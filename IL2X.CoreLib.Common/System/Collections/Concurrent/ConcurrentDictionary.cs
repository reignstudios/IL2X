using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Collections.Concurrent
{
	/// <summary>
	/// A dictionary several threads can read and change at the same time.
	///
	/// Deviations from .NET:
	/// - One lock guards a <see cref="Dictionary{TKey,TValue}"/>: correct, but threads wait for each other where
	///   .NET lets them work on different keys at the same time. As in .NET, the functions a caller passes
	///   to GetOrAdd and AddOrUpdate run outside the lock, and may run more often than once.
	/// - Enumeration, Keys and Values work on a copy taken when they are asked for. The order is the one of a
	///   Dictionary, where .NET has an order of its own.
	/// - The non generic IDictionary is not implemented.
	/// </summary>
	public class ConcurrentDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue> where TKey : notnull
	{
		private readonly object _lock = new object();
		private readonly Dictionary<TKey, TValue> _map;

		public ConcurrentDictionary()
		{
			_map = new Dictionary<TKey, TValue>();
		}

		public ConcurrentDictionary(IEqualityComparer<TKey>? comparer)
		{
			_map = new Dictionary<TKey, TValue>(comparer);
		}

		public ConcurrentDictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection) : this(collection, null)
		{
		}

		public ConcurrentDictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection, IEqualityComparer<TKey>? comparer)
		{
			if (collection == null) throw new ArgumentNullException("collection");

			_map = new Dictionary<TKey, TValue>(comparer);
			foreach (KeyValuePair<TKey, TValue> pair in collection)
			{
				if (pair.Key == null) throw new ArgumentNullException("key");
				if (!_map.TryAdd(pair.Key, pair.Value)) throw new ArgumentException("The source argument contains duplicate keys.");
			}
		}

		public ConcurrentDictionary(int concurrencyLevel, int capacity) : this(concurrencyLevel, capacity, null)
		{
		}

		public ConcurrentDictionary(int concurrencyLevel, int capacity, IEqualityComparer<TKey>? comparer)
		{
			if (concurrencyLevel == 0 || concurrencyLevel < -1) throw new ArgumentOutOfRangeException("concurrencyLevel");
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");

			_map = new Dictionary<TKey, TValue>(capacity, comparer);
		}

		public ConcurrentDictionary(int concurrencyLevel, IEnumerable<KeyValuePair<TKey, TValue>> collection, IEqualityComparer<TKey>? comparer) : this(collection, comparer)
		{
			if (concurrencyLevel == 0 || concurrencyLevel < -1) throw new ArgumentOutOfRangeException("concurrencyLevel");
		}

		public IEqualityComparer<TKey> Comparer => _map.Comparer;

		public int Count
		{
			get
			{
				lock (_lock) return _map.Count;
			}
		}

		public bool IsEmpty
		{
			get
			{
				lock (_lock) return _map.Count == 0;
			}
		}

		public TValue this[TKey key]
		{
			get
			{
				if (key == null) throw new ArgumentNullException("key");
				lock (_lock) return _map[key];
			}
			set
			{
				if (key == null) throw new ArgumentNullException("key");
				lock (_lock) _map[key] = value;
			}
		}

		public ICollection<TKey> Keys
		{
			get
			{
				lock (_lock)
				{
					var keys = new TKey[_map.Count];
					_map.Keys.CopyTo(keys, 0);
					return new ReadOnlyCollection<TKey>(keys);
				}
			}
		}

		public ICollection<TValue> Values
		{
			get
			{
				lock (_lock)
				{
					var values = new TValue[_map.Count];
					_map.Values.CopyTo(values, 0);
					return new ReadOnlyCollection<TValue>(values);
				}
			}
		}

		IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;

		IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

		bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

		public bool TryAdd(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_lock) return _map.TryAdd(key, value);
		}

		public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_lock) return _map.TryGetValue(key, out value);
		}

		public bool TryRemove(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_lock) return _map.Remove(key, out value);
		}

		/// <summary>Removes the key when it still has this value.</summary>
		public bool TryRemove(KeyValuePair<TKey, TValue> item)
		{
			if (item.Key == null) throw new ArgumentNullException("item");
			lock (_lock)
			{
				if (!_map.TryGetValue(item.Key, out TValue? current) || !EqualityComparer<TValue>.Default.Equals(current, item.Value)) return false;
				return _map.Remove(item.Key);
			}
		}

		/// <summary>Gives the key a new value when it still has the value the caller saw.</summary>
		public bool TryUpdate(TKey key, TValue newValue, TValue comparisonValue)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_lock)
			{
				if (!_map.TryGetValue(key, out TValue? current) || !EqualityComparer<TValue>.Default.Equals(current, comparisonValue)) return false;
				_map[key] = newValue;
				return true;
			}
		}

		public bool ContainsKey(TKey key)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_lock) return _map.ContainsKey(key);
		}

		public TValue GetOrAdd(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_lock)
			{
				if (_map.TryGetValue(key, out TValue? existing)) return existing;
				_map.Add(key, value);
				return value;
			}
		}

		public TValue GetOrAdd(TKey key, Func<TKey, TValue> valueFactory)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (valueFactory == null) throw new ArgumentNullException("valueFactory");

			if (TryGetValue(key, out TValue? existing)) return existing;
			return GetOrAdd(key, valueFactory(key));
		}

		public TValue GetOrAdd<TArg>(TKey key, Func<TKey, TArg, TValue> valueFactory, TArg factoryArgument)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (valueFactory == null) throw new ArgumentNullException("valueFactory");

			if (TryGetValue(key, out TValue? existing)) return existing;
			return GetOrAdd(key, valueFactory(key, factoryArgument));
		}

		public TValue AddOrUpdate(TKey key, TValue addValue, Func<TKey, TValue, TValue> updateValueFactory)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (updateValueFactory == null) throw new ArgumentNullException("updateValueFactory");

			while (true)
			{
				if (TryGetValue(key, out TValue? existing))
				{
					TValue updated = updateValueFactory(key, existing);
					if (TryUpdate(key, updated, existing)) return updated;
				}
				else if (TryAdd(key, addValue))
				{
					return addValue;
				}
			}
		}

		public TValue AddOrUpdate(TKey key, Func<TKey, TValue> addValueFactory, Func<TKey, TValue, TValue> updateValueFactory)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (addValueFactory == null) throw new ArgumentNullException("addValueFactory");
			if (updateValueFactory == null) throw new ArgumentNullException("updateValueFactory");

			while (true)
			{
				if (TryGetValue(key, out TValue? existing))
				{
					TValue updated = updateValueFactory(key, existing);
					if (TryUpdate(key, updated, existing)) return updated;
				}
				else
				{
					TValue added = addValueFactory(key);
					if (TryAdd(key, added)) return added;
				}
			}
		}

		public TValue AddOrUpdate<TArg>(TKey key, Func<TKey, TArg, TValue> addValueFactory, Func<TKey, TValue, TArg, TValue> updateValueFactory, TArg factoryArgument)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (addValueFactory == null) throw new ArgumentNullException("addValueFactory");
			if (updateValueFactory == null) throw new ArgumentNullException("updateValueFactory");

			while (true)
			{
				if (TryGetValue(key, out TValue? existing))
				{
					TValue updated = updateValueFactory(key, existing, factoryArgument);
					if (TryUpdate(key, updated, existing)) return updated;
				}
				else
				{
					TValue added = addValueFactory(key, factoryArgument);
					if (TryAdd(key, added)) return added;
				}
			}
		}

		public void Clear()
		{
			lock (_lock) _map.Clear();
		}

		public KeyValuePair<TKey, TValue>[] ToArray()
		{
			lock (_lock)
			{
				var result = new KeyValuePair<TKey, TValue>[_map.Count];
				int i = 0;
				foreach (KeyValuePair<TKey, TValue> pair in _map) result[i++] = pair;
				return result;
			}
		}

		public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
		{
			return ((IEnumerable<KeyValuePair<TKey, TValue>>)ToArray()).GetEnumerator();
		}

		System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

		void IDictionary<TKey, TValue>.Add(TKey key, TValue value)
		{
			if (!TryAdd(key, value)) throw new ArgumentException("The key already existed in the dictionary.");
		}

		bool IDictionary<TKey, TValue>.Remove(TKey key) => TryRemove(key, out _);

		void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => ((IDictionary<TKey, TValue>)this).Add(item.Key, item.Value);

		bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
			TryGetValue(item.Key, out TValue? value) && EqualityComparer<TValue>.Default.Equals(value, item.Value);

		bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) => TryRemove(item);

		void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (index < 0) throw new ArgumentOutOfRangeException("index");

			KeyValuePair<TKey, TValue>[] items = ToArray();
			if (array.Length - index < items.Length) throw new ArgumentException("The index is equal to or greater than the length of the array, or the number of elements in the dictionary is greater than the available space from index to the end of the destination array.");
			Array.Copy(items, 0, array, index, items.Length);
		}
	}
}
