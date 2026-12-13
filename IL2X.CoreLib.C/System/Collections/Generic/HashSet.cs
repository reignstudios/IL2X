namespace System.Collections.Generic
{
	/// <summary>
	/// A set of values without duplicates.
	///
	/// It works like the hash set of .NET (and like <see cref="Dictionary{TKey, TValue}"/>): buckets, entries in
	/// insertion order and a list of freed entries that are used again first. The set operations follow the
	/// same steps as in .NET, so enumeration gives the same order as there. As in .NET, Remove and Clear do not
	/// invalidate enumerators, and null is a valid element.
	///
	/// Deviation from .NET: there is no serialization and no CreateSetComparer.
	/// </summary>
	public class HashSet<T> : ISet<T>, IReadOnlySet<T>
	{
		// a set that ends up this many times larger than its elements need after construction is trimmed
		private const int ShrinkThreshold = 3;

		// Entry.Next of a free entry is this minus the index of the next free entry (so it is always below -1).
		private const int StartOfFreeList = -3;

		private int[]? _buckets; // 1 based index of the first entry of a chain; 0 for an empty bucket
		private Entry[]? _entries;
		private int _count; // number of entries used so far, free ones included
		private int _freeList;
		private int _freeCount;
		private int _version;
		private IEqualityComparer<T>? _comparer; // null for the default comparer

		private struct Entry
		{
			public int HashCode;

			/// <summary>
			/// Index of the next entry of the chain, -1 at its end. Entries on the free list hold
			/// StartOfFreeList minus the index of the next free entry: -2 at the end of that list.
			/// </summary>
			public int Next;

			public T Value;
		}

		public HashSet() : this((IEqualityComparer<T>?)null)
		{
		}

		public HashSet(IEqualityComparer<T>? comparer)
		{
			if (comparer != null && (object)comparer != EqualityComparer<T>.Default) _comparer = comparer;
		}

		public HashSet(int capacity) : this(capacity, null)
		{
		}

		public HashSet(IEnumerable<T> collection) : this(collection, null)
		{
		}

		public HashSet(IEnumerable<T> collection, IEqualityComparer<T>? comparer) : this(comparer)
		{
			if (collection == null) throw new ArgumentNullException("collection");

			if (collection is HashSet<T> otherAsHashSet && EqualityComparersAreEqual(this, otherAsHashSet))
			{
				ConstructFrom(otherAsHashSet);
			}
			else
			{
				// The count of the collection saves resizes. It may contain duplicates, so the set is trimmed
				// when it turns out much too large.
				if (collection is ICollection<T> coll)
				{
					int count = coll.Count;
					if (count > 0) Initialize(count);
				}

				UnionWith(collection);

				if (_count > 0 && _entries!.Length / _count > ShrinkThreshold) TrimExcess();
			}
		}

		public HashSet(int capacity, IEqualityComparer<T>? comparer) : this(comparer)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
			if (capacity > 0) Initialize(capacity);
		}

		/// <summary>Copies a set with the same comparer: the table as it is when it is not much too large, otherwise its elements.</summary>
		private void ConstructFrom(HashSet<T> source)
		{
			if (source.Count == 0) return;

			int capacity = source._buckets!.Length;
			int threshold = HashHelpers.ExpandPrime(source.Count + 1);

			if (threshold >= capacity)
			{
				_buckets = (int[])source._buckets.Clone();
				_entries = (Entry[])source._entries!.Clone();
				_freeList = source._freeList;
				_freeCount = source._freeCount;
				_count = source._count;
			}
			else
			{
				Initialize(source.Count);

				Entry[]? entries = source._entries;
				for (int i = 0; i < source._count; ++i)
				{
					ref Entry entry = ref entries![i];
					if (entry.Next >= -1) AddIfNotPresent(entry.Value, out _);
				}
			}
		}

		public int Count => _count - _freeCount;

		/// <summary>The number of elements the set can hold without growing.</summary>
		public int Capacity => _entries == null ? 0 : _entries.Length;

		public IEqualityComparer<T> Comparer => _comparer ?? EqualityComparer<T>.Default;

		bool ICollection<T>.IsReadOnly => false;

		// ---- elements ----

		/// <summary>Adds the element unless the set has it already; returns whether it was added.</summary>
		public bool Add(T item) => AddIfNotPresent(item, out _);

		void ICollection<T>.Add(T item) => AddIfNotPresent(item, out _);

		public bool Contains(T item) => FindItemIndex(item) >= 0;

		/// <summary>Finds the element of the set that equals the given value, which may be another object than the value.</summary>
		public bool TryGetValue(T equalValue, out T actualValue)
		{
			if (_buckets != null)
			{
				int index = FindItemIndex(equalValue);
				if (index >= 0)
				{
					actualValue = _entries![index].Value;
					return true;
				}
			}

			actualValue = default!;
			return false;
		}

		public bool Remove(T item)
		{
			int[]? buckets = _buckets;
			if (buckets != null)
			{
				Entry[] entries = _entries!;
				IEqualityComparer<T>? comparer = _comparer;
				uint collisionCount = 0;
				int last = -1;
				int hashCode = item != null ? (comparer == null ? ComparerHelpers.DefaultHashCode(item) : comparer.GetHashCode(item)) : 0;
				ref int bucket = ref buckets[(uint)hashCode % (uint)buckets.Length];
				int i = bucket - 1;

				while (i >= 0)
				{
					ref Entry entry = ref entries[i];
					if (entry.HashCode == hashCode && (comparer == null ? ComparerHelpers.DefaultEquals(entry.Value, item) : comparer.Equals(entry.Value, item)))
					{
						if (last < 0) bucket = entry.Next + 1;
						else entries[last].Next = entry.Next;

						// the entry becomes the head of the free list; its value is released for the collector
						entry.Next = StartOfFreeList - _freeList;
						entry.Value = default!;
						_freeList = i;
						++_freeCount;
						return true;
					}

					last = i;
					i = entry.Next;

					// a chain longer than the table means it has a cycle, which only concurrent writers can cause
					if (++collisionCount > (uint)entries.Length) throw ConcurrentOperation();
				}
			}
			return false;
		}

		/// <summary>Removes every element the predicate matches and returns how many there were.</summary>
		public int RemoveWhere(Predicate<T> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			Entry[]? entries = _entries;
			int numRemoved = 0;
			for (int i = 0; i < _count; ++i)
			{
				ref Entry entry = ref entries![i];
				if (entry.Next >= -1)
				{
					// a copy, because the predicate may remove the element itself
					T value = entry.Value;
					if (match(value) && Remove(value)) ++numRemoved;
				}
			}
			return numRemoved;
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

		public void CopyTo(T[] array) => CopyTo(array, 0, Count);

		public void CopyTo(T[] array, int arrayIndex) => CopyTo(array, arrayIndex, Count);

		public void CopyTo(T[] array, int arrayIndex, int count)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (arrayIndex < 0) throw new ArgumentOutOfRangeException("arrayIndex");
			if (count < 0) throw new ArgumentOutOfRangeException("count");
			if (arrayIndex > array.Length || count > array.Length - arrayIndex) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");

			Entry[]? entries = _entries;
			for (int i = 0; i < _count && count != 0; ++i)
			{
				ref Entry entry = ref entries![i];
				if (entry.Next >= -1)
				{
					array[arrayIndex++] = entry.Value;
					--count;
				}
			}
		}

		// ---- set operations ----

		/// <summary>Adds the elements of the other collection.</summary>
		public void UnionWith(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			foreach (T item in other) AddIfNotPresent(item, out _);
		}

		/// <summary>Keeps only the elements that are in the other collection as well.</summary>
		public void IntersectWith(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			// nothing to do for an empty set and for the set itself
			if (Count == 0 || (object)other == this) return;

			if (other is ICollection<T> otherAsCollection)
			{
				if (otherAsCollection.Count == 0)
				{
					Clear();
					return;
				}

				// a set with the same comparer can be asked directly
				if (other is HashSet<T> otherAsSet && EqualityComparersAreEqual(this, otherAsSet))
				{
					IntersectWithHashSetWithSameComparer(otherAsSet);
					return;
				}
			}

			IntersectWithEnumerable(other);
		}

		/// <summary>Removes the elements of the other collection.</summary>
		public void ExceptWith(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			if (Count == 0) return;

			if ((object)other == this)
			{
				Clear();
				return;
			}

			foreach (T element in other) Remove(element);
		}

		/// <summary>Keeps the elements that are in this set or in the other collection, but not in both.</summary>
		public void SymmetricExceptWith(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			if (Count == 0)
			{
				UnionWith(other);
				return;
			}

			if ((object)other == this)
			{
				Clear();
				return;
			}

			// a set with the same comparer has no duplicates, which makes one pass enough
			if (other is HashSet<T> otherAsSet && EqualityComparersAreEqual(this, otherAsSet)) SymmetricExceptWithUniqueHashSet(otherAsSet);
			else SymmetricExceptWithEnumerable(other);
		}

		public bool IsSubsetOf(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			if (Count == 0 || (object)other == this) return true;

			if (other is HashSet<T> otherAsSet && EqualityComparersAreEqual(this, otherAsSet))
			{
				if (Count > otherAsSet.Count) return false;
				return IsSubsetOfHashSetWithSameComparer(otherAsSet);
			}

			CheckUniqueAndUnfoundElements(other, false, out int uniqueCount, out int unfoundCount);
			return uniqueCount == Count && unfoundCount >= 0;
		}

		public bool IsProperSubsetOf(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			if ((object)other == this) return false;

			if (other is ICollection<T> otherAsCollection)
			{
				// no set is a proper subset of an empty set; the empty set is one of every other set
				if (otherAsCollection.Count == 0) return false;
				if (Count == 0) return otherAsCollection.Count > 0;

				if (other is HashSet<T> otherAsSet && EqualityComparersAreEqual(this, otherAsSet))
				{
					if (Count >= otherAsSet.Count) return false;
					return IsSubsetOfHashSetWithSameComparer(otherAsSet);
				}
			}

			CheckUniqueAndUnfoundElements(other, false, out int uniqueCount, out int unfoundCount);
			return uniqueCount == Count && unfoundCount > 0;
		}

		public bool IsSupersetOf(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			if ((object)other == this) return true;

			if (other is ICollection<T> otherAsCollection)
			{
				if (otherAsCollection.Count == 0) return true;

				if (other is HashSet<T> otherAsSet && EqualityComparersAreEqual(this, otherAsSet) && otherAsSet.Count > Count) return false;
			}

			foreach (T element in other)
			{
				if (!Contains(element)) return false;
			}
			return true;
		}

		public bool IsProperSupersetOf(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			if (Count == 0 || (object)other == this) return false;

			if (other is ICollection<T> otherAsCollection)
			{
				// this set has at least one element
				if (otherAsCollection.Count == 0) return true;

				if (other is HashSet<T> otherAsSet && EqualityComparersAreEqual(this, otherAsSet))
				{
					if (otherAsSet.Count >= Count) return false;
					return otherAsSet.IsSubsetOfHashSetWithSameComparer(this);
				}
			}

			CheckUniqueAndUnfoundElements(other, true, out int uniqueCount, out int unfoundCount);
			return uniqueCount < Count && unfoundCount == 0;
		}

		/// <summary>This set and the other collection have at least one element in common.</summary>
		public bool Overlaps(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			if (Count == 0) return false;
			if ((object)other == this) return true;

			foreach (T element in other)
			{
				if (Contains(element)) return true;
			}
			return false;
		}

		/// <summary>This set and the other collection have the same elements; duplicates in the collection do not matter.</summary>
		public bool SetEquals(IEnumerable<T> other)
		{
			if (other == null) throw new ArgumentNullException("other");

			if ((object)other == this) return true;

			if (other is HashSet<T> otherAsSet && EqualityComparersAreEqual(this, otherAsSet))
			{
				if (Count != otherAsSet.Count) return false;
				return IsSubsetOfHashSetWithSameComparer(otherAsSet);
			}

			if (Count == 0 && other is ICollection<T> otherAsCollection && otherAsCollection.Count > 0) return false;

			CheckUniqueAndUnfoundElements(other, true, out int uniqueCount, out int unfoundCount);
			return uniqueCount == Count && unfoundCount == 0;
		}

		// ---- capacity ----

		/// <summary>Makes room for at least the given number of elements and returns the new capacity.</summary>
		public int EnsureCapacity(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");

			int currentCapacity = _entries == null ? 0 : _entries.Length;
			if (currentCapacity >= capacity) return currentCapacity;

			if (_buckets == null) return Initialize(capacity);

			int newSize = HashHelpers.GetPrime(capacity);
			Resize(newSize);
			return newSize;
		}

		/// <summary>Shrinks the table to the size that fits the elements it has. Entries are packed, which removes the free list.</summary>
		public void TrimExcess() => TrimExcess(Count);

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
			int[] buckets = _buckets!;
			Entry[] entries = _entries!;
			int count = 0;
			for (int i = 0; i < oldCount; ++i)
			{
				if (oldEntries![i].Next >= -1)
				{
					ref Entry entry = ref entries[count];
					entry = oldEntries[i];
					ref int bucket = ref buckets[(uint)entry.HashCode % (uint)buckets.Length];
					entry.Next = bucket - 1;
					bucket = count + 1;
					++count;
				}
			}

			_count = count;
			_freeCount = 0;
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

		private void Resize(int newSize)
		{
			Entry[] entries = new Entry[newSize];
			int count = _count;
			Array.Copy(_entries!, 0, entries, 0, count);

			// free entries keep their place and their link, so the free list survives
			int[] buckets = new int[newSize];
			for (int i = 0; i < count; ++i)
			{
				ref Entry entry = ref entries[i];
				if (entry.Next >= -1)
				{
					ref int bucket = ref buckets[(uint)entry.HashCode % (uint)newSize];
					entry.Next = bucket - 1;
					bucket = i + 1;
				}
			}

			_buckets = buckets;
			_entries = entries;
		}

		/// <summary>The index of the entry of the element, or -1.</summary>
		private int FindItemIndex(T item)
		{
			int[]? buckets = _buckets;
			if (buckets == null) return -1;

			Entry[] entries = _entries!;
			IEqualityComparer<T>? comparer = _comparer;
			uint collisionCount = 0;

			if (comparer == null)
			{
				int hashCode = ComparerHelpers.DefaultHashCode(item);
				int i = buckets[(uint)hashCode % (uint)buckets.Length] - 1;
				while (i >= 0)
				{
					ref Entry entry = ref entries[i];
					if (entry.HashCode == hashCode && ComparerHelpers.DefaultEquals(entry.Value, item)) return i;

					i = entry.Next;
					if (++collisionCount > (uint)entries.Length) throw ConcurrentOperation();
				}
			}
			else
			{
				int hashCode = item != null ? comparer.GetHashCode(item) : 0;
				int i = buckets[(uint)hashCode % (uint)buckets.Length] - 1;
				while (i >= 0)
				{
					ref Entry entry = ref entries[i];
					if (entry.HashCode == hashCode && comparer.Equals(entry.Value, item)) return i;

					i = entry.Next;
					if (++collisionCount > (uint)entries.Length) throw ConcurrentOperation();
				}
			}
			return -1;
		}

		/// <summary>Adds the value unless it is there. Either way, location is the index of its entry.</summary>
		private bool AddIfNotPresent(T value, out int location)
		{
			if (_buckets == null) Initialize(0);
			int[] buckets = _buckets!;
			Entry[] entries = _entries!;
			IEqualityComparer<T>? comparer = _comparer;
			uint collisionCount = 0;
			int hashCode = value != null ? (comparer == null ? ComparerHelpers.DefaultHashCode(value) : comparer.GetHashCode(value)) : 0;
			int bucketIndex = (int)((uint)hashCode % (uint)buckets.Length);
			int i = buckets[bucketIndex] - 1;

			while (i >= 0)
			{
				ref Entry existing = ref entries[i];
				if (existing.HashCode == hashCode && (comparer == null ? ComparerHelpers.DefaultEquals(existing.Value, value) : comparer.Equals(existing.Value, value)))
				{
					location = i;
					return false;
				}

				i = existing.Next;
				if (++collisionCount > (uint)entries.Length) throw ConcurrentOperation();
			}

			int index;
			if (_freeCount > 0)
			{
				index = _freeList;
				--_freeCount;
				_freeList = StartOfFreeList - entries[index].Next;
			}
			else
			{
				int count = _count;
				if (count == entries.Length)
				{
					Resize(HashHelpers.ExpandPrime(count));
					buckets = _buckets!;
					entries = _entries!;
					bucketIndex = (int)((uint)hashCode % (uint)buckets.Length);
				}
				index = count;
				_count = count + 1;
			}

			ref Entry entry = ref entries[index];
			entry.HashCode = hashCode;
			entry.Next = buckets[bucketIndex] - 1;
			entry.Value = value;
			buckets[bucketIndex] = index + 1;
			++_version;
			location = index;
			return true;
		}

		private bool IsSubsetOfHashSetWithSameComparer(HashSet<T> other)
		{
			foreach (T item in this)
			{
				if (!other.Contains(item)) return false;
			}
			return true;
		}

		private void IntersectWithHashSetWithSameComparer(HashSet<T> other)
		{
			Entry[]? entries = _entries;
			for (int i = 0; i < _count; ++i)
			{
				ref Entry entry = ref entries![i];
				if (entry.Next >= -1)
				{
					T item = entry.Value;
					if (!other.Contains(item)) Remove(item);
				}
			}
		}

		/// <summary>Marks the entries of the elements found in the other collection, then removes the unmarked ones.</summary>
		private void IntersectWithEnumerable(IEnumerable<T> other)
		{
			int originalCount = _count;
			bool[] marked = new bool[originalCount];

			foreach (T item in other)
			{
				int index = FindItemIndex(item);
				if (index >= 0 && index < originalCount) marked[index] = true;
			}

			for (int i = 0; i < originalCount; ++i)
			{
				ref Entry entry = ref _entries![i];
				if (entry.Next >= -1 && !marked[i]) Remove(entry.Value);
			}
		}

		private void SymmetricExceptWithUniqueHashSet(HashSet<T> other)
		{
			foreach (T item in other)
			{
				if (!Remove(item)) AddIfNotPresent(item, out _);
			}
		}

		/// <summary>
		/// The other collection may have duplicates: its elements are added first, remembering which entries they
		/// went to, and the elements that were in this set before and showed up in the collection are removed last.
		/// </summary>
		private void SymmetricExceptWithEnumerable(IEnumerable<T> other)
		{
			int originalCount = _count;
			bool[] itemsToRemove = new bool[originalCount];
			bool[] itemsAddedFromOther = new bool[originalCount];

			foreach (T item in other)
			{
				if (AddIfNotPresent(item, out int location))
				{
					// New elements go to freed entries first, which are below originalCount. They must not be
					// removed when the collection has them twice.
					if (location < originalCount) itemsAddedFromOther[location] = true;
				}
				else if (location < originalCount && !itemsAddedFromOther[location])
				{
					itemsToRemove[location] = true;
				}
			}

			for (int i = 0; i < originalCount; ++i)
			{
				if (itemsToRemove[i]) Remove(_entries![i].Value);
			}
		}

		/// <summary>
		/// Counts the distinct elements of the other collection that are in this set (uniqueCount) and its elements
		/// that are not (unfoundCount; with returnIfUnfound the count stops at the first one).
		/// </summary>
		private void CheckUniqueAndUnfoundElements(IEnumerable<T> other, bool returnIfUnfound, out int uniqueCount, out int unfoundCount)
		{
			if (_count == 0)
			{
				// all that matters is whether the other collection has an element at all
				int numElementsInOther = 0;
				foreach (T item in other)
				{
					++numElementsInOther;
					break;
				}

				uniqueCount = 0;
				unfoundCount = numElementsInOther;
				return;
			}

			int originalCount = _count;
			bool[] marked = new bool[originalCount];
			int unfound = 0;
			int uniqueFound = 0;

			foreach (T item in other)
			{
				int index = FindItemIndex(item);
				if (index >= 0)
				{
					if (!marked[index])
					{
						marked[index] = true;
						++uniqueFound;
					}
				}
				else
				{
					++unfound;
					if (returnIfUnfound) break;
				}
			}

			uniqueCount = uniqueFound;
			unfoundCount = unfound;
		}

		private static bool EqualityComparersAreEqual(HashSet<T> set1, HashSet<T> set2)
		{
			return set1.Comparer.Equals(set2.Comparer);
		}

		private static Exception ConcurrentOperation()
		{
			return new InvalidOperationException("Operations that change non-concurrent collections must have exclusive access. A concurrent update was performed on this collection and corrupted its state. The collection's state is no longer correct.");
		}

		// ---- enumeration ----

		public Enumerator GetEnumerator() => new Enumerator(this);

		IEnumerator<T> IEnumerable<T>.GetEnumerator() => new Enumerator(this);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);

		public struct Enumerator : IEnumerator<T>
		{
			private readonly HashSet<T> _hashSet;
			private readonly int _version;
			private int _index;
			private T _current;

			internal Enumerator(HashSet<T> hashSet)
			{
				_hashSet = hashSet;
				_version = hashSet._version;
				_index = 0;
				_current = default!;
			}

			public bool MoveNext()
			{
				if (_version != _hashSet._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");

				// unsigned: _index is _count + 1 after the end, which is negative when _count is int.MaxValue
				while ((uint)_index < (uint)_hashSet._count)
				{
					ref Entry entry = ref _hashSet._entries![_index++];
					if (entry.Next >= -1)
					{
						_current = entry.Value;
						return true;
					}
				}

				_index = _hashSet._count + 1;
				_current = default!;
				return false;
			}

			public T Current => _current;

			public void Dispose()
			{
			}

			object? IEnumerator.Current
			{
				get
				{
					if (_index == 0 || _index == _hashSet._count + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return _current;
				}
			}

			void IEnumerator.Reset()
			{
				if (_version != _hashSet._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
				_index = 0;
				_current = default!;
			}
		}
	}
}
