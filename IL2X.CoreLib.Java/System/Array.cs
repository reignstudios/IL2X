using IL2X;
using IL2X.Java.Lang;
using IL2X.Runtime;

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
	public abstract partial class Array
	{
		internal Array() { }

		public extern int Length
		{
			[RuntimeIntrinsic(RuntimeIntrinsics.ArrayLength)]
			get;
		}

		public long LongLength => Length;

		/// <summary>The number of dimensions: 1 for T[], 2 for T[,].</summary>
		public int Rank => (object)this is MultiArray multi ? multi.Lengths.Length : 1;

		public int GetLength(int dimension)
		{
			if ((object)this is MultiArray multi)
			{
				if ((uint)dimension >= (uint)multi.Lengths.Length) throw new IndexOutOfRangeException();
				return multi.Lengths[dimension];
			}
			if (dimension != 0) throw new IndexOutOfRangeException();
			return Length;
		}

		public long GetLongLength(int dimension) => GetLength(dimension);

		/// <summary>Turns the order of the elements around. The elements of an array of structs change places as they are.</summary>
		public static void Reverse(Array array)
		{
			if (array is null) throw new ArgumentNullException("array");
			Reverse(array, 0, array.Length);
		}

		public static void Reverse(Array array, int index, int length)
		{
			if (array is null) throw new ArgumentNullException("array");
			if ((object)array is MultiArray) throw new RankException("Only single dimension arrays are supported here.");
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (array.Length - index < length) throw new ArgumentException("Offset and length were out of bounds for the array.");

			for (int low = index, high = index + length - 1; low < high; ++low, --high)
			{
				object? kept = JavaArray.Get(array, low);
				JavaArray.Set(array, low, JavaArray.Get(array, high));
				JavaArray.Set(array, high, kept);
			}
		}

		/// <summary>A new array of the same type with the same elements.</summary>
		public object Clone()
		{
			if ((object)this is MultiArray multi) return MultiArray.Create(multi.Lengths, ((Array)multi.Data).Clone());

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

		public static void Copy(Array sourceArray, Array destinationArray, long length) => Copy(sourceArray, 0, destinationArray, 0, checked((int)length));

		public static void Copy(Array sourceArray, long sourceIndex, Array destinationArray, long destinationIndex, long length)
		{
			Copy(sourceArray, checked((int)sourceIndex), destinationArray, checked((int)destinationIndex), checked((int)length));
		}

		public static void Copy(Array sourceArray, int sourceIndex, Array destinationArray, int destinationIndex, int length)
		{
			if (sourceArray == null) throw new ArgumentNullException(nameof(sourceArray));
			if (destinationArray == null) throw new ArgumentNullException(nameof(destinationArray));
			if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Non-negative number required.");
			if (sourceIndex < 0) throw new ArgumentOutOfRangeException(nameof(sourceIndex), "Number was less than the array's lower bound in the first dimension.");
			if (destinationIndex < 0) throw new ArgumentOutOfRangeException(nameof(destinationIndex), "Number was less than the array's lower bound in the first dimension.");
			if ((object)sourceArray is MultiArray || (object)destinationArray is MultiArray)
			{
				// all elements of an array of several dimensions are one row of elements, the last index varying fastest
				if (sourceArray.Rank != destinationArray.Rank) throw new RankException("The specified arrays must have the same number of dimensions.");
				Copy(MultiArray.Flat(sourceArray), sourceIndex, MultiArray.Flat(destinationArray), destinationIndex, length);
				return;
			}
			if (length > sourceArray.Length - sourceIndex) throw new ArgumentException("Source array was not long enough. Check the source index, length, and the array's lower bounds.", nameof(sourceArray));
			if (length > destinationArray.Length - destinationIndex) throw new ArgumentException("Destination array was not long enough. Check the destination index, length, and the array's lower bounds.", nameof(destinationArray));

			bool structsFrom = ValueType.IsArray(sourceArray), structsTo = ValueType.IsArray(destinationArray);
			if (!structsFrom && !structsTo)
			{
				Class source = Class.Of(sourceArray).GetComponentType(), target = Class.Of(destinationArray).GetComponentType();
				if (target.IsAssignableFrom(source))
				{
					JavaSystem.ArrayCopy(sourceArray, sourceIndex, destinationArray, destinationIndex, length);
					return;
				}

				// Elements of a base class or an interface may be of the class of the destination: each is looked at.
				// Arrays of classes that have nothing to do with each other are refused whatever they hold.
				// Deviation from .NET: so are arrays of different primitive types, which .NET widens.
				if (source.IsPrimitive() || target.IsPrimitive() || !(source.IsAssignableFrom(target) || source.IsInterface() || target.IsInterface()))
				{
					throw new ArrayTypeMismatchException("Source array type cannot be assigned to destination array type.");
				}
				try
				{
					JavaSystem.ArrayCopy(sourceArray, sourceIndex, destinationArray, destinationIndex, length);
				}
				catch (ArrayTypeMismatchException)
				{
					throw new InvalidCastException("At least one element in the source array could not be cast down to the destination array type.");
				}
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
				for (int i = 0; i != length; ++i) to[destinationIndex + i] = IL2X.Runtime.ReflectionNative.ArrayGetValue((ValueType)from[sourceIndex + i]!);
			}
		}

		/// <summary>Deviation from .NET: the same as Copy. Nothing is taken back when the copy stops at an element that does not fit.</summary>
		public static void ConstrainedCopy(Array sourceArray, int sourceIndex, Array destinationArray, int destinationIndex, int length)
		{
			Copy(sourceArray, sourceIndex, destinationArray, destinationIndex, length);
		}

		public void CopyTo(Array array, int index)
		{
			if (array != null && array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.");
			Copy(this, 0, array!, index, Length);
		}

		/// <summary>Always 0: every dimension of an array starts there.</summary>
		public int GetLowerBound(int dimension)
		{
			if ((uint)dimension >= (uint)Rank) throw new IndexOutOfRangeException();
			return 0;
		}

		public int GetUpperBound(int dimension) => GetLength(dimension) - 1;

		public bool IsFixedSize => true;
		public bool IsReadOnly => false;
		public bool IsSynchronized => false;
		public object SyncRoot => this;

		public static void Clear(Array array)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			Clear(array, 0, array.Length);
		}

		public static void Clear(Array array, int index, int length)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			array = MultiArray.Flat(array);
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
	}
}
