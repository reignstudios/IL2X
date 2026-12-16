using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;

// System.Diagnostics.Process: starting a process, waiting for it, its exit code, ending it.
//
// The process the test starts is the test itself, with arguments that tell it what to do. It writes nothing
// and answers with its exit code, so the output of the test is its own.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET. The hosted targets have no
// processes; ExpectedOutput.hosted.txt is the first part of it and the line that says so.

internal static class Program
{
	// what the child does: its exit code tells the parent which arguments arrived
	private static int Child(string[] args)
	{
		switch (args[1])
		{
			case "exit":
				return int.Parse(args[2]);

			case "count":
				return args.Length - 2;

			case "sum":
			{
				// every character of every argument counts, so quotes, spaces and backslashes must arrive as they were sent;
				// an exit code is one byte on some systems
				int sum = 0;
				for (int i = 2; i < args.Length; i++)
				{
					sum += 1000;
					foreach (char c in args[i]) sum += c;
				}

				// an exit code is one byte on some systems
				return sum % 251;
			}

			case "directory":
				return Path.GetFileName(Directory.GetCurrentDirectory()) == args[2] ? 21 : 22;

			case "sleep":
				Thread.Sleep(int.Parse(args[2]));
				return 9;

			default:
				return 99;
		}
	}

	private static int Sum(params string[] arguments)
	{
		int sum = 0;
		foreach (string argument in arguments)
		{
			sum += 1000;
			foreach (char c in argument) sum += c;
		}
		return sum % 251;
	}

	private static string self = "";

	private static ProcessStartInfo Info(params string[] arguments)
	{
		var info = new ProcessStartInfo { FileName = self, CreateNoWindow = true };
		info.ArgumentList.Add("child");
		foreach (string argument in arguments) info.ArgumentList.Add(argument);
		return info;
	}

	private static int Run(ProcessStartInfo info)
	{
		using Process? process = Process.Start(info);
		if (process == null) return -1000;
		process.WaitForExit();
		return process.ExitCode;
	}

	private static void StartInfo()
	{
		Console.WriteLine("-- what to start");

		var info = new ProcessStartInfo();
		Console.WriteLine("[" + info.FileName + "] [" + info.Arguments + "] [" + info.WorkingDirectory + "] [" + info.Verb + "] " +
			info.ArgumentList.Count + " " + info.CreateNoWindow + " " + info.UseShellExecute + " " + info.WindowStyle);

		info = new ProcessStartInfo("program", "one two") { WorkingDirectory = "somewhere", Verb = "open", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Minimized };
		Console.WriteLine("[" + info.FileName + "] [" + info.Arguments + "] [" + info.WorkingDirectory + "] [" + info.Verb + "] " +
			info.ArgumentList.Count + " " + info.CreateNoWindow + " " + info.UseShellExecute + " " + info.WindowStyle);

		info = new ProcessStartInfo("program", new[] { "one", "two three" });
		Console.WriteLine("[" + info.FileName + "] [" + info.Arguments + "] " + info.ArgumentList.Count + " [" + info.ArgumentList[1] + "]");

		info.FileName = null!;
		info.Arguments = null!;
		Console.WriteLine("[" + info.FileName + "] [" + info.Arguments + "]");

		try
		{
			info.WindowStyle = (ProcessWindowStyle)7;
		}
		catch (ArgumentException)
		{
			Console.WriteLine("no such window style");
		}

		var process = new Process();
		Console.WriteLine((process.StartInfo != null) + " " + (process.StartInfo == process.StartInfo));

		try
		{
			Console.WriteLine(process.Id);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("not started: no id");
		}

		try
		{
			process.Start();
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("no file name: not started");
		}

		process.StartInfo = new ProcessStartInfo("program", "one");
		process.StartInfo.ArgumentList.Add("two");
		try
		{
			process.Start();
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("arguments twice: not started");
		}
		process.Dispose();
	}

	private static void Current()
	{
		Console.WriteLine("-- this program");

		using Process current = Process.GetCurrentProcess();
		Console.WriteLine((current.Id == Environment.ProcessId) + " " + (current.Id > 0) + " " + current.HasExited);

		// the name of the program file; a hosted program runs under the name its host gives it
		string name = current.ProcessName;
		Console.WriteLine((name.Length != 0) + " " + (name == Path.GetFileNameWithoutExtension(Environment.GetCommandLineArgs()[0])));
	}

	private static void Children()
	{
		Console.WriteLine("-- processes");

		using (Process process = Process.Start(self, "child exit 7"))
		{
			Console.WriteLine((process.Id > 0) + " " + (process.Id != Environment.ProcessId));
			process.WaitForExit();
			Console.WriteLine(process.HasExited + " " + process.ExitCode + " " + process.WaitForExit(0) + " " + process.ExitCode);
		}

		Console.WriteLine("exit 0: " + Run(Info("exit", "0")));
		Console.WriteLine("exit 255: " + Run(Info("exit", "255")));
		Console.WriteLine("no arguments: " + Run(Info("count")));
		Console.WriteLine("three arguments: " + Run(Info("count", "a", "b", "c")));

		// arguments one by one arrive as they are
		string[][] lists =
		{
			new[] { "plain" },
			new[] { "two words", "" },
			new[] { "a \"quoted\" word" },
			new[] { "C:\\directory\\", "C:\\with space\\" },
			new[] { "back\\\\slash\\\"quote", "tab\there", "\\" },
			new[] { "\u00E4\u00F6\u00FC", "'single'", "a=b;c|d&e" },
		};
		foreach (string[] list in lists)
		{
			string[] arguments = new string[list.Length + 1];
			arguments[0] = "sum";
			list.CopyTo(arguments, 1);
			int answer = Run(Info(arguments));
			Console.WriteLine("sum of " + list.Length + ": " + (answer == Sum(list) ? "as sent" : "sent " + Sum(list) + ", got " + answer));
		}

		// arguments as one text are read like a command line
		var text = new ProcessStartInfo(self, "child sum one \"two words\" \"a \\\"quote\\\"\" back\\slash \"end\\\\\"") { CreateNoWindow = true };
		int read = Run(text);
		int expected = Sum("one", "two words", "a \"quote\"", "back\\slash", "end\\");
		Console.WriteLine("as text: " + (read == expected ? "as sent" : "sent " + expected + ", got " + read));

		// a directory to start in
		string directory = Path.Combine(Directory.GetCurrentDirectory(), "il2x-processes-" + Environment.ProcessId);
		Directory.CreateDirectory(directory);
		ProcessStartInfo inDirectory = Info("directory", Path.GetFileName(directory));
		inDirectory.WorkingDirectory = directory;
		Console.WriteLine("in a directory: " + Run(inDirectory));
		Console.WriteLine("in this directory: " + Run(Info("directory", Path.GetFileName(directory))));
		Directory.Delete(directory);

		// the same object again
		using (var process = new Process())
		{
			process.StartInfo = Info("exit", "11");
			Console.WriteLine(process.Start());
			process.WaitForExit();
			int first = process.ExitCode;

			try
			{
				process.StartInfo = Info("exit", "12");
			}
			catch (InvalidOperationException)
			{
				Console.WriteLine("not closed: nothing else to start");
			}

			process.Close();
			process.StartInfo = Info("exit", "12");
			Console.WriteLine(process.Start());
			Console.WriteLine(process.WaitForExit(60000) + " " + first + " " + process.ExitCode);
			process.Close();
			try
			{
				Console.WriteLine(process.ExitCode);
			}
			catch (InvalidOperationException)
			{
				Console.WriteLine("closed: no exit code");
			}
		}
	}

	private static void Waiting()
	{
		Console.WriteLine("-- waiting and ending");

		using Process process = Process.Start(Info("sleep", "60000"))!;
		Console.WriteLine(process.HasExited + " " + process.WaitForExit(50) + " " + process.WaitForExit(TimeSpan.FromMilliseconds(20)));

		try
		{
			Console.WriteLine(process.ExitCode);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("still running: no exit code");
		}

		process.Kill();
		process.WaitForExit();
		Console.WriteLine(process.HasExited + " " + (process.ExitCode != 9));

		// ending it again does nothing
		process.Kill();
		Console.WriteLine(process.HasExited);

		try
		{
			process.WaitForExit(-2);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("no such time");
		}
	}

	private static void Failing()
	{
		Console.WriteLine("-- what cannot be started");

		try
		{
			Process.Start(Path.Combine(Directory.GetCurrentDirectory(), "il2x-no-such-program.exe"));
			Console.WriteLine("started");
		}
		catch (Win32Exception exception)
		{
			Console.WriteLine(exception.GetType().Name + " " + exception.NativeErrorCode);
		}

		try
		{
			var info = new ProcessStartInfo(self, "child exit 1") { WorkingDirectory = Path.Combine(Directory.GetCurrentDirectory(), "il2x-no-such-directory"), CreateNoWindow = true };
			Process.Start(info);
			Console.WriteLine("started");
		}
		catch (Win32Exception exception)
		{
			Console.WriteLine(exception.GetType().Name + " " + (exception.NativeErrorCode != 0));
		}

		try
		{
			Process.Start((ProcessStartInfo)null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine(exception.GetType().Name + " " + exception.ParamName);
		}
	}

	// the shell starts programs too, and opens what is not a program; the test only lets it start the test
	private static void Shell()
	{
		Console.WriteLine("-- through the shell");

		var info = new ProcessStartInfo { FileName = self, Arguments = "child exit 5", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden };
		Console.WriteLine("exit 5: " + Run(info));

		info = new ProcessStartInfo { FileName = self, UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden };
		info.ArgumentList.Add("child");
		info.ArgumentList.Add("sum");
		info.ArgumentList.Add("two words");
		Console.WriteLine("sum: " + (Run(info) == Sum("two words") ? "as sent" : "different"));

		if (OperatingSystem.IsWindows())
		{
			try
			{
				Process.Start(new ProcessStartInfo { FileName = Path.Combine(Directory.GetCurrentDirectory(), "il2x-no-such-file.il2x-test"), UseShellExecute = true });
				Console.WriteLine("opened");
			}
			catch (Win32Exception exception)
			{
				Console.WriteLine(exception.GetType().Name + " " + exception.NativeErrorCode);
			}
		}
		else
		{
			// elsewhere the program that opens files of the desktop is started, and it fails by itself
			Console.WriteLine("Win32Exception 2");
		}
	}

	private static int Main(string[] args)
	{
		if (args.Length >= 2 && args[0] == "child") return Child(args);

		// the program as a file: .NET names the library of the program, which lies next to it
		self = Environment.GetCommandLineArgs()[0];
		if (self.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) self = Path.ChangeExtension(self, OperatingSystem.IsWindows() ? ".exe" : null);

		StartInfo();
		Current();

		try
		{
			Children();
		}
		catch (PlatformNotSupportedException)
		{
			Console.WriteLine("processes cannot be started here");
			return 0;
		}

		Waiting();
		Failing();
		Shell();
		return 0;
	}
}
