using System.Collections.Generic;
using System.Runtime.CompilerServices;
using IL2X.Runtime;

namespace System.Text
{
	/// <summary>
	/// A string that can be changed.
	///
	/// Deviations from .NET:
	/// - The characters are kept in one array that doubles when it is full, instead of a chain of chunks, so
	///   Capacity grows differently and GetChunks does not exist.
	/// - Numbers are appended with their culture invariant text and format providers are ignored, see
	///   IFormatProvider. A provider is therefore never asked for an ICustomFormatter.
	/// </summary>
	public sealed unsafe class StringBuilder
	{
		private const int DefaultCapacity = 16;

		private char[] _chars;
		private int _length;
		private readonly int _maxCapacity;

		/// <summary>The characters of the builder where they are; only valid until the builder changes.</summary>
		internal ReadOnlySpan<char> WrittenSpan => new ReadOnlySpan<char>(_chars, 0, _length);

		public StringBuilder() : this(DefaultCapacity, int.MaxValue) { }
		public StringBuilder(int capacity) : this(capacity, int.MaxValue) { }
		public StringBuilder(string? value) : this(value, DefaultCapacity) { }

		public StringBuilder(int capacity, int maxCapacity)
		{
			if (capacity > maxCapacity) throw new ArgumentOutOfRangeException("capacity", "Capacity exceeds maximum capacity.");
			if (maxCapacity < 1) throw new ArgumentOutOfRangeException("maxCapacity", "MaxCapacity must be one or greater.");
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity", "'capacity' must be greater than zero.");

			if (capacity == 0) capacity = DefaultCapacity < maxCapacity ? DefaultCapacity : maxCapacity;
			_chars = new char[capacity];
			_maxCapacity = maxCapacity;
		}

		public StringBuilder(string? value, int capacity) : this(value, 0, value != null ? value.Length : 0, capacity) { }

		public StringBuilder(string? value, int startIndex, int length, int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity", "'capacity' must be greater than zero.");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "'length' must be a non-negative number.");
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");

			if (value == null) value = string.Empty;
			if (startIndex > value.Length - length) throw new ArgumentOutOfRangeException("length", "Index and length must refer to a location within the string.");

			if (capacity == 0) capacity = DefaultCapacity;
			_chars = new char[capacity < length ? length : capacity];
			_maxCapacity = int.MaxValue;
			Append(value.AsSpan(startIndex, length));
		}

		// ---- size ----

		public int MaxCapacity => _maxCapacity;

		public int Capacity
		{
			get => _chars.Length;
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value", "Capacity must be positive.");
				if (value > _maxCapacity) throw new ArgumentOutOfRangeException("value", "Capacity exceeds maximum capacity.");
				if (value < _length) throw new ArgumentOutOfRangeException("value", "capacity was less than the current size.");

				if (value != _chars.Length) Reallocate(value);
			}
		}

		public int EnsureCapacity(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity", "Capacity must be positive.");
			if (capacity > _chars.Length) Grow(capacity - _length);
			return _chars.Length;
		}

		/// <summary>Setting a larger length appends null characters, a smaller one removes characters at the end.</summary>
		public int Length
		{
			get => _length;
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value", "Length cannot be less than zero.");
				if (value > _maxCapacity) throw new ArgumentOutOfRangeException("value", "capacity was less than the current size.");

				if (value > _length)
				{
					if (value > _chars.Length) Grow(value - _length);
					for (int i = _length; i != value; ++i) _chars[i] = '\0';
				}
				_length = value;
			}
		}

		[IndexerName("Chars")]
		public char this[int index]
		{
			get
			{
				if ((uint)index >= (uint)_length) throw new IndexOutOfRangeException();
				return _chars[index];
			}
			set
			{
				if ((uint)index >= (uint)_length) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");
				_chars[index] = value;
			}
		}

		private void Reallocate(int capacity)
		{
			char[] chars = new char[capacity];
			if (_length != 0) Array.Copy(_chars, 0, chars, 0, _length);
			_chars = chars;
		}

		/// <summary>Makes room for more characters after the current ones.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void Grow(int additional)
		{
			long needed = (long)_length + additional;
			if (needed > _maxCapacity) throw new ArgumentOutOfRangeException("requiredLength", "The length cannot be greater than the capacity.");

			long capacity = (long)_chars.Length * 2;
			if (capacity < needed) capacity = needed;
			if (capacity > _maxCapacity) capacity = _maxCapacity;
			Reallocate((int)capacity);
		}

		/// <summary>Opens a gap of characters at an index; the caller fills it.</summary>
		private void MakeRoom(int index, int count)
		{
			if (count > _chars.Length - _length) Grow(count);
			if (index != _length) Array.Copy(_chars, index, _chars, index + count, _length - index);
			_length += count;
		}

		public StringBuilder Clear()
		{
			_length = 0;
			return this;
		}

		// ---- text ----

		public override string ToString() => _length == 0 ? string.Empty : new string(_chars, 0, _length);

		public string ToString(int startIndex, int length)
		{
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			if (startIndex > _length) throw new ArgumentOutOfRangeException("startIndex", "startIndex cannot be larger than length of string.");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Length cannot be less than zero.");
			if (startIndex > _length - length) throw new ArgumentOutOfRangeException("length", "Index and length must refer to a location within the string.");

			return length == 0 ? string.Empty : new string(_chars, startIndex, length);
		}

		public void CopyTo(int sourceIndex, char[] destination, int destinationIndex, int count)
		{
			if (destination == null) throw new ArgumentNullException("destination");
			if (destinationIndex < 0) throw new ArgumentOutOfRangeException("destinationIndex", "Non-negative number required.");
			if (destinationIndex > destination.Length - count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			CopyTo(sourceIndex, new Span<char>(destination, destinationIndex, count), count);
		}

		public void CopyTo(int sourceIndex, Span<char> destination, int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Argument count must be greater than or equal to zero.");
			if ((uint)sourceIndex > (uint)_length) throw new ArgumentOutOfRangeException("sourceIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (sourceIndex > _length - count) throw new ArgumentException("Index and count must refer to a location within the buffer.");

			new ReadOnlySpan<char>(_chars, sourceIndex, count).CopyTo(destination);
		}

		/// <summary>Like in .NET (since .NET Core 3.0) the builders are equal when they have the same text, whatever their capacities.</summary>
		public bool Equals(StringBuilder? sb)
		{
			if (sb == null) return false;
			if (_length != sb._length) return false;
			if (sb == this) return true;

			for (int i = 0; i != _length; ++i)
			{
				if (_chars[i] != sb._chars[i]) return false;
			}
			return true;
		}

		/// <summary>The builder holds exactly these characters.</summary>
		public bool Equals(ReadOnlySpan<char> span)
		{
			if (span.Length != _length) return false;
			for (int i = 0; i != _length; ++i)
			{
				if (_chars[i] != span[i]) return false;
			}
			return true;
		}

		// ---- appending ----

		public StringBuilder Append(char value)
		{
			if (_length == _chars.Length) Grow(1);
			_chars[_length++] = value;
			return this;
		}

		public StringBuilder Append(char value, int repeatCount)
		{
			if (repeatCount < 0) throw new ArgumentOutOfRangeException("repeatCount", "Count cannot be less than zero.");
			if (repeatCount == 0) return this;

			if (repeatCount > _chars.Length - _length) Grow(repeatCount);
			for (int i = 0; i != repeatCount; ++i) _chars[_length + i] = value;
			_length += repeatCount;
			return this;
		}

		public StringBuilder Append(char* value, int valueCount)
		{
			if (valueCount < 0) throw new ArgumentOutOfRangeException("valueCount", "Count cannot be less than zero.");
			if (valueCount == 0) return this;
			if (value == null) throw new ArgumentNullException("value");

			if (valueCount > _chars.Length - _length) Grow(valueCount);
			fixed (char* destination = &_chars[_length])
			{
				RuntimeNative.MemoryCopy(destination, value, (nuint)valueCount * sizeof(char));
			}
			_length += valueCount;
			return this;
		}

		public StringBuilder Append(ReadOnlySpan<char> value)
		{
			if (value.Length == 0) return this;
			fixed (char* source = value) return Append(source, value.Length);
		}

		public StringBuilder Append(string? value)
		{
			if (value == null || value.Length == 0) return this;
			fixed (char* source = &value.GetRawStringData()) return Append(source, value.Length);
		}

		public StringBuilder Append(string? value, int startIndex, int count)
		{
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Value must be positive.");

			if (value == null)
			{
				if (startIndex == 0 && count == 0) return this;
				throw new ArgumentNullException("value");
			}

			if (count == 0) return this;
			if (startIndex > value.Length - count) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");

			fixed (char* source = &value.GetRawStringData()) return Append(source + startIndex, count);
		}

		public StringBuilder Append(char[]? value)
		{
			if (value == null || value.Length == 0) return this;
			fixed (char* source = &value[0]) return Append(source, value.Length);
		}

		public StringBuilder Append(char[]? value, int startIndex, int charCount)
		{
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "Value must be positive.");
			if (charCount < 0) throw new ArgumentOutOfRangeException("charCount", "Value must be positive.");

			if (value == null)
			{
				if (startIndex == 0 && charCount == 0) return this;
				throw new ArgumentNullException("value");
			}

			if (charCount > value.Length - startIndex) throw new ArgumentOutOfRangeException("charCount", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (charCount == 0) return this;

			fixed (char* source = &value[startIndex]) return Append(source, charCount);
		}

		public StringBuilder Append(StringBuilder? value)
		{
			if (value == null || value._length == 0) return this;
			return Append(value, 0, value._length);
		}

		public StringBuilder Append(StringBuilder? value, int startIndex, int count)
		{
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Value must be positive.");

			if (value == null)
			{
				if (startIndex == 0 && count == 0) return this;
				throw new ArgumentNullException("value");
			}

			if (count == 0) return this;
			if (count > value._length - startIndex) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");

			// make room first: the builder can be appended to itself
			if (count > _chars.Length - _length) Grow(count);
			Array.Copy(value._chars, startIndex, _chars, _length, count);
			_length += count;
			return this;
		}

		public StringBuilder Append(object? value) => value == null ? this : Append(value.ToString());
		public StringBuilder Append(bool value) => Append(value ? "True" : "False");
		public StringBuilder Append(sbyte value) => Append(value.ToString());
		public StringBuilder Append(byte value) => Append(value.ToString());
		public StringBuilder Append(short value) => Append(value.ToString());
		public StringBuilder Append(ushort value) => Append(value.ToString());
		public StringBuilder Append(int value) => Append(value.ToString());
		public StringBuilder Append(uint value) => Append(value.ToString());
		public StringBuilder Append(long value) => Append(value.ToString());
		public StringBuilder Append(ulong value) => Append(value.ToString());
		public StringBuilder Append(float value) => Append(value.ToString());
		public StringBuilder Append(double value) => Append(value.ToString());

		/// <summary>The handler has appended its text already, see AppendInterpolatedStringHandler.</summary>
		public StringBuilder Append([InterpolatedStringHandlerArgument("")] ref AppendInterpolatedStringHandler handler) => this;

		public StringBuilder Append(IFormatProvider? provider, [InterpolatedStringHandlerArgument("", "provider")] ref AppendInterpolatedStringHandler handler) => this;

		public StringBuilder AppendLine() => Append(Environment.NewLine);
		public StringBuilder AppendLine(string? value) => Append(value).Append(Environment.NewLine);
		public StringBuilder AppendLine([InterpolatedStringHandlerArgument("")] ref AppendInterpolatedStringHandler handler) => AppendLine();
		public StringBuilder AppendLine(IFormatProvider? provider, [InterpolatedStringHandlerArgument("", "provider")] ref AppendInterpolatedStringHandler handler) => AppendLine();

		public StringBuilder AppendJoin(string? separator, params object?[] values) => AppendJoinCore(separator, values);
		public StringBuilder AppendJoin(char separator, params object?[] values) => AppendJoinCore(new string(separator, 1), values);

		public StringBuilder AppendJoin(string? separator, params string?[] values)
		{
			if (values == null) throw new ArgumentNullException("values");
			for (int i = 0; i != values.Length; ++i)
			{
				if (i != 0) Append(separator);
				Append(values[i]);
			}
			return this;
		}

		public StringBuilder AppendJoin(char separator, params string?[] values) => AppendJoin(new string(separator, 1), values);

		private StringBuilder AppendJoinCore(string? separator, object?[] values)
		{
			if (values == null) throw new ArgumentNullException("values");
			for (int i = 0; i != values.Length; ++i)
			{
				if (i != 0) Append(separator);
				Append(values[i]);
			}
			return this;
		}

		public StringBuilder AppendJoin<T>(char separator, IEnumerable<T> values) => AppendJoin<T>(new string(separator, 1), values);

		public StringBuilder AppendJoin<T>(string? separator, IEnumerable<T> values)
		{
			if (values == null) throw new ArgumentNullException("values");

			using (IEnumerator<T> enumerator = values.GetEnumerator())
			{
				bool first = true;
				while (enumerator.MoveNext())
				{
					if (!first) Append(separator);
					first = false;

					T current = enumerator.Current;
					Append(current?.ToString());
				}
			}
			return this;
		}

		// ---- composite formatting ----

		public StringBuilder AppendFormat(string format, object? arg0) => AppendFormatCore(null, format, new object?[] { arg0 });
		public StringBuilder AppendFormat(string format, object? arg0, object? arg1) => AppendFormatCore(null, format, new object?[] { arg0, arg1 });
		public StringBuilder AppendFormat(string format, object? arg0, object? arg1, object? arg2) => AppendFormatCore(null, format, new object?[] { arg0, arg1, arg2 });

		public StringBuilder AppendFormat(string format, params object?[] args)
		{
			if (args == null) throw new ArgumentNullException(format == null ? "format" : "args");
			return AppendFormatCore(null, format, args);
		}

		public StringBuilder AppendFormat(string format, params ReadOnlySpan<object?> args) => AppendFormatCore(null, format, args.ToArray());
		public StringBuilder AppendFormat(IFormatProvider? provider, string format, params ReadOnlySpan<object?> args) => AppendFormatCore(provider, format, args.ToArray());

		public StringBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0) => AppendFormatCore(provider, format, new object?[] { arg0 });
		public StringBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0, object? arg1) => AppendFormatCore(provider, format, new object?[] { arg0, arg1 });
		public StringBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0, object? arg1, object? arg2) => AppendFormatCore(provider, format, new object?[] { arg0, arg1, arg2 });

		public StringBuilder AppendFormat(IFormatProvider? provider, string format, params object?[] args)
		{
			if (args == null) throw new ArgumentNullException(format == null ? "format" : "args");
			return AppendFormatCore(provider, format, args);
		}

		private static void ThrowFormat(int position, string reason)
		{
			throw new FormatException("Input string was not in a correct format. Failure to parse near offset " + position.ToString() + ". " + reason);
		}

		private static char NextFormatChar(string format, ref int position)
		{
			++position;
			if ((uint)position >= (uint)format.Length) ThrowFormat(position, "Format item ends prematurely.");
			return format[position];
		}

		/// <summary>
		/// Appends a composite format string: text with items of the form {index[,alignment][:format]} that are
		/// replaced by the arguments, and {{ and }} for braces. The syntax and the errors are those of .NET 8.
		/// An argument that is IFormattable gets the format of its item, the others are converted with ToString().
		/// </summary>
		internal StringBuilder AppendFormatCore(IFormatProvider? provider, string format, object?[] args)
		{
			if (format == null) throw new ArgumentNullException("format");

			// exclusive limits of the index and the alignment, like in .NET
			const int IndexLimit = 1000000;
			const int WidthLimit = 1000000;

			int position = 0;
			char c;
			while (true)
			{
				// the text up to the next item, with escaped braces
				while (true)
				{
					if ((uint)position >= (uint)format.Length) return this;

					int brace = position;
					while (brace != format.Length && format[brace] != '{' && format[brace] != '}') ++brace;

					Append(format, position, brace - position);
					position = brace;
					if (position == format.Length) return this;

					char braceChar = format[position];
					c = NextFormatChar(format, ref position);
					if (braceChar == c)
					{
						Append(c);
						++position;
						continue;
					}

					if (braceChar != '{') ThrowFormat(position, "Unexpected closing brace without a corresponding opening brace.");
					break;
				}

				// just after the opening brace: the index
				int width = 0;
				bool leftJustify = false;
				string? itemFormat = null;

				int index = c - '0';
				if ((uint)index >= 10u) ThrowFormat(position, "Expected an ASCII digit.");

				c = NextFormatChar(format, ref position);
				if (c != '}')
				{
					while (c >= '0' && c <= '9' && index < IndexLimit)
					{
						index = index * 10 + c - '0';
						c = NextFormatChar(format, ref position);
					}

					while (c == ' ') c = NextFormatChar(format, ref position);

					// the alignment
					if (c == ',')
					{
						do
						{
							c = NextFormatChar(format, ref position);
						}
						while (c == ' ');

						if (c == '-')
						{
							leftJustify = true;
							c = NextFormatChar(format, ref position);
						}

						width = c - '0';
						if ((uint)width >= 10u) ThrowFormat(position, "Expected an ASCII digit.");

						c = NextFormatChar(format, ref position);
						while (c >= '0' && c <= '9' && width < WidthLimit)
						{
							width = width * 10 + c - '0';
							c = NextFormatChar(format, ref position);
						}

						while (c == ' ') c = NextFormatChar(format, ref position);
					}

					// the format: everything up to the closing brace
					if (c != '}')
					{
						if (c != ':') ThrowFormat(position, "Format item ends prematurely.");

						int start = position + 1;
						while (true)
						{
							c = NextFormatChar(format, ref position);
							if (c == '}') break;
							if (c == '{') ThrowFormat(position, "Format item ends prematurely.");
						}

						if (position != start) itemFormat = format.Substring(start, position - start);
					}
				}

				// on the closing brace
				++position;

				if ((uint)index >= (uint)args.Length)
				{
					throw new FormatException("Index (zero based) must be greater than or equal to zero and less than the size of the argument list.");
				}

				object? arg = args[index];
				string? text;
				if (arg is IFormattable) text = ((IFormattable)arg).ToString(itemFormat, provider);
				else text = arg?.ToString();
				if (text == null) text = string.Empty;

				if (width <= text.Length)
				{
					Append(text);
				}
				else if (leftJustify)
				{
					Append(text);
					Append(' ', width - text.Length);
				}
				else
				{
					Append(' ', width - text.Length);
					Append(text);
				}
			}
		}

		// ---- inserting ----

		public StringBuilder Insert(int index, string? value)
		{
			if ((uint)index > (uint)_length) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (value == null || value.Length == 0) return this;

			MakeRoom(index, value.Length);
			value.CopyTo(0, _chars, index, value.Length);
			return this;
		}

		/// <summary>Inserts the string count times.</summary>
		public StringBuilder Insert(int index, string? value, int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if ((uint)index > (uint)_length) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (value == null || value.Length == 0 || count == 0) return this;

			long total = (long)value.Length * count;
			if (total > _maxCapacity - _length) throw new OutOfMemoryException();

			MakeRoom(index, (int)total);
			for (int i = 0; i != count; ++i) value.CopyTo(0, _chars, index + i * value.Length, value.Length);
			return this;
		}

		public StringBuilder Insert(int index, char value)
		{
			if ((uint)index > (uint)_length) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");

			MakeRoom(index, 1);
			_chars[index] = value;
			return this;
		}

		public StringBuilder Insert(int index, char[]? value)
		{
			if ((uint)index > (uint)_length) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (value == null || value.Length == 0) return this;

			MakeRoom(index, value.Length);
			Array.Copy(value, 0, _chars, index, value.Length);
			return this;
		}

		public StringBuilder Insert(int index, char[]? value, int startIndex, int charCount)
		{
			if ((uint)index > (uint)_length) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");

			if (value == null)
			{
				if (startIndex == 0 && charCount == 0) return this;
				throw new ArgumentNullException("value", "String reference not set to an instance of a String.");
			}

			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			if (charCount < 0) throw new ArgumentOutOfRangeException("charCount", "Value must be positive.");
			if (startIndex > value.Length - charCount) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (charCount == 0) return this;

			MakeRoom(index, charCount);
			Array.Copy(value, startIndex, _chars, index, charCount);
			return this;
		}

		public StringBuilder Insert(int index, ReadOnlySpan<char> value)
		{
			if ((uint)index > (uint)_length) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (value.Length == 0) return this;

			MakeRoom(index, value.Length);
			value.CopyTo(new Span<char>(_chars, index, value.Length));
			return this;
		}

		public StringBuilder Insert(int index, object? value) => value == null ? this : Insert(index, value.ToString());
		public StringBuilder Insert(int index, bool value) => Insert(index, value ? "True" : "False");
		public StringBuilder Insert(int index, sbyte value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, byte value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, short value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, ushort value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, int value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, uint value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, long value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, ulong value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, float value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, double value) => Insert(index, value.ToString());

		// ---- removing and replacing ----

		public StringBuilder Remove(int startIndex, int length)
		{
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Length cannot be less than zero.");
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			if (length > _length - startIndex) throw new ArgumentOutOfRangeException("length", "Index was out of range. Must be non-negative and less than the size of the collection.");

			if (length != 0)
			{
				int end = startIndex + length;
				if (end != _length) Array.Copy(_chars, end, _chars, startIndex, _length - end);
				_length -= length;
			}
			return this;
		}

		public StringBuilder Replace(char oldChar, char newChar) => Replace(oldChar, newChar, 0, _length);

		public StringBuilder Replace(char oldChar, char newChar, int startIndex, int count)
		{
			if ((uint)startIndex > (uint)_length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (count < 0 || startIndex > _length - count) throw new ArgumentOutOfRangeException("count", "Index was out of range. Must be non-negative and less than the size of the collection.");

			int end = startIndex + count;
			for (int i = startIndex; i != end; ++i)
			{
				if (_chars[i] == oldChar) _chars[i] = newChar;
			}
			return this;
		}

		public StringBuilder Replace(string oldValue, string? newValue) => Replace(oldValue, newValue, 0, _length);

		/// <summary>Replaces the occurrences of a string that lie completely within a range.</summary>
		public StringBuilder Replace(string oldValue, string? newValue, int startIndex, int count)
		{
			if ((uint)startIndex > (uint)_length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (count < 0 || startIndex > _length - count) throw new ArgumentOutOfRangeException("count", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (oldValue == null) throw new ArgumentNullException("oldValue");
			if (oldValue.Length == 0) throw new ArgumentException("Empty name is not legal.", "oldValue");
			if (newValue == null) newValue = string.Empty;

			int end = startIndex + count;
			int last = end - oldValue.Length;

			int first = startIndex;
			while (first <= last && !Matches(first, oldValue)) ++first;
			if (first > last) return this;

			// the text is rebuilt from the first occurrence on
			char[] chars = _chars;
			int length = _length;

			_chars = new char[chars.Length];
			_length = 0;
			fixed (char* source = &chars[0])
			{
				Append(source, first);

				int position = first;
				while (position <= last)
				{
					if (MatchesAt(source + position, oldValue))
					{
						Append(newValue);
						position += oldValue.Length;
					}
					else
					{
						Append(source[position]);
						++position;
					}
				}

				Append(source + position, length - position);
			}
			return this;
		}

		private bool Matches(int index, string value)
		{
			for (int i = 0; i != value.Length; ++i)
			{
				if (_chars[index + i] != value[i]) return false;
			}
			return true;
		}

		private static bool MatchesAt(char* chars, string value)
		{
			for (int i = 0; i != value.Length; ++i)
			{
				if (chars[i] != value[i]) return false;
			}
			return true;
		}

		/// <summary>
		/// Appends the parts of an interpolated string ($"...") that is passed to Append or AppendLine straight
		/// to the builder; the C# compiler generates the calls.
		///
		/// Deviations from .NET: see DefaultInterpolatedStringHandler.
		/// </summary>
		[InterpolatedStringHandler]
		public struct AppendInterpolatedStringHandler
		{
			private readonly StringBuilder _stringBuilder;
			private readonly IFormatProvider? _provider;

			public AppendInterpolatedStringHandler(int literalLength, int formattedCount, StringBuilder stringBuilder)
			{
				_stringBuilder = stringBuilder;
				_provider = null;
			}

			public AppendInterpolatedStringHandler(int literalLength, int formattedCount, StringBuilder stringBuilder, IFormatProvider? provider)
			{
				_stringBuilder = stringBuilder;
				_provider = provider;
			}

			public void AppendLiteral(string value) => _stringBuilder.Append(value);

			public void AppendFormatted<T>(T value) => _stringBuilder.Append(ValueFormatter.Format(value, null, _provider));

			public void AppendFormatted<T>(T value, string? format) => _stringBuilder.Append(ValueFormatter.Format(value, format, _provider));

			/// <summary>Pads the value with spaces to a minimum width: on the left for a positive alignment, on the right for a negative one.</summary>
			public void AppendFormatted<T>(T value, int alignment) => AppendAligned(ValueFormatter.Format(value, null, _provider).AsSpan(), alignment);

			public void AppendFormatted<T>(T value, int alignment, string? format) => AppendAligned(ValueFormatter.Format(value, format, _provider).AsSpan(), alignment);

			public void AppendFormatted(ReadOnlySpan<char> value) => _stringBuilder.Append(value);

			/// <summary>Characters have no formats, so the format is ignored like in .NET.</summary>
			public void AppendFormatted(ReadOnlySpan<char> value, int alignment = 0, string? format = null) => AppendAligned(value, alignment);

			public void AppendFormatted(string? value) => _stringBuilder.Append(value);

			/// <summary>Strings have no formats, so the format is ignored like in .NET.</summary>
			public void AppendFormatted(string? value, int alignment = 0, string? format = null) => AppendAligned(value.AsSpan(), alignment);

			public void AppendFormatted(object? value, int alignment = 0, string? format = null) => AppendAligned(ValueFormatter.Format(value, format, _provider).AsSpan(), alignment);

			private void AppendAligned(ReadOnlySpan<char> value, int alignment)
			{
				int padding = (alignment < 0 ? -alignment : alignment) - value.Length;

				if (alignment > 0 && padding > 0) _stringBuilder.Append(' ', padding);
				_stringBuilder.Append(value);
				if (alignment < 0 && padding > 0) _stringBuilder.Append(' ', padding);
			}
		}
	}
}
