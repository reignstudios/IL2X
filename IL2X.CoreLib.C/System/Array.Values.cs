using IL2X.Runtime;

namespace System
{
	// Elements as objects: GetValue and SetValue.
	//
	// Array does not know the type of its elements. The native runtime reads it from the description of the
	// array type and boxes and unboxes with what the descriptions of value types tell (il2x_reflection), so
	// there is no code per array type. An element is found by its position among all elements (row major order).
	//
	// Deviations from .NET: a value is stored when it is of the element type (or null, which stores the default
	// value); a number of another primitive type is not widened (an int cannot be stored in a long[]) and an
	// enum is not stored as its underlying type or the other way around: that throws InvalidCastException.
	// The elements of an array of pointers cannot be accessed (NotSupportedException).
	public abstract partial class Array
	{
		public object? GetValue(int index)
		{
			if (Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.");
			return ValueAt(Position(index, 0, 0));
		}

		public object? GetValue(int index1, int index2)
		{
			if (Rank != 2) throw new ArgumentException("Array was not a two-dimensional array.");
			int position = Position(index1, 0, 0);
			return ValueAt(Position(index2, 1, position));
		}

		public object? GetValue(int index1, int index2, int index3)
		{
			if (Rank != 3) throw new ArgumentException("Array was not a three-dimensional array.");
			int position = Position(index1, 0, 0);
			position = Position(index2, 1, position);
			return ValueAt(Position(index3, 2, position));
		}

		public object? GetValue(params int[] indices)
		{
			if (indices == null) throw new ArgumentNullException("indices");
			if (indices.Length != Rank) throw new ArgumentException("Indices length does not match the array rank.");
			return ValueAt(Position(indices));
		}

		public object? GetValue(long index)
		{
			if (index < int.MinValue || index > int.MaxValue) throw new ArgumentOutOfRangeException("index", "Arrays larger than 2GB are not supported.");
			return GetValue((int)index);
		}

		public void SetValue(object? value, int index)
		{
			if (Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.");
			StoreAt(Position(index, 0, 0), value);
		}

		public void SetValue(object? value, int index1, int index2)
		{
			if (Rank != 2) throw new ArgumentException("Array was not a two-dimensional array.");
			int position = Position(index1, 0, 0);
			StoreAt(Position(index2, 1, position), value);
		}

		public void SetValue(object? value, int index1, int index2, int index3)
		{
			if (Rank != 3) throw new ArgumentException("Array was not a three-dimensional array.");
			int position = Position(index1, 0, 0);
			position = Position(index2, 1, position);
			StoreAt(Position(index3, 2, position), value);
		}

		public void SetValue(object? value, params int[] indices)
		{
			if (indices == null) throw new ArgumentNullException("indices");
			if (indices.Length != Rank) throw new ArgumentException("Indices length does not match the array rank.");
			StoreAt(Position(indices), value);
		}

		public void SetValue(object? value, long index)
		{
			if (index < int.MinValue || index > int.MaxValue) throw new ArgumentOutOfRangeException("index", "Arrays larger than 2GB are not supported.");
			SetValue(value, (int)index);
		}

		/// <summary>The element at a position that was checked, as an object.</summary>
		private unsafe object? ValueAt(int position)
		{
			if (!ReflectionNative.ArrayHasValues(this)) throw ElementsOfUnknownType();
			int unboxable = 0;
			object? value = ReflectionNative.ArrayGetValue(this, position, &unboxable);
			if (unboxable != 0) throw new NotSupportedException("The elements of the array cannot be boxed at run time: the program has no code for objects of their type.");
			return value;
		}

		private void StoreAt(int position, object? value)
		{
			if (!ReflectionNative.ArrayHasValues(this)) throw ElementsOfUnknownType();
			if (!ReflectionNative.ArraySetValue(this, position, value)) throw new InvalidCastException("Object cannot be stored in an array of that type.");
		}

		/// <summary>The position of an element among all elements: the one of the dimensions before, moved on by an index of the next dimension.</summary>
		private int Position(int index, int dimension, int before)
		{
			int length = GetLength(dimension);
			if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
			return before * length + index;
		}

		private int Position(int[] indices)
		{
			int position = 0;
			for (int i = 0; i != indices.Length; ++i) position = Position(indices[i], i, position);
			return position;
		}
	}
}
