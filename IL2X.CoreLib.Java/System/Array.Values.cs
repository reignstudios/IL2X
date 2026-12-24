using System.Collections;
using IL2X.Java.Lang;
using IL2X.Runtime;

namespace System
{
	// Elements as objects: GetValue, SetValue and the enumerator of an array whose type is not known.
	//
	// Several array types of .NET are one array class of the JVM (an uint[] and an array of an enum over int
	// are int[] there), so an element of such an array is given as the type that owns the class: an int for
	// an element of an uint[].
	public abstract partial class Array : ICloneable, IEnumerable
	{
		public object? GetValue(int index)
		{
			object array = this;
			if (array is MultiArray) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.");
			// Deviation from .NET: an element of a Nullable<T>[] is returned as a Nullable<T>, not as a T or null,
			// and SetValue does not store a T there: this code does not know the T.
			if (ValueType.IsArray(array)) return IL2X.Runtime.ReflectionNative.ArrayGetValue(ValueType.Values(array)[index]);
			if (array is int[] ints) return ints[index];
			if (array is byte[] bytes) return bytes[index];
			if (array is char[] chars) return chars[index];
			if (array is long[] longs) return longs[index];
			if (array is double[] doubles) return doubles[index];
			if (array is bool[] bools) return bools[index];
			if (array is short[] shorts) return shorts[index];
			if (array is float[] floats) return floats[index];
			return ((object?[])array)[index];
		}

		public object? GetValue(int index1, int index2)
		{
			if ((object)this is not MultiArray multi || multi.Lengths.Length != 2) throw new ArgumentException("Array was not a two-dimensional array.");
			return ((Array)multi.Data).GetValue(MultiArray.Index(multi, index1, index2));
		}

		public object? GetValue(int index1, int index2, int index3)
		{
			if ((object)this is not MultiArray multi || multi.Lengths.Length != 3) throw new ArgumentException("Array was not a three-dimensional array.");
			return ((Array)multi.Data).GetValue(MultiArray.Index(multi, index1, index2, index3));
		}

		public object? GetValue(params int[] indices)
		{
			if (indices == null) throw new ArgumentNullException("indices");
			if (indices.Length != Rank) throw new ArgumentException("Indices length does not match the array rank.");
			if ((object)this is MultiArray multi) return ((Array)multi.Data).GetValue(MultiArray.Index(multi, indices));
			return GetValue(indices[0]);
		}

		public object? GetValue(long index)
		{
			if (index < 0 || index > int.MaxValue) throw new ArgumentOutOfRangeException("index");
			return GetValue((int)index);
		}

		public void SetValue(object? value, int index1, int index2)
		{
			if ((object)this is not MultiArray multi || multi.Lengths.Length != 2) throw new ArgumentException("Array was not a two-dimensional array.");
			((Array)multi.Data).SetValue(value, MultiArray.Index(multi, index1, index2));
		}

		public void SetValue(object? value, int index1, int index2, int index3)
		{
			if ((object)this is not MultiArray multi || multi.Lengths.Length != 3) throw new ArgumentException("Array was not a three-dimensional array.");
			((Array)multi.Data).SetValue(value, MultiArray.Index(multi, index1, index2, index3));
		}

		public void SetValue(object? value, params int[] indices)
		{
			if (indices == null) throw new ArgumentNullException("indices");
			if (indices.Length != Rank) throw new ArgumentException("Indices length does not match the array rank.");
			if ((object)this is MultiArray multi) ((Array)multi.Data).SetValue(value, MultiArray.Index(multi, indices));
			else SetValue(value, indices[0]);
		}

		public void SetValue(object? value, int index)
		{
			object array = this;
			if (array is MultiArray) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.");
			try
			{
				if (ValueType.IsArray(array))
				{
					// no value: the default value of the element type
					ValueType[] values = ValueType.Values(array);
					if (value == null) ValueType.Reset(values[index], values, index);
					else ValueType.Put((ValueType)value, values, index);
				}
				else if (array is int[] ints) ints[index] = (int)value!;
				else if (array is byte[] bytes) bytes[index] = (byte)value!;
				else if (array is char[] chars) chars[index] = (char)value!;
				else if (array is long[] longs) longs[index] = (long)value!;
				else if (array is double[] doubles) doubles[index] = (double)value!;
				else if (array is bool[] bools) bools[index] = (bool)value!;
				else if (array is short[] shorts) shorts[index] = (short)value!;
				else if (array is float[] floats) floats[index] = (float)value!;
				else ((object?[])array)[index] = value;
			}
			catch (ArrayTypeMismatchException)
			{
				throw new InvalidCastException("Object cannot be stored in an array of that type.");
			}
			catch (NullReferenceException)
			{
				throw new InvalidCastException("Object cannot be stored in an array of that type.");
			}
		}

		public void SetValue(object? value, long index)
		{
			if (index < 0 || index > int.MaxValue) throw new ArgumentOutOfRangeException("index");
			SetValue(value, (int)index);
		}

		/// <summary>All elements in their order; those of an array of several dimensions with the last index varying fastest.</summary>
		public IEnumerator GetEnumerator() => new ArrayEnumerator(MultiArray.Flat(this));
	}

	internal sealed class ArrayEnumerator : IEnumerator
	{
		private readonly Array _array;
		private readonly int _length;
		private int _index = -1;

		internal ArrayEnumerator(Array array)
		{
			_array = array;
			_length = array.Length;
		}

		public bool MoveNext()
		{
			if (_index < _length) ++_index;
			return _index < _length;
		}

		public object? Current
		{
			get
			{
				if (_index < 0) throw new InvalidOperationException("Enumeration has not started. Call MoveNext.");
				if (_index >= _length) throw new InvalidOperationException("Enumeration already finished.");
				return _array.GetValue(_index);
			}
		}

		public void Reset() => _index = -1;
	}
}
