using System.Collections.Generic;

namespace System.Collections.ObjectModel
{
	/// <summary>
	/// A list whose items are also found by a key that is part of each item (<see cref="GetKeyForItem"/>).
	/// Like .NET, the dictionary that finds items by key is only created when the collection has more items
	/// than the threshold it was created with (0: with the first item, -1: never); below that, items are
	/// found by comparing the keys one after the other.
	/// </summary>
	public abstract class KeyedCollection<TKey, TItem> : Collection<TItem> where TKey : notnull
	{
		private const int DefaultThreshold = 0;

		private readonly IEqualityComparer<TKey> _comparer;
		private Dictionary<TKey, TItem>? _dictionary;
		private int _keyCount;
		private readonly int _threshold;

		protected KeyedCollection() : this(null, DefaultThreshold)
		{
		}

		protected KeyedCollection(IEqualityComparer<TKey>? comparer) : this(comparer, DefaultThreshold)
		{
		}

		protected KeyedCollection(IEqualityComparer<TKey>? comparer, int dictionaryCreationThreshold) : base(new List<TItem>())
		{
			if (dictionaryCreationThreshold < -1) throw new ArgumentOutOfRangeException("dictionaryCreationThreshold");

			_comparer = comparer ?? EqualityComparer<TKey>.Default;
			_threshold = dictionaryCreationThreshold == -1 ? int.MaxValue : dictionaryCreationThreshold;
		}

		public IEqualityComparer<TKey> Comparer => _comparer;

		public TItem this[TKey key]
		{
			get
			{
				if (TryGetValue(key, out TItem item)) return item;
				throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
			}
		}

		public bool Contains(TKey key)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (_dictionary != null) return _dictionary.ContainsKey(key);

			foreach (TItem item in Items)
			{
				if (_comparer.Equals(GetKeyForItem(item), key)) return true;
			}
			return false;
		}

		public bool TryGetValue(TKey key, out TItem item)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (_dictionary != null) return _dictionary.TryGetValue(key, out item!);

			foreach (TItem itemInItems in Items)
			{
				TKey keyInItems = GetKeyForItem(itemInItems);
				if (keyInItems != null && _comparer.Equals(key, keyInItems))
				{
					item = itemInItems;
					return true;
				}
			}

			item = default!;
			return false;
		}

		public bool Remove(TKey key)
		{
			if (key == null) throw new ArgumentNullException("key");

			if (_dictionary != null)
			{
				return _dictionary.TryGetValue(key, out TItem? item) && Remove(item);
			}

			for (int i = 0; i < Items.Count; ++i)
			{
				if (_comparer.Equals(GetKeyForItem(Items[i]), key))
				{
					RemoveItem(i);
					return true;
				}
			}
			return false;
		}

		/// <summary>The dictionary that finds items by key; null as long as there are fewer items than the threshold.</summary>
		protected IDictionary<TKey, TItem>? Dictionary => _dictionary;

		/// <summary>Called by a derived class when the key of an item that is in the collection changes.</summary>
		protected void ChangeItemKey(TItem item, TKey newKey)
		{
			if (!ContainsItem(item)) throw new ArgumentException("The specified item does not exist in this KeyedCollection.", "item");

			TKey oldKey = GetKeyForItem(item);
			if (!_comparer.Equals(oldKey, newKey))
			{
				if (newKey != null) AddKey(newKey, item);
				if (oldKey != null) RemoveKey(oldKey);
			}
		}

		protected override void ClearItems()
		{
			base.ClearItems();
			_dictionary?.Clear();
			_keyCount = 0;
		}

		/// <summary>The key of an item: what a derived class says it is.</summary>
		protected abstract TKey GetKeyForItem(TItem item);

		protected override void InsertItem(int index, TItem item)
		{
			TKey key = GetKeyForItem(item);
			if (key != null) AddKey(key, item);
			base.InsertItem(index, item);
		}

		protected override void RemoveItem(int index)
		{
			TKey key = GetKeyForItem(Items[index]);
			if (key != null) RemoveKey(key);
			base.RemoveItem(index);
		}

		protected override void SetItem(int index, TItem item)
		{
			TKey newKey = GetKeyForItem(item);
			TKey oldKey = GetKeyForItem(Items[index]);

			if (_comparer.Equals(oldKey, newKey))
			{
				if (newKey != null && _dictionary != null) _dictionary[newKey] = item;
			}
			else
			{
				if (newKey != null) AddKey(newKey, item);
				if (oldKey != null) RemoveKey(oldKey);
			}
			base.SetItem(index, item);
		}

		private void AddKey(TKey key, TItem item)
		{
			if (_dictionary != null)
			{
				_dictionary.Add(key, item);
			}
			else if (_keyCount == _threshold)
			{
				CreateDictionary();
				_dictionary!.Add(key, item);
			}
			else
			{
				if (Contains(key)) throw new ArgumentException("An item with the same key has already been added. Key: " + key.ToString(), "key");
				++_keyCount;
			}
		}

		private bool ContainsItem(TItem item)
		{
			TKey key;
			if (_dictionary == null || (key = GetKeyForItem(item)) == null) return Items.Contains(item);
			return _dictionary.TryGetValue(key, out TItem? itemInDictionary) && EqualityComparer<TItem>.Default.Equals(itemInDictionary, item);
		}

		private void CreateDictionary()
		{
			_dictionary = new Dictionary<TKey, TItem>(_comparer);
			foreach (TItem item in Items)
			{
				TKey key = GetKeyForItem(item);
				if (key != null) _dictionary.Add(key, item);
			}
		}

		private void RemoveKey(TKey key)
		{
			if (_dictionary != null) _dictionary.Remove(key);
			else --_keyCount;
		}
	}
}
