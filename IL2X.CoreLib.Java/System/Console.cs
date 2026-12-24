using IL2X.Java.IO;

namespace System
{
	/// <summary>
	/// The console of the program: the standard output of the JVM, written as UTF-8 whatever the encoding
	/// of the system is, and complete when a call returns (nothing waits in a buffer of the program).
	/// Like in .NET the characters are written as they are, and a line ends with Environment.NewLine.
	/// </summary>
	public static class Console
	{
		private static readonly PrintStream s_out = PrintStream.Create(BufferedOutputStream.Create(FileOutputStream.Create(FileDescriptor.Out), 8192), false, "UTF-8");

		public static void Write(string? value)
		{
			if (value is null) return;
			s_out.Print(value);
			s_out.Flush();
		}

		public static void Write(char value)
		{
			s_out.Print(value);
			s_out.Flush();
		}

		public static void Write(bool value) => Write(value ? "True" : "False");
		public static void Write(int value) => Write(value.ToString());
		public static void Write(uint value) => Write(value.ToString());
		public static void Write(long value) => Write(value.ToString());
		public static void Write(ulong value) => Write(value.ToString());
		public static void Write(float value) => Write(value.ToString());
		public static void Write(double value) => Write(value.ToString());
		public static void Write(object? value) => Write(value?.ToString());
		public static void Write(char[]? buffer) => Write(buffer == null ? null : new string(buffer));
		public static void Write(string format, object? arg0) => Write(string.Format(format, arg0));
		public static void Write(string format, object? arg0, object? arg1) => Write(string.Format(format, arg0, arg1));
		public static void Write(string format, object? arg0, object? arg1, object? arg2) => Write(string.Format(format, arg0, arg1, arg2));
		public static void Write(string format, params object?[] arg) => Write(string.Format(format, arg));

		public static void WriteLine()
		{
			s_out.Print(Environment.NewLine);
			s_out.Flush();
		}

		public static void WriteLine(string? value)
		{
			if (value is not null) s_out.Print(value);
			s_out.Print(Environment.NewLine);
			s_out.Flush();
		}

		public static void WriteLine(char value)
		{
			s_out.Print(value);
			s_out.Print(Environment.NewLine);
			s_out.Flush();
		}

		public static void WriteLine(bool value) => WriteLine(value ? "True" : "False");
		public static void WriteLine(int value) => WriteLine(value.ToString());
		public static void WriteLine(uint value) => WriteLine(value.ToString());
		public static void WriteLine(long value) => WriteLine(value.ToString());
		public static void WriteLine(ulong value) => WriteLine(value.ToString());
		public static void WriteLine(float value) => WriteLine(value.ToString());
		public static void WriteLine(double value) => WriteLine(value.ToString());
		public static void WriteLine(object? value) => WriteLine(value?.ToString());
		public static void WriteLine(char[]? buffer) => WriteLine(buffer == null ? null : new string(buffer));
		public static void WriteLine(string format, object? arg0) => WriteLine(string.Format(format, arg0));
		public static void WriteLine(string format, object? arg0, object? arg1) => WriteLine(string.Format(format, arg0, arg1));
		public static void WriteLine(string format, object? arg0, object? arg1, object? arg2) => WriteLine(string.Format(format, arg0, arg1, arg2));
		public static void WriteLine(string format, params object?[] arg) => WriteLine(string.Format(format, arg));
	}
}
