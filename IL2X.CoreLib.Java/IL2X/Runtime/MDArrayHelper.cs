using System;
using System.Collections;
using IL2X;

namespace IL2X.Runtime
{
	/// <summary>
	/// The collection interfaces of arrays of more than one dimension (T[,], T[,,], ...): the non generic
	/// IList. The compiler finds the class by its name. No object of it is ever made: its methods run with
	/// such an array as their object (an object of <see cref="MultiArray"/>), which is why the class is
	/// java.lang.Object to the JVM, as <see cref="SZArrayHelper{T}"/> is.
	///
	/// Like in .NET, such an array can be enumerated (the last index varying fastest), counted and cleared
	/// through the interfaces, but not indexed or searched: those members throw the exceptions .NET throws.
	/// </summary>
	[JavaClass("java/lang/Object")]
	internal sealed class MDArrayHelper<T> : IList
	{
		private MDArrayHelper()
		{
		}

		private Array Array => (Array)(object)this;

		int ICollection.Count => Array.Length;

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => this;

		bool IList.IsReadOnly => false;

		bool IList.IsFixedSize => true;

		object? IList.this[int index]
		{
			get => throw OneDimensionOnly();
			set => throw OneDimensionOnly();
		}

		bool IList.Contains(object? value) => throw new RankException("Only single dimension arrays are supported here.");

		int IList.IndexOf(object? value) => throw new RankException("Only single dimension arrays are supported here.");

		void IList.Clear() => System.Array.Clear(Array);

		void ICollection.CopyTo(Array array, int index) => Array.CopyTo(array, index);

		int IList.Add(object? value) => throw FixedSize();
		void IList.Insert(int index, object? value) => throw FixedSize();
		void IList.Remove(object? value) => throw FixedSize();
		void IList.RemoveAt(int index) => throw FixedSize();

		private static Exception FixedSize() => new NotSupportedException("Collection was of a fixed size.");
		private static Exception OneDimensionOnly() => new ArgumentException("Only single dimensional arrays are supported for the requested action.");

		IEnumerator IEnumerable.GetEnumerator() => Array.GetEnumerator();
	}
}
