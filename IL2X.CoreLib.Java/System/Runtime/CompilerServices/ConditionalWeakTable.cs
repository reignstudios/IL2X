using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using IL2X.Java.Lang.Ref;

namespace System.Runtime.CompilerServices
{
	/// <summary>
	/// Attaches a value to an object: a table from objects, compared as references, to values, that does not
	/// keep the key alive. An entry goes away when nothing but the table refers to its key; as long as the
	/// key is alive, so is the value.
	///
	/// Deviation from .NET: the table keeps the value alive, so an entry whose value refers to its key never
	/// goes away. The JVM has no reference that lives exactly as long as another object.
	/// </summary>
	public sealed class ConditionalWeakTable<TKey, TValue> : IEnumerable<KeyValuePair<TKey, TValue>>
		where TKey : class
		where TValue : class?
	{
		/// <summary>Makes the value of a key that has none, for <see cref="GetValue"/>.</summary>
		public delegate TValue CreateValueCallback(TKey key);

		// guarded by its own lock
		private readonly ConditionalWeakEntries _entries = new ConditionalWeakEntries();

		public ConditionalWeakTable()
		{
		}

		public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			bool found;
			object? entry;
			lock (_entries) found = _entries.TryGetValue(key, out entry);
			value = (TValue)entry!;
			return found;
		}

		/// <summary>Adds a key, which must not be in the table.</summary>
		public void Add(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries)
			{
				if (!_entries.TryAdd(key, value)) throw new ArgumentException("An item with the same key has already been added.", "key");
			}
		}

		/// <summary>Adds the key when the table does not have it. Returns whether it was added.</summary>
		public bool TryAdd(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries) return _entries.TryAdd(key, value);
		}

		public void AddOrUpdate(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries) _entries.Set(key, value);
		}

		public bool Remove(TKey key)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries) return _entries.Remove(key, out _);
		}

		/// <summary>Removes the key and hands out the value it had.</summary>
		public bool Remove(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			bool found;
			object? entry;
			lock (_entries) found = _entries.Remove(key, out entry);
			value = (TValue)entry!;
			return found;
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
			return GetOrAdd(key, createValueCallback(key));
		}

		/// <summary>The value of the key; the given one when the key has none, which is added then.</summary>
		public TValue GetOrAdd(TKey key, TValue value)
		{
			if (key == null) throw new ArgumentNullException("key");
			lock (_entries)
			{
				if (_entries.TryGetValue(key, out object? existing)) return (TValue)existing!;
				_entries.TryAdd(key, value);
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

		/// <summary>Goes over the entries the table has at the time of the call, whose keys stay alive meanwhile.</summary>
		public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
		{
			KeyValuePair<object, object?>[] entries;
			lock (_entries) entries = _entries.ToArray();

			var typed = new KeyValuePair<TKey, TValue>[entries.Length];
			for (int i = 0; i < entries.Length; i++) typed[i] = new KeyValuePair<TKey, TValue>((TKey)entries[i].Key, (TValue)entries[i].Value!);
			return ((IEnumerable<KeyValuePair<TKey, TValue>>)typed).GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	/// <summary>
	/// The entries of a <see cref="ConditionalWeakTable{TKey, TValue}"/>, the same code for every table: a hash
	/// table over the identity of the keys. An entry holds its key through a weak reference of the JVM and its
	/// value as it is. The JVM puts the reference of a key it freed into a queue, and those entries leave the
	/// table at the next call, and when the program asks for a collection (<see cref="TidyAll"/>). Not safe
	/// for threads; the table locks.
	/// </summary>
	internal sealed class ConditionalWeakEntries
	{
		private sealed class Entry
		{
			internal readonly JavaWeakReference Key;
			internal object? Value;
			internal readonly int HashCode;
			internal Entry? Next;

			internal Entry(JavaWeakReference key, object? value, int hashCode)
			{
				Key = key;
				Value = value;
				HashCode = hashCode;
			}
		}

		// every table there is, held weakly
		private sealed class Table
		{
			internal readonly JavaWeakReference Entries;
			internal Table? Next;

			internal Table(ConditionalWeakEntries entries, Table? next)
			{
				Entries = JavaWeakReference.Create(entries);
				Next = next;
			}
		}

		private static readonly object s_gate = new object();
		private static Table? s_tables;
		private static int s_tableCount;

		internal ConditionalWeakEntries()
		{
			lock (s_gate)
			{
				s_tables = new Table(this, s_tables);
				++s_tableCount;
			}
		}

		/// <summary>
		/// Takes the entries of freed keys out of every table, so that their values can go with the next
		/// collection, and says whether there was one. Called by GC.Collect.
		/// </summary>
		internal static bool TidyAll()
		{
			ConditionalWeakEntries?[] tables;
			lock (s_gate)
			{
				if (s_tables == null) return false;
				tables = new ConditionalWeakEntries?[s_tableCount];
				int count = 0;
				Table? before = null;
				for (Table? table = s_tables; table != null; table = table.Next)
				{
					var entries = (ConditionalWeakEntries?)table.Entries.Get();
					if (entries == null)
					{
						// the table is gone
						if (before == null) s_tables = table.Next;
						else before.Next = table.Next;
						--s_tableCount;
						continue;
					}
					tables[count++] = entries;
					before = table;
				}
			}

			bool any = false;
			foreach (var entries in tables)
			{
				if (entries == null) break;
				lock (entries) any |= entries.Tidy();
			}
			return any;
		}

		private Entry?[] _buckets = new Entry?[8];
		private readonly ReferenceQueue _freed = ReferenceQueue.Create();

		// the entries of the table, those of freed keys included until they are taken out
		private int _count;

		/// <summary>Takes out the entries whose keys the JVM has freed.</summary>
		private bool Tidy()
		{
			object? freed;
			bool any = false;
			while ((freed = _freed.Poll()) != null)
			{
				any = true;
				for (int i = 0; i < _buckets.Length; i++)
				{
					Entry? before = null;
					for (Entry? entry = _buckets[i]; entry != null; entry = entry.Next)
					{
						if ((object)entry.Key == freed)
						{
							if (before == null) _buckets[i] = entry.Next;
							else before.Next = entry.Next;
							--_count;
							i = _buckets.Length;
							break;
						}
						before = entry;
					}
				}
			}
			return any;
		}

		private Entry? Find(object key, int hashCode)
		{
			for (Entry? entry = _buckets[(hashCode & 0x7FFFFFFF) % _buckets.Length]; entry != null; entry = entry.Next)
			{
				if (entry.HashCode == hashCode && entry.Key.Get() == key) return entry;
			}
			return null;
		}

		internal bool TryGetValue(object key, out object? value)
		{
			Tidy();
			Entry? entry = Find(key, RuntimeHelpers.GetHashCode(key));
			value = entry?.Value;
			return entry != null;
		}

		internal bool TryAdd(object key, object? value)
		{
			Tidy();
			int hashCode = RuntimeHelpers.GetHashCode(key);
			if (Find(key, hashCode) != null) return false;

			if (_count >= _buckets.Length * 2) Grow();
			int bucket = (hashCode & 0x7FFFFFFF) % _buckets.Length;
			var entry = new Entry(JavaWeakReference.Create(key, _freed), value, hashCode);
			entry.Next = _buckets[bucket];
			_buckets[bucket] = entry;
			++_count;
			return true;
		}

		internal void Set(object key, object? value)
		{
			Tidy();
			Entry? entry = Find(key, RuntimeHelpers.GetHashCode(key));
			if (entry != null) entry.Value = value;
			else TryAdd(key, value);
		}

		internal bool Remove(object key, out object? value)
		{
			Tidy();
			int hashCode = RuntimeHelpers.GetHashCode(key);
			int bucket = (hashCode & 0x7FFFFFFF) % _buckets.Length;
			Entry? before = null;
			for (Entry? entry = _buckets[bucket]; entry != null; entry = entry.Next)
			{
				if (entry.HashCode == hashCode && entry.Key.Get() == key)
				{
					if (before == null) _buckets[bucket] = entry.Next;
					else before.Next = entry.Next;
					--_count;
					value = entry.Value;
					return true;
				}
				before = entry;
			}
			value = null;
			return false;
		}

		internal void Clear()
		{
			_buckets = new Entry?[8];
			_count = 0;
		}

		internal KeyValuePair<object, object?>[] ToArray()
		{
			Tidy();
			var entries = new List<KeyValuePair<object, object?>>();
			for (int i = 0; i < _buckets.Length; i++)
			{
				for (Entry? entry = _buckets[i]; entry != null; entry = entry.Next)
				{
					object? key = entry.Key.Get();
					if (key != null) entries.Add(new KeyValuePair<object, object?>(key, entry.Value));
				}
			}
			return entries.ToArray();
		}

		private void Grow()
		{
			var buckets = new Entry?[_buckets.Length * 2];
			for (int i = 0; i < _buckets.Length; i++)
			{
				Entry? entry = _buckets[i];
				while (entry != null)
				{
					Entry? next = entry.Next;
					int bucket = (entry.HashCode & 0x7FFFFFFF) % buckets.Length;
					entry.Next = buckets[bucket];
					buckets[bucket] = entry;
					entry = next;
				}
			}
			_buckets = buckets;
		}
	}
}
