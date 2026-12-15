using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using IL2X.Runtime;

namespace System.Runtime.CompilerServices
{
	/// <summary>
	/// Attaches a value to an object: a table from objects, compared as references, to values, that keeps
	/// neither alive. An entry goes away when nothing but the table refers to its key, even when the value
	/// refers to the key; as long as the key is alive, so is the value.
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
			value = Unsafe.As<TValue>(entry)!;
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
			value = Unsafe.As<TValue>(entry)!;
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
				if (_entries.TryGetValue(key, out object? existing)) return Unsafe.As<TValue>(existing)!;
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
			for (int i = 0; i < entries.Length; i++) typed[i] = new KeyValuePair<TKey, TValue>(Unsafe.As<TKey>(entries[i].Key), Unsafe.As<TValue>(entries[i].Value)!);
			return ((IEnumerable<KeyValuePair<TKey, TValue>>)typed).GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	/// <summary>
	/// The entries of a <see cref="ConditionalWeakTable{TKey, TValue}"/>, the same code for every table: a hash
	/// table over the identity of the keys. An entry is an ephemeron of the garbage collector (il2x_gc.h): it
	/// keeps neither its key nor its value alive, and the collector keeps the value alive as long as the key is
	/// and empties both once the key is freed. Entries that were emptied leave the table when it is rebuilt,
	/// which happens when it is full. Not safe for threads; the table locks.
	/// </summary>
	internal sealed class ConditionalWeakEntries
	{
		private sealed class Entry
		{
			// weak slots of the collector, see WeakSlot
			internal nint Key;
			internal nint Value;
			internal readonly int HashCode;
			internal Entry? Next;

			internal Entry(object key, object? value, int hashCode)
			{
				HashCode = hashCode;
				WeakSlot.AddEphemeron(ref Key, ref Value);
				WeakSlot.Set(ref Key, key);
				WeakSlot.Set(ref Value, value);
			}
		}

		private Entry?[] _buckets = new Entry?[8];

		// the entries in the buckets, emptied ones included
		private int _count;

		private Entry? Find(object key, int hashCode)
		{
			for (Entry? entry = _buckets[hashCode & (_buckets.Length - 1)]; entry != null; entry = entry.Next)
			{
				if (entry.HashCode == hashCode && ReferenceEquals(WeakSlot.Get(ref entry.Key), key)) return entry;
			}
			return null;
		}

		internal bool TryGetValue(object key, out object? value)
		{
			Entry? entry = Find(key, RuntimeHelpers.GetHashCode(key));
			value = entry != null ? WeakSlot.Get(ref entry.Value) : null;
			return entry != null;
		}

		/// <summary>Adds the key unless the table has it. Returns whether it was added.</summary>
		internal bool TryAdd(object key, object? value)
		{
			int hashCode = RuntimeHelpers.GetHashCode(key);
			if (Find(key, hashCode) != null) return false;

			if (_count == _buckets.Length) Rebuild();
			var entry = new Entry(key, value, hashCode);
			int bucket = hashCode & (_buckets.Length - 1);
			entry.Next = _buckets[bucket];
			_buckets[bucket] = entry;
			_count++;
			return true;
		}

		/// <summary>Adds the key or replaces its value.</summary>
		internal void Set(object key, object? value)
		{
			Entry? entry = Find(key, RuntimeHelpers.GetHashCode(key));
			if (entry != null) WeakSlot.Set(ref entry.Value, value);
			else TryAdd(key, value);
		}

		internal bool Remove(object key, out object? value)
		{
			int hashCode = RuntimeHelpers.GetHashCode(key);
			int bucket = hashCode & (_buckets.Length - 1);
			Entry? previous = null;
			for (Entry? entry = _buckets[bucket]; entry != null; previous = entry, entry = entry.Next)
			{
				if (entry.HashCode != hashCode || !ReferenceEquals(WeakSlot.Get(ref entry.Key), key)) continue;

				value = WeakSlot.Get(ref entry.Value);
				if (previous != null) previous.Next = entry.Next;
				else _buckets[bucket] = entry.Next;
				_count--;
				return true;
			}
			value = null;
			return false;
		}

		internal void Clear()
		{
			_buckets = new Entry?[8];
			_count = 0;
		}

		/// <summary>The entries whose key is alive.</summary>
		internal KeyValuePair<object, object?>[] ToArray()
		{
			var entries = new KeyValuePair<object, object?>[_count];
			int count = 0;
			for (int bucket = 0; bucket < _buckets.Length; bucket++)
			{
				for (Entry? entry = _buckets[bucket]; entry != null; entry = entry.Next)
				{
					object? key = WeakSlot.Get(ref entry.Key);
					if (key != null) entries[count++] = new KeyValuePair<object, object?>(key, WeakSlot.Get(ref entry.Value));
				}
			}
			if (count != entries.Length) Array.Resize(ref entries, count);
			return entries;
		}

		/// <summary>Drops the entries whose key is gone, and doubles the buckets when more than half are in use after that.</summary>
		private void Rebuild()
		{
			Entry?[] old = _buckets;
			Entry? live = null;
			int count = 0;
			for (int bucket = 0; bucket < old.Length; bucket++)
			{
				Entry? entry = old[bucket];
				while (entry != null)
				{
					Entry? next = entry.Next;
					if (WeakSlot.Get(ref entry.Key) != null)
					{
						entry.Next = live;
						live = entry;
						count++;
					}
					entry = next;
				}
			}

			int length = old.Length;
			if (count * 2 > length) length *= 2;
			var buckets = new Entry?[length];
			while (live != null)
			{
				Entry? next = live.Next;
				int bucket = live.HashCode & (length - 1);
				live.Next = buckets[bucket];
				buckets[bucket] = live;
				live = next;
			}
			_buckets = buckets;
			_count = count;
		}
	}
}
