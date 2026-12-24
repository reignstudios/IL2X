using System.Diagnostics.CodeAnalysis;
using IL2X.Runtime;

namespace System.Diagnostics
{
	/// <summary>
	/// Checks and messages that only exist in builds that define DEBUG: calls of these methods are left out
	/// by the C# compiler everywhere else.
	///
	/// Deviations from .NET:
	/// - Messages are written to the standard error stream. .NET sends them to an attached debugger, which
	///   does not exist here.
	/// - A failed assertion writes "Process terminated. Assertion failed." and the messages to the standard
	///   error stream and ends the program at once with exit code 255 (IL2X_FAIL_FAST_EXIT_CODE of
	///   il2x_osinfo.c), without running finally blocks. .NET ends the process in the same way, but with
	///   the exit code of a crash and with a stack trace.
	/// - The overloads that format (string format, params object[] args) and the interpolated string handlers
	///   are missing; the C# compiler then passes an interpolated string as a string.
	/// </summary>
	public static class Debug
	{
		public static bool AutoFlush
		{
			get => true;
			set { }
		}

		public static int IndentLevel
		{
			get => DebugOutput.IndentLevel;
			set => DebugOutput.IndentLevel = value < 0 ? 0 : value;
		}

		public static int IndentSize
		{
			get => DebugOutput.IndentSize;
			set => DebugOutput.IndentSize = value < 0 ? 0 : value;
		}

		[Conditional("DEBUG")]
		public static void Close() { }

		[Conditional("DEBUG")]
		public static void Flush() { }

		[Conditional("DEBUG")]
		public static void Indent() => ++DebugOutput.IndentLevel;

		[Conditional("DEBUG")]
		public static void Unindent()
		{
			if (DebugOutput.IndentLevel > 0) --DebugOutput.IndentLevel;
		}

		[Conditional("DEBUG")]
		public static void Assert([DoesNotReturnIf(false)] bool condition)
		{
			if (!condition) DebugOutput.Fail(string.Empty, string.Empty);
		}

		[Conditional("DEBUG")]
		public static void Assert([DoesNotReturnIf(false)] bool condition, string? message)
		{
			if (!condition) DebugOutput.Fail(message, string.Empty);
		}

		[Conditional("DEBUG")]
		public static void Assert([DoesNotReturnIf(false)] bool condition, string? message, string? detailMessage)
		{
			if (!condition) DebugOutput.Fail(message, detailMessage);
		}

		[Conditional("DEBUG")]
		[DoesNotReturn]
		public static void Fail(string? message) => DebugOutput.Fail(message, string.Empty);

		[Conditional("DEBUG")]
		[DoesNotReturn]
		public static void Fail(string? message, string? detailMessage) => DebugOutput.Fail(message, detailMessage);

		[Conditional("DEBUG")]
		public static void Print(string message) => DebugOutput.WriteLine(message);

		[Conditional("DEBUG")]
		public static void Write(string? message) => DebugOutput.Write(message);

		[Conditional("DEBUG")]
		public static void Write(object? value) => DebugOutput.Write(value?.ToString());

		[Conditional("DEBUG")]
		public static void Write(string? message, string? category) => DebugOutput.Write(DebugOutput.WithCategory(message, category));

		[Conditional("DEBUG")]
		public static void Write(object? value, string? category) => DebugOutput.Write(DebugOutput.WithCategory(value?.ToString(), category));

		[Conditional("DEBUG")]
		public static void WriteLine(string? message) => DebugOutput.WriteLine(message);

		[Conditional("DEBUG")]
		public static void WriteLine(object? value) => DebugOutput.WriteLine(value?.ToString());

		[Conditional("DEBUG")]
		public static void WriteLine(string? message, string? category) => DebugOutput.WriteLine(DebugOutput.WithCategory(message, category));

		[Conditional("DEBUG")]
		public static void WriteLine(object? value, string? category) => DebugOutput.WriteLine(DebugOutput.WithCategory(value?.ToString(), category));

		[Conditional("DEBUG")]
		public static void WriteIf(bool condition, string? message)
		{
			if (condition) DebugOutput.Write(message);
		}

		[Conditional("DEBUG")]
		public static void WriteIf(bool condition, object? value)
		{
			if (condition) DebugOutput.Write(value?.ToString());
		}

		[Conditional("DEBUG")]
		public static void WriteLineIf(bool condition, string? message)
		{
			if (condition) DebugOutput.WriteLine(message);
		}

		[Conditional("DEBUG")]
		public static void WriteLineIf(bool condition, object? value)
		{
			if (condition) DebugOutput.WriteLine(value?.ToString());
		}
	}

	/// <summary>
	/// Where <see cref="Debug"/> and <see cref="Trace"/> write to: the standard error stream, through il2x_osinfo.c.
	/// The indentation is shared by both classes, like in .NET. It is not thread safe: when threads write at
	/// the same time their text and the indentation can get mixed, but nothing breaks.
	/// </summary>
	internal static class DebugOutput
	{
		internal static int IndentLevel;
		internal static int IndentSize = 4;

		// whether the next text starts a line, which is where the indentation goes
		private static bool s_atLineStart = true;

		internal static void Write(string? message)
		{
			if (string.IsNullOrEmpty(message)) return;

			if (s_atLineStart)
			{
				int indent = IndentLevel * IndentSize;
				if (indent > 0) WriteRaw(new string(' ', indent));
				s_atLineStart = false;
			}

			WriteRaw(message!);
			if (message![message.Length - 1] == '\n') s_atLineStart = true;
		}

		internal static void WriteLine(string? message)
		{
			Write(message);
			Write(Environment.NewLine);
		}

		internal static string? WithCategory(string? message, string? category)
		{
			return category == null ? message : category + ": " + message;
		}

		/// <summary>Ends the program with the messages of a failed assertion.</summary>
		[DoesNotReturn]
		internal static void Fail(string? message, string? detailMessage)
		{
			string text = "Process terminated. Assertion failed.";
			if (!string.IsNullOrEmpty(message)) text = text + Environment.NewLine + message;
			if (!string.IsNullOrEmpty(detailMessage)) text = text + Environment.NewLine + detailMessage;

			// as the other targets end such a program: the text on standard error, exit code 255
			IL2X.Java.IO.PrintStream error = IL2X.Java.Lang.JavaSystem.Error;
			error.Print(text);
			error.Print('\n');
			error.Flush();
			IL2X.Java.Lang.JavaSystem.Exit(255);

			// not reached: the JVM has ended
			throw new InvalidOperationException(text);
		}

		private static void WriteRaw(string text)
		{
			IL2X.Java.IO.PrintStream error = IL2X.Java.Lang.JavaSystem.Error;
			error.Print(text);
			error.Flush();
		}
	}
}
