namespace System.Collections.Generic
{
	/// <summary>
	/// A first in, first out collection in a circular array that grows as needed (like in .NET: doubling, by at
	/// least 4 elements).
	/// </summary>
	public class Queue<T> : IEnumerable<T>, ICollection, IReadOnlyCollection<T>
	{
		private T[] _array;
		private int _head; // index of the element to dequeue next
		private int _tail; // index to enqueue at when the queue is not full
		private int _size;
		private int _version;

		public Queue()
		{
			_array = Array.Empty<T>();
		}

		public Queue(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
			_array = new T[capacity];
		}

		/// <summary>A queue with the elements of the collection enqueued in its order.</summary>
		public Queue(IEnumerable<T> collection)
		{
			if (collection == null) throw new ArgumentNullException("collection");

			_array = EnumerableHelpers.ToArray(collection, out _size);
			if (_size != _array.Length) _tail = _size;
		}

		public int Count => _size;

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => this;

		public void Clear()
		{
			if (_size != 0)
			{
				if (_head < _tail)
				{
					Array.Clear(_array, _head, _size);
				}
				else
				{
					Array.Clear(_array, _head, _array.Length - _head);
					Array.Clear(_array, 0, _tail);
				}
				_size = 0;
			}

			_head = 0;
			_tail = 0;
			++_version;
		}

		/// <summary>Copies the elements in the order they would be dequeued.</summary>
		public void CopyTo(T[] array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (arrayIndex < 0 || arrayIndex > array.Length) throw new ArgumentOutOfRangeException("arrayIndex");
			if (array.Length - arrayIndex < _size) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			int numToCopy = _size;
			if (numToCopy == 0) return;

			int firstPart = Math.Min(_array.Length - _head, numToCopy);
			Array.Copy(_array, _head, array, arrayIndex, firstPart);
			numToCopy -= firstPart;
			if (numToCopy > 0) Array.Copy(_array, 0, array, arrayIndex + _array.Length - _head, numToCopy);
		}

		void ICollection.CopyTo(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array is T[] items)
			{
				CopyTo(items, index);
				return;
			}

			// Deviation from .NET: only arrays with exactly the element type of the queue are accepted (see Array.Copy)
			throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
		}

		/// <summary>Adds the element at the end.</summary>
		public void Enqueue(T item)
		{
			if (_size == _array.Length) Grow(_size + 1);

			_array[_tail] = item;
			MoveNext(ref _tail);
			++_size;
			++_version;
		}

		/// <summary>Removes the element at the front and returns it.</summary>
		public T Dequeue()
		{
			int head = _head;
			T[] array = _array;
			if (_size == 0) throw EmptyQueue();

			T removed = array[head];
			array[head] = default!;
			MoveNext(ref _head);
			--_size;
			++_version;
			return removed;
		}

		public bool TryDequeue(out T result)
		{
			int head = _head;
			T[] array = _array;
			if (_size == 0)
			{
				result = default!;
				return false;
			}

			result = array[head];
			array[head] = default!;
			MoveNext(ref _head);
			--_size;
			++_version;
			return true;
		}

		/// <summary>The element at the front, which stays there.</summary>
		public T Peek()
		{
			if (_size == 0) throw EmptyQueue();
			return _array[_head];
		}

		public bool TryPeek(out T result)
		{
			if (_size == 0)
			{
				result = default!;
				return false;
			}

			result = _array[_head];
			return true;
		}

		public bool Contains(T item)
		{
			if (_size == 0) return false;
			if (_head < _tail) return Array.IndexOf(_array, item, _head, _size) >= 0;

			// the elements wrap around the end of the array: search both parts
			return Array.IndexOf(_array, item, _head, _array.Length - _head) >= 0 || Array.IndexOf(_array, item, 0, _tail) >= 0;
		}

		/// <summary>The elements in the order they would be dequeued.</summary>
		public T[] ToArray()
		{
			if (_size == 0) return Array.Empty<T>();

			T[] result = new T[_size];
			if (_head < _tail)
			{
				Array.Copy(_array, _head, result, 0, _size);
			}
			else
			{
				Array.Copy(_array, _head, result, 0, _array.Length - _head);
				Array.Copy(_array, 0, result, _array.Length - _head, _tail);
			}
			return result;
		}

		/// <summary>Moves the elements to the start of a new array of the given length.</summary>
		private void SetCapacity(int capacity)
		{
			T[] newArray = new T[capacity];
			if (_size > 0)
			{
				if (_head < _tail)
				{
					Array.Copy(_array, _head, newArray, 0, _size);
				}
				else
				{
					Array.Copy(_array, _head, newArray, 0, _array.Length - _head);
					Array.Copy(_array, 0, newArray, _array.Length - _head, _tail);
				}
			}

			_array = newArray;
			_head = 0;
			_tail = _size == capacity ? 0 : _size;
			++_version;
		}

		/// <summary>Advances an index by one element, wrapping around the end of the array.</summary>
		private void MoveNext(ref int index)
		{
			int next = index + 1;
			if (next == _array.Length) next = 0;
			index = next;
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
			if (_size < threshold) SetCapacity(_size);
		}

		private void Grow(int capacity)
		{
			const int GrowFactor = 2;
			const int MinimumGrow = 4;

			int newCapacity = GrowFactor * _array.Length;

			// doubling may overflow: then the queue grows to the largest array there is
			if ((uint)newCapacity > (uint)Array.MaxLength) newCapacity = Array.MaxLength;

			newCapacity = Math.Max(newCapacity, _array.Length + MinimumGrow);
			if (newCapacity < capacity) newCapacity = capacity;
			SetCapacity(newCapacity);
		}

		private static Exception EmptyQueue() => new InvalidOperationException("Queue empty.");

		public Enumerator GetEnumerator() => new Enumerator(this);

		IEnumerator<T> IEnumerable<T>.GetEnumerator() => new Enumerator(this);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);

		public struct Enumerator : IEnumerator<T>
		{
			private readonly Queue<T> _queue;
			private readonly int _version;
			private int _index; // -1 before the first element, -2 after the last one
			private T? _currentElement;

			internal Enumerator(Queue<T> queue)
			{
				_queue = queue;
				_version = queue._version;
				_index = -1;
				_currentElement = default;
			}

			public void Dispose()
			{
				_index = -2;
				_currentElement = default;
			}

			public bool MoveNext()
			{
				if (_version != _queue._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");

				if (_index == -2) return false;

				++_index;
				if (_index == _queue._size)
				{
					_index = -2;
					_currentElement = default;
					return false;
				}

				// _index counts from the front of the queue, which can be anywhere in the array
				T[] array = _queue._array;
				uint capacity = (uint)array.Length;
				uint arrayIndex = (uint)(_queue._head + _index);
				if (arrayIndex >= capacity) arrayIndex -= capacity;

				_currentElement = array[arrayIndex];
				return true;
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
				if (_version != _queue._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
				_index = -1;
				_currentElement = default;
			}

			private Exception NotStartedOrEnded()
			{
				return new InvalidOperationException(_index == -1 ? "Enumeration has not started. Call MoveNext." : "Enumeration already finished.");
			}
		}
	}
}
