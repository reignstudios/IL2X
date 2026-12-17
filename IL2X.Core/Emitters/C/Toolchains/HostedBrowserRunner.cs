using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace IL2X.Core.Emitters.C.Toolchains;

/// <summary>What a program run in a browser did: its exit code and the exact bytes of its standard output and error.</summary>
public sealed record BrowserRunResult(int ExitCode, byte[] Output, byte[] Error, string Note)
{
	/// <summary>
	/// Why Firefox did not run the program as asm.js, in the words of Firefox, or null when it compiled the
	/// module as asm.js and linked it. Always null for a run in Chrome.
	/// </summary>
	public string? AsmJsProblem { get; init; }

	/// <summary>What the browser itself wrote to its standard error and output during the run, one message per line.</summary>
	public string BrowserOutput { get; init; } = "";
}

/// <summary>
/// Runs a program in a browser. A local HTTP server on 127.0.0.1 serves the directory of the program and a
/// generated page that loads it; the page posts the exit code back to the server.
/// <para>
/// asm.js in headless Firefox, which is the only place the asm.js tests run: the page passes the arguments
/// and standard input through <c>Module</c> and collects standard output and error byte by byte. Firefox
/// has to compile the module as asm.js; see <see cref="RunInFirefox"/>. The WASM suite runs in Node only.
/// </para>
/// <para>
/// NaCl and PNaCl in a Chrome that still has Native Client: the page embeds the .nexe, which Chrome runs, or
/// the .pexe, which it translates first. See <see cref="RunNaClInChrome"/> for what such a program gets and
/// how its output is read.
/// </para>
/// </summary>
public static class HostedBrowserRunner
{
	private const string ResultPath = "/__il2x_result";
	private const string PagePath = "/__il2x_run.html";
	private const string ManifestPath = "/__il2x_run.nmf";

	/// <summary>
	/// Runs <paramref name="scriptPath"/> in the Firefox that was named with --firefox or IL2X_FIREFOX, on a new
	/// profile in the temporary directory that is deleted afterwards; no profile of the user is read or written.
	/// The profile keeps that Firefox from connecting to anything but this machine (FirefoxStaysLocal).
	/// Returns null and a reason when there is no such Firefox, the page reported nothing within
	/// <paramref name="timeoutSeconds"/>, or the server could not start. The reason has what Firefox wrote.
	/// <para>
	/// Whether Firefox ran the program as asm.js is read from what Firefox says about the script. It writes
	/// "Successfully compiled asm.js code" for a module it accepted, "asm.js type error" for one it rejected and
	/// "asm.js link error" for one it compiled and then could not link to its heap and imports. A page cannot
	/// ask for these, and without them a rejected module runs as ordinary JavaScript with the same output. So
	/// the profile has Firefox write its script messages to its standard error
	/// (browser.dom.window.dump.enabled), and has a rejected module throw instead of running
	/// (javascript.options.throw_on_asmjs_validation_failure), which ends such a run at once.
	/// </para>
	/// </summary>
	public static BrowserRunResult? RunInFirefox(string scriptPath, IReadOnlyList<string> arguments, byte[] input, int timeoutSeconds, out string problem, CToolLocations? tools = null)
	{
		string? firefox = HostedPlatform.FindFirefox(tools, out problem);
		if (firefox == null) return null;

		string directory = Path.GetFullPath(Path.GetDirectoryName(scriptPath)!);
		string page = Page(Path.GetFileName(scriptPath), arguments, input);
		int port = FreePort();
		string origin = "http://127.0.0.1:" + port + "/";

		using var listener = new HttpListener();
		listener.Prefixes.Add(origin);
		try
		{
			listener.Start();
		}
		catch (HttpListenerException exception)
		{
			problem = "could not start the local HTTP server on " + origin + ": " + exception.Message;
			return null;
		}

		var result = new TaskCompletionSource<BrowserRunResult>(TaskCreationOptions.RunContinuationsAsynchronously);
		var generated = new Dictionary<string, (string ContentType, byte[] Body)>
		{
			[PagePath] = ("text/html; charset=utf-8", Encoding.UTF8.GetBytes(page))
		};
		var serving = Task.Run(() => Serve(listener, directory, generated, result));

		string profile = Path.Combine(Path.GetTempPath(), "il2x-firefox-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(profile);
		File.WriteAllText(Path.Combine(profile, "user.js"), FirefoxPreferences + "\n" + FirefoxStaysLocal(port) + "\n");

		var start = new ProcessStartInfo(firefox)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8
		};
		// lets the profile replace the settings server; see FirefoxStaysLocal
		start.Environment["MOZ_REMOTE_SETTINGS_DEVTOOLS"] = "1";
		foreach (string argument in new[] { "-headless", "-no-remote", "-new-instance", "-profile", profile, origin + PagePath.TrimStart('/') })
			start.ArgumentList.Add(argument);

		using var browser = new Process { StartInfo = start };
		BrowserRunResult? reported = null;
		ProcessText? written = null, said = null;
		try
		{
			browser.Start();
			// read as it comes, so that Firefox never blocks on a full pipe
			written = new ProcessText(browser.StandardOutput);
			said = new ProcessText(browser.StandardError);

			if (result.Task.Wait(TimeSpan.FromSeconds(timeoutSeconds))) reported = result.Task.Result;
			else problem = $"did not finish within {timeoutSeconds} seconds";
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
		{
			problem = "could not start Firefox: " + exception.Message;
		}
		finally
		{
			// the page of a program that has ended, or that hangs, cannot close its browser: the processes
			// this run started are ended, and only those
			try { if (!browser.HasExited) browser.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
			try { browser.WaitForExit(10000); } catch (InvalidOperationException) { }
			listener.Stop();
			try { serving.Wait(5000); } catch (AggregateException) { }
			DeleteProfile(profile);
		}

		string errorText = said?.Finish() ?? "", outputText = written?.Finish() ?? "";
		string browserOutput = Lines(errorText + "\n" + outputText);
		if (reported == null)
		{
			if (browserOutput.Length != 0) problem += "\nFirefox wrote:\n" + browserOutput;
			return null;
		}
		problem = "";
		return reported with { AsmJsProblem = AsmJsProblem(errorText, reported.Note, origin), BrowserOutput = browserOutput };
	}

	private const string TypeError = "asm.js type error: ";
	private const string LinkError = "asm.js link error: ";
	private const string NotLoaded = "the script could not be loaded: ";
	private const string Uncaught = "uncaught error: ";

	/// <summary>
	/// What Firefox said against the program being asm.js, or null when it compiled the module as asm.js and
	/// said nothing against it. <paramref name="browserError"/> is the standard error of a Firefox that writes
	/// its script messages there, each as "JavaScript warning: URL, line N: message" (or "error"), and
	/// <paramref name="origin"/> the start of the URLs of the run. <paramref name="note"/> is what the page
	/// reported: a module that is rejected throws, and the page has the message of that error before Firefox
	/// has written it, which it may never do, since the browser is ended once the page has reported.
	/// </summary>
	internal static string? AsmJsProblem(string browserError, string note, string origin)
	{
		bool compiled = false;
		var reasons = new List<string>();
		foreach (string line in browserError.Split('\n'))
		{
			int url = line.IndexOf(origin, StringComparison.Ordinal);
			if (url < 0) continue;
			if (line.Contains("Successfully compiled asm.js code", StringComparison.Ordinal))
			{
				compiled = true;
				continue;
			}
			if (!line.Contains(TypeError, StringComparison.Ordinal) && !line.Contains(LinkError, StringComparison.Ordinal)) continue;

			// from "line N: " on: where in the script and the message
			int place = line.IndexOf(", line ", url, StringComparison.Ordinal);
			string reason = (place < 0 ? line : line[(place + 2)..]).Trim();
			if (!reasons.Contains(reason)) reasons.Add(reason);
		}

		if (note.StartsWith(Uncaught, StringComparison.Ordinal) && (note.Contains(TypeError, StringComparison.Ordinal) || note.Contains(LinkError, StringComparison.Ordinal)))
		{
			// "uncaught error: TypeError: asm.js type error: message (line N of Program.js)"
			string thrown = note[Uncaught.Length..];
			int end = thrown.LastIndexOf(" (line ", StringComparison.Ordinal);
			string message = end < 0 ? thrown : thrown[..end];
			if (!reasons.Any(reason => reason.Contains(message, StringComparison.Ordinal))) reasons.Add(thrown);
		}

		if (reasons.Count != 0) return string.Join("\n", reasons);
		// a script that was never there was not rejected either
		return compiled || note.StartsWith(NotLoaded, StringComparison.Ordinal) ? null : "it did not say that it compiled the module as asm.js";
	}

	/// <summary>The lines of a text that have something in them, without the space at their ends.</summary>
	private static string Lines(string text) =>
		string.Join("\n", text.Split('\n').Select(line => line.Trim()).Where(line => line.Length != 0));

	/// <summary>Reads what a process writes to one of its streams while it runs.</summary>
	private sealed class ProcessText
	{
		private readonly StringBuilder text = new();
		private readonly Task reading;

		public ProcessText(StreamReader reader)
		{
			reading = Task.Run(() =>
			{
				var buffer = new char[4096];
				try
				{
					int count;
					while ((count = reader.Read(buffer, 0, buffer.Length)) > 0)
					{
						lock (text) text.Append(buffer, 0, count);
					}
				}
				catch (Exception exception) when (exception is IOException or ObjectDisposedException)
				{
					// the process is gone
				}
			});
		}

		/// <summary>What was written. Call it when the process has ended: it waits a short time for the last of the text.</summary>
		public string Finish()
		{
			try { reading.Wait(5000); } catch (AggregateException) { }
			lock (text) return text.ToString();
		}
	}

	/// <summary>
	/// Runs a Native Client program in the Chrome that was named with --chrome or IL2X_CHROME: a build of
	/// Chrome that still has Native Client. <paramref name="programPath"/> is the finalized .pexe of PNaCl
	/// (<paramref name="portable"/>), which Chrome translates with its PNaCl translator, or the x86-64 .nexe
	/// of NaCl, which it runs as it is. Returns null and a reason when there is no such Chrome, the page
	/// reported nothing within <paramref name="timeoutSeconds"/>, or the server could not start.
	/// <para>
	/// The program is the one sel_ldr runs: it has a main and is no Pepper plugin. Chrome runs main and
	/// reports its end as a module that ended before it talked to the page ("crashed"), with the exit code
	/// in exitStatus of the embed element. Standard output and error are written by Chrome's Native Client
	/// loader to the files NACL_EXE_STDOUT and NACL_EXE_STDERR name, which it only does without its sandbox
	/// (--no-sandbox). A module in a page has no arguments and no standard input.
	/// </para>
	/// <para>
	/// Chrome only runs a .nexe of a page that is no Chrome Web Store app when Native Client is enabled for
	/// all pages: the entry enable-nacl of chrome://flags, which is the switch --enable-nacl. The switch is
	/// passed here, since the profile of a run is a new one that has no flags set.
	/// </para>
	/// </summary>
	public static BrowserRunResult? RunNaClInChrome(string programPath, bool portable, int timeoutSeconds, out string problem, CToolLocations? tools = null)
	{
		string? chrome = HostedPlatform.FindChrome(tools);
		if (chrome == null)
		{
			problem = "Chrome was not found (pass --chrome <file> or set IL2X_CHROME to the chrome.exe of a build with Native Client)";
			return null;
		}

		string directory = Path.GetFullPath(Path.GetDirectoryName(programPath)!);
		int port = FreePort();
		string origin = "http://127.0.0.1:" + port + "/";

		using var listener = new HttpListener();
		listener.Prefixes.Add(origin);
		try
		{
			listener.Start();
		}
		catch (HttpListenerException exception)
		{
			problem = "could not start the local HTTP server on " + origin + ": " + exception.Message;
			return null;
		}

		var result = new TaskCompletionSource<BrowserRunResult>(TaskCreationOptions.RunContinuationsAsynchronously);
		string url = "{\"url\":" + JsonSerializer.Serialize(Uri.EscapeDataString(Path.GetFileName(programPath))) + "}";
		string manifest = portable
			? "{\"program\":{\"portable\":{\"pnacl-translate\":" + url + "}}}"
			: "{\"program\":{\"x86-64\":" + url + "}}";
		var generated = new Dictionary<string, (string ContentType, byte[] Body)>
		{
			[PagePath] = ("text/html; charset=utf-8", Encoding.UTF8.GetBytes(NaClPage(portable ? "application/x-pnacl" : "application/x-nacl"))),
			[ManifestPath] = ("application/json", Encoding.UTF8.GetBytes(manifest))
		};
		var serving = Task.Run(() => Serve(listener, directory, generated, result));

		// a profile of its own: this Chrome is an instance that knows nothing of one the user has open
		string profile = Path.Combine(Path.GetTempPath(), "il2x-chrome-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(profile);
		string outputFile = Path.Combine(profile, "il2x-stdout.txt");
		string errorFile = Path.Combine(profile, "il2x-stderr.txt");

		var start = new ProcessStartInfo(chrome)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		start.Environment["NACL_EXE_STDOUT"] = outputFile;
		start.Environment["NACL_EXE_STDERR"] = errorFile;
		foreach (string argument in new[]
		{
			"--user-data-dir=" + profile, "--no-first-run", "--no-default-browser-check", "--disable-background-networking",
			"--enable-nacl", "--no-sandbox",
			// plugins do not run in a headless Chrome of that time, so the window is put where no screen is
			"--window-position=-32000,-32000", "--window-size=400,300",
			origin + PagePath.TrimStart('/')
		})
			start.ArgumentList.Add(argument);

		using var browser = new Process { StartInfo = start };
		try
		{
			try
			{
				browser.Start();
			}
			catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
			{
				problem = "could not start Chrome: " + exception.Message;
				return null;
			}
			browser.OutputDataReceived += (_, _) => { };
			browser.ErrorDataReceived += (_, _) => { };
			browser.BeginOutputReadLine();
			browser.BeginErrorReadLine();

			if (!result.Task.Wait(TimeSpan.FromSeconds(timeoutSeconds)))
			{
				problem = $"did not finish within {timeoutSeconds} seconds";
				return null;
			}

			// the page only has the exit code; what the program wrote is in the files of the loader
			var reported = result.Task.Result;
			problem = "";
			return reported with { Output = ReadShared(outputFile), Error = ReadShared(errorFile) };
		}
		finally
		{
			try { if (!browser.HasExited) browser.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
			try { browser.WaitForExit(10000); } catch (InvalidOperationException) { }
			listener.Stop();
			try { serving.Wait(5000); } catch (AggregateException) { }
			DeleteProfile(profile);
		}
	}

	/// <summary>The bytes of a file another process may still have open; nothing when it was never written.</summary>
	private static byte[] ReadShared(string file)
	{
		for (int attempt = 0; attempt < 10; ++attempt)
		{
			try
			{
				if (!File.Exists(file)) return [];
				using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
				using var memory = new MemoryStream();
				stream.CopyTo(memory);
				return memory.ToArray();
			}
			catch (IOException)
			{
				Thread.Sleep(200);
			}
		}
		return [];
	}

	private static async Task Serve(HttpListener listener, string directory, IReadOnlyDictionary<string, (string ContentType, byte[] Body)> generated, TaskCompletionSource<BrowserRunResult> result)
	{
		while (listener.IsListening)
		{
			HttpListenerContext context;
			try
			{
				context = await listener.GetContextAsync().ConfigureAwait(false);
			}
			catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
			{
				return;
			}
			_ = Task.Run(() => Handle(context, directory, generated, result));
		}
	}

	private static void Handle(HttpListenerContext context, string directory, IReadOnlyDictionary<string, (string ContentType, byte[] Body)> generated, TaskCompletionSource<BrowserRunResult> result)
	{
		var response = context.Response;
		try
		{
			string path = Uri.UnescapeDataString(context.Request.Url!.AbsolutePath);
			if (context.Request.HttpMethod == "POST" && path == ResultPath)
			{
				using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
				result.TrySetResult(ParseResult(reader.ReadToEnd()));
				response.StatusCode = 200;
			}
			else if (generated.TryGetValue(path, out var document))
			{
				Send(response, document.ContentType, document.Body);
			}
			else
			{
				string file = Path.GetFullPath(Path.Combine(directory, path.TrimStart('/')));
				if (file.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(file))
					Send(response, ContentType(file), File.ReadAllBytes(file));
				else
					response.StatusCode = 404;
			}
		}
		catch (Exception exception) when (exception is HttpListenerException or IOException or JsonException or FormatException)
		{
			result.TrySetResult(new BrowserRunResult(-1, [], [], "the runner page sent an unreadable result: " + exception.Message));
			response.StatusCode = 500;
		}
		finally
		{
			try { response.Close(); } catch (HttpListenerException) { }
		}
	}

	private static void Send(HttpListenerResponse response, string contentType, byte[] body)
	{
		response.StatusCode = 200;
		response.ContentType = contentType;
		response.Headers["Cache-Control"] = "no-store";
		response.ContentLength64 = body.Length;
		response.OutputStream.Write(body, 0, body.Length);
	}

	private static BrowserRunResult ParseResult(string json)
	{
		using var document = JsonDocument.Parse(json);
		var root = document.RootElement;
		return new BrowserRunResult(
			root.GetProperty("exitCode").GetInt32(),
			Convert.FromBase64String(root.GetProperty("output").GetString() ?? ""),
			Convert.FromBase64String(root.GetProperty("error").GetString() ?? ""),
			root.GetProperty("note").GetString() ?? "");
	}

	private static string ContentType(string file) => Path.GetExtension(file).ToLowerInvariant() switch
	{
		".js" => "text/javascript",
		".html" => "text/html",
		".wasm" => "application/wasm",
		".pexe" => "application/x-pnacl",
		_ => "application/octet-stream"
	};

	/// <summary>
	/// The page that runs the program. Standard input, output and error are byte devices (Module.stdin / stdout /
	/// stderr), so the captured output is exactly what the program wrote, including a missing final newline.
	/// <para>
	/// Emscripten only links these devices into a program that uses its file system. One that never opens a
	/// file has none: what it writes reaches the page line by line as text, through Module.print and
	/// Module.printErr, which default to the console of the browser. The page takes those lines too, as the
	/// bytes a console gets for them (UTF-8 and a line feed). A program has one of the two paths, never both.
	/// </para>
	/// <para>
	/// The page names the program (Module.thisProgram) by the file name of its script, which is element 0 of
	/// Environment.GetCommandLineArgs; a page that names nothing leaves it at Emscripten's "./this.program".
	/// A script that cannot be fetched is reported as such, where the page would otherwise wait for an exit
	/// that never comes.
	/// </para>
	/// </summary>
	private static string Page(string script, IReadOnlyList<string> arguments, byte[] input) => $$"""
		<!doctype html>
		<html><head><meta charset="utf-8"><title>IL2X</title></head><body>
		<script>
		(function () {
			var input = atob("{{Convert.ToBase64String(input)}}");
			var script = {{JsonSerializer.Serialize(script)}};
			var position = 0, output = [], error = [], sent = false;
			function base64(bytes) {
				var text = "";
				for (var i = 0; i < bytes.length; i += 32768) text += String.fromCharCode.apply(null, bytes.slice(i, i + 32768));
				return btoa(text);
			}
			function send(exitCode, note) {
				if (sent) return;
				sent = true;
				var request = new XMLHttpRequest();
				request.open("POST", "{{ResultPath}}", false);
				request.send(JSON.stringify({ exitCode: exitCode, note: note || "", output: base64(output), error: base64(error) }));
			}
			function lines(bytes) {
				var encoder = new TextEncoder();
				return function (line) {
					var encoded = encoder.encode(String(line));
					for (var i = 0; i < encoded.length; ++i) bytes.push(encoded[i]);
					bytes.push(10);
				};
			}
			window.Module = {
				thisProgram: script,
				print: lines(output),
				printErr: lines(error),
				arguments: {{JsonSerializer.Serialize(arguments)}},
				stdin: function () { return position < input.length ? input.charCodeAt(position++) : null; },
				stdout: function (c) { if (c !== null) output.push(c & 255); },
				stderr: function (c) { if (c !== null) error.push(c & 255); },
				onExit: function (code) { send(code); },
				onAbort: function (what) { send(-1, "abort: " + what); }
			};
			window.addEventListener("error", function (e) {
				if (e.error && e.error.name === "ExitStatus") return;
				send(-1, "{{Uncaught}}" + e.message + (e.lineno ? " (line " + e.lineno + " of " + String(e.filename).split("/").pop() + ")" : ""));
			});
			var element = document.createElement("script");
			element.onerror = function () { send(-1, "{{NotLoaded}}" + element.src); };
			element.src = encodeURIComponent(script);
			document.body.appendChild(element);
		})();
		</script>
		</body></html>
		""";

	/// <summary>
	/// The page that runs a Native Client program; <paramref name="type"/> is the MIME type of NaCl or PNaCl.
	/// A program with a main that is no Pepper plugin never loads as far as the page is concerned: when it
	/// ends, Chrome reports an error ("Nexe crashed during startup") or, had it been loaded, a crash, and
	/// exitStatus is the exit code of the program then. It stays -1 when the module never ran (a program
	/// Chrome could not fetch, translate or load); lastError says why.
	/// </summary>
	private static string NaClPage(string type) => $$"""
		<!doctype html>
		<html><head><meta charset="utf-8"><title>IL2X</title></head><body>
		<div id="listener"></div>
		<script>
		(function () {
			var sent = false;
			var listener = document.getElementById("listener");
			var module = document.createElement("embed");
			function send() {
				if (sent) return;
				sent = true;
				var request = new XMLHttpRequest();
				request.open("POST", "{{ResultPath}}", false);
				request.send(JSON.stringify({ exitCode: module.exitStatus, note: module.lastError || "", output: "", error: "" }));
			}
			["error", "crash", "abort", "load"].forEach(function (name) {
				listener.addEventListener(name, function () {
					// loaded after all: the program is a Pepper plugin, which this runner does not talk to
					if (name !== "load") send();
				}, true);
			});
			module.setAttribute("width", "0");
			module.setAttribute("height", "0");
			module.setAttribute("src", "{{ManifestPath.TrimStart('/')}}");
			module.setAttribute("type", "{{type}}");
			listener.appendChild(module);
		})();
		</script>
		</body></html>
		""";

	/// <summary>
	/// A fresh profile per run: no updates, telemetry, first-run pages or slow-script dialogs. The last four
	/// are what tells whether Firefox ran a program as asm.js: asm.js is on whatever the default of the version
	/// is, a module that is rejected throws, script messages go to standard error, and the notice that asm.js
	/// is deprecated, which every module gets, is left out of them.
	/// </summary>
	private const string FirefoxPreferences = """
		user_pref("app.update.disabledForTesting", true);
		user_pref("app.update.auto", false);
		user_pref("browser.shell.checkDefaultBrowser", false);
		user_pref("browser.startup.homepage_override.mstone", "ignore");
		user_pref("browser.aboutwelcome.enabled", false);
		user_pref("browser.sessionstore.resume_from_crash", false);
		user_pref("datareporting.policy.dataSubmissionEnabled", false);
		user_pref("datareporting.healthreport.uploadEnabled", false);
		user_pref("toolkit.telemetry.enabled", false);
		user_pref("toolkit.startup.max_resumed_crashes", -1);
		user_pref("extensions.update.enabled", false);
		user_pref("network.captive-portal-service.enabled", false);
		user_pref("network.connectivity-service.enabled", false);
		user_pref("dom.max_script_run_time", 0);
		user_pref("dom.max_chrome_script_run_time", 0);
		user_pref("javascript.options.asmjs", true);
		user_pref("javascript.options.throw_on_asmjs_validation_failure", true);
		user_pref("browser.dom.window.dump.enabled", true);
		user_pref("javascript.options.warn_asmjs_deprecation", false);
		""";

	/// <summary>
	/// Keeps the Firefox of a run on this machine: a browser contacts its maker's servers on its own (settings
	/// it syncs, experiments, updates of media plugins and built-in add-ons, push, its region, lists of unsafe
	/// sites), and a test needs none of it. Two layers:
	/// <para>
	/// Everything that is not for 127.0.0.1 goes to a proxy, and the proxy is the server of the run at
	/// <paramref name="port"/>, which serves 127.0.0.1 only and turns such a request down. Firefox is told not
	/// to go around a proxy that fails, which it otherwise does for its own requests.
	/// </para>
	/// <para>
	/// The parts that were seen asking are switched off, so that they do not try, and the two that complain
	/// about every failed try are kept from writing. The settings server can only be replaced in a release of
	/// Firefox that is started with MOZ_REMOTE_SETTINGS_DEVTOOLS in its environment, which the run sets.
	/// </para>
	/// </summary>
	private static string FirefoxStaysLocal(int port) => $"""
		user_pref("network.proxy.type", 1);
		user_pref("network.proxy.http", "127.0.0.1");
		user_pref("network.proxy.http_port", {port});
		user_pref("network.proxy.ssl", "127.0.0.1");
		user_pref("network.proxy.ssl_port", {port});
		user_pref("network.proxy.no_proxies_on", "127.0.0.1");
		user_pref("network.proxy.failover_direct", false);
		user_pref("network.proxy.allow_bypass", false);
		user_pref("services.settings.server", "data:,#remote-settings-dummy/v1");
		user_pref("services.settings.loglevel", "off");
		user_pref("messaging-system.log", "off");
		user_pref("app.normandy.enabled", false);
		user_pref("app.shield.optoutstudies.enabled", false);
		user_pref("media.gmp-manager.updateEnabled", false);
		user_pref("extensions.systemAddon.update.enabled", false);
		user_pref("dom.push.connection.enabled", false);
		user_pref("browser.region.update.enabled", false);
		user_pref("browser.region.network.url", "");
		user_pref("browser.safebrowsing.malware.enabled", false);
		user_pref("browser.safebrowsing.phishing.enabled", false);
		user_pref("browser.safebrowsing.downloads.remote.enabled", false);
		""";

	private static int FreePort()
	{
		var socket = new TcpListener(IPAddress.Loopback, 0);
		socket.Start();
		int port = ((IPEndPoint)socket.LocalEndpoint).Port;
		socket.Stop();
		return port;
	}

	private static void DeleteProfile(string profile)
	{
		for (int attempt = 0; attempt < 10; ++attempt)
		{
			try
			{
				if (Directory.Exists(profile)) Directory.Delete(profile, recursive: true);
				return;
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
				Thread.Sleep(500);
			}
		}
	}
}
