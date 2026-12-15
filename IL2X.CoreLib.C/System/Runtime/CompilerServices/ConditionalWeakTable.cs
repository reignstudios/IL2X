using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System.Runtime.CompilerServices
{
	/// <summary>
	/// Attaches a value to an object: a table from objects, compared as references, to values.
	///
	/// Deviation from .NET: the table keeps its keys and values alive. In .NET an entry goes away when
	/// nothing but the table refers to its key; here it stays until it is removed, so a table that is never
	/// cleaned up grows with every key it was given (see WeakReference for the same deviation).
	/// </summary>
	public sealed class ConditionalWeakTable<TKey, TValue> : IEnumerable<KeyValuePair<TKey, TValue>>
		where TKey : class
		where TValue : class?
	{
		/// <summary>Makes the value of a key that has none, for <see cref="GetValue"/>.</summary>
		public delegate TValue CreateValueCallback(TKey key);

		// guarded by its own lock
		private readonly Dictionary<object, TValue> _entries = new Dictionary<object, TValue>(ReferenceEqualityComparer.Instance);

		public ConditionalWeakTable()
		{
		}

		public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries) return _entries.TryGetValue(key, out value);
		}

		/// <summary>Adds a key, which must not be in the table.</summary>
		public void Add(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries)
			{
				if (_entries.ContainsKey(key)) throw new ArgumentException("An item with the same key has already been added.", "key");
				_entries.Add(key, value);
			}
		}

		/// <summary>Adds the key when the table does not have it. Returns whether it was added.</summary>
		public bool TryAdd(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries)
			{
				if (_entries.ContainsKey(key)) return false;
				_entries.Add(key, value);
				return true;
			}
		}

		public void AddOrUpdate(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries) _entries[key] = value;
		}

		public bool Remove(TKey key)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries) return _entries.Remove(key);
		}

		/// <summary>Removes the key and hands out the value it had.</summary>
		public bool Remove(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries) return _entries.Remove(key, out value);
		}

		public void Clear()
		{
			lock (_entries) _entries.Clear();
		}

		/// <summary>
		/// The value of the key; made by the callback when the key has none. The callback runs outside the
		/// lock of the table: when another thread adds the key in the meantime, its value is the result and
		/// the one the callback made is dropped.
		/// </summary>
		public TValue GetValue(TKey key, CreateValueCallback createValueCallback)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (createValueCallback == null) throw new ArgumentNullException("createValueCallback");

			if (TryGetValue(key, out TValue? existing)) return existing;

			TValue created = createValueCallback(key);
			lock (_entries)
			{
				if (_entries.TryGetValue(key, out existing)) return existing;
				_entries.Add(key, created);
				return created;
			}
		}

		/// <summary>The value of the key; the given one when the key has none, which is added then.</summary>
		public TValue GetOrAdd(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries)
			{
				if (_entries.TryGetValue(key, out TValue? existing)) return existing;
				_entries.Add(key, value);
				return value;
			}
		}

		public TValue GetOrAdd(TKey key, Func<TKey, TValue> valueFactory)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (valueFactory == null) throw new ArgumentNullException("valueFactory");

			if (TryGetValue(key, out TValue? existing)) return existing;

			TValue created = valueFactory(key);
			lock (_entries)
			{
				if (_entries.TryGetValue(key, out existing)) return existing;
				_entries.Add(key, created);
				return created;
			}
		}

		/// <summary>Goes over the entries the table has at the time of the call.</summary>
		public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
		{
			KeyValuePair<TKey, TValue>[] entries;
			lock (_entries)
			{
				entries = new KeyValuePair<TKey, TValue>[_entries.Count];
				int index = 0;
				foreach (KeyValuePair<object, TValue> entry in _entries) entries[index++] = new KeyValuePair<TKey, TValue>((TKey)entry.Key, entry.Value);
			}
			return ((IEnumerable<KeyValuePair<TKey, TValue>>)entries).GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}
}
