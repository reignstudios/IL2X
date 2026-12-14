using IL2X.Runtime;
using System.IO;
using System.Text;

namespace System
{
	/// <summary>
	/// The console. Text is written to the standard output stream and read from the standard input stream.
	/// Deviation from .NET: both are UTF-8 whatever the code page of the terminal is; there are no
	/// InputEncoding and OutputEncoding to change that.
	/// Like in .NET the characters are written as they are, and a line ends with Environment.NewLine.
	/// </summary>
	public static unsafe class Console
	{
		// A character that was read while looking for the end of a line, plus one; 0 when there is none.
		private static int s_pendingInput;

		// The writers are created when they are asked for, so programs that only call Write and WriteLine
		// do not carry the TextWriter classes.
		private static TextWriter? s_out;
		private static TextWriter? s_error;

		/// <summary>
		/// A writer of the standard output stream.
		/// Deviation from .NET: there are no SetOut and SetError; the writers always write to the streams of the process.
		/// </summary>
		public static TextWriter Out => s_out ??= new ConsoleWriter(false);

		/// <summary>A writer of the standard error stream. It is not buffered.</summary>
		public static TextWriter Error => s_error ??= new ConsoleWriter(true);

		/// <summary>Whether the standard input is something else than a terminal (a file, a pipe, nothing). True on platforms that cannot tell.</summary>
		public static bool IsInputRedirected => RuntimeNative.ConsoleIsRedirected(0);

		/// <summary>Whether the standard output is something else than a terminal. True on platforms that cannot tell.</summary>
		public static bool IsOutputRedirected => RuntimeNative.ConsoleIsRedirected(1);

		/// <summary>Whether the standard error stream is something else than a terminal. True on platforms that cannot tell.</summary>
		public static bool IsErrorRedirected => RuntimeNative.ConsoleIsRedirected(2);

		// The colors the program set, as ConsoleColor values; -1 while it has not set one.
		private static int s_foreground = -1;
		private static int s_background = -1;

		/// <summary>
		/// The color of the text that is written to the terminal from now on. Nothing changes when the
		/// standard output is not a terminal.
		/// Deviation from .NET: reading it gives the color the program set last, and Gray before it set one;
		/// the terminal is not asked.
		/// </summary>
		public static ConsoleColor ForegroundColor
		{
			get => s_foreground < 0 ? ConsoleColor.Gray : (ConsoleColor)s_foreground;
			set
			{
				if ((uint)value > (uint)ConsoleColor.White) throw new ArgumentException("The ConsoleColor enum value was not defined on that enum.", "value");
				s_foreground = (int)value;
				RuntimeNative.ConsoleSetColors(s_foreground, s_background);
			}
		}

		/// <summary>
		/// The color behind the text that is written to the terminal from now on.
		/// Deviation from .NET: reading it gives the color the program set last, and Black before it set one.
		/// </summary>
		public static ConsoleColor BackgroundColor
		{
			get => s_background < 0 ? ConsoleColor.Black : (ConsoleColor)s_background;
			set
			{
				if ((uint)value > (uint)ConsoleColor.White) throw new ArgumentException("The ConsoleColor enum value was not defined on that enum.", "value");
				s_background = (int)value;
				RuntimeNative.ConsoleSetColors(s_foreground, s_background);
			}
		}

		/// <summary>Back to the colors the terminal had before the program set any.</summary>
		public static void ResetColor()
		{
			s_foreground = -1;
			s_background = -1;
			RuntimeNative.ConsoleSetColors(-1, -1);
		}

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

		public static void Write(string format, object? arg0) => Write(string.Format(format, arg0));
		public static void Write(string format, object? arg0, object? arg1) => Write(string.Format(format, arg0, arg1));
		public static void Write(string format, object? arg0, object? arg1, object? arg2) => Write(string.Format(format, arg0, arg1, arg2));
		public static void Write(string format, params object?[]? arg)
		{
			if (arg == null) Write(format);
			else Write(string.Format(format, arg));
		}

		public static void WriteLine()
		{
			char none = '\0';
			RuntimeNative.ConsoleWriteLine(&none, 0);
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

		public static void WriteLine(string format, object? arg0) => WriteLine(string.Format(format, arg0));
		public static void WriteLine(string format, object? arg0, object? arg1) => WriteLine(string.Format(format, arg0, arg1));
		public static void WriteLine(string format, object? arg0, object? arg1, object? arg2) => WriteLine(string.Format(format, arg0, arg1, arg2));
		public static void WriteLine(string format, params object?[]? arg)
		{
			if (arg == null) WriteLine(format);
			else WriteLine(string.Format(format, arg));
		}

		private sealed class ConsoleWriter : TextWriter
		{
			private readonly bool _error;

			internal ConsoleWriter(bool error)
			{
				_error = error;
			}

			public override Encoding Encoding => Encoding.UTF8;

			private void WriteChars(char* chars, int length)
			{
				if (length == 0) return;
				if (_error) RuntimeNative.ConsoleWriteError(chars, length);
				else RuntimeNative.ConsoleWrite(chars, length);
			}

			public override void Write(char value)
			{
				WriteChars(&value, 1);
			}

			public override void Write(char[] buffer, int index, int count)
			{
				if (buffer == null) throw new ArgumentNullException("buffer");
				if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
				if (count < 0 || buffer.Length - index < count) throw new ArgumentOutOfRangeException("count");
				if (count == 0) return;
				fixed (char* chars = &buffer[index])
				{
					WriteChars(chars, count);
				}
			}

			public override void Write(string? value)
			{
				if (value == null || value.Length == 0) return;
				fixed (char* chars = &value.GetRawStringData())
				{
					WriteChars(chars, value.Length);
				}
			}

			public override void WriteLine(string? value)
			{
				// one call of the native runtime per line, so lines of different threads do not mix
				if (_error) Write(value + Environment.NewLine);
				else Console.WriteLine(value);
			}
		}
	}
}
