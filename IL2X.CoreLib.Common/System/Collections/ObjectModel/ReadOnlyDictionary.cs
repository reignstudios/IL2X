using System.Collections.Generic;

namespace System.Collections.ObjectModel
{
	/// <summary>
	/// A dictionary that cannot be changed through this object. It is a view: changes of the wrapped
	/// dictionary show through.
	/// </summary>
	public class ReadOnlyDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IDictionary, IReadOnlyDictionary<TKey, TValue> where TKey : notnull
	{
		private static ReadOnlyDictionary<TKey, TValue>? s_empty;

		private readonly IDictionary<TKey, TValue> _dictionary;
		private KeyCollection? _keys;
		private ValueCollection? _values;

		public ReadOnlyDictionary(IDictionary<TKey, TValue> dictionary)
		{
			if (dictionary == null) throw new ArgumentNullException("dictionary");
			_dictionary = dictionary;
		}

		public static ReadOnlyDictionary<TKey, TValue> Empty => s_empty ??= new ReadOnlyDictionary<TKey, TValue>(new Dictionary<TKey, TValue>());

		/// <summary>The wrapped dictionary.</summary>
		protected IDictionary<TKey, TValue> Dictionary => _dictionary;

		public KeyCollection Keys => _keys ??= new KeyCollection(_dictionary.Keys);

		public ValueCollection Values => _values ??= new ValueCollection(_dictionary.Values);

		public int Count => _dictionary.Count;

		public TValue this[TKey key] => _dictionary[key];

		public bool ContainsKey(TKey key) => _dictionary.ContainsKey(key);

		public bool TryGetValue(TKey key, out TValue value) => _dictionary.TryGetValue(key, out value!);

		public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => _dictionary.GetEnumerator();

		// ---- IDictionary<TKey, TValue> ----

		ICollection<TKey> IDictionary<TKey, TValue>.Keys => Keys;

		ICollection<TValue> IDictionary<TKey, TValue>.Values => Values;

		TValue IDictionary<TKey, TValue>.this[TKey key]
		{
			get => _dictionary[key];
			set => throw NotSupported();
		}

		void IDictionary<TKey, TValue>.Add(TKey key, TValue value) => throw NotSupported();

		bool IDictionary<TKey, TValue>.Remove(TKey key) => throw NotSupported();

		bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => true;

		void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => throw NotSupported();

		void ICollection<KeyValuePair<TKey, TValue>>.Clear() => throw NotSupported();

		bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) => _dictionary.Contains(item);

		void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) => _dictionary.CopyTo(array, arrayIndex);

		bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) => throw NotSupported();

		IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)_dictionary).GetEnumerator();

		// ---- IReadOnlyDictionary<TKey, TValue> ----

		IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;

		IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

		// ---- IDictionary ----

		private static bool IsCompatibleKey(object key)
		{
			if (key == null) throw new ArgumentNullException("key");
			return key is TKey;
		}

		void IDictionary.Add(object key, object? value) => throw NotSupported();

		void IDictionary.Clear() => throw NotSupported();

		bool IDictionary.Contains(object key) => IsCompatibleKey(key) && ContainsKey((TKey)key);

		IDictionaryEnumerator IDictionary.GetEnumerator()
		{
			if (_dictionary is IDictionary dictionary) return dictionary.GetEnumerator();
			return new DictionaryEnumerator(_dictionary);
		}

		bool IDictionary.IsFixedSize => true;

		bool IDictionary.IsReadOnly => true;

		ICollection IDictionary.Keys => Keys;

		void IDictionary.Remove(object key) => throw NotSupported();

		ICollection IDictionary.Values => Values;

		object? IDictionary.this[object key]
		{
			get
			{
				if (!IsCompatibleKey(key)) return null;
				return _dictionary.TryGetValue((TKey)key, out TValue? value) ? value : null;
			}
			set => throw NotSupported();
		}

		void ICollection.CopyTo(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.", "array");
			if (index < 0 || index > array.Length) throw new ArgumentOutOfRangeException("index");
			if (array.Length - index < Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");

			if (array is KeyValuePair<TKey, TValue>[] pairs)
			{
				_dictionary.CopyTo(pairs, index);
			}
			else if (array is DictionaryEntry[] entries)
			{
				foreach (KeyValuePair<TKey, TValue> item in _dictionary) entries[index++] = new DictionaryEntry(item.Key, item.Value);
			}
			else if (array is object[] objects)
			{
				foreach (KeyValuePair<TKey, TValue> item in _dictionary) objects[index++] = new KeyValuePair<TKey, TValue>(item.Key, item.Value);
			}
			else
			{
				throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
			}
		}

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => _dictionary is ICollection collection ? collection.SyncRoot : this;

		private static Exception NotSupported() => new NotSupportedException("Collection is read-only.");

		private sealed class DictionaryEnumerator : IDictionaryEnumerator
		{
			private readonly IEnumerator<KeyValuePair<TKey, TValue>> _enumerator;

			public DictionaryEnumerator(IDictionary<TKey, TValue> dictionary)
			{
				_enumerator = dictionary.GetEnumerator();
			}

			public DictionaryEntry Entry => new DictionaryEntry(_enumerator.Current.Key, _enumerator.Current.Value);

			public object Key => _enumerator.Current.Key;

			public object? Value => _enumerator.Current.Value;

			public object Current => Entry;

			public bool MoveNext() => _enumerator.MoveNext();

			public void Reset() => _enumerator.Reset();
		}

		/// <summary>The keys of a <see cref="ReadOnlyDictionary{TKey, TValue}"/>: a view of the keys of the wrapped dictionary.</summary>
		public sealed class KeyCollection : ICollection<TKey>, ICollection, IReadOnlyCollection<TKey>
		{
			private readonly ICollection<TKey> _collection;

			internal KeyCollection(ICollection<TKey> collection)
			{
				_collection = collection;
			}

			public int Count => _collection.Count;

			public bool Contains(TKey item) => _collection.Contains(item);

			public void CopyTo(TKey[] array, int arrayIndex) => _collection.CopyTo(array, arrayIndex);

			public IEnumerator<TKey> GetEnumerator() => _collection.GetEnumerator();

			bool ICollection<TKey>.IsReadOnly => true;

			void ICollection<TKey>.Add(TKey item) => throw NotSupported();

			void ICollection<TKey>.Clear() => throw NotSupported();

			bool ICollection<TKey>.Remove(TKey item) => throw NotSupported();

			IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)_collection).GetEnumerator();

			void ICollection.CopyTo(Array array, int index) => CopyItems(_collection, array, index);

			bool ICollection.IsSynchronized => false;

			object ICollection.SyncRoot => _collection is ICollection collection ? collection.SyncRoot : this;
		}

		/// <summary>The values of a <see cref="ReadOnlyDictionary{TKey, TValue}"/>: a view of the values of the wrapped dictionary.</summary>
		public sealed class ValueCollection : ICollection<TValue>, ICollection, IReadOnlyCollection<TValue>
		{
			private readonly ICollection<TValue> _collection;

			internal ValueCollection(ICollection<TValue> collection)
			{
				_collection = collection;
			}

			public int Count => _collection.Count;

			public void CopyTo(TValue[] array, int arrayIndex) => _collection.CopyTo(array, arrayIndex);

			public IEnumerator<TValue> GetEnumerator() => _collection.GetEnumerator();

			bool ICollection<TValue>.IsReadOnly => true;

			void ICollection<TValue>.Add(TValue item) => throw NotSupported();

			void ICollection<TValue>.Clear() => throw NotSupported();

			bool ICollection<TValue>.Contains(TValue item) => _collection.Contains(item);

			bool ICollection<TValue>.Remove(TValue item) => throw NotSupported();

			IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)_collection).GetEnumerator();

			void ICollection.CopyTo(Array array, int index) => CopyItems(_collection, array, index);

			bool ICollection.IsSynchronized => false;

			object ICollection.SyncRoot => _collection is ICollection collection ? collection.SyncRoot : this;
		}

		private static void CopyItems<T>(ICollection<T> collection, Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.", "array");
			if (index < 0 || index > array.Length) throw new ArgumentOutOfRangeException("index");
			if (array.Length - index < collection.Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");

			if (array is T[] items)
			{
				collection.CopyTo(items, index);
			}
			else if (array is object?[] objects)
			{
				foreach (T item in collection) objects[index++] = item;
			}
			else
			{
				throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
			}
		}
	}
}
