namespace System.Collections.Generic
{
	public class List<T> : IEnumerable<T>
	{
		private const int DefaultCapacity = 4;

		private static readonly T[] s_emptyArray = new T[0];

		private T[] _items;
		private int _size;
		private int _version;

		public List()
		{
			_items = s_emptyArray;
		}

		public List(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
			_items = capacity == 0 ? s_emptyArray : new T[capacity];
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

		public void Add(T item)
		{
			if (_size == _items.Length) Grow(_size + 1);
			_items[_size++] = item;
			++_version;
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

		public void RemoveAt(int index)
		{
			if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException("index");
			--_size;
			if (index < _size) Array.Copy(_items, index + 1, _items, index, _size - index);
			_items[_size] = default!;
			++_version;
		}

		public void Clear()
		{
			if (_size > 0)
			{
				Array.Clear(_items, 0, _size);
				_size = 0;
			}
			++_version;
		}

		public T[] ToArray()
		{
			if (_size == 0) return s_emptyArray;
			T[] result = new T[_size];
			Array.Copy(_items, 0, result, 0, _size);
			return result;
		}

		private void Grow(int minimumCapacity)
		{
			int newCapacity = _items.Length == 0 ? DefaultCapacity : _items.Length * 2;
			if (newCapacity < minimumCapacity) newCapacity = minimumCapacity;
			Capacity = newCapacity;
		}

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

			object? IEnumerator.Current => _current;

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
