using IL2X;
using IL2X.Java.Lang;

namespace System
{
	/// <summary>
	/// An array is an array of the JVM, and the JVM has no class all arrays derive from but
	/// <c>java.lang.Object</c>: a variable of type System.Array is a variable of that class.
	///
	/// An array of structs holds an object for each element (see the Java emitter): copying and clearing such
	/// an array goes element by element, so that no two elements ever share an object.
	/// </summary>
	[JavaClass("java/lang/Object")]
	public abstract class Array
	{
		internal Array() { }

		public extern int Length
		{
			[RuntimeIntrinsic(RuntimeIntrinsics.ArrayLength)]
			get;
		}

		public long LongLength => Length;

		public int Rank => 1;

		public int GetLength(int dimension)
		{
			if (dimension != 0) throw new IndexOutOfRangeException();
			return Length;
		}

		/// <summary>A new array of the same type with the same elements.</summary>
		public object Clone()
		{
			int length = Length;
			object copy = JavaArray.NewInstance(Class.Of(this).GetComponentType(), length);
			if (ValueType.IsArray(this))
			{
				ValueType[] from = ValueType.Values(this), to = ValueType.Values(copy);
				for (int i = 0; i != length; ++i) to[i] = ValueType.CopyValue(from[i]);
			}
			else
			{
				JavaSystem.ArrayCopy(this, 0, copy, 0, length);
			}
			return copy;
		}

		public static void Copy(Array sourceArray, Array destinationArray, int length) => Copy(sourceArray, 0, destinationArray, 0, length);

		public static void Copy(Array sourceArray, int sourceIndex, Array destinationArray, int destinationIndex, int length)
		{
			if (sourceArray == null) throw new ArgumentNullException(nameof(sourceArray));
			if (destinationArray == null) throw new ArgumentNullException(nameof(destinationArray));
			if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Non-negative number required.");
			if (sourceIndex < 0) throw new ArgumentOutOfRangeException(nameof(sourceIndex), "Number was less than the array's lower bound in the first dimension.");
			if (destinationIndex < 0) throw new ArgumentOutOfRangeException(nameof(destinationIndex), "Number was less than the array's lower bound in the first dimension.");
			if (length > sourceArray.Length - sourceIndex) throw new ArgumentException("Source array was not long enough. Check the source index, length, and the array's lower bounds.", nameof(sourceArray));
			if (length > destinationArray.Length - destinationIndex) throw new ArgumentException("Destination array was not long enough. Check the destination index, length, and the array's lower bounds.", nameof(destinationArray));

			bool structsFrom = ValueType.IsArray(sourceArray), structsTo = ValueType.IsArray(destinationArray);
			if (!structsFrom && !structsTo)
			{
				JavaSystem.ArrayCopy(sourceArray, sourceIndex, destinationArray, destinationIndex, length);
				return;
			}

			// between the elements of one array the order matters, as the ranges may overlap
			object?[] from = (object?[])sourceArray;
			bool backwards = (object)sourceArray == destinationArray && sourceIndex < destinationIndex;
			if (structsTo)
			{
				ValueType[] to = ValueType.Values(destinationArray);
				for (int n = 0; n != length; ++n)
				{
					int i = backwards ? length - 1 - n : n;
					if (from[sourceIndex + i] is ValueType value) ValueType.Put(value, to, destinationIndex + i);
					else throw new InvalidCastException("At least one element in the source array could not be cast down to the destination array type.");
				}
			}
			else
			{
				// structs into an array of references: each one is boxed
				object?[] to = (object?[])destinationArray;
				for (int i = 0; i != length; ++i) to[destinationIndex + i] = ValueType.CopyValue((ValueType)from[sourceIndex + i]!);
			}
		}

		public static void Clear(Array array)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			Clear(array, 0, array.Length);
		}

		public static void Clear(Array array, int index, int length)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			if (index < 0 || length < 0 || length > array.Length - index) throw new IndexOutOfRangeException();

			if (ValueType.IsArray(array))
			{
				ValueType[] values = ValueType.Values(array);
				for (int i = 0; i != length; ++i) ValueType.Reset(values[index + i], values, index + i);
				return;
			}

			// a new array of the JVM is all zero: the elements are copied from one
			if (length == 0) return;
			JavaSystem.ArrayCopy(JavaArray.NewInstance(Class.Of(array).GetComponentType(), length), 0, array, index, length);
		}

		public static void Resize<T>(ref T[]? array, int newSize)
		{
			if (newSize < 0) throw new ArgumentOutOfRangeException(nameof(newSize), "Non-negative number required.");
			T[]? old = array;
			if (old == null)
			{
				array = new T[newSize];
				return;
			}
			if (old.Length == newSize) return;

			T[] resized = new T[newSize];
			Copy(old, 0, resized, 0, old.Length < newSize ? old.Length : newSize);
			array = resized;
		}

		public static T[] Empty<T>() => EmptyArray<T>.Value;

		private static class EmptyArray<T>
		{
			internal static readonly T[] Value = new T[0];
		}

		public static int IndexOf<T>(T[] array, T value)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			for (int i = 0; i != array.Length; ++i)
			{
				T element = array[i];
				if (element == null ? value == null : element.Equals(value)) return i;
			}
			return -1;
		}

		public static void Reverse<T>(T[] array)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			for (int low = 0, high = array.Length - 1; low < high; ++low, --high)
			{
				T kept = array[low];
				array[low] = array[high];
				array[high] = kept;
			}
		}

		public static void Fill<T>(T[] array, T value)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			for (int i = 0; i != array.Length; ++i) array[i] = value;
		}
	}
}
