namespace System.Collections.Generic
{
	/// <summary>
	/// A last in, first out collection in an array that grows as needed (4, then doubling, like in .NET).
	/// Enumeration starts with the element pushed last.
	/// </summary>
	public class Stack<T> : IEnumerable<T>, ICollection, IReadOnlyCollection<T>
	{
		private const int DefaultCapacity = 4;

		private T[] _array;
		private int _size;
		private int _version;

		public Stack()
		{
			_array = Array.Empty<T>();
		}

		public Stack(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
			_array = new T[capacity];
		}

		/// <summary>A stack with the elements of the collection pushed in its order: the last one is on top.</summary>
		public Stack(IEnumerable<T> collection)
		{
			if (collection == null) throw new ArgumentNullException("collection");
			_array = EnumerableHelpers.ToArray(collection, out _size);
		}

		public int Count => _size;

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => this;

		public void Clear()
		{
			Array.Clear(_array, 0, _size);
			_size = 0;
			++_version;
		}

		public bool Contains(T item)
		{
			return _size != 0 && Array.LastIndexOf(_array, item, _size - 1) != -1;
		}

		/// <summary>Copies the elements in the order they would be popped.</summary>
		public void CopyTo(T[] array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (arrayIndex < 0 || arrayIndex > array.Length) throw new ArgumentOutOfRangeException("arrayIndex");
			if (array.Length - arrayIndex < _size) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			int sourceIndex = 0;
			int destinationIndex = arrayIndex + _size;
			while (sourceIndex < _size) array[--destinationIndex] = _array[sourceIndex++];
		}

		void ICollection.CopyTo(Array array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array is T[] items)
			{
				CopyTo(items, arrayIndex);
				return;
			}

			// Deviation from .NET: only arrays with exactly the element type of the stack are accepted (see Array.Copy)
			throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
		}

		/// <summary>The element on top, which stays there.</summary>
		public T Peek()
		{
			int size = _size - 1;
			T[] array = _array;
			if ((uint)size >= (uint)array.Length) throw EmptyStack();
			return array[size];
		}

		public bool TryPeek(out T result)
		{
			int size = _size - 1;
			T[] array = _array;
			if ((uint)size >= (uint)array.Length)
			{
				result = default!;
				return false;
			}

			result = array[size];
			return true;
		}

		/// <summary>Removes the element on top and returns it.</summary>
		public T Pop()
		{
			int size = _size - 1;
			T[] array = _array;
			if ((uint)size >= (uint)array.Length) throw EmptyStack();

			++_version;
			_size = size;
			T item = array[size];
			array[size] = default!;
			return item;
		}

		public bool TryPop(out T result)
		{
			int size = _size - 1;
			T[] array = _array;
			if ((uint)size >= (uint)array.Length)
			{
				result = default!;
				return false;
			}

			++_version;
			_size = size;
			result = array[size];
			array[size] = default!;
			return true;
		}

		public void Push(T item)
		{
			if (_size == _array.Length) Grow(_size + 1);
			_array[_size] = item;
			++_version;
			++_size;
		}

		/// <summary>Makes room for at least the given number of elements and returns the new capacity.</summary>
		public int EnsureCapacity(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
			if (_array.Length < capacity) Grow(capacity);
			return _array.Length;
		}

		/// <summary>Gives memory back when less than 90 percent of the capacity is used.</summary>
		public void TrimExcess()
		{
			int threshold = (int)(_array.Length * 0.9);
			if (_size < threshold) Array.Resize(ref _array, _size);
		}

		private void Grow(int capacity)
		{
			int newCapacity = _array.Length == 0 ? DefaultCapacity : 2 * _array.Length;

			// doubling may overflow: then the stack grows to the largest array there is
			if ((uint)newCapacity > (uint)Array.MaxLength) newCapacity = Array.MaxLength;
			if (newCapacity < capacity) newCapacity = capacity;
			Array.Resize(ref _array, newCapacity);
		}

		/// <summary>The elements in the order they would be popped.</summary>
		public T[] ToArray()
		{
			if (_size == 0) return Array.Empty<T>();

			T[] result = new T[_size];
			for (int i = 0; i < _size; ++i) result[i] = _array[_size - i - 1];
			return result;
		}

		private static Exception EmptyStack() => new InvalidOperationException("Stack empty.");

		public Enumerator GetEnumerator() => new Enumerator(this);

		IEnumerator<T> IEnumerable<T>.GetEnumerator() => new Enumerator(this);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);

		public struct Enumerator : IEnumerator<T>
		{
			private readonly Stack<T> _stack;
			private readonly int _version;
			private int _index; // -2 before the first element, -1 after the last one
			private T? _currentElement;

			internal Enumerator(Stack<T> stack)
			{
				_stack = stack;
				_version = stack._version;
				_index = -2;
				_currentElement = default;
			}

			public void Dispose()
			{
				_index = -1;
			}

			public bool MoveNext()
			{
				if (_version != _stack._version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");

				bool hasElement;
				if (_index == -2)
				{
					_index = _stack._size - 1;
					hasElement = _index >= 0;
					if (hasElement) _currentElement = _stack._array[_index];
					return hasElement;
				}
				if (_index == -1) return false;

				hasElement = --_index >= 0;
				_currentElement = hasElement ? _stack._array[_index] : default;
				return hasElement;
			}

			public T Current
			{
				get
				{
					if (_index < 0) throw NotStartedOrEnded();
					return _currentElement!;
				}
			}

			object? IEnumerator.Current => Current;

			void IEnumerator.Reset()
			{
				if (_version != _stack._version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");
				_index = -2;
				_currentElement = default;
			}

			private Exception NotStartedOrEnded()
			{
				return new InvalidOperationException(_index == -2 ? "Enumeration has not started. Call MoveNext." : "Enumeration already finished.");
			}
		}
	}

	/// <summary>Helpers of the collections that are filled from any enumerable.</summary>
	internal static class EnumerableHelpers
	{
		/// <summary>
		/// The elements of a collection in an array that may be longer than their number, which is returned in
		/// length. A collection that knows its count gives an array of exactly that length.
		/// </summary>
		internal static T[] ToArray<T>(IEnumerable<T> source, out int length)
		{
			if (source is ICollection<T> collection)
			{
				int count = collection.Count;
				if (count != 0)
				{
					T[] exact = new T[count];
					collection.CopyTo(exact, 0);
					length = count;
					return exact;
				}
			}
			else
			{
				using (IEnumerator<T> enumerator = source.GetEnumerator())
				{
					if (enumerator.MoveNext())
					{
						T[] buffer = new T[4];
						buffer[0] = enumerator.Current;
						int count = 1;

						while (enumerator.MoveNext())
						{
							if (count == buffer.Length)
							{
								// doubling may overflow: then the buffer grows to the largest array there is
								int newLength = count << 1;
								if ((uint)newLength > (uint)Array.MaxLength) newLength = Array.MaxLength <= count ? count + 1 : Array.MaxLength;
								Array.Resize(ref buffer, newLength);
							}
							buffer[count++] = enumerator.Current;
						}

						length = count;
						return buffer;
					}
				}
			}

			length = 0;
			return Array.Empty<T>();
		}

		/// <summary>The elements of a collection in an array of exactly their number.</summary>
		internal static T[] ToArray<T>(IEnumerable<T> source)
		{
			T[] buffer = ToArray(source, out int length);
			if (buffer.Length != length) Array.Resize(ref buffer, length);
			return buffer;
		}
	}
}
