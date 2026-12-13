using System.Text;

namespace System.IO
{
	/// <summary>
	/// A writer of a sequence of characters.
	///
	/// Deviations from .NET:
	/// - No overloads that format (Write(string format, ...)), none for decimal, and no TextWriter.Synchronized.
	/// - <see cref="FormatProvider"/> is kept for the code that asks for it; the writer itself formats numbers
	///   the way the invariant culture does, whatever the provider is.
	/// - The asynchronous operations of a writer that has none of its own are the synchronous ones (see
	///   AsyncIO.cs).
	/// - The default <see cref="NewLine"/> is Environment.NewLine, which is "\n" on every target here.
	/// </summary>
	public abstract partial class TextWriter : IDisposable
	{
		/// <summary>A writer that writes nowhere.</summary>
		public static readonly TextWriter Null = new NullTextWriter();

		/// <summary>The characters that end a line.</summary>
		protected char[] CoreNewLine = Environment.NewLine.ToCharArray();

		private string _newLine = Environment.NewLine;

		private readonly IFormatProvider? _formatProvider;

		protected TextWriter() { }

		protected TextWriter(IFormatProvider? formatProvider)
		{
			_formatProvider = formatProvider;
		}

		/// <summary>The provider the writer was created with, or the invariant culture: there is no culture of the thread here.</summary>
		public virtual IFormatProvider FormatProvider => _formatProvider ?? System.Globalization.CultureInfo.InvariantCulture;

		/// <summary>The encoding the characters are written in.</summary>
		public abstract Encoding Encoding { get; }

		/// <summary>The text that ends a line; setting null selects the default.</summary>
		public virtual string NewLine
		{
			get => _newLine;
			set
			{
				if (value == null) value = Environment.NewLine;
				_newLine = value;
				CoreNewLine = value.ToCharArray();
			}
		}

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

		/// <summary>Writes what is buffered to where the text goes.</summary>
		public virtual void Flush() { }

		// ---- Write ----

		/// <summary>Writes a character. Every other method ends up here unless a writer overrides more.</summary>
		public virtual void Write(char value) { }

		public virtual void Write(char[]? buffer)
		{
			if (buffer != null) Write(buffer, 0, buffer.Length);
		}

		public virtual void Write(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			for (int i = 0; i < count; ++i) Write(buffer[index + i]);
		}

		public virtual void Write(ReadOnlySpan<char> buffer)
		{
			char[] array = buffer.ToArray();
			Write(array, 0, array.Length);
		}

		public virtual void Write(bool value) => Write(value ? "True" : "False");

		public virtual void Write(int value) => Write(value.ToString());

		public virtual void Write(uint value) => Write(value.ToString());

		public virtual void Write(long value) => Write(value.ToString());

		public virtual void Write(ulong value) => Write(value.ToString());

		public virtual void Write(float value) => Write(value.ToString());

		public virtual void Write(double value) => Write(value.ToString());

		public virtual void Write(string? value)
		{
			if (value != null) Write(value.ToCharArray());
		}

		public virtual void Write(object? value)
		{
			if (value != null) Write(value.ToString());
		}

		/// <summary>Writes the characters of the builder, without making a string of them first.</summary>
		public virtual void Write(StringBuilder? value)
		{
			if (value == null) return;
			Write(value.WrittenSpan);
		}

		// ---- WriteLine ----

		public virtual void WriteLine() => Write(CoreNewLine);

		public virtual void WriteLine(StringBuilder? value)
		{
			Write(value);
			WriteLine();
		}

		public virtual void WriteLine(char value)
		{
			Write(value);
			WriteLine();
		}

		public virtual void WriteLine(char[]? buffer)
		{
			Write(buffer);
			WriteLine();
		}

		public virtual void WriteLine(char[] buffer, int index, int count)
		{
			Write(buffer, index, count);
			WriteLine();
		}

		public virtual void WriteLine(ReadOnlySpan<char> buffer)
		{
			Write(buffer);
			WriteLine();
		}

		public virtual void WriteLine(bool value)
		{
			Write(value);
			WriteLine();
		}

		public virtual void WriteLine(int value)
		{
			Write(value);
			WriteLine();
		}

		public virtual void WriteLine(uint value)
		{
			Write(value);
			WriteLine();
		}

		public virtual void WriteLine(long value)
		{
			Write(value);
			WriteLine();
		}

		public virtual void WriteLine(ulong value)
		{
			Write(value);
			WriteLine();
		}

		public virtual void WriteLine(float value)
		{
			Write(value);
			WriteLine();
		}

		public virtual void WriteLine(double value)
		{
			Write(value);
			WriteLine();
		}

		public virtual void WriteLine(string? value)
		{
			if (value != null) Write(value);
			Write(CoreNewLine);
		}

		public virtual void WriteLine(object? value)
		{
			if (value == null)
			{
				WriteLine();
			}
			else
			{
				WriteLine(value.ToString());
			}
		}

		private sealed class NullTextWriter : TextWriter
		{
			public override Encoding Encoding => Encoding.UTF8;

			public override void Write(char value) { }
			public override void Write(char[]? buffer) { }
			public override void Write(char[] buffer, int index, int count) { }
			public override void Write(ReadOnlySpan<char> buffer) { }
			public override void Write(string? value) { }
			public override void Write(object? value) { }
			public override void WriteLine() { }
			public override void WriteLine(string? value) { }
			public override void WriteLine(object? value) { }
		}
	}

	/// <summary>A writer that collects what is written in a <see cref="StringBuilder"/>.</summary>
	public class StringWriter : TextWriter
	{
		private readonly StringBuilder _builder;
		private bool _disposed;

		public StringWriter() : this(new StringBuilder())
		{
		}

		public StringWriter(IFormatProvider? formatProvider) : this(new StringBuilder(), formatProvider)
		{
		}

		public StringWriter(StringBuilder sb) : this(sb, null)
		{
		}

		public StringWriter(StringBuilder sb, IFormatProvider? formatProvider) : base(formatProvider)
		{
			if (sb == null) throw new ArgumentNullException("sb");
			_builder = sb;
		}

		/// <summary>Strings are UTF-16.</summary>
		public override Encoding Encoding => Encoding.Unicode;

		public virtual StringBuilder GetStringBuilder() => _builder;

		public override void Close() => Dispose(true);

		protected override void Dispose(bool disposing)
		{
			_disposed = true;
			base.Dispose(disposing);
		}

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(null, "Cannot write to a closed TextWriter.");
		}

		public override void Write(char value)
		{
			ThrowIfDisposed();
			_builder.Append(value);
		}

		public override void Write(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			ThrowIfDisposed();
			_builder.Append(new ReadOnlySpan<char>(buffer, index, count));
		}

		public override void Write(ReadOnlySpan<char> buffer)
		{
			ThrowIfDisposed();
			_builder.Append(buffer);
		}

		public override void Write(string? value)
		{
			ThrowIfDisposed();
			if (value != null) _builder.Append(value);
		}

		/// <summary>What was written so far.</summary>
		public override string ToString() => _builder.ToString();
	}
}
