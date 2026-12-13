namespace System.Collections.Generic
{
	// The generic collection interfaces, with the members they have in .NET.
	// Deviation from .NET: variance is declared but not honored by runtime casts (see IEnumerable<T>), and
	// arrays do not implement these interfaces yet.

	public interface ICollection<T> : IEnumerable<T>
	{
		int Count { get; }
		bool IsReadOnly { get; }

		void Add(T item);
		void Clear();
		bool Contains(T item);
		void CopyTo(T[] array, int arrayIndex);
		bool Remove(T item);
	}

	public interface IList<T> : ICollection<T>
	{
		T this[int index] { get; set; }

		int IndexOf(T item);
		void Insert(int index, T item);
		void RemoveAt(int index);
	}

	public interface IReadOnlyCollection<out T> : IEnumerable<T>
	{
		int Count { get; }
	}

	public interface IReadOnlyList<out T> : IReadOnlyCollection<T>
	{
		T this[int index] { get; }
	}

	public interface IDictionary<TKey, TValue> : ICollection<KeyValuePair<TKey, TValue>>
	{
		TValue this[TKey key] { get; set; }

		ICollection<TKey> Keys { get; }
		ICollection<TValue> Values { get; }

		void Add(TKey key, TValue value);
		bool ContainsKey(TKey key);
		bool Remove(TKey key);
		bool TryGetValue(TKey key, out TValue value);
	}

	public interface IReadOnlyDictionary<TKey, TValue> : IReadOnlyCollection<KeyValuePair<TKey, TValue>>
	{
		TValue this[TKey key] { get; }

		IEnumerable<TKey> Keys { get; }
		IEnumerable<TValue> Values { get; }

		bool ContainsKey(TKey key);
		bool TryGetValue(TKey key, out TValue value);
	}

	public interface ISet<T> : ICollection<T>
	{
		new bool Add(T item);

		void UnionWith(IEnumerable<T> other);
		void IntersectWith(IEnumerable<T> other);
		void ExceptWith(IEnumerable<T> other);
		void SymmetricExceptWith(IEnumerable<T> other);

		bool IsSubsetOf(IEnumerable<T> other);
		bool IsSupersetOf(IEnumerable<T> other);
		bool IsProperSupersetOf(IEnumerable<T> other);
		bool IsProperSubsetOf(IEnumerable<T> other);
		bool Overlaps(IEnumerable<T> other);
		bool SetEquals(IEnumerable<T> other);
	}

	public interface IReadOnlySet<T> : IReadOnlyCollection<T>
	{
		bool Contains(T item);

		bool IsProperSubsetOf(IEnumerable<T> other);
		bool IsProperSupersetOf(IEnumerable<T> other);
		bool IsSubsetOf(IEnumerable<T> other);
		bool IsSupersetOf(IEnumerable<T> other);
		bool Overlaps(IEnumerable<T> other);
		bool SetEquals(IEnumerable<T> other);
	}

	public interface IComparer<in T>
	{
		int Compare(T? x, T? y);
	}

	public interface IEqualityComparer<in T>
	{
		bool Equals(T? x, T? y);
		int GetHashCode(T obj);
	}
}
