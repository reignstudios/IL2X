using IL2X;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Base of all arrays. Only single dimensional, zero based arrays are supported.
	/// The length and element storage live in the native array header, not in managed fields.
	/// </summary>
	public abstract class Array
	{
		public extern int Length
		{
			[RuntimeIntrinsic(RuntimeIntrinsics.ArrayLength)]
			get;
		}

		/// <summary>An array without elements. Every call returns the same array for the same element type.</summary>
		public static T[] Empty<T>() => EmptyArray<T>.Value;

		/// <summary>A new array of the same type with the same elements (references are copied, not the objects behind them).</summary>
		public object Clone() => RuntimeNative.ArrayClone(this);

		public static void Copy(Array sourceArray, Array destinationArray, int length)
		{
			Copy(sourceArray, 0, destinationArray, 0, length);
		}

		/// <summary>
		/// Copies a range of elements; overlapping ranges are handled.
		/// Deviation from .NET: element types must match exactly, no boxing or widening conversions are performed.
		/// </summary>
		public static void Copy(Array sourceArray, int sourceIndex, Array destinationArray, int destinationIndex, int length)
		{
			if (sourceArray == null) throw new ArgumentNullException("sourceArray");
			if (destinationArray == null) throw new ArgumentNullException("destinationArray");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (sourceIndex < 0 || sourceIndex > sourceArray.Length - length) throw new ArgumentOutOfRangeException("sourceIndex");
			if (destinationIndex < 0 || destinationIndex > destinationArray.Length - length) throw new ArgumentOutOfRangeException("destinationIndex");
			if (!RuntimeNative.ArrayCopy(sourceArray, sourceIndex, destinationArray, destinationIndex, length)) throw new ArrayTypeMismatchException();
		}

		public static void Clear(Array array, int index, int length)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (index < 0 || length < 0 || index > array.Length - length) throw new IndexOutOfRangeException();
			RuntimeNative.ArrayClear(array, index, length);
		}

		public static void Resize<T>([System.Diagnostics.CodeAnalysis.NotNull] ref T[]? array, int newSize)
		{
			if (newSize < 0) throw new ArgumentOutOfRangeException("newSize");

			T[]? oldArray = array;
			if (oldArray == null)
			{
				array = new T[newSize];
				return;
			}

			if (oldArray.Length != newSize)
			{
				T[] newArray = new T[newSize];
				Copy(oldArray, 0, newArray, 0, oldArray.Length > newSize ? newSize : oldArray.Length);
				oldArray = newArray;
			}
			array = oldArray;
		}
	}

	internal static class EmptyArray<T>
	{
		internal static readonly T[] Value = new T[0];
	}
}
