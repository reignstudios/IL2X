using System.Collections;

namespace System
{
	// System.Array as a non generic collection (IList, ICollection, IEnumerable), like in .NET. C# needs the
	// declaration to compile a foreach over a multi-dimensional array, even though it turns that loop into loops
	// over the dimensions and never calls a member of the interfaces.
	//
	// The members below are not what runs for an array: Array does not know the type of its elements, so it
	// cannot box them. The compiler puts the methods of a helper class that does know it into the interface
	// tables of every array type: IL2X.Runtime.SZArrayHelper<T> for T[] and IL2X.Runtime.MDArrayHelper<T> for
	// T[,], T[,,], ... Only arrays of pointers, which have no such class (a pointer cannot be a type argument),
	// end up here.
	public abstract partial class Array
	{
		/// <summary>
		/// Enumerates the elements, those of a multi-dimensional array in row major order (the last index varies fastest).
		/// Deviation from .NET: arrays of pointers cannot be enumerated (NotSupportedException).
		/// </summary>
		public IEnumerator GetEnumerator() => ((IEnumerable)this).GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => throw ElementsOfUnknownType();

		int ICollection.Count => Length;

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => this;

		bool IList.IsReadOnly => false;

		bool IList.IsFixedSize => true;

		object? IList.this[int index]
		{
			get => throw ElementsOfUnknownType();
			set => throw ElementsOfUnknownType();
		}

		bool IList.Contains(object? value) => throw ElementsOfUnknownType();

		int IList.IndexOf(object? value) => throw ElementsOfUnknownType();

		void IList.Clear() => Clear(this);

		int IList.Add(object? value) => throw new NotSupportedException("Collection was of a fixed size.");

		void IList.Insert(int index, object? value) => throw new NotSupportedException("Collection was of a fixed size.");

		void IList.Remove(object? value) => throw new NotSupportedException("Collection was of a fixed size.");

		void IList.RemoveAt(int index) => throw new NotSupportedException("Collection was of a fixed size.");

		private static Exception ElementsOfUnknownType() => new NotSupportedException("The elements of an array of pointers cannot be accessed as objects.");
	}
}
