using System;
using System.Collections;
using System.Collections.Generic;
using IL2X;

namespace IL2X.Runtime
{
	/// <summary>
	/// What an array of T is as a collection: the interfaces .NET gives every T[]. The compiler finds the
	/// class by its name. No object of it is ever made: its methods run with an array as their object,
	/// which is why the class is java.lang.Object to the JVM, and the code that calls through one of the
	/// interfaces asks first whether its object is an array (see the Java emitter, InvokeInterface).
	/// </summary>
	[JavaClass("java/lang/Object")]
	internal sealed class SZArrayHelper<T> : IList<T>, IReadOnlyList<T>, IList
	{
		private SZArrayHelper()
		{
		}

		private T[] Array => (T[])(object)this;

		public int Count => Array.Length;

		bool ICollection<T>.IsReadOnly => true;

		bool IList.IsReadOnly => false;

		bool IList.IsFixedSize => true;

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => this;

		public T this[int index]
		{
			get
			{
				T[] array = Array;
				if ((uint)index >= (uint)array.Length) throw new ArgumentOutOfRangeException(nameof(index));
				return array[index];
			}
			set
			{
				T[] array = Array;
				if ((uint)index >= (uint)array.Length) throw new ArgumentOutOfRangeException(nameof(index));
				array[index] = value;
			}
		}

		object? IList.this[int index]
		{
			get => Array[index];
			set
			{
				T[] array = Array;
				if (value == null) array[index] = default!;
				else if (value is T item) array[index] = item;
				else throw new InvalidCastException("Object cannot be stored in an array of that type.");
			}
		}

		public bool Contains(T item) => System.Array.IndexOf(Array, item) >= 0;

		public int IndexOf(T item) => System.Array.IndexOf(Array, item);

		public void CopyTo(T[] array, int arrayIndex)
		{
			T[] source = Array;
			System.Array.Copy(source, 0, array, arrayIndex, source.Length);
		}

		void ICollection.CopyTo(Array array, int index)
		{
			T[] source = Array;
			System.Array.Copy(source, 0, array, index, source.Length);
		}

		bool IList.Contains(object? value) => value is T item ? Contains(item) : value == null && default(T) == null && Contains(default!);

		int IList.IndexOf(object? value) => value is T item ? IndexOf(item) : value == null && default(T) == null ? IndexOf(default!) : -1;

		public void Add(T item) => throw FixedSize();
		public void Clear() => throw FixedSize();
		public void Insert(int index, T item) => throw FixedSize();
		public bool Remove(T item) => throw FixedSize();
		public void RemoveAt(int index) => throw FixedSize();

		int IList.Add(object? value) => throw FixedSize();
		void IList.Insert(int index, object? value) => throw FixedSize();
		void IList.Remove(object? value) => throw FixedSize();

		private static Exception FixedSize() => new NotSupportedException("Collection was of a fixed size.");

		public IEnumerator<T> GetEnumerator() => new SZArrayEnumerator<T>(Array);

		IEnumerator IEnumerable.GetEnumerator() => new SZArrayEnumerator<T>(Array);
	}

	/// <summary>Goes through the elements of an array.</summary>
	internal sealed class SZArrayEnumerator<T> : IEnumerator<T>
	{
		private readonly T[] _array;
		private int _index = -1;

		internal SZArrayEnumerator(T[] array)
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

		public T Current
		{
			get
			{
				// Deviation from .NET: before the first and after the last element this is the default value, not an exception.
				return (uint)_index < (uint)_array.Length ? _array[_index] : default!;
			}
		}

		object? IEnumerator.Current => Current;

		public void Reset() => _index = -1;

		public void Dispose()
		{
		}
	}
}
