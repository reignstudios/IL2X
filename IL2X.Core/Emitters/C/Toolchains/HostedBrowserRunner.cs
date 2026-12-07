using System.Diagnostics;
using System.Text;

namespace IL2X.Core.Emitters.C.Toolchains;

/// <summary>
/// Runs an Emscripten <c>*.browser.html</c> package in Firefox via <c>emrun</c> and captures the program's
/// standard output. Used for optional asm.js smoke checks; the WASM suite runner is Node only.
/// </summary>
public static class HostedBrowserRunner
{
	/// <summary>
	/// Serves <paramref name="htmlPath"/> with emrun in the user-supplied Firefox (asm.js / wasm2js smoke) and
	/// returns captured stdout, or null.
	/// </summary>
	public static string? RunWithFirefox(string htmlPath, int timeoutSeconds, out string log) =>
		RunWithBrowser(htmlPath, HostedPlatform.FindFirefox(), "Firefox", timeoutSeconds, out log);

	/// <summary>
	/// Serves <paramref name="htmlPath"/> with emrun, opens it in <paramref name="browserPath"/>, and returns
	/// captured stdout, or null when emrun / the browser is missing. Times out after <paramref name="timeoutSeconds"/>.
	/// </summary>
	public static string? RunWithBrowser(string htmlPath, string? browserPath, string browserName, int timeoutSeconds, out string log)
	{
		log = "";
		if (!File.Exists(htmlPath))
		{
			log = "browser html was not found: " + htmlPath;
			return null;
		}

		string? emrun = FindEmrun();
		if (emrun == null)
		{
			log = "emrun was not found (activate EMSDK)";
			return null;
		}
		if (string.IsNullOrWhiteSpace(browserPath) || !File.Exists(browserPath))
		{
			log = browserName + " was not found";
			return null;
		}

		var start = new ProcessStartInfo(emrun)
		{
			WorkingDirectory = Path.GetDirectoryName(htmlPath)!,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		start.ArgumentList.Add("--browser");
		start.ArgumentList.Add(browserPath);
		start.ArgumentList.Add("--no_emrun_detect");
		start.ArgumentList.Add("--kill_exit");
		start.ArgumentList.Add(htmlPath);

		var output = new StringBuilder();
		var error = new StringBuilder();
		using var process = new Process { StartInfo = start };
		process.OutputDataReceived += (_, e) => { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
		process.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (error) error.AppendLine(e.Data); };

		try
		{
			process.Start();
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
		{
			log = "could not start emrun: " + exception.Message;
			return null;
		}

		process.BeginOutputReadLine();
		process.BeginErrorReadLine();
		if (!process.WaitForExit(timeoutSeconds * 1000))
		{
			try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
			log = "emrun/" + browserName + " did not finish within " + timeoutSeconds + " seconds\n" + error;
			string partial = output.ToString();
			return partial.Length != 0 ? partial : null;
		}
		process.WaitForExit();
		log = error.ToString();
		return output.ToString();
	}

	private static string? FindEmrun()
	{
		string? onPath = CToolchain.FindExecutableOnPath("emrun");
		if (onPath != null) return onPath;
		string? root = HostedPlatform.FindEmscriptenRoot();
		if (root == null) return null;
		foreach (string relative in new[]
		{
			Path.Combine("upstream", "emscripten", "emrun.exe"),
			Path.Combine("upstream", "emscripten", "emrun.bat"),
			Path.Combine("upstream", "emscripten", "emrun"),
			Path.Combine("upstream", "emscripten", "emrun.py")
		})
		{
			string candidate = Path.Combine(root, relative);
			if (File.Exists(candidate)) return candidate;
		}
		return null;
	}
}
