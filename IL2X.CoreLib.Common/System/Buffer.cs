using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Copies bytes between arrays of primitive values and between blocks of memory.
	///
	/// Deviation from .NET: BlockCopy, ByteLength, GetByte and SetByte accept every array whose elements are
	/// values without references to objects, not only arrays of primitive types (an array knows the size of its
	/// elements and whether they hold references at run time, but not whether they are primitive).
	/// </summary>
	public static unsafe class Buffer
	{
		/// <summary>Copies count bytes between two arrays of values; the ranges may overlap. All offsets are in bytes.</summary>
		public static void BlockCopy(Array src, int srcOffset, Array dst, int dstOffset, int count)
		{
			if (src == null) throw new ArgumentNullException("src");
			if (dst == null) throw new ArgumentNullException("dst");

			nuint sourceLength = ByteLengthOf(src, "src");
			nuint destinationLength = ReferenceEquals(src, dst) ? sourceLength : ByteLengthOf(dst, "dst");

			if (srcOffset < 0) throw new ArgumentOutOfRangeException("srcOffset", "Non-negative number required.");
			if (dstOffset < 0) throw new ArgumentOutOfRangeException("dstOffset", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");

			if ((nuint)srcOffset + (nuint)count > sourceLength || (nuint)dstOffset + (nuint)count > destinationLength)
			{
				throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			}

			RuntimeNative.MemoryCopy((byte*)InteropNative.ArrayData(dst) + dstOffset, (byte*)InteropNative.ArrayData(src) + srcOffset, (nuint)count);
		}

		/// <summary>The size of all elements of an array of values in bytes.</summary>
		public static int ByteLength(Array array)
		{
			if (array == null) throw new ArgumentNullException("array");

			nuint length = ByteLengthOf(array, "array");
			if (length > (nuint)int.MaxValue) throw new OverflowException();
			return (int)length;
		}

		/// <summary>The byte at a position counted in bytes from the start of the elements.</summary>
		public static byte GetByte(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if ((nuint)(uint)index >= ByteLengthOf(array, "array") || index < 0) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");
			return ((byte*)InteropNative.ArrayData(array))[index];
		}

		public static void SetByte(Array array, int index, byte value)
		{
			if (array == null) throw new ArgumentNullException("array");
			if ((nuint)(uint)index >= ByteLengthOf(array, "array") || index < 0) throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");
			((byte*)InteropNative.ArrayData(array))[index] = value;
		}

		/// <summary>
		/// Copies sourceBytesToCopy bytes; the blocks may overlap.
		/// Note the order of the parameters: the source comes first, unlike in the C functions.
		/// </summary>
		public static void MemoryCopy(void* source, void* destination, long destinationSizeInBytes, long sourceBytesToCopy)
		{
			if (sourceBytesToCopy > destinationSizeInBytes) throw new ArgumentOutOfRangeException("sourceBytesToCopy");

			if (sourceBytesToCopy < 0) throw new OverflowException();
			RuntimeNative.MemoryCopy(destination, source, (nuint)(ulong)sourceBytesToCopy);
		}

		public static void MemoryCopy(void* source, void* destination, ulong destinationSizeInBytes, ulong sourceBytesToCopy)
		{
			if (sourceBytesToCopy > destinationSizeInBytes) throw new ArgumentOutOfRangeException("sourceBytesToCopy");
			RuntimeNative.MemoryCopy(destination, source, (nuint)sourceBytesToCopy);
		}

		private static nuint ByteLengthOf(Array array, string parameterName)
		{
			int elementSize = InteropNative.ArrayValueSize(array);
			if (elementSize == 0) throw new ArgumentException("Object must be an array of primitives.", parameterName);
			return (nuint)array.Length * (nuint)elementSize;
		}
	}
}
