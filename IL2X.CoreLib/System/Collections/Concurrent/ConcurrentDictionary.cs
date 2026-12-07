using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System.Collections.Concurrent
{
	/// <summary>
	/// A thread-safe dictionary.
	/// Deviation from .NET: locking wraps a <see cref="Dictionary{TKey,TValue}"/> (correct, not lock-free).
	/// </summary>
	public class ConcurrentDictionary<TKey, TValue> : IEnumerable<KeyValuePair<TKey, TValue>> where TKey : notnull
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

		public ConcurrentDictionary(int concurrencyLevel, int capacity)
		{
			_ = concurrencyLevel;
			_map = new Dictionary<TKey, TValue>(capacity);
		}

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
				lock (_lock) return _map[key];
			}
			set
			{
				lock (_lock) _map[key] = value;
			}
		}

		public bool TryAdd(TKey key, TValue value)
		{
			lock (_lock) return _map.TryAdd(key, value);
		}

		public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			lock (_lock) return _map.TryGetValue(key, out value);
		}

		public bool TryRemove(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			lock (_lock) return _map.Remove(key, out value);
		}

		public bool ContainsKey(TKey key)
		{
			lock (_lock) return _map.ContainsKey(key);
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
			// a snapshot so enumeration is not concurrent with writers of this instance
			return ((IEnumerable<KeyValuePair<TKey, TValue>>)ToArray()).GetEnumerator();
		}

		System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
	}
}
