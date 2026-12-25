using System.Collections.Generic;

namespace System.Collections.ObjectModel
{
	/// <summary>
	/// A list made to derive from: every change goes through one of four virtual methods
	/// (InsertItem, SetItem, RemoveItem, ClearItems), which a derived class overrides to react.
	/// </summary>
	public class Collection<T> : IList<T>, IList, IReadOnlyList<T>
	{
		private readonly IList<T> _items;

		public Collection()
		{
			_items = new List<T>();
		}

		/// <summary>A collection over an existing list, which is wrapped, not copied.</summary>
		public Collection(IList<T> list)
		{
			if (list == null) throw new ArgumentNullException("list");
			_items = list;
		}

		public int Count => _items.Count;

		/// <summary>The wrapped list.</summary>
		protected IList<T> Items => _items;

		public T this[int index]
		{
			get => _items[index];
			set
			{
				if (_items.IsReadOnly) throw NotSupported();
				if ((uint)index >= (uint)_items.Count) throw new ArgumentOutOfRangeException("index");
				SetItem(index, value);
			}
		}

		public void Add(T item)
		{
			if (_items.IsReadOnly) throw NotSupported();
			InsertItem(_items.Count, item);
		}

		public void Clear()
		{
			if (_items.IsReadOnly) throw NotSupported();
			ClearItems();
		}

		public void CopyTo(T[] array, int index) => _items.CopyTo(array, index);

		public bool Contains(T item) => _items.Contains(item);

		public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

		public int IndexOf(T item) => _items.IndexOf(item);

		public void Insert(int index, T item)
		{
			if (_items.IsReadOnly) throw NotSupported();
			if ((uint)index > (uint)_items.Count) throw new ArgumentOutOfRangeException("index");
			InsertItem(index, item);
		}

		public bool Remove(T item)
		{
			if (_items.IsReadOnly) throw NotSupported();

			int index = _items.IndexOf(item);
			if (index < 0) return false;
			RemoveItem(index);
			return true;
		}

		public void RemoveAt(int index)
		{
			if (_items.IsReadOnly) throw NotSupported();
			if ((uint)index >= (uint)_items.Count) throw new ArgumentOutOfRangeException("index");
			RemoveItem(index);
		}

		protected virtual void ClearItems() => _items.Clear();

		protected virtual void InsertItem(int index, T item) => _items.Insert(index, item);

		protected virtual void RemoveItem(int index) => _items.RemoveAt(index);

		protected virtual void SetItem(int index, T item) => _items[index] = item;

		bool ICollection<T>.IsReadOnly => _items.IsReadOnly;

		IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

		// ---- non generic interfaces ----

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => _items is ICollection collection ? collection.SyncRoot : this;

		void ICollection.CopyTo(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array is T[] items)
			{
				_items.CopyTo(items, index);
				return;
			}

			// Deviation from .NET: only arrays with exactly the element type of the collection are accepted (see Array.Copy)
			throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
		}

		object? IList.this[int index]
		{
			get => _items[index];
			set => this[index] = (T)value!;
		}

		bool IList.IsReadOnly => _items.IsReadOnly;

		bool IList.IsFixedSize => _items is IList list ? list.IsFixedSize : _items.IsReadOnly;

		int IList.Add(object? value)
		{
			Add((T)value!);
			return Count - 1;
		}

		bool IList.Contains(object? value) => IsCompatibleObject(value) && Contains((T)value!);

		int IList.IndexOf(object? value) => IsCompatibleObject(value) ? IndexOf((T)value!) : -1;

		void IList.Insert(int index, object? value) => Insert(index, (T)value!);

		void IList.Remove(object? value)
		{
			if (IsCompatibleObject(value)) Remove((T)value!);
		}

		private static bool IsCompatibleObject(object? value)
		{
			return value is T || (value == null && default(T) == null);
		}

		private static Exception NotSupported() => new NotSupportedException("Collection is read-only.");
	}
}
