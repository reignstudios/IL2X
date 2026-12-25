using System.Collections.Generic;

namespace System.Collections.ObjectModel
{
	/// <summary>
	/// A list that cannot be changed through this object. It is a view: changes of the wrapped list show through.
	/// </summary>
	public class ReadOnlyCollection<T> : IList<T>, IList, IReadOnlyList<T>
	{
		private static ReadOnlyCollection<T>? s_empty;

		private readonly IList<T> _list;

		public ReadOnlyCollection(IList<T> list)
		{
			if (list == null) throw new ArgumentNullException("list");
			_list = list;
		}

		/// <summary>Wraps an array, which is not an IList&lt;T&gt; in IL2X (see System.Array).</summary>
		internal ReadOnlyCollection(T[] items)
		{
			_list = new ArrayWrapper<T>(items);
		}

		public static ReadOnlyCollection<T> Empty => s_empty ??= new ReadOnlyCollection<T>(Array.Empty<T>());

		public int Count => _list.Count;

		public T this[int index] => _list[index];

		/// <summary>The wrapped list.</summary>
		protected IList<T> Items => _list;

		public bool Contains(T value) => _list.Contains(value);

		public void CopyTo(T[] array, int index) => _list.CopyTo(array, index);

		public int IndexOf(T value) => _list.IndexOf(value);

		public IEnumerator<T> GetEnumerator() => _list.GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => _list.GetEnumerator();

		// ---- the members that would change the list ----

		bool ICollection<T>.IsReadOnly => true;

		T IList<T>.this[int index]
		{
			get => _list[index];
			set => throw NotSupported();
		}

		void ICollection<T>.Add(T value) => throw NotSupported();

		void ICollection<T>.Clear() => throw NotSupported();

		void IList<T>.Insert(int index, T value) => throw NotSupported();

		bool ICollection<T>.Remove(T value) => throw NotSupported();

		void IList<T>.RemoveAt(int index) => throw NotSupported();

		// ---- non generic interfaces ----

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => _list is ICollection collection ? collection.SyncRoot : this;

		void ICollection.CopyTo(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array is T[] items)
			{
				_list.CopyTo(items, index);
				return;
			}

			// Deviation from .NET: only arrays with exactly the element type of the list are accepted (see Array.Copy)
			throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
		}

		bool IList.IsFixedSize => true;

		bool IList.IsReadOnly => true;

		object? IList.this[int index]
		{
			get => _list[index];
			set => throw NotSupported();
		}

		int IList.Add(object? value) => throw NotSupported();

		void IList.Clear() => throw NotSupported();

		bool IList.Contains(object? value) => IsCompatibleObject(value) && Contains((T)value!);

		int IList.IndexOf(object? value) => IsCompatibleObject(value) ? IndexOf((T)value!) : -1;

		void IList.Insert(int index, object? value) => throw NotSupported();

		void IList.Remove(object? value) => throw NotSupported();

		void IList.RemoveAt(int index) => throw NotSupported();

		private static bool IsCompatibleObject(object? value)
		{
			return value is T || (value == null && default(T) == null);
		}

		private static Exception NotSupported() => new NotSupportedException("Collection is read-only.");
	}
}
