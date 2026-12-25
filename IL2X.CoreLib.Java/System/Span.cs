using System.Runtime.CompilerServices;

namespace System
{
	// Spans on the Java target. The JVM has no reference to the inside of an array or to a variable that
	// could be kept and moved, so a span is a part of an array: the array, where the part begins and how long
	// it is. What follows from that (SPEC.md, "Programs of the Java target"):
	//   * a span over one variable (new Span<T>(ref value)) and a span over a string are spans over a copy;
	//   * there is no span over memory that is no array (pointers, stackalloc by its address).

	/// <summary>A part of an array whose elements can be read and written.</summary>
	public readonly ref struct Span<T>
	{
		internal readonly T[]? _array;
		internal readonly int _start;
		private readonly int _length;

		/// <summary>
		/// What the C# compiler names for <c>Span&lt;T&gt; s = stackalloc T[n]</c>, which is safe code. The JVM has no memory
		/// to point into, so this constructor has no code: the compiler of IL2X makes an array where the
		/// memory of the stack or the constant data would be, and the span is one over that array
		/// (JavaMethodEmitter.EmitSpanOverMemory). A call with any other pointer is unsafe code, which the
		/// target does not compile.
		/// </summary>
		[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
		public unsafe Span(void* pointer, int length)
		{
			// never run: the compiler writes every call of this constructor itself, and no code for it
			throw new PlatformNotSupportedException();
		}

		public Span(T[]? array)
		{
			_array = array;
			_start = 0;
			_length = array == null ? 0 : array.Length;
		}

		public Span(T[]? array, int start, int length)
		{
			if (array == null)
			{
				if (start != 0 || length != 0) throw new ArgumentOutOfRangeException();
				_array = null;
				_start = 0;
				_length = 0;
				return;
			}
			if ((uint)start > (uint)array.Length || (uint)length > (uint)(array.Length - start)) throw new ArgumentOutOfRangeException();
			_array = array;
			_start = start;
			_length = length;
		}

		/// <summary>A span of one element with the value of the variable: a copy (see above).</summary>
		public Span(ref T reference)
		{
			_array = new T[1];
			_array[0] = reference;
			_start = 0;
			_length = 1;
		}

		public static Span<T> Empty => default;

		public int Length => _length;
		public bool IsEmpty => _length == 0;

		/// <summary>What a fixed statement asks a span for. A span of this target has no address: unsafe code.</summary>
		[IL2X.NativeExtern(IL2X.NativeTarget.Java, "unsafe")]
		public extern ref T GetPinnableReference();

		public ref T this[int index]
		{
			get
			{
				if ((uint)index >= (uint)_length) throw new IndexOutOfRangeException();
				return ref _array![_start + index];
			}
		}

		public Span<T> Slice(int start)
		{
			if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException();
			return new Span<T>(_array, _start + start, _length - start);
		}

		public Span<T> Slice(int start, int length)
		{
			if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException();
			return new Span<T>(_array, _start + start, length);
		}

		public void Clear()
		{
			if (_length != 0) Array.Clear(_array!, _start, _length);
		}

		public void Fill(T value)
		{
			for (int i = 0; i != _length; ++i) _array![_start + i] = value;
		}

		public void CopyTo(Span<T> destination)
		{
			if (_length > destination._length) throw new ArgumentException("Destination is too short.", nameof(destination));
			if (_length != 0) Array.Copy(_array!, _start, destination._array!, destination._start, _length);
		}

		public bool TryCopyTo(Span<T> destination)
		{
			if (_length > destination._length) return false;
			if (_length != 0) Array.Copy(_array!, _start, destination._array!, destination._start, _length);
			return true;
		}

		public T[] ToArray()
		{
			T[] result = new T[_length];
			if (_length != 0) Array.Copy(_array!, _start, result, 0, _length);
			return result;
		}

		public static bool operator ==(Span<T> left, Span<T> right) => left._length == right._length && (left._length == 0 || ((object?)left._array == right._array && left._start == right._start));
		public static bool operator !=(Span<T> left, Span<T> right) => !(left == right);

		public static implicit operator Span<T>(ArraySegment<T> segment) => new Span<T>(segment.Array, segment.Offset, segment.Count);

		public static implicit operator Span<T>(T[]? array) => new Span<T>(array);
		public static implicit operator ReadOnlySpan<T>(Span<T> span) => new ReadOnlySpan<T>(span._array, span._start, span._length);

		public override string ToString()
		{
			if (_array is char[] chars) return new string(chars, _start, _length);

			// an empty span has no array to tell by
			if (_length == 0 && typeof(T) == typeof(char)) return string.Empty;
			return "System.Span[" + _length.ToString() + "]";
		}

		public override bool Equals(object? obj) => throw new NotSupportedException("Equals() on Span and ReadOnlySpan is not supported. Use operator== instead.");
		public override int GetHashCode() => throw new NotSupportedException("GetHashCode() on Span and ReadOnlySpan is not supported.");

		public Enumerator GetEnumerator() => new Enumerator(this);

		public ref struct Enumerator
		{
			private readonly Span<T> _span;
			private int _index;

			internal Enumerator(Span<T> span)
			{
				_span = span;
				_index = -1;
			}

			public bool MoveNext()
			{
				int next = _index + 1;
				if (next >= _span.Length) return false;
				_index = next;
				return true;
			}

			public ref T Current => ref _span[_index];
		}
	}

	/// <summary>A part of an array whose elements can be read.</summary>
	public readonly ref struct ReadOnlySpan<T>
	{
		internal readonly T[]? _array;
		internal readonly int _start;
		private readonly int _length;

		/// <summary>
		/// What the C# compiler names for <c>ReadOnlySpan&lt;T&gt; s = stackalloc T[n]</c> and for a <c>ReadOnlySpan&lt;byte&gt;</c> of constants</c>, which is safe code. The JVM has no memory
		/// to point into, so this constructor has no code: the compiler of IL2X makes an array where the
		/// memory of the stack or the constant data would be, and the span is one over that array
		/// (JavaMethodEmitter.EmitSpanOverMemory). A call with any other pointer is unsafe code, which the
		/// target does not compile.
		/// </summary>
		[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
		public unsafe ReadOnlySpan(void* pointer, int length)
		{
			// never run: the compiler writes every call of this constructor itself, and no code for it
			throw new PlatformNotSupportedException();
		}

		public ReadOnlySpan(T[]? array)
		{
			_array = array;
			_start = 0;
			_length = array == null ? 0 : array.Length;
		}

		public ReadOnlySpan(T[]? array, int start, int length)
		{
			if (array == null)
			{
				if (start != 0 || length != 0) throw new ArgumentOutOfRangeException();
				_array = null;
				_start = 0;
				_length = 0;
				return;
			}
			if ((uint)start > (uint)array.Length || (uint)length > (uint)(array.Length - start)) throw new ArgumentOutOfRangeException();
			_array = array;
			_start = start;
			_length = length;
		}

		/// <summary>A span of one element with the value of the variable: a copy (see above).</summary>
		public ReadOnlySpan(ref readonly T reference)
		{
			_array = new T[1];
			_array[0] = reference;
			_start = 0;
			_length = 1;
		}

		public static ReadOnlySpan<T> Empty => default;

		public int Length => _length;
		public bool IsEmpty => _length == 0;

		/// <summary>What a fixed statement asks a span for. A span of this target has no address: unsafe code.</summary>
		[IL2X.NativeExtern(IL2X.NativeTarget.Java, "unsafe")]
		public extern ref readonly T GetPinnableReference();

		public ref readonly T this[int index]
		{
			get
			{
				if ((uint)index >= (uint)_length) throw new IndexOutOfRangeException();
				return ref _array![_start + index];
			}
		}

		public ReadOnlySpan<T> Slice(int start)
		{
			if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException();
			return new ReadOnlySpan<T>(_array, _start + start, _length - start);
		}

		public ReadOnlySpan<T> Slice(int start, int length)
		{
			if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException();
			return new ReadOnlySpan<T>(_array, _start + start, length);
		}

		public void CopyTo(Span<T> destination)
		{
			if (_length > destination.Length) throw new ArgumentException("Destination is too short.", nameof(destination));
			if (_length != 0) Array.Copy(_array!, _start, destination._array!, destination._start, _length);
		}

		public bool TryCopyTo(Span<T> destination)
		{
			if (_length > destination.Length) return false;
			if (_length != 0) Array.Copy(_array!, _start, destination._array!, destination._start, _length);
			return true;
		}

		public T[] ToArray()
		{
			T[] result = new T[_length];
			if (_length != 0) Array.Copy(_array!, _start, result, 0, _length);
			return result;
		}

		public static bool operator ==(ReadOnlySpan<T> left, ReadOnlySpan<T> right) => left._length == right._length && (left._length == 0 || ((object?)left._array == right._array && left._start == right._start));
		public static bool operator !=(ReadOnlySpan<T> left, ReadOnlySpan<T> right) => !(left == right);

		public static implicit operator ReadOnlySpan<T>(ArraySegment<T> segment) => new ReadOnlySpan<T>(segment.Array, segment.Offset, segment.Count);

		public static implicit operator ReadOnlySpan<T>(T[]? array) => new ReadOnlySpan<T>(array);

		public override string ToString()
		{
			if (_array is char[] chars) return new string(chars, _start, _length);

			// an empty span has no array to tell by
			if (_length == 0 && typeof(T) == typeof(char)) return string.Empty;
			return "System.ReadOnlySpan[" + _length.ToString() + "]";
		}

		public override bool Equals(object? obj) => throw new NotSupportedException("Equals() on Span and ReadOnlySpan is not supported. Use operator== instead.");
		public override int GetHashCode() => throw new NotSupportedException("GetHashCode() on Span and ReadOnlySpan is not supported.");

		public Enumerator GetEnumerator() => new Enumerator(this);

		public ref struct Enumerator
		{
			private readonly ReadOnlySpan<T> _span;
			private int _index;

			internal Enumerator(ReadOnlySpan<T> span)
			{
				_span = span;
				_index = -1;
			}

			public bool MoveNext()
			{
				int next = _index + 1;
				if (next >= _span.Length) return false;
				_index = next;
				return true;
			}

			public ref readonly T Current => ref _span[_index];
		}
	}

	public static partial class MemoryExtensions
	{
		/// <summary>Turns the order of the elements around.</summary>
		public static void Reverse<T>(this Span<T> span)
		{
			if (span.Length > 1) Array.Reverse(span._array!, span._start, span.Length);
		}

		public static bool StartsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return value.Length <= span.Length && SequenceEqual(span.Slice(0, value.Length), value);
		}

		public static bool StartsWith<T>(this Span<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>? => StartsWith((ReadOnlySpan<T>)span, value);

		public static bool EndsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return value.Length <= span.Length && SequenceEqual(span.Slice(span.Length - value.Length), value);
		}

		public static bool EndsWith<T>(this Span<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>? => EndsWith((ReadOnlySpan<T>)span, value);

		public static bool StartsWith(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType)
		{
			return span.ToString().StartsWith(value.ToString(), comparisonType);
		}

		public static bool EndsWith(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType)
		{
			return span.ToString().EndsWith(value.ToString(), comparisonType);
		}

		public static bool Equals(this ReadOnlySpan<char> span, ReadOnlySpan<char> other, StringComparison comparisonType)
		{
			return string.Equals(span.ToString(), other.ToString(), comparisonType);
		}

		public static int LastIndexOf<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>?
		{
			for (int i = span.Length - 1; i >= 0; --i)
			{
				T item = span[i];
				if (item is null ? value is null : item.Equals(value)) return i;
			}
			return -1;
		}

		public static int LastIndexOf<T>(this Span<T> span, T value) where T : IEquatable<T>? => LastIndexOf((ReadOnlySpan<T>)span, value);

		public static Span<T> AsSpan<T>(this T[]? array) => new Span<T>(array);

		public static Span<T> AsSpan<T>(this T[]? array, int start)
		{
			if (array == null)
			{
				if (start != 0) throw new ArgumentOutOfRangeException();
				return default;
			}
			if ((uint)start > (uint)array.Length) throw new ArgumentOutOfRangeException();
			return new Span<T>(array, start, array.Length - start);
		}

		public static Span<T> AsSpan<T>(this T[]? array, int start, int length) => new Span<T>(array, start, length);

		public static Span<T> AsSpan<T>(this T[]? array, Index startIndex)
		{
			if (array == null)
			{
				if (!startIndex.Equals(Index.Start)) throw new ArgumentNullException("array");
				return default;
			}
			int start = startIndex.GetOffset(array.Length);
			if ((uint)start > (uint)array.Length) throw new ArgumentOutOfRangeException("startIndex");
			return new Span<T>(array, start, array.Length - start);
		}

		public static Span<T> AsSpan<T>(this T[]? array, Range range)
		{
			if (array == null)
			{
				if (!range.Start.Equals(Index.Start) || !range.End.Equals(Index.Start)) throw new ArgumentNullException("array");
				return default;
			}
			(int start, int length) = range.GetOffsetAndLength(array.Length);
			return new Span<T>(array, start, length);
		}

		public static ReadOnlySpan<char> AsSpan(this string? text, Index startIndex)
		{
			if (text == null)
			{
				if (!startIndex.Equals(Index.Start)) throw new ArgumentOutOfRangeException("startIndex");
				return default;
			}
			int start = startIndex.GetOffset(text.Length);
			if ((uint)start > (uint)text.Length) throw new ArgumentOutOfRangeException("startIndex");
			return text.AsSpan(start, text.Length - start);
		}

		public static ReadOnlySpan<char> AsSpan(this string? text, Range range)
		{
			if (text == null)
			{
				if (!range.Start.Equals(Index.Start) || !range.End.Equals(Index.Start)) throw new ArgumentNullException("text");
				return default;
			}
			(int start, int length) = range.GetOffsetAndLength(text.Length);
			return text.AsSpan(start, length);
		}

		/// <summary>The characters of the string as a span: a copy of them, since a string of Java is no array.</summary>
		public static ReadOnlySpan<char> AsSpan(this string? text) => text == null ? default : new ReadOnlySpan<char>(text.ToCharArray());

		public static ReadOnlySpan<char> AsSpan(this string? text, int start)
		{
			if (text == null)
			{
				if (start != 0) throw new ArgumentOutOfRangeException(nameof(start));
				return default;
			}
			if ((uint)start > (uint)text.Length) throw new ArgumentOutOfRangeException(nameof(start));
			return new ReadOnlySpan<char>(text.ToCharArray(start, text.Length - start));
		}

		public static ReadOnlySpan<char> AsSpan(this string? text, int start, int length)
		{
			if (text == null)
			{
				if (start != 0 || length != 0) throw new ArgumentOutOfRangeException(nameof(start));
				return default;
			}
			if ((uint)start > (uint)text.Length || (uint)length > (uint)(text.Length - start)) throw new ArgumentOutOfRangeException(nameof(start));
			return new ReadOnlySpan<char>(text.ToCharArray(start, length));
		}

		public static void CopyTo<T>(this T[]? source, Span<T> destination) => new ReadOnlySpan<T>(source).CopyTo(destination);

		public static bool SequenceEqual<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other) where T : IEquatable<T>?
		{
			if (span.Length != other.Length) return false;
			for (int i = 0; i != span.Length; ++i)
			{
				T left = span[i], right = other[i];
				if (left == null ? right != null : !left.Equals(right)) return false;
			}
			return true;
		}

		public static bool SequenceEqual<T>(this Span<T> span, ReadOnlySpan<T> other) where T : IEquatable<T>? => SequenceEqual((ReadOnlySpan<T>)span, other);

		public static int IndexOf<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				T element = span[i];
				if (element == null ? value == null : element.Equals(value)) return i;
			}
			return -1;
		}

		public static int IndexOf<T>(this Span<T> span, T value) where T : IEquatable<T>? => IndexOf((ReadOnlySpan<T>)span, value);

		public static bool Contains<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>? => IndexOf(span, value) >= 0;
		public static bool Contains<T>(this Span<T> span, T value) where T : IEquatable<T>? => IndexOf((ReadOnlySpan<T>)span, value) >= 0;

		// ---- text ----

		/// <summary>The span without white space at its start and end.</summary>
		public static ReadOnlySpan<char> Trim(this ReadOnlySpan<char> span) => span.TrimStart().TrimEnd();

		public static ReadOnlySpan<char> TrimStart(this ReadOnlySpan<char> span)
		{
			int start = 0;
			while (start != span.Length && char.IsWhiteSpace(span[start])) ++start;
			return span.Slice(start);
		}

		public static ReadOnlySpan<char> TrimEnd(this ReadOnlySpan<char> span)
		{
			int end = span.Length;
			while (end != 0 && char.IsWhiteSpace(span[end - 1])) --end;
			return span.Slice(0, end);
		}

		/// <summary>The span without the given character at its start and end.</summary>
		public static ReadOnlySpan<char> Trim(this ReadOnlySpan<char> span, char trimChar) => span.TrimStart(trimChar).TrimEnd(trimChar);

		public static ReadOnlySpan<char> TrimStart(this ReadOnlySpan<char> span, char trimChar)
		{
			int start = 0;
			while (start != span.Length && span[start] == trimChar) ++start;
			return span.Slice(start);
		}

		public static ReadOnlySpan<char> TrimEnd(this ReadOnlySpan<char> span, char trimChar)
		{
			int end = span.Length;
			while (end != 0 && span[end - 1] == trimChar) --end;
			return span.Slice(0, end);
		}

		public static Span<char> Trim(this Span<char> span) => span.TrimStart().TrimEnd();

		public static Span<char> TrimStart(this Span<char> span)
		{
			int start = 0;
			while (start != span.Length && char.IsWhiteSpace(span[start])) ++start;
			return span.Slice(start);
		}

		public static Span<char> TrimEnd(this Span<char> span)
		{
			int end = span.Length;
			while (end != 0 && char.IsWhiteSpace(span[end - 1])) --end;
			return span.Slice(0, end);
		}

		/// <summary>The span is empty or holds nothing but white space.</summary>
		public static bool IsWhiteSpace(this ReadOnlySpan<char> span)
		{
			for (int i = 0; i != span.Length; ++i)
			{
				if (!char.IsWhiteSpace(span[i])) return false;
			}
			return true;
		}
	}
}
