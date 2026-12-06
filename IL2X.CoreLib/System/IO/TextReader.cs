namespace System.IO
{
	/// <summary>
	/// A reader of a sequence of characters.
	/// Deviations from .NET: there is no TextReader.Synchronized, and the asynchronous operations of a
	/// reader that has none of its own are the synchronous ones (see AsyncIO.cs).
	/// </summary>
	public abstract partial class TextReader : IDisposable
	{
		/// <summary>A reader without text.</summary>
		public static readonly TextReader Null = new NullTextReader();

		protected TextReader() { }

		public virtual void Close()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing) { }

		/// <summary>The next character without moving behind it; -1 when there is none or the reader cannot look ahead.</summary>
		public virtual int Peek() => -1;

		/// <summary>The next character; -1 at the end.</summary>
		public virtual int Read() => -1;

		/// <summary>Reads up to count characters into the array; returns how many were read, 0 at the end.</summary>
		public virtual int Read(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			int n;
			for (n = 0; n < count; ++n)
			{
				int ch = Read();
				if (ch == -1) break;
				buffer[index + n] = (char)ch;
			}
			return n;
		}

		/// <summary>Reads up to as many characters as the span holds. Readers should override this: it reads into an array first.</summary>
		public virtual int Read(Span<char> buffer)
		{
			char[] array = new char[buffer.Length];
			int read = Read(array, 0, array.Length);
			if ((uint)read > (uint)buffer.Length) throw new IOException("The read operation returned an invalid length.");

			new ReadOnlySpan<char>(array, 0, read).CopyTo(buffer);
			return read;
		}

		/// <summary>Like Read, but goes on reading until count characters are there or the text ends.</summary>
		public virtual int ReadBlock(char[] buffer, int index, int count)
		{
			int i;
			int n = 0;
			do
			{
				n += (i = Read(buffer, index + n, count - n));
			}
			while (i > 0 && n < count);
			return n;
		}

		public virtual int ReadBlock(Span<char> buffer)
		{
			char[] array = new char[buffer.Length];
			int read = ReadBlock(array, 0, array.Length);
			if ((uint)read > (uint)buffer.Length) throw new IOException("The read operation returned an invalid length.");

			new ReadOnlySpan<char>(array, 0, read).CopyTo(buffer);
			return read;
		}

		/// <summary>Everything from the position to the end.</summary>
		public virtual string ReadToEnd()
		{
			char[] chars = new char[4096];
			CharBuilder builder = default;
			int read;
			while ((read = Read(chars, 0, chars.Length)) != 0) builder.Append(chars, 0, read);
			return builder.ToString();
		}

		/// <summary>
		/// The next line without its end, which is "\n", "\r" or "\r\n"; null when the text has ended.
		/// </summary>
		public virtual string? ReadLine()
		{
			CharBuilder builder = default;
			while (true)
			{
				int ch = Read();
				if (ch == -1) break;
				if (ch == '\r' || ch == '\n')
				{
					if (ch == '\r' && Peek() == '\n') Read();
					return builder.ToString();
				}
				builder.Append((char)ch);
			}
			return builder.Length > 0 ? builder.ToString() : null;
		}

		private sealed class NullTextReader : TextReader
		{
			public override int Read(char[] buffer, int index, int count) => 0;
			public override int Read(Span<char> buffer) => 0;
			public override int ReadBlock(Span<char> buffer) => 0;
			public override string ReadToEnd() => string.Empty;
			public override string? ReadLine() => null;
		}
	}

	/// <summary>A reader of the characters of a string.</summary>
	public class StringReader : TextReader
	{
		private string? _s;
		private int _pos;

		public StringReader(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			_s = s;
		}

		public override void Close() => Dispose(true);

		protected override void Dispose(bool disposing)
		{
			_s = null;
			base.Dispose(disposing);
		}

		private string Text()
		{
			string? s = _s;
			if (s == null) throw new ObjectDisposedException(null, "Cannot read from a closed TextReader.");
			return s;
		}

		public override int Peek()
		{
			string s = Text();
			return _pos == s.Length ? -1 : s[_pos];
		}

		public override int Read()
		{
			string s = Text();
			return _pos == s.Length ? -1 : s[_pos++];
		}

		public override int Read(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			return Read(new Span<char>(buffer, index, count));
		}

		public override int Read(Span<char> buffer)
		{
			string s = Text();

			int n = s.Length - _pos;
			if (n > buffer.Length) n = buffer.Length;
			for (int i = 0; i < n; ++i) buffer[i] = s[_pos + i];

			_pos += n;
			return n;
		}

		public override int ReadBlock(Span<char> buffer) => Read(buffer);

		public override string ReadToEnd()
		{
			string s = Text();
			string result = _pos == 0 ? s : s.Substring(_pos, s.Length - _pos);
			_pos = s.Length;
			return result;
		}

		public override string? ReadLine()
		{
			string s = Text();
			int start = _pos;
			if (start >= s.Length) return null;

			int i = start;
			while (i < s.Length && s[i] != '\r' && s[i] != '\n') ++i;

			string result = s.Substring(start, i - start);
			if (i < s.Length)
			{
				// "\r\n" is one end of line
				if (s[i] == '\r' && i + 1 < s.Length && s[i + 1] == '\n') ++i;
				++i;
			}
			_pos = i;
			return result;
		}
	}

	/// <summary>
	/// Collects characters for a string, for the readers: there is no StringBuilder they could use. The
	/// default value is an empty builder.
	/// </summary>
	internal struct CharBuilder
	{
		private char[]? _chars;
		private int _length;

		internal int Length => _length;

		internal void Append(char value)
		{
			char[]? chars = _chars;
			if (chars == null || _length == chars.Length) chars = Grow(1);
			chars[_length++] = value;
		}

		internal void Append(char[] values, int index, int count)
		{
			if (count == 0) return;

			char[]? chars = _chars;
			if (chars == null || chars.Length - _length < count) chars = Grow(count);

			Array.Copy(values, index, chars, _length, count);
			_length += count;
		}

		private char[] Grow(int count)
		{
			char[]? chars = _chars;
			int needed = _length + count;
			if (needed < 0) throw new OutOfMemoryException();

			int capacity = chars == null ? 80 : chars.Length * 2;
			if (capacity < needed) capacity = needed;

			char[] grown = new char[capacity];
			if (chars != null) Array.Copy(chars, 0, grown, 0, _length);
			_chars = grown;
			return grown;
		}

		public override string ToString()
		{
			char[]? chars = _chars;
			return chars == null || _length == 0 ? string.Empty : new string(chars, 0, _length);
		}
	}
}
