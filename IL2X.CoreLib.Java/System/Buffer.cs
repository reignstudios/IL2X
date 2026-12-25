namespace System
{
	/// <summary>
	/// Copies and reads the bytes of arrays of primitive values.
	///
	/// The Java target: an array of the JVM has no bytes a program can reach, so a byte of an element is
	/// computed from the element, in the order the other targets store it (the lowest byte first). A copy
	/// between arrays of the same kind that covers whole elements copies elements; any other goes byte by
	/// byte. Memory behind pointers (MemoryCopy) does not exist here.
	/// </summary>
	public static class Buffer
	{
		/// <summary>Copies count bytes between two arrays of primitive values; the ranges may overlap. All offsets are in bytes.</summary>
		public static void BlockCopy(Array src, int srcOffset, Array dst, int dstOffset, int count)
		{
			if (src == null) throw new ArgumentNullException("src");
			if (dst == null) throw new ArgumentNullException("dst");
			src = IL2X.Runtime.MultiArray.Flat(src);
			dst = IL2X.Runtime.MultiArray.Flat(dst);

			int sourceSize = ElementSize(src, "src");
			int destinationSize = ElementSize(dst, "dst");
			long sourceLength = (long)src.Length * sourceSize;
			long destinationLength = (long)dst.Length * destinationSize;

			if (srcOffset < 0) throw new ArgumentOutOfRangeException("srcOffset", "Non-negative number required.");
			if (dstOffset < 0) throw new ArgumentOutOfRangeException("dstOffset", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");

			if ((long)srcOffset + count > sourceLength || (long)dstOffset + count > destinationLength)
			{
				throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			}

			if (SameKind(src, dst) && srcOffset % sourceSize == 0 && dstOffset % sourceSize == 0 && count % sourceSize == 0)
			{
				IL2X.Java.Lang.JavaSystem.ArrayCopy(src, srcOffset / sourceSize, dst, dstOffset / sourceSize, count / sourceSize);
				return;
			}

			if (ReferenceEquals(src, dst) && dstOffset > srcOffset)
			{
				for (int i = count - 1; i >= 0; --i) SetByte(dst, dstOffset + i, GetByte(src, srcOffset + i));
			}
			else
			{
				for (int i = 0; i != count; ++i) SetByte(dst, dstOffset + i, GetByte(src, srcOffset + i));
			}
		}

		/// <summary>The size of all elements of an array of primitive values in bytes.</summary>
		public static int ByteLength(Array array)
		{
			if (array == null) throw new ArgumentNullException("array");
			array = IL2X.Runtime.MultiArray.Flat(array);

			long length = (long)array.Length * ElementSize(array, "array");
			if (length > int.MaxValue) throw new OverflowException();
			return (int)length;
		}

		/// <summary>The byte at a position counted in bytes from the start of the elements.</summary>
		public static byte GetByte(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			array = IL2X.Runtime.MultiArray.Flat(array);
			int size = ElementSize(array, "array");
			if (index < 0 || index >= (long)array.Length * size) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");
			return (byte)(Bits(array, index / size) >> ((index % size) * 8));
		}

		public static void SetByte(Array array, int index, byte value)
		{
			if (array == null) throw new ArgumentNullException("array");
			array = IL2X.Runtime.MultiArray.Flat(array);
			int size = ElementSize(array, "array");
			if (index < 0 || index >= (long)array.Length * size) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");

			int shift = (index % size) * 8;
			long bits = Bits(array, index / size);
			bits = (bits & ~(0xFFL << shift)) | ((long)value << shift);
			SetBits(array, index / size, bits);
		}

		// An array of a signed type and of the unsigned one of its size are the same class to the JVM, as are
		// char[] and ushort[], so each test here stands for both.
		private static int ElementSize(Array array, string parameterName)
		{
			if (array is byte[] || array is bool[]) return 1;
			if (array is char[] || array is short[]) return 2;
			if (array is int[] || array is float[]) return 4;
			if (array is long[] || array is double[]) return 8;
			throw new ArgumentException("Object must be an array of primitives.", parameterName);
		}

		private static bool SameKind(Array left, Array right)
		{
			return (left is byte[] && right is byte[]) || (left is bool[] && right is bool[]) || (left is char[] && right is char[])
				|| (left is short[] && right is short[]) || (left is int[] && right is int[]) || (left is float[] && right is float[])
				|| (left is long[] && right is long[]) || (left is double[] && right is double[]);
		}

		private static long Bits(Array array, int element)
		{
			if (array is byte[] bytes) return bytes[element];
			if (array is bool[] flags) return flags[element] ? 1 : 0;
			if (array is char[] chars) return chars[element];
			if (array is short[] shorts) return shorts[element];
			if (array is int[] ints) return ints[element];
			if (array is float[] floats) return BitConverter.SingleToInt32Bits(floats[element]);
			if (array is long[] longs) return longs[element];
			return BitConverter.DoubleToInt64Bits(((double[])array)[element]);
		}

		private static void SetBits(Array array, int element, long bits)
		{
			if (array is byte[] bytes) bytes[element] = (byte)bits;
			else if (array is bool[] flags) flags[element] = (bits & 0xFF) != 0;
			else if (array is char[] chars) chars[element] = (char)bits;
			else if (array is short[] shorts) shorts[element] = (short)bits;
			else if (array is int[] ints) ints[element] = (int)bits;
			else if (array is float[] floats) floats[element] = BitConverter.Int32BitsToSingle((int)bits);
			else if (array is long[] longs) longs[element] = bits;
			else ((double[])array)[element] = BitConverter.Int64BitsToDouble(bits);
		}
	}
}
