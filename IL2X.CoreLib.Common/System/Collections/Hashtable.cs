using System.Collections.Generic;

namespace System.Collections
{
	/// <summary>
	/// The non generic hash table of keys and their values.
	///
	/// Deviations from .NET:
	/// - It is a <see cref="Dictionary{TKey, TValue}"/> of objects underneath, so enumeration goes in the order
	///   the keys were added (.NET goes through its buckets). There are no load factors, no IHashCodeProvider
	///   and no serialization.
	/// - Keys and Values are copies made when they are asked for, not views of the table.
	/// - .NET promises that many threads can read while one writes. Here every call takes a lock for that,
	///   so any number of threads can read and write; enumerating while another thread writes still fails.
	/// </summary>
	public class Hashtable : IDictionary, ICollection, IEnumerable
	{
		private readonly Dictionary<object, object?> _items;
		private readonly IEqualityComparer? _comparer;

		public Hashtable() : this(0, (IEqualityComparer?)null)
		{
		}

		public Hashtable(int capacity) : this(capacity, (IEqualityComparer?)null)
		{
		}

		public Hashtable(IEqualityComparer? equalityComparer) : this(0, equalityComparer)
		{
		}

		public Hashtable(int capacity, IEqualityComparer? equalityComparer)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity", "Non-negative number required.");
			_comparer = equalityComparer;
			_items = equalityComparer == null
				? new Dictionary<object, object?>(capacity)
				: new Dictionary<object, object?>(capacity, new KeyComparer(equalityComparer));
		}

		public Hashtable(IDictionary d) : this(d, null)
		{
		}

		public Hashtable(IDictionary d, IEqualityComparer? equalityComparer) : this(d != null ? d.Count : 0, equalityComparer)
		{
			if (d == null) throw new ArgumentNullException("d");
			IDictionaryEnumerator enumerator = d.GetEnumerator();
			while (enumerator.MoveNext()) _items.Add(enumerator.Key, enumerator.Value);
		}

		/// <summary>What compares and hashes the keys; null when the keys do it themselves.</summary>
		protected IEqualityComparer? EqualityComparer => _comparer;

		public virtual int Count
		{
			get
			{
				lock (_items) return _items.Count;
			}
		}

		public virtual bool IsReadOnly => false;

		public virtual bool IsFixedSize => false;

		public virtual bool IsSynchronized => false;

		public virtual object SyncRoot => this;

		/// <summary>The value of the key, or null when the key is not in the table. Setting adds the key or replaces its value.</summary>
		public virtual object? this[object key]
		{
			get
			{
				if (key == null) throw new ArgumentNullException("key");
				lock (_items)
				{
					_items.TryGetValue(key, out object? value);
					return value;
				}
			}
			set
			{
				if (key == null) throw new ArgumentNullException("key");
				lock (_items) _items[key] = value;
			}
		}

		/// <summary>A copy of the keys at the time of the call.</summary>
		public virtual ICollection Keys
		{
			get
			{
				lock (_items)
				{
					var keys = new object[_items.Count];
					_items.Keys.CopyTo(keys, 0);
					return new List<object>(keys);
				}
			}
		}

		/// <summary>A copy of the values at the time of the call.</summary>
		public virtual ICollection Values
		{
			get
			{
				lock (_items)
				{
					var values = new object?[_items.Count];
					_items.Values.CopyTo(values, 0);
					return new List<object?>(values);
				}
			}
		}

		public virtual void Add(object key, object? value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_items) _items.Add(key, value);
		}

		public virtual void Clear()
		{
			lock (_items) _items.Clear();
		}

		public virtual bool Contains(object key) => ContainsKey(key);

		public virtual bool ContainsKey(object key)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_items) return _items.ContainsKey(key);
		}

		public virtual bool ContainsValue(object? value)
		{
			lock (_items) return _items.ContainsValue(value);
		}

		public virtual void Remove(object key)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_items) _items.Remove(key);
		}

		/// <summary>A table with the same keys and values; the keys and values themselves are not copied.</summary>
		public virtual object Clone()
		{
			var clone = new Hashtable(0, _comparer);
			lock (_items)
			{
				foreach (KeyValuePair<object, object?> pair in _items) clone._items.Add(pair.Key, pair.Value);
			}
			return clone;
		}

		/// <summary>Copies the entries to an array of <see cref="DictionaryEntry"/> or of object.</summary>
		public virtual void CopyTo(Array array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (arrayIndex < 0) throw new ArgumentOutOfRangeException("arrayIndex", "Non-negative number required.");
			lock (_items)
			{
				if (array.Length - arrayIndex < _items.Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
				if (array is DictionaryEntry[] entries)
				{
					foreach (KeyValuePair<object, object?> pair in _items) entries[arrayIndex++] = new DictionaryEntry(pair.Key, pair.Value);
				}
				else if (array is object?[] objects)
				{
					foreach (KeyValuePair<object, object?> pair in _items) objects[arrayIndex++] = new DictionaryEntry(pair.Key, pair.Value);
				}
				else throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
			}
		}

		public virtual IDictionaryEnumerator GetEnumerator() => new Enumerator(_items.GetEnumerator());

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		private sealed class Enumerator : IDictionaryEnumerator
		{
			private Dictionary<object, object?>.Enumerator _enumerator;
			private bool _valid;

			internal Enumerator(Dictionary<object, object?>.Enumerator enumerator)
			{
				_enumerator = enumerator;
			}

			public bool MoveNext()
			{
				_valid = _enumerator.MoveNext();
				return _valid;
			}

			public void Reset()
			{
				((IEnumerator)_enumerator).Reset();
				_valid = false;
			}

			public DictionaryEntry Entry
			{
				get
				{
					if (!_valid) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return new DictionaryEntry(_enumerator.Current.Key, _enumerator.Current.Value);
				}
			}

			public object Key => Entry.Key;

			public object? Value => Entry.Value;

			public object Current => Entry;
		}

		/// <summary>Lets the dictionary underneath ask a non generic comparer.</summary>
		private sealed class KeyComparer : IEqualityComparer<object>
		{
			private readonly IEqualityComparer _comparer;

			internal KeyComparer(IEqualityComparer comparer)
			{
				_comparer = comparer;
			}

			public new bool Equals(object? x, object? y) => _comparer.Equals(x, y);

			public int GetHashCode(object obj) => _comparer.GetHashCode(obj);
		}
	}
}
