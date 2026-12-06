using System.Diagnostics.CodeAnalysis;

namespace System.Diagnostics
{
	/// <summary>
	/// Checks and messages that only exist in builds that define TRACE: calls of these methods are left out
	/// by the C# compiler everywhere else.
	///
	/// Deviations from .NET:
	/// - There are no listeners, switches or configuration: messages are written to the standard error stream,
	///   and a failed assertion ends the program like <see cref="Debug.Assert(bool)"/> does.
	/// - The overloads that format (string format, params object[] args) are missing.
	/// </summary>
	public static class Trace
	{
		public static bool AutoFlush
		{
			get => true;
			set { }
		}

		/// <summary>Whether messages are written under a lock: there is none, see the class.</summary>
		public static bool UseGlobalLock
		{
			get => false;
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

		[Conditional("TRACE")]
		public static void Close() { }

		[Conditional("TRACE")]
		public static void Flush() { }

		[Conditional("TRACE")]
		public static void Indent() => ++DebugOutput.IndentLevel;

		[Conditional("TRACE")]
		public static void Unindent()
		{
			if (DebugOutput.IndentLevel > 0) --DebugOutput.IndentLevel;
		}

		[Conditional("TRACE")]
		public static void Assert([DoesNotReturnIf(false)] bool condition)
		{
			if (!condition) DebugOutput.Fail(string.Empty, string.Empty);
		}

		[Conditional("TRACE")]
		public static void Assert([DoesNotReturnIf(false)] bool condition, string? message)
		{
			if (!condition) DebugOutput.Fail(message, string.Empty);
		}

		[Conditional("TRACE")]
		public static void Assert([DoesNotReturnIf(false)] bool condition, string? message, string? detailMessage)
		{
			if (!condition) DebugOutput.Fail(message, detailMessage);
		}

		[Conditional("TRACE")]
		[DoesNotReturn]
		public static void Fail(string? message) => DebugOutput.Fail(message, string.Empty);

		[Conditional("TRACE")]
		[DoesNotReturn]
		public static void Fail(string? message, string? detailMessage) => DebugOutput.Fail(message, detailMessage);

		[Conditional("TRACE")]
		public static void TraceInformation(string? message) => DebugOutput.WriteLine("Information: " + message);

		[Conditional("TRACE")]
		public static void TraceWarning(string? message) => DebugOutput.WriteLine("Warning: " + message);

		[Conditional("TRACE")]
		public static void TraceError(string? message) => DebugOutput.WriteLine("Error: " + message);

		[Conditional("TRACE")]
		public static void Write(string? message) => DebugOutput.Write(message);

		[Conditional("TRACE")]
		public static void Write(object? value) => DebugOutput.Write(value?.ToString());

		[Conditional("TRACE")]
		public static void Write(string? message, string? category) => DebugOutput.Write(DebugOutput.WithCategory(message, category));

		[Conditional("TRACE")]
		public static void Write(object? value, string? category) => DebugOutput.Write(DebugOutput.WithCategory(value?.ToString(), category));

		[Conditional("TRACE")]
		public static void WriteLine(string? message) => DebugOutput.WriteLine(message);

		[Conditional("TRACE")]
		public static void WriteLine(object? value) => DebugOutput.WriteLine(value?.ToString());

		[Conditional("TRACE")]
		public static void WriteLine(string? message, string? category) => DebugOutput.WriteLine(DebugOutput.WithCategory(message, category));

		[Conditional("TRACE")]
		public static void WriteLine(object? value, string? category) => DebugOutput.WriteLine(DebugOutput.WithCategory(value?.ToString(), category));

		[Conditional("TRACE")]
		public static void WriteIf(bool condition, string? message)
		{
			if (condition) DebugOutput.Write(message);
		}

		[Conditional("TRACE")]
		public static void WriteIf(bool condition, object? value)
		{
			if (condition) DebugOutput.Write(value?.ToString());
		}

		[Conditional("TRACE")]
		public static void WriteLineIf(bool condition, string? message)
		{
			if (condition) DebugOutput.WriteLine(message);
		}

		[Conditional("TRACE")]
		public static void WriteLineIf(bool condition, object? value)
		{
			if (condition) DebugOutput.WriteLine(value?.ToString());
		}
	}
}
