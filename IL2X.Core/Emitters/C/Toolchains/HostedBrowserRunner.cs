using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace IL2X.Core.Emitters.C.Toolchains;

/// <summary>What a program run in a browser did: its exit code and the exact bytes of its standard output and error.</summary>
public sealed record BrowserRunResult(int ExitCode, byte[] Output, byte[] Error, string Note);

/// <summary>
/// Runs an Emscripten asm.js program (linked with <c>-sENVIRONMENT=web,node</c>) in a headless browser. A local
/// HTTP server on 127.0.0.1 serves the directory of the program and a generated page that loads it: the page passes
/// the arguments and standard input through <c>Module</c>, collects standard output and error byte by byte, and
/// posts them with the exit code back to the server. Used for asm.js in Firefox; the WASM suite runs in Node only.
/// </summary>
public static class HostedBrowserRunner
{
	private const string ResultPath = "/__il2x_result";
	private const string PagePath = "/__il2x_run.html";

	/// <summary>
	/// Runs <paramref name="scriptPath"/> in the user-supplied Firefox. Returns null and a reason when Firefox is
	/// missing, the page reported nothing within <paramref name="timeoutSeconds"/>, or the server could not start.
	/// </summary>
	public static BrowserRunResult? RunInFirefox(string scriptPath, IReadOnlyList<string> arguments, byte[] input, int timeoutSeconds, out string problem, CToolLocations? tools = null)
	{
		string? firefox = HostedPlatform.FindFirefox(tools);
		if (firefox == null)
		{
			problem = "Firefox was not found (pass --firefox <file> or set IL2X_FIREFOX to firefox.exe)";
			return null;
		}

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
		var serving = Task.Run(() => Serve(listener, directory, page, result));

		string profile = Path.Combine(Path.GetTempPath(), "il2x-firefox-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(profile);
		File.WriteAllText(Path.Combine(profile, "user.js"), FirefoxPreferences);

		var start = new ProcessStartInfo(firefox)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		foreach (string argument in new[] { "-headless", "-no-remote", "-new-instance", "-profile", profile, origin + PagePath.TrimStart('/') })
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
				problem = "could not start Firefox: " + exception.Message;
				return null;
			}
			// Firefox writes a lot of its own diagnostics; drain them so it never blocks on a full pipe.
			browser.OutputDataReceived += (_, _) => { };
			browser.ErrorDataReceived += (_, _) => { };
			browser.BeginOutputReadLine();
			browser.BeginErrorReadLine();

			if (!result.Task.Wait(TimeSpan.FromSeconds(timeoutSeconds)))
			{
				problem = $"did not finish within {timeoutSeconds} seconds";
				return null;
			}
			problem = "";
			return result.Task.Result;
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

	private static async Task Serve(HttpListener listener, string directory, string page, TaskCompletionSource<BrowserRunResult> result)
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
			_ = Task.Run(() => Handle(context, directory, page, result));
		}
	}

	private static void Handle(HttpListenerContext context, string directory, string page, TaskCompletionSource<BrowserRunResult> result)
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
			else if (path == PagePath)
			{
				Send(response, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(page));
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
		_ => "application/octet-stream"
	};

	/// <summary>
	/// The page that runs the program. Standard input, output and error are byte devices (Module.stdin / stdout /
	/// stderr), so the captured output is exactly what the program wrote, including a missing final newline.
	/// </summary>
	private static string Page(string script, IReadOnlyList<string> arguments, byte[] input) => $$"""
		<!doctype html>
		<html><head><meta charset="utf-8"><title>IL2X</title></head><body>
		<script>
		(function () {
			var input = atob("{{Convert.ToBase64String(input)}}");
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
			window.Module = {
				arguments: {{JsonSerializer.Serialize(arguments)}},
				stdin: function () { return position < input.length ? input.charCodeAt(position++) : null; },
				stdout: function (c) { if (c !== null) output.push(c & 255); },
				stderr: function (c) { if (c !== null) error.push(c & 255); },
				onExit: function (code) { send(code); },
				onAbort: function (what) { send(-1, "abort: " + what); }
			};
			window.addEventListener("error", function (e) {
				if (e.error && e.error.name === "ExitStatus") return;
				send(-1, "uncaught error: " + e.message);
			});
		})();
		</script>
		<script src="{{script}}"></script>
		</body></html>
		""";

	/// <summary>A fresh profile per run: no updates, telemetry, first-run pages or slow-script dialogs.</summary>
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
