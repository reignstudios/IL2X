using IL2X.Runtime;

namespace System
{
	// Arrays of an element type that is only known at run time.
	//
	// Deviation from .NET: a compiled program only contains the array types it uses, so only those can be
	// created; for any other this throws NotSupportedException. An array type is part of the program when the
	// program creates such arrays, names the type (a typeof or a cast is enough) or was published with it as
	// reflectable (--reflect "App.Item[]"). Every dimension starts at index 0: other lower bounds throw
	// PlatformNotSupportedException, as in a program compiled with .NET Native AOT.
	public abstract partial class Array
	{
		public static Array CreateInstance(Type elementType, int length)
		{
			if (elementType is null) throw new ArgumentNullException("elementType");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			return (Array)ArrayTypeNative.NewData(elementType.ArrayTypeHandle(1), length);
		}

		public static Array CreateInstance(Type elementType, int length1, int length2)
		{
			if (elementType is null) throw new ArgumentNullException("elementType");
			if (length1 < 0) throw new ArgumentOutOfRangeException("length1");
			if (length2 < 0) throw new ArgumentOutOfRangeException("length2");
			return Several(elementType.ArrayTypeHandle(2), new[] { length1, length2 });
		}

		public static Array CreateInstance(Type elementType, int length1, int length2, int length3)
		{
			if (elementType is null) throw new ArgumentNullException("elementType");
			if (length1 < 0) throw new ArgumentOutOfRangeException("length1");
			if (length2 < 0) throw new ArgumentOutOfRangeException("length2");
			if (length3 < 0) throw new ArgumentOutOfRangeException("length3");
			return Several(elementType.ArrayTypeHandle(3), new[] { length1, length2, length3 });
		}

		/// <summary>An array with one dimension per length; with one length it is a T[].</summary>
		public static Array CreateInstance(Type elementType, params int[] lengths)
		{
			if (elementType is null) throw new ArgumentNullException("elementType");
			if (lengths == null) throw new ArgumentNullException("lengths");
			if (lengths.Length == 0) throw new ArgumentException("Must provide at least one rank.");
			for (int i = 0; i != lengths.Length; ++i)
			{
				if (lengths[i] < 0) throw new ArgumentOutOfRangeException("lengths[" + i.ToString() + "]");
			}

			int arrayType = elementType.ArrayTypeHandle(lengths.Length);
			if (lengths.Length == 1) return (Array)ArrayTypeNative.NewData(arrayType, lengths[0]);
			return Several(arrayType, (int[])lengths.Clone());
		}

		public static Array CreateInstance(Type elementType, int[] lengths, int[] lowerBounds)
		{
			if (lengths == null) throw new ArgumentNullException("lengths");
			if (lowerBounds == null) throw new ArgumentNullException("lowerBounds");
			if (lengths.Length != lowerBounds.Length) throw new ArgumentException("The number of lengths and lowerBounds must match.");
			for (int i = 0; i != lowerBounds.Length; ++i)
			{
				if (lowerBounds[i] != 0) throw new PlatformNotSupportedException("Arrays with non-zero lower bounds are not supported.");
			}
			return CreateInstance(elementType, lengths);
		}

		/// <summary>An array of the given array type, which is a T[].</summary>
		public static Array CreateInstanceFromArrayType(Type arrayType, int length)
		{
			if (arrayType is null) throw new ArgumentNullException("arrayType");
			if (!arrayType.IsArray) throw new ArgumentException("Type must be an array type.", "arrayType");
			if (!arrayType.IsSZArray) throw new ArgumentException("The number of lengths provided does not match the array's rank.");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			return (Array)ArrayTypeNative.NewData(arrayType.GetElementType()!.ArrayTypeHandle(1), length);
		}

		/// <summary>An array of several dimensions: one array of the JVM with all elements, and the lengths.</summary>
		private static Array Several(int arrayType, int[] lengths)
		{
			return (Array)(object)MultiArray.Create(lengths, ArrayTypeNative.NewData(arrayType, MultiArray.CountOf(lengths)));
		}
	}
}
