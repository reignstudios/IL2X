using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// The console. Text is written to the standard output stream and read from the standard input stream.
	/// Deviation from .NET: both are UTF-8 whatever the code page of the terminal is; there are no
	/// InputEncoding and OutputEncoding to change that.
	/// </summary>
	public static unsafe class Console
	{
		// A character that was read while looking for the end of a line, plus one; 0 when there is none.
		private static int s_pendingInput;

		/// <summary>The next character of the standard input, or -1 at its end. Waits until input is available.</summary>
		public static int Read()
		{
			int pending = s_pendingInput;
			if (pending != 0)
			{
				s_pendingInput = 0;
				return pending - 1;
			}
			return RuntimeNative.ConsoleRead();
		}

		/// <summary>
		/// The next line of the standard input without its end, or null when the input has ended.
		/// A line ends with a line feed, a carriage return, or a carriage return followed by a line feed.
		/// </summary>
		public static string? ReadLine()
		{
			char[]? buffer = null;
			int length = 0;

			while (true)
			{
				int value = Read();
				if (value < 0)
				{
					if (length == 0) return null;
					break;
				}
				if (value == '\n') break;
				if (value == '\r')
				{
					// a line feed behind it belongs to the same line end; anything else is kept for the next read
					int next = Read();
					if (next >= 0 && next != '\n') s_pendingInput = next + 1;
					break;
				}

				if (buffer == null) buffer = new char[128];
				else if (length == buffer.Length) Array.Resize(ref buffer, length * 2);
				buffer[length++] = (char)value;
			}

			return buffer == null ? "" : new string(buffer, 0, length);
		}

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

		// A line is written with one call of the native runtime, so lines of different threads do not mix.

		public static void WriteLine(string? value)
		{
			if (value == null)
			{
				WriteLine();
				return;
			}
			fixed (char* chars = &value.GetRawStringData())
			{
				RuntimeNative.ConsoleWriteLine(chars, value.Length);
			}
		}

		public static void WriteLine(char value)
		{
			RuntimeNative.ConsoleWriteLine(&value, 1);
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
