using System.Runtime.CompilerServices;
using IL2X.Runtime;

#pragma warning disable CS8500 // pointers to managed types: objects never move, so elements can be addressed like native memory

namespace System
{
	/// <summary>
	/// A view of a run of elements in an array or in native memory. Spans only live on the stack.
	///
	/// Deviation from .NET: the element type of an array is not checked when a span is created over it
	/// (IL2X has no array covariance, so an array always has exactly its static element type).
	/// </summary>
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
		public ref T GetPinnableReference() => ref _reference;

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
		public static implicit operator ReadOnlySpan<T>(Span<T> span) => new ReadOnlySpan<T>(ref span._reference, span._length);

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
		public ref readonly T GetPinnableReference() => ref _reference;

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
	}

	/// <summary>Creates spans over arrays and strings.</summary>
	public static class MemoryExtensions
	{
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

		/// <summary>The elements of both spans are equal, compared with Equals.</summary>
		public static bool SequenceEqual<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other) where T : IEquatable<T>?
		{
			if (span.Length != other.Length) return false;
			for (int i = 0; i != span.Length; ++i)
			{
				T left = span[i];
				T right = other[i];
				if (left == null ? right != null : !left.Equals(right)) return false;
			}
			return true;
		}

		public static bool SequenceEqual<T>(this Span<T> span, ReadOnlySpan<T> other) where T : IEquatable<T>? => SequenceEqual((ReadOnlySpan<T>)span, other);
	}
}
