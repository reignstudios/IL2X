using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace IL2X.Runtime
{
	/// <summary>
	/// The collection interfaces of multi-dimensional arrays (T[,], T[,,], ...): the non generic IList, which
	/// System.Array declares. An array of any number of dimensions with elements of type T implements it with
	/// the methods of this class: the compiler puts them into the interface tables of the array types (the name
	/// of the class is relied on by the compiler). No instance of the class ever exists; 'this' is always an array.
	///
	/// Like in .NET, such an array can be enumerated (in row major order), counted and cleared through the
	/// interfaces, but not indexed or searched: those members throw the exceptions .NET throws.
	/// </summary>
	internal sealed class MDArrayHelper<T> : IList
	{
		private MDArrayHelper()
		{
		}

		/// <summary>What 'this' really is. The cast is checked, and always succeeds.</summary>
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

		IEnumerator IEnumerable.GetEnumerator() => new MDArrayEnumerator<T>(Array);
	}

	/// <summary>Enumerates the elements of an array of any number of dimensions in the order they are stored in.</summary>
	internal sealed class MDArrayEnumerator<T> : IEnumerator
	{
		private readonly Array _array;
		private int _index = -1;

		internal MDArrayEnumerator(Array array)
		{
			_array = array;
		}

		public bool MoveNext()
		{
			int next = _index + 1;
			if (next >= _array.Length)
			{
				_index = _array.Length;
				return false;
			}
			_index = next;
			return true;
		}

		public object? Current
		{
			get
			{
				if ((uint)_index >= (uint)_array.Length) throw new InvalidOperationException("Enumeration has either not started or has already finished.");

				// the elements of the array are of type T: that is what the array type got this class for
				ref T first = ref Unsafe.As<byte, T>(ref MemoryMarshal.GetArrayDataReference(_array));
				return Unsafe.Add(ref first, _index);
			}
		}

		public void Reset() => _index = -1;
	}
}
