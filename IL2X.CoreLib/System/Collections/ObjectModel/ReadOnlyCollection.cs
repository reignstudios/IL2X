using System.Collections.Generic;

namespace System.Collections.ObjectModel
{
	/// <summary>
	/// A list that cannot be changed through this object.
	/// Deviation from .NET: wraps an array instead of any IList&lt;T&gt;, and only implements IEnumerable&lt;T&gt;.
	/// </summary>
	public class ReadOnlyCollection<T> : IEnumerable<T>
	{
		private readonly T[] _items;

		internal ReadOnlyCollection(T[] items)
		{
			_items = items;
		}

		public static ReadOnlyCollection<T> Empty => new ReadOnlyCollection<T>(Array.Empty<T>());

		public int Count => _items.Length;

		public T this[int index]
		{
			get
			{
				if ((uint)index >= (uint)_items.Length) throw new ArgumentOutOfRangeException("index");
				return _items[index];
			}
		}

		public IEnumerator<T> GetEnumerator() => new Enumerator(_items);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(_items);

		private sealed class Enumerator : IEnumerator<T>
		{
			private readonly T[] _items;
			private int _index = -1;

			internal Enumerator(T[] items)
			{
				_items = items;
			}

			public bool MoveNext()
			{
				if (_index + 1 >= _items.Length)
				{
					_index = _items.Length;
					return false;
				}
				++_index;
				return true;
			}

			public T Current => (uint)_index < (uint)_items.Length ? _items[_index] : default!;

			object? IEnumerator.Current => Current;

			public void Reset() => _index = -1;

			public void Dispose()
			{
			}
		}
	}
}
