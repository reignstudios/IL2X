using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System.Collections.Concurrent
{
	/// <summary>
	/// A thread-safe collection without an order: what is taken is some item that was added.
	/// Deviation from .NET: locking wraps a <see cref="List{T}"/> (correct, not lock-free, and without a
	/// list of its own for every thread). The item taken is the one added last, which is what .NET does for
	/// items a thread added itself.
	/// </summary>
	public class ConcurrentBag<T> : IReadOnlyCollection<T>
	{
		private readonly object _lock = new object();
		private readonly List<T> _items;

		public ConcurrentBag()
		{
			_items = new List<T>();
		}

		public ConcurrentBag(IEnumerable<T> collection)
		{
			if (collection == null) throw new ArgumentNullException("collection");
			_items = new List<T>(collection);
		}

		public int Count
		{
			get
			{
				lock (_lock) return _items.Count;
			}
		}

		public bool IsEmpty
		{
			get
			{
				lock (_lock) return _items.Count == 0;
			}
		}

		public void Add(T item)
		{
			lock (_lock) _items.Add(item);
		}

		/// <summary>Takes an item out of the bag. Returns false when the bag is empty.</summary>
		public bool TryTake([MaybeNullWhen(false)] out T result)
		{
			lock (_lock)
			{
				int last = _items.Count - 1;
				if (last < 0)
				{
					result = default!;
					return false;
				}
				result = _items[last];
				_items.RemoveAt(last);
				return true;
			}
		}

		/// <summary>The item <see cref="TryTake"/> would take, which stays in the bag.</summary>
		public bool TryPeek([MaybeNullWhen(false)] out T result)
		{
			lock (_lock)
			{
				int last = _items.Count - 1;
				if (last < 0)
				{
					result = default!;
					return false;
				}
				result = _items[last];
				return true;
			}
		}

		public void Clear()
		{
			lock (_lock) _items.Clear();
		}

		/// <summary>The items of the bag, in the order they would be taken.</summary>
		public T[] ToArray()
		{
			lock (_lock)
			{
				T[] array = _items.ToArray();
				Array.Reverse(array);
				return array;
			}
		}

		public void CopyTo(T[] array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			T[] items = ToArray();
			Array.Copy(items, 0, array, index, items.Length);
		}

		/// <summary>Goes over the items the bag has at the time of the call.</summary>
		public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)ToArray()).GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}
}
