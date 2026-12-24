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
			[NativeExtern(NativeTarget.Java, "capacity")]
			get;
			set => EnsureCapacity(value);
		}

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
	}
}
