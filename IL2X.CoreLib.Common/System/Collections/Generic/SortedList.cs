using System.Diagnostics.CodeAnalysis;

namespace System.Collections.Generic
{
	/// <summary>
	/// Keys with their values, kept in the order of the keys in two arrays: finding a key is a binary search,
	/// and adding or removing one moves everything after it.
	///
	/// Deviations from .NET:
	/// - The non-generic interfaces (IDictionary, ICollection) are not implemented.
	/// - Keys and Values are made anew for every call; they are views of the list either way.
	/// </summary>
	public class SortedList<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue> where TKey : notnull
	{
		private const int DefaultCapacity = 4;

		private TKey[] _keys;
		private TValue[] _values;
		private int _size;
		private int _version;
		private readonly IComparer<TKey> _comparer;

		public SortedList() : this(0, null)
		{
		}

		public SortedList(int capacity) : this(capacity, null)
		{
		}

		public SortedList(IComparer<TKey>? comparer) : this(0, comparer)
		{
		}

		public SortedList(int capacity, IComparer<TKey>? comparer)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
			_keys = capacity == 0 ? Array.Empty<TKey>() : new TKey[capacity];
			_values = capacity == 0 ? Array.Empty<TValue>() : new TValue[capacity];
			_comparer = comparer ?? Comparer<TKey>.Default;
		}

		public SortedList(IDictionary<TKey, TValue> dictionary) : this(dictionary, null)
		{
		}

		public SortedList(IDictionary<TKey, TValue> dictionary, IComparer<TKey>? comparer)
			: this(dictionary != null ? dictionary.Count : throw new ArgumentNullException("dictionary"), comparer)
		{
			foreach (KeyValuePair<TKey, TValue> pair in dictionary) Add(pair.Key, pair.Value);
		}

		public int Count => _size;

		public IComparer<TKey> Comparer => _comparer;

		/// <summary>How many entries the arrays have room for.</summary>
		public int Capacity
		{
			get => _keys.Length;
			set
			{
				if (value == _keys.Length) return;
				if (value < _size) throw new ArgumentOutOfRangeException("value");

				if (value == 0)
				{
					_keys = Array.Empty<TKey>();
					_values = Array.Empty<TValue>();
					return;
				}

				var keys = new TKey[value];
				var values = new TValue[value];
				if (_size > 0)
				{
					Array.Copy(_keys, keys, _size);
					Array.Copy(_values, values, _size);
				}
				_keys = keys;
				_values = values;
			}
		}

		public IList<TKey> Keys => new KeyList(this);

		public IList<TValue> Values => new ValueList(this);

		ICollection<TKey> IDictionary<TKey, TValue>.Keys => new KeyList(this);

		ICollection<TValue> IDictionary<TKey, TValue>.Values => new ValueList(this);

		IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => new KeyList(this);

		IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => new ValueList(this);

		bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

		public TValue this[TKey key]
		{
			get
			{
				int index = IndexOfKey(key);
				if (index < 0) throw new KeyNotFoundException("The given key '" + key + "' was not present in the dictionary.");
				return _values[index];
			}
			set
			{
				if (key == null) throw new ArgumentNullException("key");
				int index = Array.BinarySearch(_keys, 0, _size, key, _comparer);
				if (index >= 0)
				{
					_values[index] = value;
					++_version;
					return;
				}
				Insert(~index, key, value);
			}
		}

		public void Add(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			int index = Array.BinarySearch(_keys, 0, _size, key, _comparer);
			if (index >= 0) throw new ArgumentException("An item with the same key has already been added. Key: " + key, "key");
			Insert(~index, key, value);
		}

		void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item)
		{
			Add(item.Key, item.Value);
		}

		/// <summary>Adds the pair when the key is new. Returns whether it was.</summary>
		public bool TryAdd(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			int index = Array.BinarySearch(_keys, 0, _size, key, _comparer);
			if (index >= 0) return false;
			Insert(~index, key, value);
			return true;
		}

		private void Insert(int index, TKey key, TValue value)
		{
			if (_size == _keys.Length)
			{
				int capacity = _keys.Length == 0 ? DefaultCapacity : _keys.Length * 2;
				if ((uint)capacity > (uint)Array.MaxLength) capacity = Array.MaxLength;
				if (capacity < _size + 1) capacity = _size + 1;
				Capacity = capacity;
			}

			if (index < _size)
			{
				Array.Copy(_keys, index, _keys, index + 1, _size - index);
				Array.Copy(_values, index, _values, index + 1, _size - index);
			}
			_keys[index] = key;
			_values[index] = value;
			++_size;
			++_version;
		}

		public void Clear()
		{
			++_version;
			Array.Clear(_keys, 0, _size);
			Array.Clear(_values, 0, _size);
			_size = 0;
		}

		public bool ContainsKey(TKey key) => IndexOfKey(key) >= 0;

		public bool ContainsValue(TValue value) => IndexOfValue(value) >= 0;

		bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item)
		{
			int index = IndexOfKey(item.Key);
			return index >= 0 && EqualityComparer<TValue>.Default.Equals(_values[index], item.Value);
		}

		/// <summary>Where the key is in the order of the keys; -1 when the list does not have it.</summary>
		public int IndexOfKey(TKey key)
		{
			if (key == null) throw new ArgumentNullException("key");
			int index = Array.BinarySearch(_keys, 0, _size, key, _comparer);
			return index >= 0 ? index : -1;
		}

		/// <summary>Where the first entry with the value is; -1 when there is none.</summary>
		public int IndexOfValue(TValue value) => Array.IndexOf(_values, value, 0, _size);

		public TKey GetKeyAtIndex(int index)
		{
			if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException("index");
			return _keys[index];
		}

		public TValue GetValueAtIndex(int index)
		{
			if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException("index");
			return _values[index];
		}

		public void SetValueAtIndex(int index, TValue value)
		{
			if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException("index");
			_values[index] = value;
			++_version;
		}

		public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			int index = IndexOfKey(key);
			if (index >= 0)
			{
				value = _values[index];
				return true;
			}
			value = default;
			return false;
		}

		public bool Remove(TKey key)
		{
			int index = IndexOfKey(key);
			if (index >= 0) RemoveAt(index);
			return index >= 0;
		}

		bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
		{
			int index = IndexOfKey(item.Key);
			if (index < 0 || !EqualityComparer<TValue>.Default.Equals(_values[index], item.Value)) return false;
			RemoveAt(index);
			return true;
		}

		public void RemoveAt(int index)
		{
			if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException("index");
			--_size;
			if (index < _size)
			{
				Array.Copy(_keys, index + 1, _keys, index, _size - index);
				Array.Copy(_values, index + 1, _values, index, _size - index);
			}
			_keys[_size] = default!;
			_values[_size] = default!;
			++_version;
		}

		/// <summary>Gives back the room the list does not need, unless it uses nearly all of it.</summary>
		public void TrimExcess()
		{
			if (_size < (int)(_keys.Length * 0.9)) Capacity = _size;
		}

		void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (arrayIndex < 0 || arrayIndex > array.Length) throw new ArgumentOutOfRangeException("arrayIndex");
			if (array.Length - arrayIndex < _size) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");

			for (int i = 0; i != _size; ++i) array[arrayIndex + i] = new KeyValuePair<TKey, TValue>(_keys[i], _values[i]);
		}

		public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => new Enumerator(this);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);

		private static InvalidOperationException Modified()
		{
			return new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
		}

		private sealed class Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>
		{
			private readonly SortedList<TKey, TValue> _list;
			private readonly int _version;
			private int _index;
			private KeyValuePair<TKey, TValue> _current;

			internal Enumerator(SortedList<TKey, TValue> list)
			{
				_list = list;
				_version = list._version;
			}

			public KeyValuePair<TKey, TValue> Current => _current;

			object IEnumerator.Current => _current;

			public bool MoveNext()
			{
				if (_version != _list._version) throw Modified();
				if (_index < _list._size)
				{
					_current = new KeyValuePair<TKey, TValue>(_list._keys[_index], _list._values[_index]);
					++_index;
					return true;
				}
				_current = default;
				return false;
			}

			public void Reset()
			{
				if (_version != _list._version) throw Modified();
				_index = 0;
				_current = default;
			}

			public void Dispose()
			{
			}
		}

		private sealed class KeyEnumerator : IEnumerator<TKey>
		{
			private readonly SortedList<TKey, TValue> _list;
			private readonly int _version;
			private int _index;
			private TKey? _current;

			internal KeyEnumerator(SortedList<TKey, TValue> list)
			{
				_list = list;
				_version = list._version;
			}

			public TKey Current => _current!;

			object? IEnumerator.Current => _current;

			public bool MoveNext()
			{
				if (_version != _list._version) throw Modified();
				if (_index < _list._size)
				{
					_current = _list._keys[_index];
					++_index;
					return true;
				}
				_current = default;
				return false;
			}

			public void Reset()
			{
				if (_version != _list._version) throw Modified();
				_index = 0;
				_current = default;
			}

			public void Dispose()
			{
			}
		}

		private sealed class ValueEnumerator : IEnumerator<TValue>
		{
			private readonly SortedList<TKey, TValue> _list;
			private readonly int _version;
			private int _index;
			private TValue? _current;

			internal ValueEnumerator(SortedList<TKey, TValue> list)
			{
				_list = list;
				_version = list._version;
			}

			public TValue Current => _current!;

			object? IEnumerator.Current => _current;

			public bool MoveNext()
			{
				if (_version != _list._version) throw Modified();
				if (_index < _list._size)
				{
					_current = _list._values[_index];
					++_index;
					return true;
				}
				_current = default;
				return false;
			}

			public void Reset()
			{
				if (_version != _list._version) throw Modified();
				_index = 0;
				_current = default;
			}

			public void Dispose()
			{
			}
		}

		private static NotSupportedException ReadOnly()
		{
			return new NotSupportedException("This operation is not supported on SortedList nested types because they require modifying the original SortedList.");
		}

		/// <summary>The keys of a list, in order; changes with the list and cannot be changed itself.</summary>
		private sealed class KeyList : IList<TKey>, IReadOnlyList<TKey>
		{
			private readonly SortedList<TKey, TValue> _list;

			internal KeyList(SortedList<TKey, TValue> list)
			{
				_list = list;
			}

			public int Count => _list._size;
			public bool IsReadOnly => true;

			public TKey this[int index]
			{
				get => _list.GetKeyAtIndex(index);
				set => throw ReadOnly();
			}

			public void Add(TKey item) => throw ReadOnly();
			public void Clear() => throw ReadOnly();
			public void Insert(int index, TKey item) => throw ReadOnly();
			public bool Remove(TKey item) => throw ReadOnly();
			public void RemoveAt(int index) => throw ReadOnly();

			public bool Contains(TKey item) => _list.ContainsKey(item);

			public int IndexOf(TKey item) => _list.IndexOfKey(item);

			public void CopyTo(TKey[] array, int arrayIndex)
			{
				Array.Copy(_list._keys, 0, array, arrayIndex, _list._size);
			}

			public IEnumerator<TKey> GetEnumerator() => new KeyEnumerator(_list);

			IEnumerator IEnumerable.GetEnumerator() => new KeyEnumerator(_list);
		}

		/// <summary>The values of a list, in the order of their keys; changes with the list and cannot be changed itself.</summary>
		private sealed class ValueList : IList<TValue>, IReadOnlyList<TValue>
		{
			private readonly SortedList<TKey, TValue> _list;

			internal ValueList(SortedList<TKey, TValue> list)
			{
				_list = list;
			}

			public int Count => _list._size;
			public bool IsReadOnly => true;

			public TValue this[int index]
			{
				get => _list.GetValueAtIndex(index);
				set => throw ReadOnly();
			}

			public void Add(TValue item) => throw ReadOnly();
			public void Clear() => throw ReadOnly();
			public void Insert(int index, TValue item) => throw ReadOnly();
			public bool Remove(TValue item) => throw ReadOnly();
			public void RemoveAt(int index) => throw ReadOnly();

			public bool Contains(TValue item) => _list.ContainsValue(item);

			public int IndexOf(TValue item) => _list.IndexOfValue(item);

			public void CopyTo(TValue[] array, int arrayIndex)
			{
				Array.Copy(_list._values, 0, array, arrayIndex, _list._size);
			}

			public IEnumerator<TValue> GetEnumerator() => new ValueEnumerator(_list);

			IEnumerator IEnumerable.GetEnumerator() => new ValueEnumerator(_list);
		}
	}
}
