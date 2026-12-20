using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace System
{
	/// <summary>
	/// A part of an array that, unlike a <see cref="Span{T}"/>, can be kept in fields and across awaits.
	///
	/// The memory is a part of an array, or of what a <see cref="MemoryManager{T}"/> manages, which may be
	/// memory outside of the garbage collector.
	/// </summary>
	public readonly struct Memory<T> : IEquatable<Memory<T>>
	{
		// a T[] or a MemoryManager<T>
		private readonly object? _object;
		private readonly int _start;
		private readonly int _length;

		public Memory(T[]? array)
		{
			_object = array;
			_start = 0;
			_length = array != null ? array.Length : 0;
		}

		public Memory(T[]? array, int start, int length)
		{
			if (array == null)
			{
				if (start != 0 || length != 0) throw new ArgumentOutOfRangeException("start");
				this = default;
				return;
			}
			if ((uint)start > (uint)array.Length || (uint)length > (uint)(array.Length - start)) throw new ArgumentOutOfRangeException("start");

			_object = array;
			_start = start;
			_length = length;
		}

		/// <summary>The first elements of what a manager manages.</summary>
		internal Memory(MemoryManager<T> manager, int length)
		{
			if (length < 0) throw new ArgumentOutOfRangeException("length");

			_object = manager;
			_start = 0;
			_length = length;
		}

		/// <summary>A part of what a manager manages. Whether the part is inside of it shows when the memory is used, like in .NET.</summary>
		internal Memory(MemoryManager<T> manager, int start, int length)
		{
			if (length < 0 || start < 0) throw new ArgumentOutOfRangeException(length < 0 ? "length" : "start");

			_object = manager;
			_start = start;
			_length = length;
		}

		private Memory(object? arrayOrManager, int start, int length)
		{
			_object = arrayOrManager;
			_start = start;
			_length = length;
		}

		public static implicit operator Memory<T>(T[]? array) => new Memory<T>(array);
		public static implicit operator Memory<T>(ArraySegment<T> segment) => new Memory<T>(segment.Array, segment.Offset, segment.Count);
		public static implicit operator ReadOnlyMemory<T>(Memory<T> memory) => new ReadOnlyMemory<T>(memory._object, memory._start, memory._length);

		public static Memory<T> Empty => default;

		public int Length => _length;
		public bool IsEmpty => _length == 0;

		/// <summary>The array the memory is a part of, and where in it the memory starts. Null for empty memory and for memory of a manager.</summary>
		internal T[]? Array => _object as T[];
		internal int Start => _start;

		public Span<T> Span
		{
			get
			{
				object? value = _object;
				if (value == null) return default;
				if (value is T[] array) return new Span<T>(array, _start, _length);

				// the manager is asked every time, it may hand out other memory than before
				return ((MemoryManager<T>)value).GetSpan().Slice(_start, _length);
			}
		}

		public Memory<T> Slice(int start)
		{
			if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException("start");
			return new Memory<T>(_object, _start + start, _length - start);
		}

		public Memory<T> Slice(int start, int length)
		{
			if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException("start");
			return new Memory<T>(_object, _start + start, length);
		}

		/// <summary>
		/// The address of the memory, which stays where it is and alive until the handle is disposed.
		/// Memory of a manager is pinned by the manager.
		/// </summary>
		public unsafe MemoryHandle Pin() => ((ReadOnlyMemory<T>)this).Pin();

		public void CopyTo(Memory<T> destination) => Span.CopyTo(destination.Span);
		public bool TryCopyTo(Memory<T> destination) => Span.TryCopyTo(destination.Span);
		public T[] ToArray() => Span.ToArray();

		public bool Equals(Memory<T> other) => ReferenceEquals(_object, other._object) && _start == other._start && _length == other._length;
		public override bool Equals(object? obj) => obj is Memory<T> other && Equals(other);
		public override int GetHashCode() => _object == null ? 0 : _object.GetHashCode() ^ (_start * 31) ^ (_length * 961);

		/// <summary>Memory of characters is its text, like in .NET.</summary>
		public override string ToString()
		{
			if (_object is char[] chars) return new string(chars, _start, _length);
			if (_object is MemoryManager<T> && typeof(T) == typeof(char)) return ReadOnlyMemory<T>.ManagedText(Span);
			return "System.Memory<" + typeof(T).Name + ">[" + _length.ToString() + "]";
		}
	}

	/// <summary>
	/// A part of an array, of a string (as ReadOnlyMemory of char) or of what a <see cref="MemoryManager{T}"/>
	/// manages, that can be read but not changed.
	/// </summary>
	public readonly struct ReadOnlyMemory<T> : IEquatable<ReadOnlyMemory<T>>
	{
		// a T[], a MemoryManager<T>, or a string when T is char
		private readonly object? _object;
		private readonly int _start;
		private readonly int _length;

		public ReadOnlyMemory(T[]? array)
		{
			_object = array;
			_start = 0;
			_length = array != null ? array.Length : 0;
		}

		public ReadOnlyMemory(T[]? array, int start, int length)
		{
			if (array == null)
			{
				if (start != 0 || length != 0) throw new ArgumentOutOfRangeException("start");
				this = default;
				return;
			}
			if ((uint)start > (uint)array.Length || (uint)length > (uint)(array.Length - start)) throw new ArgumentOutOfRangeException("start");

			_object = array;
			_start = start;
			_length = length;
		}

		/// <summary>A part of an array or a string that is known to be inside of it, or a part of what a manager manages.</summary>
		internal ReadOnlyMemory(object? arrayStringOrManager, int start, int length)
		{
			_object = arrayStringOrManager;
			_start = start;
			_length = length;
		}

		public static implicit operator ReadOnlyMemory<T>(T[]? array) => new ReadOnlyMemory<T>(array);
		public static implicit operator ReadOnlyMemory<T>(ArraySegment<T> segment) => new ReadOnlyMemory<T>(segment.Array, segment.Offset, segment.Count);

		public static ReadOnlyMemory<T> Empty => default;

		public int Length => _length;
		public bool IsEmpty => _length == 0;

		/// <summary>The array the memory is a part of: null for empty memory and for memory of a string or a manager.</summary>
		internal T[]? Array => _object as T[];
		internal object? Object => _object;
		internal int Start => _start;

		public ReadOnlySpan<T> Span
		{
			get
			{
				object? value = _object;
				if (value == null) return default;
				if (value is T[] array) return new ReadOnlySpan<T>(array, _start, _length);
				if (value is MemoryManager<T> manager) return manager.GetSpan().Slice(_start, _length);

				// a string: T is char
				if (_length == 0) return default;
				ReadOnlySpan<char> chars = ((string)value).AsSpan(_start, _length);
				return new ReadOnlySpan<T>(ref Unsafe.As<char, T>(ref MemoryMarshal.GetReference(chars)), _length);
			}
		}

		public ReadOnlyMemory<T> Slice(int start)
		{
			if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException("start");
			return new ReadOnlyMemory<T>(_object, _start + start, _length - start);
		}

		public ReadOnlyMemory<T> Slice(int start, int length)
		{
			if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException("start");
			return new ReadOnlyMemory<T>(_object, _start + start, length);
		}

		/// <summary>
		/// The address of the memory, which stays where it is and alive until the handle is disposed.
		/// Memory of a manager is pinned by the manager.
		///
		/// Deviation from .NET: an array of any type of element can be pinned, see <see cref="GCHandle"/>.
		/// </summary>
		public unsafe MemoryHandle Pin()
		{
			object? value = _object;
			if (value == null) return default;
			if (value is MemoryManager<T> manager) return manager.Pin(_start);

			// an array or a string: the handle keeps it alive, and objects never move
			GCHandle handle = GCHandle.Alloc(value, GCHandleType.Pinned);
			return new MemoryHandle((byte*)handle.AddrOfPinnedObject() + (nint)_start * sizeof(T), handle);
		}

		public void CopyTo(Memory<T> destination) => Span.CopyTo(destination.Span);
		public bool TryCopyTo(Memory<T> destination) => Span.TryCopyTo(destination.Span);
		public T[] ToArray() => Span.ToArray();

		public bool Equals(ReadOnlyMemory<T> other) => ReferenceEquals(_object, other._object) && _start == other._start && _length == other._length;
		public override bool Equals(object? obj) => obj is ReadOnlyMemory<T> other && Equals(other);
		public override int GetHashCode() => _object == null ? 0 : _object.GetHashCode() ^ (_start * 31) ^ (_length * 961);

		/// <summary>Memory of characters is its text, like in .NET.</summary>
		public override string ToString()
		{
			if (_object is string text) return text.Substring(_start, _length);
			if (_object is char[] chars) return new string(chars, _start, _length);
			if (_object is MemoryManager<T> && typeof(T) == typeof(char)) return ManagedText(Span);
			return "System.ReadOnlyMemory<" + typeof(T).Name + ">[" + _length.ToString() + "]";
		}

		/// <summary>The text of characters of a manager; T is char.</summary>
		internal static string ManagedText(ReadOnlySpan<T> span)
		{
			return new string(MemoryMarshal.CreateReadOnlySpan(ref Unsafe.As<T, char>(ref MemoryMarshal.GetReference(span)), span.Length));
		}
	}

	/// <summary>
	/// A part of an array: the array, where the part starts and how many elements it has.
	///
	/// Deviation from .NET: of the collection interfaces only IEnumerable is implemented.
	/// </summary>
	public readonly struct ArraySegment<T> : IEnumerable<T>, IEquatable<ArraySegment<T>>
	{
		private readonly T[]? _array;
		private readonly int _offset;
		private readonly int _count;

		public ArraySegment(T[] array)
		{
			if (array == null) throw new ArgumentNullException("array");
			_array = array;
			_offset = 0;
			_count = array.Length;
		}

		public ArraySegment(T[] array, int offset, int count)
		{
			if (array == null) throw new ArgumentNullException("array");
			if ((uint)offset > (uint)array.Length || (uint)count > (uint)(array.Length - offset)) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			_array = array;
			_offset = offset;
			_count = count;
		}

		public static ArraySegment<T> Empty => new ArraySegment<T>(new T[0]);

		public static implicit operator ArraySegment<T>(T[]? array) => array != null ? new ArraySegment<T>(array) : default;

		public T[]? Array => _array;
		public int Offset => _offset;
		public int Count => _count;

		public T this[int index]
		{
			get
			{
				if ((uint)index >= (uint)_count) throw new ArgumentOutOfRangeException("index");
				return _array![_offset + index];
			}
			set
			{
				if ((uint)index >= (uint)_count) throw new ArgumentOutOfRangeException("index");
				_array![_offset + index] = value;
			}
		}

		private void ThrowIfDefault()
		{
			if (_array == null) throw new InvalidOperationException("The underlying array is null.");
		}

		public ArraySegment<T> Slice(int index)
		{
			ThrowIfDefault();
			if ((uint)index > (uint)_count) throw new ArgumentOutOfRangeException("index");
			return new ArraySegment<T>(_array!, _offset + index, _count - index);
		}

		public ArraySegment<T> Slice(int index, int count)
		{
			ThrowIfDefault();
			if ((uint)index > (uint)_count || (uint)count > (uint)(_count - index)) throw new ArgumentOutOfRangeException("index");
			return new ArraySegment<T>(_array!, _offset + index, count);
		}

		public void CopyTo(T[] destination) => CopyTo(destination, 0);

		public void CopyTo(T[] destination, int destinationIndex)
		{
			ThrowIfDefault();
			System.Array.Copy(_array!, _offset, destination, destinationIndex, _count);
		}

		public void CopyTo(ArraySegment<T> destination)
		{
			ThrowIfDefault();
			destination.ThrowIfDefault();
			if (_count > destination._count) throw new ArgumentException("Destination is too short.", "destination");
			System.Array.Copy(_array!, _offset, destination._array!, destination._offset, _count);
		}

		public T[] ToArray()
		{
			ThrowIfDefault();
			var array = new T[_count];
			System.Array.Copy(_array!, _offset, array, 0, _count);
			return array;
		}

		public bool Equals(ArraySegment<T> other) => ReferenceEquals(_array, other._array) && _offset == other._offset && _count == other._count;
		public override bool Equals(object? obj) => obj is ArraySegment<T> other && Equals(other);
		public override int GetHashCode() => _array == null ? 0 : _array.GetHashCode() ^ (_offset * 31) ^ (_count * 961);

		public static bool operator ==(ArraySegment<T> a, ArraySegment<T> b) => a.Equals(b);
		public static bool operator !=(ArraySegment<T> a, ArraySegment<T> b) => !a.Equals(b);

		public Enumerator GetEnumerator()
		{
			ThrowIfDefault();
			return new Enumerator(this);
		}

		IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		public struct Enumerator : IEnumerator<T>
		{
			private readonly T[]? _array;
			private readonly int _start;
			private readonly int _end;
			private int _current;

			internal Enumerator(ArraySegment<T> segment)
			{
				_array = segment._array;
				_start = segment._offset;
				_end = segment._offset + segment._count;
				_current = segment._offset - 1;
			}

			public bool MoveNext()
			{
				if (_current < _end)
				{
					++_current;
					return _current < _end;
				}
				return false;
			}

			public T Current
			{
				get
				{
					if (_current < _start || _current >= _end) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return _array![_current];
				}
			}

			object? IEnumerator.Current => Current;

			void IEnumerator.Reset() => _current = _start - 1;

			public void Dispose()
			{
			}
		}
	}

	public static partial class MemoryExtensions
	{
		public static Memory<T> AsMemory<T>(this T[]? array) => new Memory<T>(array);

		public static Memory<T> AsMemory<T>(this T[]? array, int start)
		{
			if (array == null)
			{
				if (start != 0) throw new ArgumentOutOfRangeException("start");
				return default;
			}
			if ((uint)start > (uint)array.Length) throw new ArgumentOutOfRangeException("start");
			return new Memory<T>(array, start, array.Length - start);
		}

		public static Memory<T> AsMemory<T>(this T[]? array, int start, int length) => new Memory<T>(array, start, length);

		public static Memory<T> AsMemory<T>(this ArraySegment<T> segment) => new Memory<T>(segment.Array, segment.Offset, segment.Count);

		public static Span<T> AsSpan<T>(this ArraySegment<T> segment) => new Span<T>(segment.Array, segment.Offset, segment.Count);

		/// <summary>The characters of a string as memory.</summary>
		public static ReadOnlyMemory<char> AsMemory(this string? text)
		{
			return text == null ? default : new ReadOnlyMemory<char>((object)text, 0, text.Length);
		}

		public static ReadOnlyMemory<char> AsMemory(this string? text, int start)
		{
			if (text == null)
			{
				if (start != 0) throw new ArgumentOutOfRangeException("start");
				return default;
			}
			if ((uint)start > (uint)text.Length) throw new ArgumentOutOfRangeException("start");
			return new ReadOnlyMemory<char>((object)text, start, text.Length - start);
		}

		public static ReadOnlyMemory<char> AsMemory(this string? text, int start, int length)
		{
			if (text == null)
			{
				if (start != 0 || length != 0) throw new ArgumentOutOfRangeException("start");
				return default;
			}
			if ((uint)start > (uint)text.Length || (uint)length > (uint)(text.Length - start)) throw new ArgumentOutOfRangeException("start");
			return new ReadOnlyMemory<char>((object)text, start, length);
		}

		public static ReadOnlyMemory<char> AsMemory(this string? text, Index startIndex)
		{
			if (text == null)
			{
				if (!startIndex.Equals(Index.Start)) throw new ArgumentNullException("text");
				return default;
			}
			int start = startIndex.GetOffset(text.Length);
			if ((uint)start > (uint)text.Length) throw new ArgumentOutOfRangeException("startIndex");
			return new ReadOnlyMemory<char>((object)text, start, text.Length - start);
		}

		public static ReadOnlyMemory<char> AsMemory(this string? text, Range range)
		{
			if (text == null)
			{
				if (!range.Start.Equals(Index.Start) || !range.End.Equals(Index.Start)) throw new ArgumentNullException("text");
				return default;
			}
			(int start, int length) = range.GetOffsetAndLength(text.Length);
			return new ReadOnlyMemory<char>((object)text, start, length);
		}

		public static Memory<T> AsMemory<T>(this T[]? array, Index startIndex)
		{
			if (array == null)
			{
				if (!startIndex.Equals(Index.Start)) throw new ArgumentNullException("array");
				return default;
			}
			int start = startIndex.GetOffset(array.Length);
			if ((uint)start > (uint)array.Length) throw new ArgumentOutOfRangeException("startIndex");
			return new Memory<T>(array, start, array.Length - start);
		}

		public static Memory<T> AsMemory<T>(this T[]? array, Range range)
		{
			if (array == null)
			{
				if (!range.Start.Equals(Index.Start) || !range.End.Equals(Index.Start)) throw new ArgumentNullException("array");
				return default;
			}
			(int start, int length) = range.GetOffsetAndLength(array.Length);
			return new Memory<T>(array, start, length);
		}
	}
}

namespace System.Runtime.InteropServices
{
	public static partial class MemoryMarshal
	{
		/// <summary>
		/// The array the memory is a part of; empty memory is a part of an empty array. False for memory of a
		/// string, and for memory of a manager unless the manager says that it manages an array.
		/// </summary>
		public static bool TryGetArray<T>(ReadOnlyMemory<T> memory, out ArraySegment<T> segment)
		{
			T[]? array = memory.Array;
			if (array != null)
			{
				segment = new ArraySegment<T>(array, memory.Start, memory.Length);
				return true;
			}
			if (memory.Object is MemoryManager<T> manager)
			{
				if (manager.TryGetArray(out ArraySegment<T> managed))
				{
					segment = new ArraySegment<T>(managed.Array!, managed.Offset + memory.Start, memory.Length);
					return true;
				}
				segment = default;
				return false;
			}
			if (memory.Length == 0)
			{
				segment = ArraySegment<T>.Empty;
				return true;
			}
			segment = default;
			return false;
		}

		/// <summary>The string the memory is a part of, and which part. False for memory of an array.</summary>
		public static bool TryGetString(ReadOnlyMemory<char> memory, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? text, out int start, out int length)
		{
			if (memory.Object is string value)
			{
				text = value;
				start = memory.Start;
				length = memory.Length;
				return true;
			}
			text = null;
			start = 0;
			length = 0;
			return false;
		}

		/// <summary>The manager of the memory. False for memory of an array or a string, and for a manager of another type.</summary>
		public static bool TryGetMemoryManager<T, TManager>(ReadOnlyMemory<T> memory, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out TManager? manager)
			where TManager : MemoryManager<T>
		{
			manager = memory.Object as TManager;
			return manager != null;
		}

		/// <summary>The manager of the memory, and which part of what it manages the memory is.</summary>
		public static bool TryGetMemoryManager<T, TManager>(ReadOnlyMemory<T> memory, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out TManager? manager, out int start, out int length)
			where TManager : MemoryManager<T>
		{
			manager = memory.Object as TManager;
			if (manager != null)
			{
				start = memory.Start;
				length = memory.Length;
				return true;
			}
			start = 0;
			length = 0;
			return false;
		}
	}
}
