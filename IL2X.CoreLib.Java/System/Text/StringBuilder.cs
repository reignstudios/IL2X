using System.Runtime.CompilerServices;
using IL2X;

namespace System.Text
{
	/// <summary>
	/// Text that is put together piece by piece. On the Java target it is <c>java.lang.StringBuilder</c>:
	/// an object of this type is an object of that class, and what the class of Java has is used as it is.
	/// </summary>
	[JavaClass("java/lang/StringBuilder")]
	public sealed class StringBuilder
	{
		// The object is made by the constructor of Java that takes nothing; these run after it.
		public StringBuilder()
		{
		}

		public StringBuilder(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
			EnsureCapacity(capacity);
		}

		public StringBuilder(string? value)
		{
			if (value != null) AppendText(value);
		}

		public StringBuilder(string? value, int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
			EnsureCapacity(capacity);
			if (value != null) AppendText(value);
		}

		public StringBuilder(string? value, int startIndex, int length, int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
			if (length < 0) throw new ArgumentOutOfRangeException(nameof(length));
			if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex));
			value ??= "";
			if (startIndex > value.Length - length) throw new ArgumentOutOfRangeException(nameof(length));
			EnsureCapacity(capacity);
			AppendText(value.Substring(startIndex, length));
		}

		public StringBuilder(int capacity, int maxCapacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
			EnsureCapacity(capacity);
		}

		[NativeExtern(NativeTarget.Java, "length")]
		private extern int GetLength();

		public int Length
		{
			get => GetLength();
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
				SetLength(value);
			}
		}

		[NativeExtern(NativeTarget.Java, "setLength")]
		private extern void SetLength(int length);

		public int Capacity
		{
			get => GetCapacity();
			set => EnsureCapacity(value);
		}

		[NativeExtern(NativeTarget.Java, "capacity")]
		private extern int GetCapacity();

		public int MaxCapacity => int.MaxValue;

		[NativeExtern(NativeTarget.Java, "ensureCapacity")]
		private extern void Ensure(int capacity);

		public int EnsureCapacity(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
			Ensure(capacity);
			return Capacity;
		}

		[System.Runtime.CompilerServices.IndexerName("Chars")]
		public char this[int index]
		{
			get
			{
				if ((uint)index >= (uint)Length) throw new IndexOutOfRangeException();
				return CharAt(index);
			}
			set
			{
				if ((uint)index >= (uint)Length) throw new ArgumentOutOfRangeException(nameof(index));
				SetCharAt(index, value);
			}
		}

		[NativeExtern(NativeTarget.Java, "charAt")]
		private extern char CharAt(int index);

		[NativeExtern(NativeTarget.Java, "setCharAt")]
		private extern void SetCharAt(int index, char value);

		[NativeExtern(NativeTarget.Java, "append")]
		private extern StringBuilder AppendText(string value);

		[NativeExtern(NativeTarget.Java, "append")]
		private extern StringBuilder AppendChars(char[] value, int offset, int length);

		[NativeExtern(NativeTarget.Java, "append(Ljava/lang/CharSequence;II)Ljava/lang/StringBuilder;")]
		private extern StringBuilder AppendRange(object text, int start, int end);

		[NativeExtern(NativeTarget.Java, "insert")]
		private extern StringBuilder InsertText(int index, string value);

		[NativeExtern(NativeTarget.Java, "delete")]
		private extern StringBuilder Delete(int start, int end);

		[NativeExtern(NativeTarget.Java, "substring")]
		private extern string Substring(int start, int end);

		[NativeExtern(NativeTarget.Java, "toString")]
		public extern override string ToString();

		public string ToString(int startIndex, int length)
		{
			if (startIndex < 0 || startIndex > Length) throw new ArgumentOutOfRangeException(nameof(startIndex));
			if (length < 0 || startIndex > Length - length) throw new ArgumentOutOfRangeException(nameof(length));
			return Substring(startIndex, startIndex + length);
		}

		public StringBuilder Clear()
		{
			SetLength(0);
			return this;
		}

		public StringBuilder Append(string? value) => value == null ? this : AppendText(value);

		[NativeExtern(NativeTarget.Java, "append")]
		public extern StringBuilder Append(char value);

		/// <summary>Declared so that a program that uses it is told it has unsafe code, which the Java target does not compile.</summary>
		public unsafe StringBuilder Append(char* value, int valueCount) => throw new NotSupportedException();

		public StringBuilder Append(char value, int repeatCount)
		{
			if (repeatCount < 0) throw new ArgumentOutOfRangeException(nameof(repeatCount));
			for (int i = 0; i < repeatCount; ++i) Append(value);
			return this;
		}

		public StringBuilder Append(string? value, int startIndex, int count)
		{
			if (value == null)
			{
				if (startIndex == 0 && count == 0) return this;
				throw new ArgumentNullException(nameof(value));
			}
			if (startIndex < 0 || count < 0 || startIndex > value.Length - count) throw new ArgumentOutOfRangeException(nameof(startIndex));
			return AppendRange(value, startIndex, startIndex + count);
		}

		public StringBuilder Append(char[]? value) => value == null ? this : AppendChars(value, 0, value.Length);

		public StringBuilder Append(char[]? value, int startIndex, int charCount)
		{
			if (value == null)
			{
				if (startIndex == 0 && charCount == 0) return this;
				throw new ArgumentNullException(nameof(value));
			}
			if (startIndex < 0 || charCount < 0 || startIndex > value.Length - charCount) throw new ArgumentOutOfRangeException(nameof(startIndex));
			return AppendChars(value, startIndex, charCount);
		}

		public StringBuilder Append(ReadOnlySpan<char> value) => value.Length == 0 ? this : AppendChars(value._array!, value._start, value.Length);

		public StringBuilder Append(StringBuilder? value) => value == null ? this : AppendRange(value, 0, value.Length);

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
			if (count > value.Length - startIndex) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");

			// the text first: the builder can be appended to itself
			return AppendText(value.ToString(startIndex, count));
		}

		public StringBuilder Append(object? value) => value == null ? this : Append(value.ToString());
		public StringBuilder Append(bool value) => AppendText(value.ToString());
		public StringBuilder Append(sbyte value) => AppendText(value.ToString());
		public StringBuilder Append(byte value) => AppendText(value.ToString());
		public StringBuilder Append(short value) => AppendText(value.ToString());
		public StringBuilder Append(ushort value) => AppendText(value.ToString());
		public StringBuilder Append(int value) => AppendText(value.ToString());
		public StringBuilder Append(uint value) => AppendText(value.ToString());
		public StringBuilder Append(long value) => AppendText(value.ToString());
		public StringBuilder Append(ulong value) => AppendText(value.ToString());
		public StringBuilder Append(float value) => AppendText(value.ToString());
		public StringBuilder Append(double value) => AppendText(value.ToString());

		public StringBuilder AppendLine() => AppendText(Environment.NewLine);
		public StringBuilder AppendLine(string? value) => Append(value).AppendText(Environment.NewLine);

		public StringBuilder AppendFormat(string format, object? arg0) => AppendText(string.Format(format, arg0));
		public StringBuilder AppendFormat(string format, object? arg0, object? arg1) => AppendText(string.Format(format, arg0, arg1));
		public StringBuilder AppendFormat(string format, object? arg0, object? arg1, object? arg2) => AppendText(string.Format(format, arg0, arg1, arg2));
		public StringBuilder AppendFormat(string format, params object?[] args) => AppendText(string.Format(format, args));
		public StringBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0) => AppendText(string.Format(provider, format, arg0));
		public StringBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0, object? arg1) => AppendText(string.Format(provider, format, arg0, arg1));
		public StringBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0, object? arg1, object? arg2) => AppendText(string.Format(provider, format, arg0, arg1, arg2));
		public StringBuilder AppendFormat(IFormatProvider? provider, string format, params object?[] args) => AppendText(string.Format(provider, format, args));
		public StringBuilder AppendFormat(string format, params ReadOnlySpan<object?> args) => AppendText(string.Format(format, args.ToArray()));
		public StringBuilder AppendFormat(IFormatProvider? provider, string format, params ReadOnlySpan<object?> args) => AppendText(string.Format(provider, format, args.ToArray()));
		public StringBuilder AppendJoin(string? separator, params ReadOnlySpan<object?> values) => AppendText(string.Join(separator, values.ToArray()));
		public StringBuilder AppendJoin(string? separator, params ReadOnlySpan<string?> values) => AppendText(string.Join(separator, values.ToArray()));
		public StringBuilder AppendJoin(char separator, params ReadOnlySpan<object?> values) => AppendText(string.Join(separator.ToString(), values.ToArray()));
		public StringBuilder AppendJoin(char separator, params ReadOnlySpan<string?> values) => AppendText(string.Join(separator.ToString(), values.ToArray()));

		public StringBuilder AppendJoin<T>(string? separator, System.Collections.Generic.IEnumerable<T> values) => AppendText(string.Join(separator, values));
		public StringBuilder AppendJoin<T>(char separator, System.Collections.Generic.IEnumerable<T> values) => AppendText(string.Join(separator.ToString(), values));
		public StringBuilder AppendJoin(string? separator, params object?[] values) => AppendText(string.Join(separator, values));
		public StringBuilder AppendJoin(string? separator, params string?[] values) => AppendText(string.Join(separator, values));
		public StringBuilder AppendJoin(char separator, params object?[] values) => AppendText(string.Join(separator.ToString(), values));
		public StringBuilder AppendJoin(char separator, params string?[] values) => AppendText(string.Join(separator.ToString(), values));

		public StringBuilder Insert(int index, string? value)
		{
			if ((uint)index > (uint)Length) throw new ArgumentOutOfRangeException(nameof(index));
			return value == null ? this : InsertText(index, value);
		}

		public StringBuilder Insert(int index, char value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, object? value) => Insert(index, value?.ToString());
		public StringBuilder Insert(int index, int value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, long value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, bool value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, sbyte value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, byte value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, short value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, ushort value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, uint value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, ulong value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, float value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, decimal value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, ReadOnlySpan<char> value) => Insert(index, value.ToString());
		public StringBuilder Insert(int index, char[]? value) => value == null ? Insert(index, (string?)null) : Insert(index, new string(value));

		public StringBuilder Insert(int index, char[]? value, int startIndex, int charCount)
		{
			if (value == null)
			{
				if (startIndex == 0 && charCount == 0) return this;
				throw new ArgumentNullException(nameof(value));
			}
			if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex));
			if (charCount < 0) throw new ArgumentOutOfRangeException(nameof(charCount));
			if (startIndex > value.Length - charCount) throw new ArgumentOutOfRangeException(nameof(startIndex));
			return Insert(index, new string(value, startIndex, charCount));
		}
		public StringBuilder Insert(int index, double value) => Insert(index, value.ToString());

		public StringBuilder Insert(int index, string? value, int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
			if ((uint)index > (uint)Length) throw new ArgumentOutOfRangeException(nameof(index));
			if (value == null) return this;
			for (int i = 0; i < count; ++i) InsertText(index, value);
			return this;
		}

		public StringBuilder Remove(int startIndex, int length)
		{
			if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex));
			if (length < 0 || startIndex > Length - length) throw new ArgumentOutOfRangeException(nameof(length));
			return Delete(startIndex, startIndex + length);
		}

		public StringBuilder Replace(char oldChar, char newChar) => Replace(oldChar, newChar, 0, Length);

		public StringBuilder Replace(char oldChar, char newChar, int startIndex, int count)
		{
			if (startIndex < 0 || count < 0 || startIndex > Length - count) throw new ArgumentOutOfRangeException(nameof(startIndex));
			for (int i = startIndex; i < startIndex + count; ++i)
			{
				if (CharAt(i) == oldChar) SetCharAt(i, newChar);
			}
			return this;
		}

		public StringBuilder Replace(string oldValue, string? newValue) => Replace(oldValue, newValue, 0, Length);

		public StringBuilder Replace(string oldValue, string? newValue, int startIndex, int count)
		{
			if (oldValue == null) throw new ArgumentNullException(nameof(oldValue));
			if (oldValue.Length == 0) throw new ArgumentException("String cannot be of zero length.", nameof(oldValue));
			if (startIndex < 0 || count < 0 || startIndex > Length - count) throw new ArgumentOutOfRangeException(nameof(startIndex));

			string replaced = Substring(startIndex, startIndex + count).Replace(oldValue, newValue);
			Delete(startIndex, startIndex + count);
			InsertText(startIndex, replaced);
			return this;
		}

		public void CopyTo(int sourceIndex, char[] destination, int destinationIndex, int count)
		{
			if (destination == null) throw new ArgumentNullException(nameof(destination));
			if (sourceIndex < 0 || count < 0 || sourceIndex > Length - count) throw new ArgumentOutOfRangeException(nameof(sourceIndex));
			if (destinationIndex < 0 || destinationIndex > destination.Length - count) throw new ArgumentException("Destination is too short.", nameof(destination));
			for (int i = 0; i < count; ++i) destination[destinationIndex + i] = CharAt(sourceIndex + i);
		}

		public void CopyTo(int sourceIndex, Span<char> destination, int count)
		{
			if (sourceIndex < 0 || count < 0 || sourceIndex > Length - count) throw new ArgumentOutOfRangeException(nameof(sourceIndex));
			if (count > destination.Length) throw new ArgumentException("Destination is too short.", nameof(destination));
			for (int i = 0; i < count; ++i) destination[i] = CharAt(sourceIndex + i);
		}

		public bool Equals(ReadOnlySpan<char> span)
		{
			if (span.Length != Length) return false;
			for (int i = 0; i < span.Length; ++i)
			{
				if (span[i] != CharAt(i)) return false;
			}
			return true;
		}

		public bool Equals(StringBuilder? sb)
		{
			if (sb == null) return false;
			if ((object)sb == this) return true;
			if (sb.Length != Length) return false;
			for (int i = 0; i < Length; ++i)
			{
				if (CharAt(i) != sb.CharAt(i)) return false;
			}
			return true;
		}

		/// <summary>The handler has appended its text already, see AppendInterpolatedStringHandler.</summary>
		public StringBuilder Append([InterpolatedStringHandlerArgument("")] ref AppendInterpolatedStringHandler handler) => this;

		public StringBuilder Append(IFormatProvider? provider, [InterpolatedStringHandlerArgument("", "provider")] ref AppendInterpolatedStringHandler handler) => this;

		public StringBuilder AppendLine([InterpolatedStringHandlerArgument("")] ref AppendInterpolatedStringHandler handler) => AppendLine();

		public StringBuilder AppendLine(IFormatProvider? provider, [InterpolatedStringHandlerArgument("", "provider")] ref AppendInterpolatedStringHandler handler) => AppendLine();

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
