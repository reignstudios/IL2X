using IL2X.Java.Lang;

namespace IL2X.Runtime
{
	/// <summary>
	/// Fills arrays from the constant data of array initializers. A class file has no place for bytes, so the
	/// compiler writes the data as text, one character for each byte, and the methods here put the elements
	/// together as a little endian machine reads them. A text of a class file holds 65535 bytes, so a long
	/// array comes in pieces: <c>first</c> is the element a piece starts at.
	///
	/// The compiler calls the method whose array is the array of the JVM (an <c>uint[]</c> is an <c>int[]</c>
	/// there, an <c>sbyte[]</c> a <c>byte[]</c>, a <c>ushort[]</c> a <c>char[]</c>).
	/// </summary>
	internal static class ArrayData
	{
		[NativeExport(NativeTarget.Java, "array.fill.Z")]
		internal static void Fill(bool[] array, string data, int first)
		{
			for (int i = 0; i != data.Length; ++i) array[first + i] = data[i] != 0;
		}

		[NativeExport(NativeTarget.Java, "array.fill.B")]
		internal static void Fill(byte[] array, string data, int first)
		{
			for (int i = 0; i != data.Length; ++i) array[first + i] = (byte)data[i];
		}

		[NativeExport(NativeTarget.Java, "array.fill.C")]
		internal static void Fill(char[] array, string data, int first)
		{
			for (int i = 0; i + 1 < data.Length; i += 2) array[first + (i >> 1)] = (char)(data[i] | data[i + 1] << 8);
		}

		[NativeExport(NativeTarget.Java, "array.fill.S")]
		internal static void Fill(short[] array, string data, int first)
		{
			for (int i = 0; i + 1 < data.Length; i += 2) array[first + (i >> 1)] = (short)(data[i] | data[i + 1] << 8);
		}

		[NativeExport(NativeTarget.Java, "array.fill.I")]
		internal static void Fill(int[] array, string data, int first)
		{
			for (int i = 0; i + 3 < data.Length; i += 4) array[first + (i >> 2)] = Int32At(data, i);
		}

		[NativeExport(NativeTarget.Java, "array.fill.J")]
		internal static void Fill(long[] array, string data, int first)
		{
			for (int i = 0; i + 7 < data.Length; i += 8) array[first + (i >> 3)] = Int64At(data, i);
		}

		[NativeExport(NativeTarget.Java, "array.fill.F")]
		internal static void Fill(float[] array, string data, int first)
		{
			for (int i = 0; i + 3 < data.Length; i += 4) array[first + (i >> 2)] = JavaNumbers.Int32BitsToSingle(Int32At(data, i));
		}

		[NativeExport(NativeTarget.Java, "array.fill.D")]
		internal static void Fill(double[] array, string data, int first)
		{
			for (int i = 0; i + 7 < data.Length; i += 8) array[first + (i >> 3)] = JavaNumbers.Int64BitsToDouble(Int64At(data, i));
		}

		private static int Int32At(string data, int index)
		{
			return data[index] | data[index + 1] << 8 | data[index + 2] << 16 | data[index + 3] << 24;
		}

		private static long Int64At(string data, int index)
		{
			return (uint)Int32At(data, index) | (long)Int32At(data, index + 4) << 32;
		}
	}
}
