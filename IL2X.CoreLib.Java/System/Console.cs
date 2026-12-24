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

		// The standard error stream, written as UTF-8 like the standard output and never buffered.
		private static PrintStream? s_errorStream;

		// The standard input, read as UTF-8.
		private static InputStream? s_in;

		// The second half of a character outside the Basic Multilingual Plane, for the next read; 0 when there is none.
		private static int s_pendingLow;

		// A character that was read while looking for the end of a line, plus one; 0 when there is none.
		private static int s_pendingInput;

		// The writers are created when they are asked for, so programs that only call Write and WriteLine
		// do not carry the TextWriter classes.
		private static System.IO.TextWriter? s_outWriter;
		private static System.IO.TextWriter? s_errorWriter;

		/// <summary>
		/// A writer of the standard output stream.
		/// Deviation from .NET: there are no SetOut and SetError; the writers always write to the streams of the process.
		/// </summary>
		public static System.IO.TextWriter Out => s_outWriter ??= new ConsoleWriter(false);

		/// <summary>A writer of the standard error stream. It is not buffered.</summary>
		public static System.IO.TextWriter Error => s_errorWriter ??= new ConsoleWriter(true);

		/// <summary>True: the JVM does not say whether a standard stream is a terminal.</summary>
		public static bool IsInputRedirected => true;

		/// <summary>True, see <see cref="IsInputRedirected"/>.</summary>
		public static bool IsOutputRedirected => true;

		/// <summary>True, see <see cref="IsInputRedirected"/>.</summary>
		public static bool IsErrorRedirected => true;

		// The colors the program set, as ConsoleColor values; -1 while it has not set one.
		private static int s_foreground = -1;
		private static int s_background = -1;

		/// <summary>
		/// The color of the text. Deviation from .NET: reading it gives the color the program set last, and
		/// Gray before it set one. On this target nothing is written for a color: the JVM does not say whether
		/// the standard output is a terminal, and a color changes nothing where it is not.
		/// </summary>
		public static ConsoleColor ForegroundColor
		{
			get => s_foreground < 0 ? ConsoleColor.Gray : (ConsoleColor)s_foreground;
			set
			{
				if ((uint)value > (uint)ConsoleColor.White) throw new ArgumentException("The ConsoleColor enum value was not defined on that enum.", "value");
				s_foreground = (int)value;
			}
		}

		/// <summary>The color behind the text, see <see cref="ForegroundColor"/>; Black before the program set one.</summary>
		public static ConsoleColor BackgroundColor
		{
			get => s_background < 0 ? ConsoleColor.Black : (ConsoleColor)s_background;
			set
			{
				if ((uint)value > (uint)ConsoleColor.White) throw new ArgumentException("The ConsoleColor enum value was not defined on that enum.", "value");
				s_background = (int)value;
			}
		}

		public static void ResetColor()
		{
			s_foreground = -1;
			s_background = -1;
		}

		private static void WriteError(string value)
		{
			PrintStream stream = s_errorStream ??= PrintStream.Create(FileOutputStream.Create(FileDescriptor.Error), true, "UTF-8");
			stream.Print(value);
			stream.Flush();
		}

		// The next UTF-16 unit of the standard input, which is read as UTF-8, or -1 at its end.
		private static int ReadUnit()
		{
			int low = s_pendingLow;
			if (low != 0)
			{
				s_pendingLow = 0;
				return low;
			}

			InputStream input = s_in ??= BufferedInputStream.Create(FileInputStream.Create(FileDescriptor.In), 8192);
			int first = input.Read();
			if (first < 0x80) return first;

			int more;
			int value;
			if ((first & 0xE0) == 0xC0)
			{
				more = 1;
				value = first & 0x1F;
			}
			else if ((first & 0xF0) == 0xE0)
			{
				more = 2;
				value = first & 0x0F;
			}
			else if ((first & 0xF8) == 0xF0)
			{
				more = 3;
				value = first & 0x07;
			}
			else
			{
				return 0xFFFD;
			}

			for (int i = 0; i != more; ++i)
			{
				int next = input.Read();
				if (next < 0 || (next & 0xC0) != 0x80) return 0xFFFD;
				value = (value << 6) | (next & 0x3F);
			}

			if (value < 0x10000) return value;
			value -= 0x10000;
			s_pendingLow = 0xDC00 + (value & 0x3FF);
			return 0xD800 + (value >> 10);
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
			return ReadUnit();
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

		private sealed class ConsoleWriter : System.IO.TextWriter
		{
			private readonly bool _error;

			internal ConsoleWriter(bool error)
			{
				_error = error;
			}

			public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;

			public override void Write(char value)
			{
				if (_error) WriteError(value.ToString());
				else Console.Write(value);
			}

			public override void Write(char[] buffer, int index, int count)
			{
				if (buffer == null) throw new ArgumentNullException("buffer");
				if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
				if (count < 0 || buffer.Length - index < count) throw new ArgumentOutOfRangeException("count");
				if (count == 0) return;
				Write(new string(buffer, index, count));
			}

			public override void Write(string? value)
			{
				if (value == null || value.Length == 0) return;
				if (_error) WriteError(value);
				else Console.Write(value);
			}

			public override void WriteLine(string? value)
			{
				if (_error) Write(value + Environment.NewLine);
				else Console.WriteLine(value);
			}
		}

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
		public static void WriteLine(string format, params ReadOnlySpan<object?> arg) => WriteLine(string.Format(format, arg.ToArray()));
		public static void Write(string format, params ReadOnlySpan<object?> arg) => Write(string.Format(format, arg.ToArray()));
	}
}
