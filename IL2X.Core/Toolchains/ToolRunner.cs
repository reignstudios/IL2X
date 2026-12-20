using System.Diagnostics;
using System.Text;

namespace IL2X.Core.Toolchains;

/// <summary>What the toolchains of every emitter do with the compilers and linkers they drive: find them, run them, hand them lists of files.</summary>
public static class ToolRunner
{
	/// <summary>Searches a PATH style list for an executable (with the usual extensions on Windows).</summary>
	public static string? FindOnPath(string fileName, string? pathVariable)
	{
		if (string.IsNullOrEmpty(pathVariable)) return null;
		string[] extensions = OperatingSystem.IsWindows() ? [".exe", ".cmd", ".bat", ""] : [""];

		foreach (string directory in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
		{
			foreach (string extension in extensions)
			{
				string candidate;
				try
				{
					candidate = Path.Combine(directory.Trim().Trim('"'), fileName + extension);
				}
				catch (ArgumentException)
				{
					continue; // malformed PATH entry
				}
				if (File.Exists(candidate)) return candidate;
			}
		}
		return null;
	}

	/// <summary>
	/// Runs a tool to its end and returns its exit code with everything it wrote. A tool that cannot be
	/// started, or that does not finish within 45 minutes, gives -1 and the reason.
	/// </summary>
	public static (int ExitCode, string Output) Run(string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string>? environment = null)
	{
		var startInfo = new ProcessStartInfo(fileName, arguments)
		{
			WorkingDirectory = workingDirectory,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		if (environment != null)
		{
			startInfo.Environment.Clear();
			foreach (var pair in environment) startInfo.Environment[pair.Key] = pair.Value;
		}

		var output = new StringBuilder();
		using var process = new Process { StartInfo = startInfo };
		process.OutputDataReceived += (_, e) => Append(e.Data);
		process.ErrorDataReceived += (_, e) => Append(e.Data);

		try
		{
			process.Start();
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
		{
			return (-1, $"Cannot start '{fileName}': {exception.Message}");
		}

		process.BeginOutputReadLine();
		process.BeginErrorReadLine();
		/* Single-file layouts (e.g. Vectors) can exceed 15 minutes under --gc-stress / PortableGC. */
		if (!process.WaitForExit(45 * 60 * 1000))
		{
			process.Kill(entireProcessTree: true);
			return (-1, output + "\nThe compiler did not finish within 45 minutes.");
		}
		process.WaitForExit(); // flushes the output handlers
		return (process.ExitCode, output.ToString());

		void Append(string? line)
		{
			if (line == null) return;
			lock (output) output.AppendLine(line);
		}
	}

	/// <summary>Writes a response file with one quoted path per line. Forward slashes are understood by every compiler.</summary>
	public static string WriteResponseFile(string path, IEnumerable<string> files)
	{
		File.WriteAllLines(path, files.Select(file => "\"" + file.Replace('\\', '/') + "\""));
		return path;
	}
}
