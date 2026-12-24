using System.Collections.ObjectModel;

namespace System.Collections.Generic
{
	/// <summary>
	/// A list of elements in an array that grows as needed. Capacities grow like in .NET: 4, then doubling.
	/// </summary>
	public class List<T> : IList<T>, IList, IReadOnlyList<T>
	{
		private const int DefaultCapacity = 4;

		private static readonly T[] s_emptyArray = new T[0];

		internal T[] _items;
		internal int _size;
		internal int _version;

		public List()
		{
			_items = s_emptyArray;
		}

		public List(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
			_items = capacity == 0 ? s_emptyArray : new T[capacity];
		}

		/// <summary>A list with the elements of the collection; its capacity is their number when the collection knows it.</summary>
		public List(IEnumerable<T> collection)
		{
			if (collection == null) throw new ArgumentNullException("collection");

			if (collection is ICollection<T> c)
			{
				int count = c.Count;
				if (count == 0)
				{
					_items = s_emptyArray;
				}
				else
				{
					_items = new T[count];
					c.CopyTo(_items, 0);
					_size = count;
				}
			}
			else
			{
				_items = s_emptyArray;
				using (IEnumerator<T> enumerator = collection.GetEnumerator())
				{
					while (enumerator.MoveNext()) Add(enumerator.Current);
				}
			}
		}

		public int Count => _size;

		public int Capacity
		{
			get => _items.Length;
			set
			{
				if (value < _size) throw new ArgumentOutOfRangeException("value");
				if (value == _items.Length) return;

				if (value > 0)
				{
					T[] newItems = new T[value];
					if (_size > 0) Array.Copy(_items, 0, newItems, 0, _size);
					_items = newItems;
				}
				else
				{
					_items = s_emptyArray;
				}
			}
		}

		public T this[int index]
		{
			get
			{
				if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException("index");
				return _items[index];
			}
			set
			{
				if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException("index");
				_items[index] = value;
				++_version;
			}
		}

		bool ICollection<T>.IsReadOnly => false;

		bool IList.IsReadOnly => false;

		bool IList.IsFixedSize => false;

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => this;

		object? IList.this[int index]
		{
			get => this[index];
			set => this[index] = (T)value!;
		}

		// ---- adding ----

		public void Add(T item)
		{
			if (_size == _items.Length) Grow(_size + 1);
			_items[_size++] = item;
			++_version;
		}

		int IList.Add(object? value)
		{
			Add((T)value!);
			return Count - 1;
		}

		public void AddRange(IEnumerable<T> collection)
		{
			if (collection == null) throw new ArgumentNullException("collection");

			if (collection is ICollection<T> c)
			{
				int count = c.Count;
				if (count > 0)
				{
					if (_items.Length - _size < count) Grow(_size + count);
					c.CopyTo(_items, _size);
					_size += count;
					++_version;
				}
			}
			else
			{
				using (IEnumerator<T> enumerator = collection.GetEnumerator())
				{
					while (enumerator.MoveNext()) Add(enumerator.Current);
				}
			}
		}

		public void Insert(int index, T item)
		{
			if ((uint)index > (uint)_size) throw new ArgumentOutOfRangeException("index");
			if (_size == _items.Length) Grow(_size + 1);
			if (index < _size) Array.Copy(_items, index, _items, index + 1, _size - index);
			_items[index] = item;
			++_size;
			++_version;
		}

		void IList.Insert(int index, object? value) => Insert(index, (T)value!);

		public void InsertRange(int index, IEnumerable<T> collection)
		{
			if (collection == null) throw new ArgumentNullException("collection");
			if ((uint)index > (uint)_size) throw new ArgumentOutOfRangeException("index");

			if (collection is ICollection<T> c)
			{
				int count = c.Count;
				if (count > 0)
				{
					if (_items.Length - _size < count) Grow(_size + count);
					if (index < _size) Array.Copy(_items, index, _items, index + count, _size - index);

					if ((object)this == c)
					{
						// the list is inserted into itself: its first part is still in place, its second part was moved
						Array.Copy(_items, 0, _items, index, index);
						Array.Copy(_items, index + count, _items, index * 2, _size - index);
					}
					else
					{
						c.CopyTo(_items, index);
					}
					_size += count;
					++_version;
				}
			}
			else
			{
				using (IEnumerator<T> enumerator = collection.GetEnumerator())
				{
					while (enumerator.MoveNext()) Insert(index++, enumerator.Current);
				}
			}
		}

		// ---- removing ----

		public bool Remove(T item)
		{
			int index = IndexOf(item);
			if (index >= 0)
			{
				RemoveAt(index);
				return true;
			}
			return false;
		}

		void IList.Remove(object? value)
		{
			if (IsCompatibleObject(value)) Remove((T)value!);
		}

		public void RemoveAt(int index)
		{
			if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException("index");
			--_size;
			if (index < _size) Array.Copy(_items, index + 1, _items, index, _size - index);
			_items[_size] = default!;
			++_version;
		}

		/// <summary>Removes every element the predicate matches and returns how many there were.</summary>
		public int RemoveAll(Predicate<T> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			// the first element to remove: everything in front of it stays where it is
			int freeIndex = 0;
			while (freeIndex < _size && !match(_items[freeIndex])) ++freeIndex;
			if (freeIndex >= _size) return 0;

			int current = freeIndex + 1;
			while (current < _size)
			{
				while (current < _size && match(_items[current])) ++current;
				if (current < _size) _items[freeIndex++] = _items[current++];
			}

			Array.Clear(_items, freeIndex, _size - freeIndex);
			int result = _size - freeIndex;
			_size = freeIndex;
			++_version;
			return result;
		}

		public void RemoveRange(int index, int count)
		{
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (count < 0) throw new ArgumentOutOfRangeException("count");
			if (_size - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			if (count > 0)
			{
				_size -= count;
				if (index < _size) Array.Copy(_items, index + count, _items, index, _size - index);
				++_version;
				Array.Clear(_items, _size, count);
			}
		}

		public void Clear()
		{
			++_version;
			if (_size > 0)
			{
				Array.Clear(_items, 0, _size);
				_size = 0;
			}
		}

		// ---- searching ----

		public bool Contains(T item) => _size != 0 && IndexOf(item) >= 0;

		bool IList.Contains(object? value) => IsCompatibleObject(value) && Contains((T)value!);

		public int IndexOf(T item) => Array.IndexOf(_items, item, 0, _size);

		int IList.IndexOf(object? value) => IsCompatibleObject(value) ? IndexOf((T)value!) : -1;

		public int IndexOf(T item, int index)
		{
			if (index > _size) throw new ArgumentOutOfRangeException("index");
			return Array.IndexOf(_items, item, index, _size - index);
		}

		public int IndexOf(T item, int index, int count)
		{
			if (index > _size) throw new ArgumentOutOfRangeException("index");
			if (count < 0 || index > _size - count) throw new ArgumentOutOfRangeException("count");
			return Array.IndexOf(_items, item, index, count);
		}

		public int LastIndexOf(T item)
		{
			if (_size == 0) return -1;
			return LastIndexOf(item, _size - 1, _size);
		}

		public int LastIndexOf(T item, int index)
		{
			if (index >= _size) throw new ArgumentOutOfRangeException("index");
			return LastIndexOf(item, index, index + 1);
		}

		/// <summary>Searches backwards: count elements, starting at index.</summary>
		public int LastIndexOf(T item, int index, int count)
		{
			if (_size != 0 && index < 0) throw new ArgumentOutOfRangeException("index");
			if (_size != 0 && count < 0) throw new ArgumentOutOfRangeException("count");
			if (_size == 0) return -1;
			if (index >= _size) throw new ArgumentOutOfRangeException("index");
			if (count > index + 1) throw new ArgumentOutOfRangeException("count");

			return Array.LastIndexOf(_items, item, index, count);
		}

		public int BinarySearch(T item) => BinarySearch(0, Count, item, null);

		public int BinarySearch(T item, IComparer<T>? comparer) => BinarySearch(0, Count, item, comparer);

		/// <summary>Searches a sorted range; see Array.BinarySearch for the result.</summary>
		public int BinarySearch(int index, int count, T item, IComparer<T>? comparer)
		{
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (count < 0) throw new ArgumentOutOfRangeException("count");
			if (_size - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			return Array.BinarySearch(_items, index, count, item, comparer);
		}

		public bool Exists(Predicate<T> match) => FindIndex(match) != -1;

		public T? Find(Predicate<T> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			for (int i = 0; i < _size; ++i)
			{
				if (match(_items[i])) return _items[i];
			}
			return default;
		}

		public List<T> FindAll(Predicate<T> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			List<T> list = new List<T>();
			for (int i = 0; i < _size; ++i)
			{
				if (match(_items[i])) list.Add(_items[i]);
			}
			return list;
		}

		public int FindIndex(Predicate<T> match) => FindIndex(0, _size, match);

		public int FindIndex(int startIndex, Predicate<T> match) => FindIndex(startIndex, _size - startIndex, match);

		public int FindIndex(int startIndex, int count, Predicate<T> match)
		{
			if ((uint)startIndex > (uint)_size) throw new ArgumentOutOfRangeException("startIndex");
			if (count < 0 || startIndex > _size - count) throw new ArgumentOutOfRangeException("count");
			if (match == null) throw new ArgumentNullException("match");

			int endIndex = startIndex + count;
			for (int i = startIndex; i < endIndex; ++i)
			{
				if (match(_items[i])) return i;
			}
			return -1;
		}

		public T? FindLast(Predicate<T> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			for (int i = _size - 1; i >= 0; --i)
			{
				if (match(_items[i])) return _items[i];
			}
			return default;
		}

		public int FindLastIndex(Predicate<T> match) => FindLastIndex(_size - 1, _size, match);

		public int FindLastIndex(int startIndex, Predicate<T> match) => FindLastIndex(startIndex, startIndex + 1, match);

		/// <summary>Searches backwards: count elements, starting at startIndex.</summary>
		public int FindLastIndex(int startIndex, int count, Predicate<T> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			if (_size == 0)
			{
				// -1 is the only start of a search in an empty list
				if (startIndex != -1) throw new ArgumentOutOfRangeException("startIndex");
			}
			else if ((uint)startIndex >= (uint)_size)
			{
				throw new ArgumentOutOfRangeException("startIndex");
			}
			if (count < 0 || startIndex - count + 1 < 0) throw new ArgumentOutOfRangeException("count");

			int endIndex = startIndex - count;
			for (int i = startIndex; i > endIndex; --i)
			{
				if (match(_items[i])) return i;
			}
			return -1;
		}

		public bool TrueForAll(Predicate<T> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			for (int i = 0; i < _size; ++i)
			{
				if (!match(_items[i])) return false;
			}
			return true;
		}

		/// <summary>Calls the action for every element. The action must not change the list.</summary>
		public void ForEach(Action<T> action)
		{
			if (action == null) throw new ArgumentNullException("action");

			int version = _version;
			for (int i = 0; i < _size; ++i)
			{
				if (version != _version) break;
				action(_items[i]);
			}
			if (version != _version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
		}

		// ---- ordering ----
		// The sort is not stable; see ArraySortHelper for how its results relate to those of .NET.

		public void Sort() => Sort(0, Count, null);

		public void Sort(IComparer<T>? comparer) => Sort(0, Count, comparer);

		public void Sort(int index, int count, IComparer<T>? comparer)
		{
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (count < 0) throw new ArgumentOutOfRangeException("count");
			if (_size - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			if (count > 1) Array.Sort(_items, index, count, comparer);
			++_version;
		}

		public void Sort(Comparison<T> comparison)
		{
			if (comparison == null) throw new ArgumentNullException("comparison");

			if (_size > 1) ArraySortHelper<T>.Sort(new Span<T>(_items, 0, _size), comparison);
			++_version;
		}

		public void Reverse() => Reverse(0, Count);

		public void Reverse(int index, int count)
		{
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (count < 0) throw new ArgumentOutOfRangeException("count");
			if (_size - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			if (count > 1) Array.Reverse(_items, index, count);
			++_version;
		}

		// ---- copies and views ----

		public T[] ToArray()
		{
			if (_size == 0) return s_emptyArray;
			T[] result = new T[_size];
			Array.Copy(_items, 0, result, 0, _size);
			return result;
		}

		public void CopyTo(T[] array) => CopyTo(array, 0);

		public void CopyTo(T[] array, int arrayIndex)
		{
			// Array.Copy checks the arguments
			Array.Copy(_items, 0, array, arrayIndex, _size);
		}

		public void CopyTo(int index, T[] array, int arrayIndex, int count)
		{
			if (_size - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			Array.Copy(_items, index, array, arrayIndex, count);
		}

		void ICollection.CopyTo(Array array, int arrayIndex)
		{
			// Deviation from .NET: the array must have exactly the element type of the list (see Array.Copy)
			Array.Copy(_items, 0, array, arrayIndex, _size);
		}

		/// <summary>A new list with a copy of a range of the elements.</summary>
		public List<T> GetRange(int index, int count)
		{
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (count < 0) throw new ArgumentOutOfRangeException("count");
			if (_size - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			List<T> list = new List<T>(count);
			Array.Copy(_items, index, list._items, 0, count);
			list._size = count;
			return list;
		}

		/// <summary>The same as GetRange; what the C# range syntax list[a..b] calls.</summary>
		public List<T> Slice(int start, int length) => GetRange(start, length);

		public List<TOutput> ConvertAll<TOutput>(Converter<T, TOutput> converter)
		{
			if (converter == null) throw new ArgumentNullException("converter");

			List<TOutput> list = new List<TOutput>(_size);
			for (int i = 0; i < _size; ++i) list._items[i] = converter(_items[i]);
			list._size = _size;
			return list;
		}

		/// <summary>A read only view of this list; changes of the list show through it.</summary>
		public ReadOnlyCollection<T> AsReadOnly() => new ReadOnlyCollection<T>(this);

		// ---- capacity ----

		/// <summary>Makes room for at least the given number of elements and returns the new capacity.</summary>
		public int EnsureCapacity(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
			if (_items.Length < capacity) Grow(capacity);
			return _items.Length;
		}

		/// <summary>Gives memory back when less than 90 percent of the capacity is used.</summary>
		public void TrimExcess()
		{
			int threshold = (int)(_items.Length * 0.9);
			if (_size < threshold) Capacity = _size;
		}

		private void Grow(int minimumCapacity)
		{
			int newCapacity = _items.Length == 0 ? DefaultCapacity : 2 * _items.Length;

			// doubling may overflow: then the list grows to the largest array there is
			if ((uint)newCapacity > (uint)Array.MaxLength) newCapacity = Array.MaxLength;
			if (newCapacity < minimumCapacity) newCapacity = minimumCapacity;
			Capacity = newCapacity;
		}

		/// <summary>The object can be stored in the list: it is a T, or null when T has null.</summary>
		private static bool IsCompatibleObject(object? value)
		{
			return value is T || (value == null && default(T) == null);
		}

		// ---- enumeration ----

		public Enumerator GetEnumerator() => new Enumerator(this);

		IEnumerator<T> IEnumerable<T>.GetEnumerator() => new Enumerator(this);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);

		public struct Enumerator : IEnumerator<T>
		{
			private readonly List<T> _list;
			private readonly int _version;
			private int _index;
			private T? _current;

			internal Enumerator(List<T> list)
			{
				_list = list;
				_version = list._version;
				_index = 0;
				_current = default;
			}

			public bool MoveNext()
			{
				List<T> list = _list;
				if (_version != list._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");

				if ((uint)_index < (uint)list._size)
				{
					_current = list._items[_index];
					++_index;
					return true;
				}

				_index = list._size + 1;
				_current = default;
				return false;
			}

			public T Current => _current!;

			object? IEnumerator.Current
			{
				get
				{
					if (_index == 0 || _index == _list._size + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return _current;
				}
			}

			void IEnumerator.Reset()
			{
				if (_version != _list._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
				_index = 0;
				_current = default;
			}

			public void Dispose()
			{
			}
		}
	}
}
