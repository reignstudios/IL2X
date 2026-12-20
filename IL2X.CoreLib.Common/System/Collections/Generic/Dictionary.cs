namespace System.Collections.Generic
{
	/// <summary>What inserting a key that is already in a dictionary does.</summary>
	internal enum InsertionBehavior
	{
		None,
		OverwriteExisting,
		ThrowOnExisting
	}

	/// <summary>
	/// A hash table of keys and their values.
	///
	/// It works like the dictionary of .NET: an array of buckets with the heads of the collision chains, an array
	/// of entries that fills up in insertion order, and a list of the entries freed by Remove, which are used
	/// again first (the one freed last comes first). Enumeration goes through the entries, so its order is the
	/// same as in .NET, also after removals, and does not depend on hash codes. The sizes are the same primes.
	/// As in .NET, Remove, Clear and assigning the value of an existing key do not invalidate enumerators.
	///
	/// Deviation from .NET: there is no serialization.
	/// With the default comparer, keys are compared and hashed without interface calls (see ComparerHelpers).
	/// </summary>
	public class Dictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>, IDictionary where TKey : notnull
	{
		// Entry.next of a free entry is this minus the index of the next free entry (so it is always below -1).
		private const int StartOfFreeList = -3;

		private int[]? _buckets; // 1 based index of the first entry of a chain; 0 for an empty bucket
		private Entry[]? _entries;
		private int _count; // number of entries used so far, free ones included
		private int _freeList;
		private int _freeCount;
		private int _version;
		private IEqualityComparer<TKey>? _comparer; // null for the default comparer
		private KeyCollection? _keys;
		private ValueCollection? _values;

		private struct Entry
		{
			public uint hashCode;

			/// <summary>
			/// Index of the next entry of the chain, -1 at its end. Entries on the free list hold
			/// StartOfFreeList minus the index of the next free entry: -2 at the end of that list.
			/// </summary>
			public int next;

			public TKey key;
			public TValue value;
		}

		public Dictionary() : this(0, null)
		{
		}

		public Dictionary(int capacity) : this(capacity, null)
		{
		}

		public Dictionary(IEqualityComparer<TKey>? comparer) : this(0, comparer)
		{
		}

		public Dictionary(int capacity, IEqualityComparer<TKey>? comparer)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
			if (capacity > 0) Initialize(capacity);
			if (comparer != null && (object)comparer != EqualityComparer<TKey>.Default) _comparer = comparer;
		}

		public Dictionary(IDictionary<TKey, TValue> dictionary) : this(dictionary, null)
		{
		}

		public Dictionary(IDictionary<TKey, TValue> dictionary, IEqualityComparer<TKey>? comparer) : this(dictionary != null ? dictionary.Count : 0, comparer)
		{
			if (dictionary == null) throw new ArgumentNullException("dictionary");
			AddRange(dictionary);
		}

		public Dictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection) : this(collection, null)
		{
		}

		public Dictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection, IEqualityComparer<TKey>? comparer)
			: this(collection is ICollection<KeyValuePair<TKey, TValue>> sized ? sized.Count : 0, comparer)
		{
			if (collection == null) throw new ArgumentNullException("collection");
			AddRange(collection);
		}

		private void AddRange(IEnumerable<KeyValuePair<TKey, TValue>> enumerable)
		{
			if (enumerable is Dictionary<TKey, TValue> source)
			{
				if (source.Count == 0) return;

				Entry[] oldEntries = source._entries!;
				if (source._comparer == _comparer)
				{
					// the hash codes stay valid: copy the entries without hashing the keys again
					CopyEntries(oldEntries, source._count);
					return;
				}

				int count = source._count;
				for (int i = 0; i < count; ++i)
				{
					if (oldEntries[i].next >= -1) Add(oldEntries[i].key, oldEntries[i].value);
				}
				return;
			}

			foreach (KeyValuePair<TKey, TValue> pair in enumerable) Add(pair.Key, pair.Value);
		}

		public IEqualityComparer<TKey> Comparer => _comparer ?? EqualityComparer<TKey>.Default;

		public int Count => _count - _freeCount;

		/// <summary>The number of entries the dictionary can hold without growing.</summary>
		public int Capacity => _entries == null ? 0 : _entries.Length;

		public KeyCollection Keys => _keys ??= new KeyCollection(this);

		public ValueCollection Values => _values ??= new ValueCollection(this);

		ICollection<TKey> IDictionary<TKey, TValue>.Keys => Keys;

		IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;

		ICollection<TValue> IDictionary<TKey, TValue>.Values => Values;

		IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

		public TValue this[TKey key]
		{
			get
			{
				int index = FindEntry(key);
				if (index >= 0) return _entries![index].value;
				throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
			}
			set => TryInsert(key, value, InsertionBehavior.OverwriteExisting);
		}

		public void Add(TKey key, TValue value)
		{
			TryInsert(key, value, InsertionBehavior.ThrowOnExisting);
		}

		/// <summary>Adds the key with its value unless the key is there already; returns whether it was added.</summary>
		public bool TryAdd(TKey key, TValue value) => TryInsert(key, value, InsertionBehavior.None);

		public bool ContainsKey(TKey key) => FindEntry(key) >= 0;

		public bool ContainsValue(TValue value)
		{
			Entry[]? entries = _entries;
			if (value == null)
			{
				for (int i = 0; i < _count; ++i)
				{
					if (entries![i].next >= -1 && entries[i].value == null) return true;
				}
			}
			else
			{
				for (int i = 0; i < _count; ++i)
				{
					if (entries![i].next >= -1 && ComparerHelpers.DefaultEquals(entries[i].value, value)) return true;
				}
			}
			return false;
		}

		public bool TryGetValue(TKey key, out TValue value)
		{
			int index = FindEntry(key);
			if (index >= 0)
			{
				value = _entries![index].value;
				return true;
			}

			value = default!;
			return false;
		}

		/// <summary>
		/// A reference to the value of the key. When the key was missing it is added with the default value
		/// and <paramref name="exists"/> is false. Used by <see cref="System.Runtime.InteropServices.CollectionsMarshal"/>.
		/// </summary>
		internal ref TValue GetValueRefOrAddDefault(TKey key, out bool exists)
		{
			int index = FindEntry(key);
			if (index >= 0)
			{
				exists = true;
				return ref _entries![index].value;
			}

			exists = false;
			TryInsert(key, default!, InsertionBehavior.None);
			index = FindEntry(key);
			return ref _entries![index].value;
		}

		/// <summary>A reference to the value of the key, or a null reference when the key is missing.</summary>
		internal ref TValue GetValueRefOrNullRef(TKey key)
		{
			int index = FindEntry(key);
			if (index >= 0) return ref _entries![index].value;
			return ref System.Runtime.CompilerServices.Unsafe.NullRef<TValue>();
		}

		public void Clear()
		{
			int count = _count;
			if (count > 0)
			{
				Array.Clear(_buckets!, 0, _buckets!.Length);
				_count = 0;
				_freeList = -1;
				_freeCount = 0;
				Array.Clear(_entries!, 0, count);
			}
		}

		public bool Remove(TKey key)
		{
			return Remove(key, out _);
		}

		/// <summary>Removes the key and returns the value it had.</summary>
		public bool Remove(TKey key, out TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");

			int[]? buckets = _buckets;
			if (buckets != null)
			{
				Entry[] entries = _entries!;
				IEqualityComparer<TKey>? comparer = _comparer;
				uint hashCode = (uint)(comparer == null ? ComparerHelpers.DefaultHashCode(key) : comparer.GetHashCode(key));
				ref int bucket = ref buckets[hashCode % (uint)buckets.Length];
				uint collisionCount = 0;
				int last = -1;
				int i = bucket - 1;

				while (i >= 0)
				{
					ref Entry entry = ref entries[i];
					if (entry.hashCode == hashCode && (comparer == null ? ComparerHelpers.DefaultEquals(entry.key, key) : comparer.Equals(entry.key, key)))
					{
						if (last < 0) bucket = entry.next + 1;
						else entries[last].next = entry.next;

						value = entry.value;

						// the entry becomes the head of the free list; its key and value are released for the collector
						entry.next = StartOfFreeList - _freeList;
						entry.key = default!;
						entry.value = default!;
						_freeList = i;
						++_freeCount;
						return true;
					}

					last = i;
					i = entry.next;

					// a chain longer than the table means it has a cycle, which only concurrent writers can cause
					if (++collisionCount > (uint)entries.Length) throw ConcurrentOperation();
				}
			}

			value = default!;
			return false;
		}

		/// <summary>Makes room for at least the given number of entries and returns the new capacity.</summary>
		public int EnsureCapacity(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");

			int currentCapacity = _entries == null ? 0 : _entries.Length;
			if (currentCapacity >= capacity) return currentCapacity;

			++_version;
			if (_buckets == null) return Initialize(capacity);

			int newSize = HashHelpers.GetPrime(capacity);
			Resize(newSize);
			return newSize;
		}

		/// <summary>Shrinks the table to the size that fits the entries it has.</summary>
		public void TrimExcess() => TrimExcess(Count);

		/// <summary>Shrinks the table to the size that fits the given number of entries. Entries are packed, which removes the free list.</summary>
		public void TrimExcess(int capacity)
		{
			if (capacity < Count) throw new ArgumentOutOfRangeException("capacity");

			int newSize = HashHelpers.GetPrime(capacity);
			Entry[]? oldEntries = _entries;
			int currentCapacity = oldEntries == null ? 0 : oldEntries.Length;
			if (newSize >= currentCapacity) return;

			int oldCount = _count;
			++_version;
			Initialize(newSize);
			CopyEntries(oldEntries!, oldCount);
		}

		// ---- the table ----

		private int Initialize(int capacity)
		{
			int size = HashHelpers.GetPrime(capacity);
			_freeList = -1;
			_buckets = new int[size];
			_entries = new Entry[size];
			return size;
		}

		/// <summary>The index of the entry of the key, or -1.</summary>
		private int FindEntry(TKey key)
		{
			if (key == null) throw new ArgumentNullException("key");

			int[]? buckets = _buckets;
			if (buckets == null) return -1;

			Entry[] entries = _entries!;
			IEqualityComparer<TKey>? comparer = _comparer;
			uint collisionCount = 0;

			if (comparer == null)
			{
				uint hashCode = (uint)ComparerHelpers.DefaultHashCode(key);
				int i = buckets[hashCode % (uint)buckets.Length] - 1;
				while ((uint)i < (uint)entries.Length)
				{
					ref Entry entry = ref entries[i];
					if (entry.hashCode == hashCode && ComparerHelpers.DefaultEquals(entry.key, key)) return i;

					i = entry.next;
					if (++collisionCount > (uint)entries.Length) throw ConcurrentOperation();
				}
			}
			else
			{
				uint hashCode = (uint)comparer.GetHashCode(key);
				int i = buckets[hashCode % (uint)buckets.Length] - 1;
				while ((uint)i < (uint)entries.Length)
				{
					ref Entry entry = ref entries[i];
					if (entry.hashCode == hashCode && comparer.Equals(entry.key, key)) return i;

					i = entry.next;
					if (++collisionCount > (uint)entries.Length) throw ConcurrentOperation();
				}
			}
			return -1;
		}

		private bool TryInsert(TKey key, TValue value, InsertionBehavior behavior)
		{
			if (key == null) throw new ArgumentNullException("key");

			if (_buckets == null) Initialize(0);
			int[] buckets = _buckets!;
			Entry[] entries = _entries!;
			IEqualityComparer<TKey>? comparer = _comparer;
			uint hashCode = (uint)(comparer == null ? ComparerHelpers.DefaultHashCode(key) : comparer.GetHashCode(key));
			uint collisionCount = 0;
			int bucketIndex = (int)(hashCode % (uint)buckets.Length);
			int i = buckets[bucketIndex] - 1;

			while ((uint)i < (uint)entries.Length)
			{
				ref Entry existing = ref entries[i];
				if (existing.hashCode == hashCode && (comparer == null ? ComparerHelpers.DefaultEquals(existing.key, key) : comparer.Equals(existing.key, key)))
				{
					if (behavior == InsertionBehavior.OverwriteExisting)
					{
						// as in .NET this does not count as a change for running enumerators
						existing.value = value;
						return true;
					}

					if (behavior == InsertionBehavior.ThrowOnExisting) throw new ArgumentException("An item with the same key has already been added. Key: " + key.ToString());
					return false;
				}

				i = existing.next;
				if (++collisionCount > (uint)entries.Length) throw ConcurrentOperation();
			}

			int index;
			if (_freeCount > 0)
			{
				index = _freeList;
				_freeList = StartOfFreeList - entries[index].next;
				--_freeCount;
			}
			else
			{
				int count = _count;
				if (count == entries.Length)
				{
					Resize(HashHelpers.ExpandPrime(count));
					buckets = _buckets!;
					entries = _entries!;
					bucketIndex = (int)(hashCode % (uint)buckets.Length);
				}
				index = count;
				_count = count + 1;
			}

			ref Entry entry = ref entries[index];
			entry.hashCode = hashCode;
			entry.next = buckets[bucketIndex] - 1;
			entry.key = key;
			entry.value = value;
			buckets[bucketIndex] = index + 1;
			++_version;
			return true;
		}

		private void Resize(int newSize)
		{
			Entry[] entries = new Entry[newSize];
			int count = _count;
			Array.Copy(_entries!, 0, entries, 0, count);

			// free entries keep their place and their link, so the free list survives
			int[] buckets = new int[newSize];
			for (int i = 0; i < count; ++i)
			{
				if (entries[i].next >= -1)
				{
					ref int bucket = ref buckets[entries[i].hashCode % (uint)newSize];
					entries[i].next = bucket - 1;
					bucket = i + 1;
				}
			}

			_buckets = buckets;
			_entries = entries;
		}

		/// <summary>Fills this (empty, large enough) table with the used entries of another table, in their order.</summary>
		private void CopyEntries(Entry[] entries, int count)
		{
			int[] buckets = _buckets!;
			Entry[] newEntries = _entries!;
			int newCount = 0;
			for (int i = 0; i < count; ++i)
			{
				if (entries[i].next >= -1)
				{
					ref Entry entry = ref newEntries[newCount];
					entry = entries[i];
					ref int bucket = ref buckets[entry.hashCode % (uint)buckets.Length];
					entry.next = bucket - 1;
					bucket = newCount + 1;
					++newCount;
				}
			}

			_count = newCount;
			_freeCount = 0;
		}

		private static Exception ConcurrentOperation()
		{
			return new InvalidOperationException("Operations that change non-concurrent collections must have exclusive access. A concurrent update was performed on this collection and corrupted its state. The collection's state is no longer correct.");
		}

		private static Exception VersionChanged()
		{
			return new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
		}

		// ---- interfaces ----

		bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

		void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> keyValuePair) => Add(keyValuePair.Key, keyValuePair.Value);

		bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> keyValuePair)
		{
			int index = FindEntry(keyValuePair.Key);
			return index >= 0 && ComparerHelpers.DefaultEquals(_entries![index].value, keyValuePair.Value);
		}

		bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> keyValuePair)
		{
			int index = FindEntry(keyValuePair.Key);
			if (index >= 0 && ComparerHelpers.DefaultEquals(_entries![index].value, keyValuePair.Value))
			{
				Remove(keyValuePair.Key);
				return true;
			}
			return false;
		}

		void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int index) => CopyTo(array, index);

		private void CopyTo(KeyValuePair<TKey, TValue>[] array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if ((uint)index > (uint)array.Length) throw new ArgumentOutOfRangeException("index");
			if (array.Length - index < Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");

			int count = _count;
			Entry[]? entries = _entries;
			for (int i = 0; i < count; ++i)
			{
				if (entries![i].next >= -1) array[index++] = new KeyValuePair<TKey, TValue>(entries[i].key, entries[i].value);
			}
		}

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => this;

		void ICollection.CopyTo(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array is KeyValuePair<TKey, TValue>[] pairs)
			{
				CopyTo(pairs, index);
				return;
			}

			if ((uint)index > (uint)array.Length) throw new ArgumentOutOfRangeException("index");
			if (array.Length - index < Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");

			int count = _count;
			Entry[]? entries = _entries;
			if (array is DictionaryEntry[] dictionaryEntries)
			{
				for (int i = 0; i < count; ++i)
				{
					if (entries![i].next >= -1) dictionaryEntries[index++] = new DictionaryEntry(entries[i].key, entries[i].value);
				}
			}
			else if (array is object[] objects)
			{
				for (int i = 0; i < count; ++i)
				{
					if (entries![i].next >= -1) objects[index++] = new KeyValuePair<TKey, TValue>(entries[i].key, entries[i].value);
				}
			}
			else throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
		}

		// ---- the non generic dictionary: keys and values are objects ----

		bool IDictionary.IsFixedSize => false;

		bool IDictionary.IsReadOnly => false;

		ICollection IDictionary.Keys => Keys;

		ICollection IDictionary.Values => Values;

		object? IDictionary.this[object key]
		{
			get
			{
				if (key == null) throw new ArgumentNullException("key");
				if (key is TKey typedKey)
				{
					int index = FindEntry(typedKey);
					if (index >= 0) return _entries![index].value;
				}
				return null;
			}
			set => this[KeyOf(key)] = ValueOf(value);
		}

		void IDictionary.Add(object key, object? value) => Add(KeyOf(key), ValueOf(value));

		bool IDictionary.Contains(object key)
		{
			if (key == null) throw new ArgumentNullException("key");
			return key is TKey typedKey && ContainsKey(typedKey);
		}

		void IDictionary.Remove(object key)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (key is TKey typedKey) Remove(typedKey);
		}

		IDictionaryEnumerator IDictionary.GetEnumerator() => new Enumerator(this, true);

		private static TKey KeyOf(object key)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (key is TKey typedKey) return typedKey;
			throw new ArgumentException("The value \"" + key.ToString() + "\" is not of type \"" + typeof(TKey).ToString() + "\" and cannot be used in this generic collection.", "key");
		}

		private static TValue ValueOf(object? value)
		{
			if (value is TValue typedValue) return typedValue;
			if (value == null && default(TValue) == null) return default!;
			throw new ArgumentException("The value \"" + value?.ToString() + "\" is not of type \"" + typeof(TValue).ToString() + "\" and cannot be used in this generic collection.", "value");
		}

		// ---- enumeration ----

		public Enumerator GetEnumerator() => new Enumerator(this);

		IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() => new Enumerator(this);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);

		public struct Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>, IDictionaryEnumerator
		{
			private readonly Dictionary<TKey, TValue> _dictionary;
			private readonly int _version;
			private int _index;
			private KeyValuePair<TKey, TValue> _current;

			// whether the non generic Current is a DictionaryEntry (the enumerator of IDictionary) or a KeyValuePair
			private readonly bool _entries;

			internal Enumerator(Dictionary<TKey, TValue> dictionary) : this(dictionary, false)
			{
			}

			internal Enumerator(Dictionary<TKey, TValue> dictionary, bool entries)
			{
				_dictionary = dictionary;
				_version = dictionary._version;
				_index = 0;
				_current = default;
				_entries = entries;
			}

			public bool MoveNext()
			{
				if (_version != _dictionary._version) throw VersionChanged();

				// unsigned: _index is _count + 1 after the end, which is negative when _count is int.MaxValue
				while ((uint)_index < (uint)_dictionary._count)
				{
					ref Entry entry = ref _dictionary._entries![_index++];
					if (entry.next >= -1)
					{
						_current = new KeyValuePair<TKey, TValue>(entry.key, entry.value);
						return true;
					}
				}

				_index = _dictionary._count + 1;
				_current = default;
				return false;
			}

			public KeyValuePair<TKey, TValue> Current => _current;

			public void Dispose()
			{
			}

			object? IEnumerator.Current
			{
				get
				{
					if (_index == 0 || _index == _dictionary._count + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					if (_entries) return new DictionaryEntry(_current.Key, _current.Value);
					return _current;
				}
			}

			void IEnumerator.Reset()
			{
				if (_version != _dictionary._version) throw VersionChanged();
				_index = 0;
				_current = default;
			}

			DictionaryEntry IDictionaryEnumerator.Entry
			{
				get
				{
					if (_index == 0 || _index == _dictionary._count + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return new DictionaryEntry(_current.Key, _current.Value);
				}
			}

			object IDictionaryEnumerator.Key
			{
				get
				{
					if (_index == 0 || _index == _dictionary._count + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return _current.Key;
				}
			}

			object? IDictionaryEnumerator.Value
			{
				get
				{
					if (_index == 0 || _index == _dictionary._count + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return _current.Value;
				}
			}
		}

		/// <summary>The keys of a dictionary: a view, not a copy.</summary>
		public sealed class KeyCollection : ICollection<TKey>, ICollection, IReadOnlyCollection<TKey>
		{
			private readonly Dictionary<TKey, TValue> _dictionary;

			public KeyCollection(Dictionary<TKey, TValue> dictionary)
			{
				if (dictionary == null) throw new ArgumentNullException("dictionary");
				_dictionary = dictionary;
			}

			public int Count => _dictionary.Count;

			public bool Contains(TKey item) => _dictionary.ContainsKey(item);

			public void CopyTo(TKey[] array, int index)
			{
				if (array == null) throw new ArgumentNullException("array");
				if (index < 0 || index > array.Length) throw new ArgumentOutOfRangeException("index");
				if (array.Length - index < _dictionary.Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");

				int count = _dictionary._count;
				Entry[]? entries = _dictionary._entries;
				for (int i = 0; i < count; ++i)
				{
					if (entries![i].next >= -1) array[index++] = entries[i].key;
				}
			}

			public Enumerator GetEnumerator() => new Enumerator(_dictionary);

			IEnumerator<TKey> IEnumerable<TKey>.GetEnumerator() => new Enumerator(_dictionary);

			IEnumerator IEnumerable.GetEnumerator() => new Enumerator(_dictionary);

			bool ICollection<TKey>.IsReadOnly => true;

			void ICollection<TKey>.Add(TKey item) => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");

			void ICollection<TKey>.Clear() => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");

			bool ICollection<TKey>.Remove(TKey item) => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");

			bool ICollection.IsSynchronized => false;

			object ICollection.SyncRoot => _dictionary;

			void ICollection.CopyTo(Array array, int index)
			{
				if (array == null) throw new ArgumentNullException("array");
				if (array is TKey[] keys)
				{
					CopyTo(keys, index);
					return;
				}

				// Deviation from .NET: only arrays with exactly the key type are accepted (see Array.Copy)
				throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
			}

			public struct Enumerator : IEnumerator<TKey>
			{
				private readonly Dictionary<TKey, TValue> _dictionary;
				private int _index;
				private readonly int _version;
				private TKey? _currentKey;

				internal Enumerator(Dictionary<TKey, TValue> dictionary)
				{
					_dictionary = dictionary;
					_version = dictionary._version;
					_index = 0;
					_currentKey = default;
				}

				public void Dispose()
				{
				}

				public bool MoveNext()
				{
					if (_version != _dictionary._version) throw VersionChanged();

					while ((uint)_index < (uint)_dictionary._count)
					{
						ref Entry entry = ref _dictionary._entries![_index++];
						if (entry.next >= -1)
						{
							_currentKey = entry.key;
							return true;
						}
					}

					_index = _dictionary._count + 1;
					_currentKey = default;
					return false;
				}

				public TKey Current => _currentKey!;

				object? IEnumerator.Current
				{
					get
					{
						if (_index == 0 || _index == _dictionary._count + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
						return _currentKey;
					}
				}

				void IEnumerator.Reset()
				{
					if (_version != _dictionary._version) throw VersionChanged();
					_index = 0;
					_currentKey = default;
				}
			}
		}

		/// <summary>The values of a dictionary: a view, not a copy.</summary>
		public sealed class ValueCollection : ICollection<TValue>, ICollection, IReadOnlyCollection<TValue>
		{
			private readonly Dictionary<TKey, TValue> _dictionary;

			public ValueCollection(Dictionary<TKey, TValue> dictionary)
			{
				if (dictionary == null) throw new ArgumentNullException("dictionary");
				_dictionary = dictionary;
			}

			public int Count => _dictionary.Count;

			public void CopyTo(TValue[] array, int index)
			{
				if (array == null) throw new ArgumentNullException("array");
				if ((uint)index > (uint)array.Length) throw new ArgumentOutOfRangeException("index");
				if (array.Length - index < _dictionary.Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");

				int count = _dictionary._count;
				Entry[]? entries = _dictionary._entries;
				for (int i = 0; i < count; ++i)
				{
					if (entries![i].next >= -1) array[index++] = entries[i].value;
				}
			}

			public Enumerator GetEnumerator() => new Enumerator(_dictionary);

			IEnumerator<TValue> IEnumerable<TValue>.GetEnumerator() => new Enumerator(_dictionary);

			IEnumerator IEnumerable.GetEnumerator() => new Enumerator(_dictionary);

			bool ICollection<TValue>.IsReadOnly => true;

			void ICollection<TValue>.Add(TValue item) => throw new NotSupportedException("Mutating a value collection derived from a dictionary is not allowed.");

			void ICollection<TValue>.Clear() => throw new NotSupportedException("Mutating a value collection derived from a dictionary is not allowed.");

			bool ICollection<TValue>.Contains(TValue item) => _dictionary.ContainsValue(item);

			bool ICollection<TValue>.Remove(TValue item) => throw new NotSupportedException("Mutating a value collection derived from a dictionary is not allowed.");

			bool ICollection.IsSynchronized => false;

			object ICollection.SyncRoot => _dictionary;

			void ICollection.CopyTo(Array array, int index)
			{
				if (array == null) throw new ArgumentNullException("array");
				if (array is TValue[] values)
				{
					CopyTo(values, index);
					return;
				}

				// Deviation from .NET: only arrays with exactly the value type are accepted (see Array.Copy)
				throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
			}

			public struct Enumerator : IEnumerator<TValue>
			{
				private readonly Dictionary<TKey, TValue> _dictionary;
				private int _index;
				private readonly int _version;
				private TValue? _currentValue;

				internal Enumerator(Dictionary<TKey, TValue> dictionary)
				{
					_dictionary = dictionary;
					_version = dictionary._version;
					_index = 0;
					_currentValue = default;
				}

				public void Dispose()
				{
				}

				public bool MoveNext()
				{
					if (_version != _dictionary._version) throw VersionChanged();

					while ((uint)_index < (uint)_dictionary._count)
					{
						ref Entry entry = ref _dictionary._entries![_index++];
						if (entry.next >= -1)
						{
							_currentValue = entry.value;
							return true;
						}
					}

					_index = _dictionary._count + 1;
					_currentValue = default;
					return false;
				}

				public TValue Current => _currentValue!;

				object? IEnumerator.Current
				{
					get
					{
						if (_index == 0 || _index == _dictionary._count + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
						return _currentValue;
					}
				}

				void IEnumerator.Reset()
				{
					if (_version != _dictionary._version) throw VersionChanged();
					_index = 0;
					_currentValue = default;
				}
			}
		}
	}
}
