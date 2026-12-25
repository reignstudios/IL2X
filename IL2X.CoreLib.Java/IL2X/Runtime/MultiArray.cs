using System;
using IL2X.Java.Lang;

namespace IL2X.Runtime
{
	/// <summary>
	/// An array of more than one dimension (T[,], T[,,]). The JVM has arrays of one dimension only, so such
	/// an array is an object of this class: one array of the JVM with all the elements, the last index
	/// varying fastest as in .NET, and the length of each dimension. Every dimension starts at 0.
	///
	/// A variable of such an array type is a variable of this class to the JVM, whatever the elements are;
	/// the compiler reads and writes an element through <see cref="Data"/> and the position the methods
	/// here compute, and a cast to such a type asks for the number of dimensions and the class of the
	/// array with the elements (<see cref="DataOf"/>, <see cref="DataFor"/>).
	/// </summary>
	internal sealed class MultiArray
	{
		/// <summary>The array of the JVM with the elements: an int[] for an int[,].</summary>
		internal readonly object Data;

		/// <summary>The length of each dimension.</summary>
		internal readonly int[] Lengths;

		private MultiArray(int[] lengths, object data)
		{
			Lengths = lengths;
			Data = data;
		}

		/// <summary>The number of elements of an array with these lengths.</summary>
		[NativeExport(NativeTarget.Java, "multiarray.count")]
		internal static int CountOf(int[] lengths)
		{
			// The dimensions are looked at in order, like .NET does: a negative length is an OverflowException,
			// and a number of elements that does not fit in 32 bits an OutOfMemoryException.
			long count = 1;
			bool tooLong = false;
			for (int i = 0; i != lengths.Length; ++i)
			{
				long length = lengths[i];
				if (length < 0) throw new OverflowException();
				if (length > 0x7FFFFFC7) tooLong = true; // the longest dimension .NET allows, also when the array has no elements
				if (length != 0 && count > 0xFFFFFFFFL / length) throw new OutOfMemoryException();
				count *= length;
			}
			if (tooLong || count > int.MaxValue) throw new OutOfMemoryException();
			return (int)count;
		}

		[NativeExport(NativeTarget.Java, "multiarray.new")]
		internal static MultiArray Create(int[] lengths, object data) => new MultiArray(lengths, data);

		/// <summary>The array with the elements when the object is an array of that many dimensions, else null.</summary>
		[NativeExport(NativeTarget.Java, "multiarray.data")]
		internal static object? DataOf(object? value, int rank)
		{
			return value is MultiArray array && array.Lengths.Length == rank ? array.Data : null;
		}

		/// <summary>What a cast to an array type of that many dimensions looks at: the array with the elements, null for null.</summary>
		[NativeExport(NativeTarget.Java, "multiarray.cast")]
		internal static object? DataFor(object? value, int rank)
		{
			if (value == null) return null;
			if (value is MultiArray array && array.Lengths.Length == rank) return array.Data;
			throw new InvalidCastException();
		}

		/// <summary>The position of an element in <see cref="Data"/>. Throws for a null array and for an index outside its dimension.</summary>
		[NativeExport(NativeTarget.Java, "multiarray.index.2")]
		internal static int Index(MultiArray array, int index0, int index1)
		{
			int[] lengths = array.Lengths;
			if ((uint)index0 >= (uint)lengths[0] || (uint)index1 >= (uint)lengths[1]) throw new IndexOutOfRangeException();
			return index0 * lengths[1] + index1;
		}

		[NativeExport(NativeTarget.Java, "multiarray.index.3")]
		internal static int Index(MultiArray array, int index0, int index1, int index2)
		{
			int[] lengths = array.Lengths;
			if ((uint)index0 >= (uint)lengths[0] || (uint)index1 >= (uint)lengths[1] || (uint)index2 >= (uint)lengths[2]) throw new IndexOutOfRangeException();
			return (index0 * lengths[1] + index1) * lengths[2] + index2;
		}

		[NativeExport(NativeTarget.Java, "multiarray.index.n")]
		internal static int Index(MultiArray array, int[] indices)
		{
			int[] lengths = array.Lengths;
			int position = 0;
			for (int i = 0; i != lengths.Length; ++i)
			{
				if ((uint)indices[i] >= (uint)lengths[i]) throw new IndexOutOfRangeException();
				position = position * lengths[i] + indices[i];
			}
			return position;
		}

		/// <summary>Array.Length of an array whose type the compiler does not know: all elements of all dimensions.</summary>
		[NativeExport(NativeTarget.Java, "array.length")]
		internal static int LengthOf(object array)
		{
			return JavaArray.GetLength(array is MultiArray multi ? multi.Data : array);
		}

		/// <summary>What .NET says for an array: the name of its type.</summary>
		public override string ToString() => GetType().ToString();

		/// <summary>The object is an array: one of the JVM, or one of several dimensions. Every object is a System.Array to the JVM.</summary>
		[NativeExport(NativeTarget.Java, "array.is")]
		internal static bool IsArray(object? value) => value != null && (value is MultiArray || Class.Of(value).IsArray());

		/// <summary>A cast to System.Array.</summary>
		[NativeExport(NativeTarget.Java, "array.cast")]
		internal static object? AsArray(object? value)
		{
			if (value == null || value is MultiArray || Class.Of(value).IsArray()) return value;
			throw new InvalidCastException();
		}

		/// <summary>The array of the JVM with the elements of any array.</summary>
		internal static Array Flat(Array array) => (object)array is MultiArray multi ? (Array)multi.Data : array;
	}
}
