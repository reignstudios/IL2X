using IL2X.Runtime;

namespace System
{
	/// <summary>Console output. Text is written to the standard output stream as UTF-8.</summary>
	public static unsafe class Console
	{
		public static void Write(string? value)
		{
			if (value == null || value.Length == 0) return;
			fixed (char* chars = &value.GetRawStringData())
			{
				RuntimeNative.ConsoleWrite(chars, value.Length);
			}
		}

		public static void Write(char value)
		{
			RuntimeNative.ConsoleWrite(&value, 1);
		}

		public static void Write(bool value) => Write(value ? "True" : "False");
		public static void Write(int value) => Write(value.ToString());
		public static void Write(uint value) => Write(value.ToString());
		public static void Write(long value) => Write(value.ToString());
		public static void Write(ulong value) => Write(value.ToString());
		public static void Write(float value) => Write(value.ToString());
		public static void Write(double value) => Write(value.ToString());
		public static void Write(object? value) => Write(value?.ToString());

		public static void WriteLine()
		{
			char newLine = '\n';
			RuntimeNative.ConsoleWrite(&newLine, 1);
		}

		public static void WriteLine(string? value)
		{
			Write(value);
			WriteLine();
		}

		public static void WriteLine(char value)
		{
			Write(value);
			WriteLine();
		}

		public static void WriteLine(bool value) => WriteLine(value ? "True" : "False");
		public static void WriteLine(int value) => WriteLine(value.ToString());
		public static void WriteLine(uint value) => WriteLine(value.ToString());
		public static void WriteLine(long value) => WriteLine(value.ToString());
		public static void WriteLine(ulong value) => WriteLine(value.ToString());
		public static void WriteLine(float value) => WriteLine(value.ToString());
		public static void WriteLine(double value) => WriteLine(value.ToString());
		public static void WriteLine(object? value) => WriteLine(value?.ToString());
	}
}
