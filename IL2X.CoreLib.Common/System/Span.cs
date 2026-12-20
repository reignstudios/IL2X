using System.Collections.Generic;
using System.Runtime.CompilerServices;
using IL2X;
using IL2X.Runtime;

#pragma warning disable CS8500 // pointers to managed types: objects never move, so elements can be addressed like native memory

namespace System
{
	/// <summary>
	/// A view of a run of elements in an array or in native memory. Spans only live on the stack.
	///
	/// Deviation from .NET: the element type of an array is not checked when a span is created over it
	/// (.NET throws ArrayTypeMismatchException for an array of a more derived element type).
	/// </summary>
	[System.Runtime.InteropServices.Marshalling.NativeMarshalling(typeof(System.Runtime.InteropServices.Marshalling.SpanMarshaller<,>))]
	public readonly unsafe ref struct Span<T>
	{
		internal readonly ref T _reference;
		private readonly int _length;

		public Span(T[]? array)
		{
			if (array == null || array.Length == 0)
			{
				this = default;
				return;
			}
			_reference = ref array[0];
			_length = array.Length;
		}

		public Span(T[]? array, int start, int length)
		{
			if (array == null)
			{
				if (start != 0 || length != 0) throw new ArgumentOutOfRangeException();
				this = default;
				return;
			}

			// one comparison of 64 bit values covers negative numbers and overflow of the sum
			if ((ulong)(uint)start + (ulong)(uint)length > (ulong)(uint)array.Length) throw new ArgumentOutOfRangeException();
			if (length == 0)
			{
				this = default;
				return;
			}
			_reference = ref array[start];
			_length = length;
		}

		public Span(void* pointer, int length)
		{
			if (length < 0) throw new ArgumentOutOfRangeException();
			_reference = ref *(T*)pointer;
			_length = length;
		}

		public Span(ref T reference)
		{
			_reference = ref reference;
			_length = 1;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal Span(ref T reference, int length)
		{
			_reference = ref reference;
			_length = length;
		}

		public static Span<T> Empty => default;

		public int Length
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => _length;
		}

		public bool IsEmpty => _length == 0;

		public ref T this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if ((uint)index >= (uint)_length) ThrowHelper.ThrowIndexOutOfRange();
				return ref Unsafe.Add(ref _reference, index);
			}
		}

		/// <summary>Reference to the first element for pinning; a null reference when the span is empty.</summary>
		public ref T GetPinnableReference()
		{
			if (_length != 0) return ref _reference;
			return ref Unsafe.NullRef<T>();
		}

		public Span<T> Slice(int start)
		{
			if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException();
			return new Span<T>(ref Unsafe.Add(ref _reference, start), _length - start);
		}

		public Span<T> Slice(int start, int length)
		{
			if ((ulong)(uint)start + (ulong)(uint)length > (ulong)(uint)_length) throw new ArgumentOutOfRangeException();
			return new Span<T>(ref Unsafe.Add(ref _reference, start), length);
		}

		public void Clear()
		{
			for (int i = 0; i != _length; ++i) Unsafe.Add(ref _reference, i) = default!;
		}

		public void Fill(T value)
		{
			for (int i = 0; i != _length; ++i) Unsafe.Add(ref _reference, i) = value;
		}

		/// <summary>Copies the elements to the start of another span, which may overlap this one.</summary>
		public void CopyTo(Span<T> destination)
		{
			if ((uint)_length > (uint)destination._length) throw new ArgumentException("Destination is too short.", "destination");
			SpanHelpers.Copy(ref destination._reference, ref _reference, _length);
		}

		public bool TryCopyTo(Span<T> destination)
		{
			if ((uint)_length > (uint)destination._length) return false;
			SpanHelpers.Copy(ref destination._reference, ref _reference, _length);
			return true;
		}

		public T[] ToArray()
		{
			if (_length == 0) return Array.Empty<T>();

			T[] array = new T[_length];
			SpanHelpers.Copy(ref array[0], ref _reference, _length);
			return array;
		}

		public static bool operator ==(Span<T> left, Span<T> right) => left._length == right._length && Unsafe.AreSame(ref left._reference, ref right._reference);
		public static bool operator !=(Span<T> left, Span<T> right) => !(left == right);

		public static implicit operator Span<T>(T[]? array) => new Span<T>(array);
		public static implicit operator Span<T>(ArraySegment<T> segment) => new Span<T>(segment.Array, segment.Offset, segment.Count);
		public static implicit operator ReadOnlySpan<T>(Span<T> span) => new ReadOnlySpan<T>(ref span._reference, span._length);

		/// <summary>
		/// The text of a span of characters. Deviation from .NET: for every other element type the result is
		/// "System.Span&lt;T&gt;[length]" with a literal T, because the names of types are not known at run time.
		/// </summary>
		public override string ToString()
		{
			if (typeof(T) == typeof(char))
			{
				fixed (T* chars = &_reference) return new string((char*)chars, 0, _length);
			}
			return "System.Span<T>[" + _length.ToString() + "]";
		}

#pragma warning disable CS0809 // obsolete member overrides a member that is not obsolete
		[Obsolete("Equals() on Span will always throw an exception. Use the equality operator instead.")]
		public override bool Equals(object? obj) => throw new NotSupportedException("Equals() on Span and ReadOnlySpan is not supported. Use operator== instead.");

		[Obsolete("GetHashCode() on Span will always throw an exception.")]
		public override int GetHashCode() => throw new NotSupportedException("GetHashCode() on Span and ReadOnlySpan is not supported.");
#pragma warning restore CS0809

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
				int index = _index + 1;
				if (index < _span.Length)
				{
					_index = index;
					return true;
				}
				return false;
			}

			public ref T Current => ref _span[_index];
		}
	}

	/// <summary>
	/// A read only view of a run of elements in an array, a string or native memory. Spans only live on the stack.
	/// </summary>
	[System.Runtime.InteropServices.Marshalling.NativeMarshalling(typeof(System.Runtime.InteropServices.Marshalling.ReadOnlySpanMarshaller<,>))]
	public readonly unsafe ref struct ReadOnlySpan<T>
	{
		internal readonly ref T _reference;
		private readonly int _length;

		public ReadOnlySpan(T[]? array)
		{
			if (array == null || array.Length == 0)
			{
				this = default;
				return;
			}
			_reference = ref array[0];
			_length = array.Length;
		}

		public ReadOnlySpan(T[]? array, int start, int length)
		{
			if (array == null)
			{
				if (start != 0 || length != 0) throw new ArgumentOutOfRangeException();
				this = default;
				return;
			}

			if ((ulong)(uint)start + (ulong)(uint)length > (ulong)(uint)array.Length) throw new ArgumentOutOfRangeException();
			if (length == 0)
			{
				this = default;
				return;
			}
			_reference = ref array[start];
			_length = length;
		}

		public ReadOnlySpan(void* pointer, int length)
		{
			if (length < 0) throw new ArgumentOutOfRangeException();
			_reference = ref *(T*)pointer;
			_length = length;
		}

		public ReadOnlySpan(ref readonly T reference)
		{
			fixed (T* pointer = &reference) _reference = ref *pointer;
			_length = 1;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal ReadOnlySpan(ref T reference, int length)
		{
			_reference = ref reference;
			_length = length;
		}

		public static ReadOnlySpan<T> Empty => default;

		public int Length
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => _length;
		}

		public bool IsEmpty => _length == 0;

		public ref readonly T this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if ((uint)index >= (uint)_length) ThrowHelper.ThrowIndexOutOfRange();
				return ref Unsafe.Add(ref _reference, index);
			}
		}

		/// <summary>Reference to the first element for pinning; a null reference when the span is empty.</summary>
		public ref readonly T GetPinnableReference()
		{
			if (_length != 0) return ref _reference;
			return ref Unsafe.NullRef<T>();
		}

		public ReadOnlySpan<T> Slice(int start)
		{
			if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException();
			return new ReadOnlySpan<T>(ref Unsafe.Add(ref _reference, start), _length - start);
		}

		public ReadOnlySpan<T> Slice(int start, int length)
		{
			if ((ulong)(uint)start + (ulong)(uint)length > (ulong)(uint)_length) throw new ArgumentOutOfRangeException();
			return new ReadOnlySpan<T>(ref Unsafe.Add(ref _reference, start), length);
		}

		/// <summary>Copies the elements to the start of a span, which may overlap this one.</summary>
		public void CopyTo(Span<T> destination)
		{
			if ((uint)_length > (uint)destination.Length) throw new ArgumentException("Destination is too short.", "destination");
			SpanHelpers.Copy(ref destination._reference, ref _reference, _length);
		}

		public bool TryCopyTo(Span<T> destination)
		{
			if ((uint)_length > (uint)destination.Length) return false;
			SpanHelpers.Copy(ref destination._reference, ref _reference, _length);
			return true;
		}

		public T[] ToArray()
		{
			if (_length == 0) return Array.Empty<T>();

			T[] array = new T[_length];
			SpanHelpers.Copy(ref array[0], ref _reference, _length);
			return array;
		}

		public static bool operator ==(ReadOnlySpan<T> left, ReadOnlySpan<T> right) => left._length == right._length && Unsafe.AreSame(ref left._reference, ref right._reference);
		public static bool operator !=(ReadOnlySpan<T> left, ReadOnlySpan<T> right) => !(left == right);

		public static implicit operator ReadOnlySpan<T>(T[]? array) => new ReadOnlySpan<T>(array);
		public static implicit operator ReadOnlySpan<T>(ArraySegment<T> segment) => new ReadOnlySpan<T>(segment.Array, segment.Offset, segment.Count);

		/// <summary>
		/// The text of a span of characters. Deviation from .NET: for every other element type the result is
		/// "System.ReadOnlySpan&lt;T&gt;[length]" with a literal T, because the names of types are not known at run time.
		/// </summary>
		public override string ToString()
		{
			if (typeof(T) == typeof(char))
			{
				fixed (T* chars = &_reference) return new string((char*)chars, 0, _length);
			}
			return "System.ReadOnlySpan<T>[" + _length.ToString() + "]";
		}

#pragma warning disable CS0809 // obsolete member overrides a member that is not obsolete
		[Obsolete("Equals() on ReadOnlySpan will always throw an exception. Use the equality operator instead.")]
		public override bool Equals(object? obj) => throw new NotSupportedException("Equals() on Span and ReadOnlySpan is not supported. Use operator== instead.");

		[Obsolete("GetHashCode() on ReadOnlySpan will always throw an exception.")]
		public override int GetHashCode() => throw new NotSupportedException("GetHashCode() on Span and ReadOnlySpan is not supported.");
#pragma warning restore CS0809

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
				int index = _index + 1;
				if (index < _span.Length)
				{
					_index = index;
					return true;
				}
				return false;
			}

			public ref readonly T Current => ref _span[_index];
		}
	}

	internal static unsafe class SpanHelpers
	{
		/// <summary>Copies elements between two runs of memory that may overlap.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static void Copy<T>(ref T destination, ref T source, int count)
		{
			fixed (T* to = &destination)
			fixed (T* from = &source)
			{
				RuntimeNative.MemoryCopy(to, from, (nuint)count * (nuint)sizeof(T));
			}
		}

		[NativeExtern(NativeTarget.C, "memcmp", Header = "<string.h>")]
		private static extern int MemoryCompare(void* left, void* right, nuint byteCount);

		/// <summary>
		/// Values of the type are equal exactly when their bytes are: the integer types, char and bool.
		/// A constant in every instantiation of the calling code.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static bool IsBitwiseEquatable<T>()
		{
			if (typeof(T) == typeof(byte)) return true;
			if (typeof(T) == typeof(sbyte)) return true;
			if (typeof(T) == typeof(bool)) return true;
			if (typeof(T) == typeof(char)) return true;
			if (typeof(T) == typeof(short)) return true;
			if (typeof(T) == typeof(ushort)) return true;
			if (typeof(T) == typeof(int)) return true;
			if (typeof(T) == typeof(uint)) return true;
			if (typeof(T) == typeof(long)) return true;
			if (typeof(T) == typeof(ulong)) return true;
			if (typeof(T) == typeof(nint)) return true;
			if (typeof(T) == typeof(nuint)) return true;
			return false;
		}

		// The comparisons below follow .NET: elements are compared with IEquatable<T>.Equals, null only equals null.

		internal static bool SequenceEqual<T>(ref T first, ref T second, int length) where T : IEquatable<T>?
		{
			if (length == 0 || Unsafe.AreSame(ref first, ref second)) return true;

			if (IsBitwiseEquatable<T>())
			{
				fixed (T* left = &first)
				fixed (T* right = &second)
				{
					return MemoryCompare(left, right, (nuint)length * (nuint)sizeof(T)) == 0;
				}
			}

			for (int i = 0; i != length; ++i)
			{
				T left = Unsafe.Add(ref first, i);
				T right = Unsafe.Add(ref second, i);
				if (left == null ? right != null : !left.Equals(right)) return false;
			}
			return true;
		}

		internal static int IndexOf<T>(ref T searchSpace, int length, T value) where T : IEquatable<T>?
		{
			if (value == null)
			{
				for (int i = 0; i != length; ++i)
				{
					if (Unsafe.Add(ref searchSpace, i) == null) return i;
				}
			}
			else
			{
				for (int i = 0; i != length; ++i)
				{
					if (value.Equals(Unsafe.Add(ref searchSpace, i))) return i;
				}
			}
			return -1;
		}

		internal static int LastIndexOf<T>(ref T searchSpace, int length, T value) where T : IEquatable<T>?
		{
			if (value == null)
			{
				for (int i = length - 1; i >= 0; --i)
				{
					if (Unsafe.Add(ref searchSpace, i) == null) return i;
				}
			}
			else
			{
				for (int i = length - 1; i >= 0; --i)
				{
					if (value.Equals(Unsafe.Add(ref searchSpace, i))) return i;
				}
			}
			return -1;
		}

		/// <summary>Index of the first place where all of value follows, or -1.</summary>
		internal static int IndexOf<T>(ref T searchSpace, int length, ref T value, int valueLength) where T : IEquatable<T>?
		{
			if (valueLength == 0) return 0;

			for (int i = 0; i <= length - valueLength; ++i)
			{
				if (SequenceEqual(ref Unsafe.Add(ref searchSpace, i), ref value, valueLength)) return i;
			}
			return -1;
		}

		/// <summary>Index of the last place where all of value follows, or -1.</summary>
		internal static int LastIndexOf<T>(ref T searchSpace, int length, ref T value, int valueLength) where T : IEquatable<T>?
		{
			if (valueLength == 0) return length;

			for (int i = length - valueLength; i >= 0; --i)
			{
				if (SequenceEqual(ref Unsafe.Add(ref searchSpace, i), ref value, valueLength)) return i;
			}
			return -1;
		}

		internal static int IndexOfAny<T>(ref T searchSpace, int length, ref T values, int valuesLength) where T : IEquatable<T>?
		{
			for (int i = 0; i != length; ++i)
			{
				if (IndexOf(ref values, valuesLength, Unsafe.Add(ref searchSpace, i)) >= 0) return i;
			}
			return -1;
		}

		internal static int LastIndexOfAny<T>(ref T searchSpace, int length, ref T values, int valuesLength) where T : IEquatable<T>?
		{
			for (int i = length - 1; i >= 0; --i)
			{
				if (IndexOf(ref values, valuesLength, Unsafe.Add(ref searchSpace, i)) >= 0) return i;
			}
			return -1;
		}

		internal static bool ElementEquals<T>(T left, T right) where T : IEquatable<T>?
		{
			return left == null ? right == null : left.Equals(right);
		}

		internal static int SequenceCompareTo<T>(ref T first, int firstLength, ref T second, int secondLength) where T : IComparable<T>?
		{
			int length = firstLength < secondLength ? firstLength : secondLength;
			for (int i = 0; i != length; ++i)
			{
				T left = Unsafe.Add(ref first, i);
				T right = Unsafe.Add(ref second, i);
				int result = left == null ? (right == null ? 0 : -1) : left.CompareTo(right);
				if (result != 0) return result;
			}
			return firstLength < secondLength ? -1 : (firstLength > secondLength ? 1 : 0);
		}

		internal static void Reverse<T>(ref T first, int length)
		{
			for (int low = 0, high = length - 1; low < high; ++low, --high)
			{
				T value = Unsafe.Add(ref first, low);
				Unsafe.Add(ref first, low) = Unsafe.Add(ref first, high);
				Unsafe.Add(ref first, high) = value;
			}
		}

		internal static int BinarySearch<T, TComparable>(ref T first, int length, TComparable comparable) where TComparable : IComparable<T>
		{
			if (comparable == null) throw new ArgumentNullException("comparable");

			int low = 0;
			int high = length - 1;
			while (low <= high)
			{
				int middle = (int)(((uint)high + (uint)low) >> 1);
				int order = comparable.CompareTo(Unsafe.Add(ref first, middle));
				if (order == 0) return middle;
				if (order > 0) low = middle + 1;
				else high = middle - 1;
			}
			return ~low;
		}

		// ---- sorting ----

		/// <summary>
		/// The order of two values without a comparison supplied by the caller: the numeric order of the
		/// primitive types, IComparable&lt;T&gt; for everything else (there is no Comparer&lt;T&gt; yet). Null comes first.
		/// </summary>
		private static int CompareDefault<T>(T left, T right)
		{
			if (typeof(T) == typeof(int)) { int a = (int)(object)left!; int b = (int)(object)right!; return a < b ? -1 : (a > b ? 1 : 0); }
			if (typeof(T) == typeof(uint)) { uint a = (uint)(object)left!; uint b = (uint)(object)right!; return a < b ? -1 : (a > b ? 1 : 0); }
			if (typeof(T) == typeof(long)) { long a = (long)(object)left!; long b = (long)(object)right!; return a < b ? -1 : (a > b ? 1 : 0); }
			if (typeof(T) == typeof(ulong)) { ulong a = (ulong)(object)left!; ulong b = (ulong)(object)right!; return a < b ? -1 : (a > b ? 1 : 0); }
			if (typeof(T) == typeof(short)) { short a = (short)(object)left!; short b = (short)(object)right!; return a - b; }
			if (typeof(T) == typeof(ushort)) { ushort a = (ushort)(object)left!; ushort b = (ushort)(object)right!; return a - b; }
			if (typeof(T) == typeof(sbyte)) { sbyte a = (sbyte)(object)left!; sbyte b = (sbyte)(object)right!; return a - b; }
			if (typeof(T) == typeof(byte)) { byte a = (byte)(object)left!; byte b = (byte)(object)right!; return a - b; }
			if (typeof(T) == typeof(char)) { char a = (char)(object)left!; char b = (char)(object)right!; return a - b; }

			// like .NET, NaN is smaller than every other value and equal to itself
			if (typeof(T) == typeof(float))
			{
				float a = (float)(object)left!;
				float b = (float)(object)right!;
				if (a < b) return -1;
				if (a > b) return 1;
				if (a == b) return 0;
				return float.IsNaN(a) ? (float.IsNaN(b) ? 0 : -1) : 1;
			}
			if (typeof(T) == typeof(double))
			{
				double a = (double)(object)left!;
				double b = (double)(object)right!;
				if (a < b) return -1;
				if (a > b) return 1;
				if (a == b) return 0;
				return double.IsNaN(a) ? (double.IsNaN(b) ? 0 : -1) : 1;
			}

			if (left == null) return right == null ? 0 : -1;
			if (right == null) return 1;
			if (left is IComparable<T> comparable) return comparable.CompareTo(right);
			throw new InvalidOperationException("Failed to compare two elements in the array.");
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static int Compare<T>(T left, T right, Comparison<T>? comparison)
		{
			return comparison != null ? comparison(left, right) : CompareDefault(left, right);
		}

		/// <summary>
		/// Sorts in place: an insertion sort for short runs, a heap sort for everything else, which needs no
		/// extra memory and no recursion. Like the sort of .NET it is not stable; elements that compare as equal
		/// may end up in another order than they do there.
		/// </summary>
		internal static void Sort<T>(ref T first, int length, Comparison<T>? comparison)
		{
			if (length < 2) return;

			if (length <= 16)
			{
				for (int i = 1; i != length; ++i)
				{
					T value = Unsafe.Add(ref first, i);
					int position = i;
					while (position != 0 && Compare(Unsafe.Add(ref first, position - 1), value, comparison) > 0)
					{
						Unsafe.Add(ref first, position) = Unsafe.Add(ref first, position - 1);
						--position;
					}
					Unsafe.Add(ref first, position) = value;
				}
				return;
			}

			for (int root = length / 2 - 1; root >= 0; --root) SiftDown(ref first, root, length, comparison);
			for (int end = length - 1; end > 0; --end)
			{
				T largest = first;
				first = Unsafe.Add(ref first, end);
				Unsafe.Add(ref first, end) = largest;
				SiftDown(ref first, 0, end, comparison);
			}
		}

		private static void SiftDown<T>(ref T first, int root, int length, Comparison<T>? comparison)
		{
			T value = Unsafe.Add(ref first, root);
			while (true)
			{
				int child = root * 2 + 1;
				if (child >= length) break;
				if (child + 1 < length && Compare(Unsafe.Add(ref first, child), Unsafe.Add(ref first, child + 1), comparison) < 0) ++child;
				if (Compare(value, Unsafe.Add(ref first, child), comparison) >= 0) break;

				Unsafe.Add(ref first, root) = Unsafe.Add(ref first, child);
				root = child;
			}
			Unsafe.Add(ref first, root) = value;
		}
	}

	/// <summary>
	/// Creates spans over arrays and strings, and searches, compares and sorts spans.
	///
	/// Deviations from .NET: the overloads that take an Index, a Range, an ArraySegment, a Memory or an
	/// IComparer do not exist, the ones with a StringComparison compare like the methods of String do (the
	/// culture is ignored), and nothing is vectorized.
	/// </summary>
	public static partial class MemoryExtensions
	{
		// ---- spans over arrays and strings ----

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

		public static ReadOnlySpan<char> AsSpan(this string? text)
		{
			if (text == null || text.Length == 0) return default;
			return new ReadOnlySpan<char>(ref text.GetRawStringData(), text.Length);
		}

		public static ReadOnlySpan<char> AsSpan(this string? text, int start)
		{
			if (text == null)
			{
				if (start != 0) throw new ArgumentOutOfRangeException("start");
				return default;
			}
			if ((uint)start > (uint)text.Length) throw new ArgumentOutOfRangeException("start");
			return new ReadOnlySpan<char>(ref Unsafe.Add(ref text.GetRawStringData(), start), text.Length - start);
		}

		public static ReadOnlySpan<char> AsSpan(this string? text, int start, int length)
		{
			if (text == null)
			{
				if (start != 0 || length != 0) throw new ArgumentOutOfRangeException("start");
				return default;
			}
			if ((ulong)(uint)start + (ulong)(uint)length > (ulong)(uint)text.Length) throw new ArgumentOutOfRangeException("start");
			return new ReadOnlySpan<char>(ref Unsafe.Add(ref text.GetRawStringData(), start), length);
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
			return new ReadOnlySpan<char>(ref Unsafe.Add(ref text.GetRawStringData(), start), text.Length - start);
		}

		public static ReadOnlySpan<char> AsSpan(this string? text, Range range)
		{
			if (text == null)
			{
				if (!range.Start.Equals(Index.Start) || !range.End.Equals(Index.Start)) throw new ArgumentNullException("text");
				return default;
			}
			(int start, int length) = range.GetOffsetAndLength(text.Length);
			return new ReadOnlySpan<char>(ref Unsafe.Add(ref text.GetRawStringData(), start), length);
		}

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

		/// <summary>Copies the elements of the array to the start of a span.</summary>
		public static void CopyTo<T>(this T[]? source, Span<T> destination) => new ReadOnlySpan<T>(source).CopyTo(destination);

		// ---- comparing ----

		/// <summary>The elements of both spans are equal, compared with Equals.</summary>
		public static bool SequenceEqual<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other) where T : IEquatable<T>?
		{
			return span.Length == other.Length && SpanHelpers.SequenceEqual(ref span._reference, ref other._reference, span.Length);
		}

		public static bool SequenceEqual<T>(this Span<T> span, ReadOnlySpan<T> other) where T : IEquatable<T>?
		{
			return span.Length == other.Length && SpanHelpers.SequenceEqual(ref span._reference, ref other._reference, span.Length);
		}

		/// <summary>The order of two spans: of their first different elements, or of their lengths when one starts with the other.</summary>
		public static int SequenceCompareTo<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other) where T : IComparable<T>?
		{
			return SpanHelpers.SequenceCompareTo(ref span._reference, span.Length, ref other._reference, other.Length);
		}

		public static int SequenceCompareTo<T>(this Span<T> span, ReadOnlySpan<T> other) where T : IComparable<T>?
		{
			return SpanHelpers.SequenceCompareTo(ref span._reference, span.Length, ref other._reference, other.Length);
		}

		public static bool StartsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return value.Length <= span.Length && SpanHelpers.SequenceEqual(ref span._reference, ref value._reference, value.Length);
		}

		public static bool StartsWith<T>(this Span<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return value.Length <= span.Length && SpanHelpers.SequenceEqual(ref span._reference, ref value._reference, value.Length);
		}

		public static bool EndsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return value.Length <= span.Length
				&& SpanHelpers.SequenceEqual(ref Unsafe.Add(ref span._reference, span.Length - value.Length), ref value._reference, value.Length);
		}

		public static bool EndsWith<T>(this Span<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return value.Length <= span.Length
				&& SpanHelpers.SequenceEqual(ref Unsafe.Add(ref span._reference, span.Length - value.Length), ref value._reference, value.Length);
		}

		/// <summary>The elements of both spans are equal by the comparer, or by the default comparer of T when it is null.</summary>
		public static bool SequenceEqual<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other, IEqualityComparer<T>? comparer)
		{
			if (span.Length != other.Length) return false;
			comparer ??= EqualityComparer<T>.Default;
			for (int i = 0; i != span.Length; ++i)
			{
				if (!comparer.Equals(span[i], other[i])) return false;
			}
			return true;
		}

		public static bool SequenceEqual<T>(this Span<T> span, ReadOnlySpan<T> other, IEqualityComparer<T>? comparer) => SequenceEqual((ReadOnlySpan<T>)span, other, comparer);

		// ---- comparing text ----

		public static bool Equals(this ReadOnlySpan<char> span, ReadOnlySpan<char> other, StringComparison comparisonType) => string.SpanEquals(span, other, comparisonType);

		/// <summary>The order of two texts, like String.Compare.</summary>
		public static int CompareTo(this ReadOnlySpan<char> span, ReadOnlySpan<char> other, StringComparison comparisonType) => string.SpanCompare(span, other, comparisonType);

		public static bool StartsWith(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType)
		{
			return value.Length <= span.Length && string.SpanEquals(span.Slice(0, value.Length), value, comparisonType);
		}

		public static bool EndsWith(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType)
		{
			return value.Length <= span.Length && string.SpanEquals(span.Slice(span.Length - value.Length), value, comparisonType);
		}

		public static bool Contains(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) => string.SpanIndexOf(span, value, comparisonType) >= 0;

		/// <summary>Index of the first place where the text of value starts, or -1. An empty value is found at 0.</summary>
		public static int IndexOf(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) => string.SpanIndexOf(span, value, comparisonType);

		public static int LastIndexOf(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) => string.SpanLastIndexOf(span, value, comparisonType);

		// ---- searching ----

		/// <summary>Whether an element equals the value by the comparer, or by the default comparer of T when it is null.</summary>
		public static bool Contains<T>(this ReadOnlySpan<T> span, T value, IEqualityComparer<T>? comparer) => IndexOf(span, value, comparer) >= 0;

		public static int IndexOf<T>(this ReadOnlySpan<T> span, T value, IEqualityComparer<T>? comparer)
		{
			comparer ??= EqualityComparer<T>.Default;
			for (int i = 0; i != span.Length; ++i)
			{
				if (comparer.Equals(span[i], value)) return i;
			}
			return -1;
		}

		public static int LastIndexOf<T>(this ReadOnlySpan<T> span, T value, IEqualityComparer<T>? comparer)
		{
			comparer ??= EqualityComparer<T>.Default;
			for (int i = span.Length - 1; i >= 0; --i)
			{
				if (comparer.Equals(span[i], value)) return i;
			}
			return -1;
		}

		public static bool Contains<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>?
		{
			return SpanHelpers.IndexOf(ref span._reference, span.Length, value) >= 0;
		}

		public static bool Contains<T>(this Span<T> span, T value) where T : IEquatable<T>?
		{
			return SpanHelpers.IndexOf(ref span._reference, span.Length, value) >= 0;
		}

		public static int IndexOf<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>?
		{
			return SpanHelpers.IndexOf(ref span._reference, span.Length, value);
		}

		public static int IndexOf<T>(this Span<T> span, T value) where T : IEquatable<T>?
		{
			return SpanHelpers.IndexOf(ref span._reference, span.Length, value);
		}

		/// <summary>Index of the first place where all elements of value follow, or -1. An empty value is found at 0.</summary>
		public static int IndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return SpanHelpers.IndexOf(ref span._reference, span.Length, ref value._reference, value.Length);
		}

		public static int IndexOf<T>(this Span<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return SpanHelpers.IndexOf(ref span._reference, span.Length, ref value._reference, value.Length);
		}

		public static int LastIndexOf<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>?
		{
			return SpanHelpers.LastIndexOf(ref span._reference, span.Length, value);
		}

		public static int LastIndexOf<T>(this Span<T> span, T value) where T : IEquatable<T>?
		{
			return SpanHelpers.LastIndexOf(ref span._reference, span.Length, value);
		}

		/// <summary>Index of the last place where all elements of value follow, or -1. An empty value is found at the end.</summary>
		public static int LastIndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return SpanHelpers.LastIndexOf(ref span._reference, span.Length, ref value._reference, value.Length);
		}

		public static int LastIndexOf<T>(this Span<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			return SpanHelpers.LastIndexOf(ref span._reference, span.Length, ref value._reference, value.Length);
		}

		public static int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				T element = span[i];
				if (SpanHelpers.ElementEquals(element, value0) || SpanHelpers.ElementEquals(element, value1)) return i;
			}
			return -1;
		}

		public static int IndexOfAny<T>(this Span<T> span, T value0, T value1) where T : IEquatable<T>?
		{
			return IndexOfAny((ReadOnlySpan<T>)span, value0, value1);
		}

		public static int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				T element = span[i];
				if (SpanHelpers.ElementEquals(element, value0) || SpanHelpers.ElementEquals(element, value1) || SpanHelpers.ElementEquals(element, value2)) return i;
			}
			return -1;
		}

		public static int IndexOfAny<T>(this Span<T> span, T value0, T value1, T value2) where T : IEquatable<T>?
		{
			return IndexOfAny((ReadOnlySpan<T>)span, value0, value1, value2);
		}

		/// <summary>Index of the first element that is equal to one of the values, or -1.</summary>
		public static int IndexOfAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values) where T : IEquatable<T>?
		{
			return SpanHelpers.IndexOfAny(ref span._reference, span.Length, ref values._reference, values.Length);
		}

		public static int IndexOfAny<T>(this Span<T> span, ReadOnlySpan<T> values) where T : IEquatable<T>?
		{
			return SpanHelpers.IndexOfAny(ref span._reference, span.Length, ref values._reference, values.Length);
		}

		public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1) where T : IEquatable<T>?
		{
			for (int i = span.Length - 1; i >= 0; --i)
			{
				T element = span[i];
				if (SpanHelpers.ElementEquals(element, value0) || SpanHelpers.ElementEquals(element, value1)) return i;
			}
			return -1;
		}

		public static int LastIndexOfAny<T>(this Span<T> span, T value0, T value1) where T : IEquatable<T>?
		{
			return LastIndexOfAny((ReadOnlySpan<T>)span, value0, value1);
		}

		public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2) where T : IEquatable<T>?
		{
			for (int i = span.Length - 1; i >= 0; --i)
			{
				T element = span[i];
				if (SpanHelpers.ElementEquals(element, value0) || SpanHelpers.ElementEquals(element, value1) || SpanHelpers.ElementEquals(element, value2)) return i;
			}
			return -1;
		}

		public static int LastIndexOfAny<T>(this Span<T> span, T value0, T value1, T value2) where T : IEquatable<T>?
		{
			return LastIndexOfAny((ReadOnlySpan<T>)span, value0, value1, value2);
		}

		/// <summary>Index of the last element that is equal to one of the values, or -1.</summary>
		public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values) where T : IEquatable<T>?
		{
			return SpanHelpers.LastIndexOfAny(ref span._reference, span.Length, ref values._reference, values.Length);
		}

		public static int LastIndexOfAny<T>(this Span<T> span, ReadOnlySpan<T> values) where T : IEquatable<T>?
		{
			return SpanHelpers.LastIndexOfAny(ref span._reference, span.Length, ref values._reference, values.Length);
		}

		/// <summary>Index of the first element that is not equal to the value, or -1.</summary>
		public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				if (!SpanHelpers.ElementEquals(span[i], value)) return i;
			}
			return -1;
		}

		public static int IndexOfAnyExcept<T>(this Span<T> span, T value) where T : IEquatable<T>?
		{
			return IndexOfAnyExcept((ReadOnlySpan<T>)span, value);
		}

		/// <summary>The number of elements that are equal to the value.</summary>
		public static int Count<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>?
		{
			int count = 0;
			for (int i = 0; i != span.Length; ++i)
			{
				if (SpanHelpers.ElementEquals(span[i], value)) ++count;
			}
			return count;
		}

		public static int Count<T>(this Span<T> span, T value) where T : IEquatable<T>?
		{
			return Count((ReadOnlySpan<T>)span, value);
		}

		/// <summary>Replaces every element that is equal to oldValue with newValue.</summary>
		public static void Replace<T>(this Span<T> span, T oldValue, T newValue) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				if (SpanHelpers.ElementEquals(span[i], oldValue)) span[i] = newValue;
			}
		}

		/// <summary>
		/// Searches a sorted span. Returns the index of an element the value compares equal to, or the complement
		/// (~) of the index of the first element that is larger (of the length when there is none).
		/// </summary>
		public static int BinarySearch<T>(this ReadOnlySpan<T> span, IComparable<T> comparable)
		{
			return SpanHelpers.BinarySearch(ref span._reference, span.Length, comparable);
		}

		public static int BinarySearch<T>(this Span<T> span, IComparable<T> comparable)
		{
			return SpanHelpers.BinarySearch(ref span._reference, span.Length, comparable);
		}

		public static int BinarySearch<T, TComparable>(this ReadOnlySpan<T> span, TComparable comparable) where TComparable : IComparable<T>
		{
			return SpanHelpers.BinarySearch(ref span._reference, span.Length, comparable);
		}

		public static int BinarySearch<T, TComparable>(this Span<T> span, TComparable comparable) where TComparable : IComparable<T>
		{
			return SpanHelpers.BinarySearch(ref span._reference, span.Length, comparable);
		}

		// ---- changing the order ----

		public static void Reverse<T>(this Span<T> span) => SpanHelpers.Reverse(ref span._reference, span.Length);

		/// <summary>
		/// Sorts the elements: primitive values by their numeric order, everything else with IComparable&lt;T&gt;.
		/// Deviation from .NET: elements that implement only the non generic IComparable cannot be sorted (that
		/// interface and Comparer&lt;T&gt; do not exist yet), and elements that compare as equal may end up in
		/// another order than in .NET (neither sort is stable).
		/// </summary>
		public static void Sort<T>(this Span<T> span) => SpanHelpers.Sort(ref span._reference, span.Length, null);

		public static void Sort<T>(this Span<T> span, Comparison<T> comparison)
		{
			if (comparison == null) throw new ArgumentNullException("comparison");
			SpanHelpers.Sort(ref span._reference, span.Length, comparison);
		}

		/// <summary>Sorts the elements in the order of the comparer; with null in the order <see cref="Sort{T}(Span{T})"/> uses.</summary>
		public static void Sort<T, TComparer>(this Span<T> span, TComparer comparer) where TComparer : IComparer<T>?
		{
			if (span.Length < 2) return;
			if (comparer == null) SpanHelpers.Sort(ref span._reference, span.Length, null);
			else SpanHelpers.Sort(ref span._reference, span.Length, new Comparison<T>(comparer.Compare));
		}

		/// <summary>Searches a span that is sorted in the order of the comparer; see <see cref="BinarySearch{T}(ReadOnlySpan{T}, IComparable{T})"/> for the result.</summary>
		public static int BinarySearch<T, TComparer>(this ReadOnlySpan<T> span, T value, TComparer comparer) where TComparer : IComparer<T>
		{
			if (comparer == null) throw new ArgumentNullException("comparer");

			int low = 0;
			int high = span.Length - 1;
			while (low <= high)
			{
				int middle = (int)(((uint)high + (uint)low) >> 1);
				int order = comparer.Compare(value, span[middle]);
				if (order == 0) return middle;
				if (order > 0) low = middle + 1;
				else high = middle - 1;
			}
			return ~low;
		}

		public static int BinarySearch<T, TComparer>(this Span<T> span, T value, TComparer comparer) where TComparer : IComparer<T>
		{
			return BinarySearch((ReadOnlySpan<T>)span, value, comparer);
		}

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
