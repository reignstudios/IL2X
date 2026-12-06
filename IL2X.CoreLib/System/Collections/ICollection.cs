namespace System.Collections
{
	// The non generic collection interfaces. Elements are passed as objects, so value types are boxed.
	// Deviation from .NET: arrays do not implement them (see System.Array), and the non generic IDictionary,
	// IDictionaryEnumerator and DictionaryEntry do not exist.

	public interface ICollection : IEnumerable
	{
		int Count { get; }

		/// <summary>Always false for the collections of the core library.</summary>
		bool IsSynchronized { get; }

		object SyncRoot { get; }

		void CopyTo(Array array, int index);
	}

	public interface IList : ICollection
	{
		object? this[int index] { get; set; }

		bool IsFixedSize { get; }
		bool IsReadOnly { get; }

		int Add(object? value);
		void Clear();
		bool Contains(object? value);
		int IndexOf(object? value);
		void Insert(int index, object? value);
		void Remove(object? value);
		void RemoveAt(int index);
	}

	public interface IComparer
	{
		int Compare(object? x, object? y);
	}

	public interface IEqualityComparer
	{
		bool Equals(object? x, object? y);
		int GetHashCode(object obj);
	}
}
