using System;
using System.Runtime.Intrinsics.Extensions.Arm;

// SME2 (the classes Sme and SmeF64f64): whole operations over spans, each computed by plain code first. The
// plain code is the definition of the result: a sum of products in the order of its terms, every product
// added with one rounding (FusedMultiplyAdd), and for the dot product of floating point numbers 16 running
// sums (8 for double) that are added in pairs at the end. A matrix is printed as one number made of all its
// elements, and compared element by element.
internal static partial class Program
{
	private static float NextSingle() => ((long)(Next() % 2000001) - 1000000) / 1024f;
	private static double NextDouble() => ((long)(Next() % 2000000001) - 1000000000) / 4096.0;

	private static ulong Fold(float[] values)
	{
		ulong result = 0xCBF29CE484222325;
		for (int i = 0; i < values.Length; i++) result = (result ^ Bits(values[i])) * 0x100000001B3;
		return result;
	}

	private static ulong Fold(double[] values)
	{
		ulong result = 0xCBF29CE484222325;
		for (int i = 0; i < values.Length; i++) result = (result ^ Bits(values[i])) * 0x100000001B3;
		return result;
	}

	private static void CheckAll(string name, float[] expected, float[] actual)
	{
		for (int i = 0; i < expected.Length; i++)
		{
			if (Bits(expected[i]) != Bits(actual[i])) { Fail(name + " at " + i.ToString() + ": " + Hex(Bits(actual[i]), 8)); return; }
		}
	}

	private static void CheckAll(string name, double[] expected, double[] actual)
	{
		for (int i = 0; i < expected.Length; i++)
		{
			if (Bits(expected[i]) != Bits(actual[i])) { Fail(name + " at " + i.ToString() + ": " + Hex(Bits(actual[i]), 16)); return; }
		}
	}

	private static float[] Multiply(float[] left, float[] right, float[] start, int rows, int inner, int columns, bool add)
	{
		float[] result = new float[rows * columns];
		for (int row = 0; row < rows; row++)
		{
			for (int column = 0; column < columns; column++)
			{
				float sum = add ? start[row * columns + column] : 0;
				for (int k = 0; k < inner; k++) sum = MathF.FusedMultiplyAdd(left[row * inner + k], right[k * columns + column], sum);
				result[row * columns + column] = sum;
			}
		}
		return result;
	}

	private static double[] Multiply(double[] left, double[] right, double[] start, int rows, int inner, int columns, bool add)
	{
		double[] result = new double[rows * columns];
		for (int row = 0; row < rows; row++)
		{
			for (int column = 0; column < columns; column++)
			{
				double sum = add ? start[row * columns + column] : 0;
				for (int k = 0; k < inner; k++) sum = Math.FusedMultiplyAdd(left[row * inner + k], right[k * columns + column], sum);
				result[row * columns + column] = sum;
			}
		}
		return result;
	}

	private static float[] Outer(float[] left, float[] right, float[] start, bool subtract)
	{
		float[] result = new float[left.Length * right.Length];
		for (int row = 0; row < left.Length; row++)
		{
			for (int column = 0; column < right.Length; column++)
			{
				int at = row * right.Length + column;
				result[at] = MathF.FusedMultiplyAdd(subtract ? -left[row] : left[row], right[column], start[at]);
			}
		}
		return result;
	}

	private static double[] Outer(double[] left, double[] right, double[] start, bool subtract)
	{
		double[] result = new double[left.Length * right.Length];
		for (int row = 0; row < left.Length; row++)
		{
			for (int column = 0; column < right.Length; column++)
			{
				int at = row * right.Length + column;
				result[at] = Math.FusedMultiplyAdd(subtract ? -left[row] : left[row], right[column], start[at]);
			}
		}
		return result;
	}

	private static float Dot(float[] left, float[] right)
	{
		float[] sums = new float[16];
		for (int i = 0; i < left.Length; i++) sums[i & 15] = MathF.FusedMultiplyAdd(left[i], right[i], sums[i & 15]);
		for (int step = 1; step < 16; step *= 2)
		{
			for (int i = 0; i < 16; i += 2 * step) sums[i] += sums[i + step];
		}
		return sums[0];
	}

	private static double Dot(double[] left, double[] right)
	{
		double[] sums = new double[8];
		for (int i = 0; i < left.Length; i++) sums[i & 7] = Math.FusedMultiplyAdd(left[i], right[i], sums[i & 7]);
		for (int step = 1; step < 8; step *= 2)
		{
			for (int i = 0; i < 8; i += 2 * step) sums[i] += sums[i + step];
		}
		return sums[0];
	}

	private static bool Refuses(Action action)
	{
		try { action(); }
		catch (ArgumentException) { return true; }
		return false;
	}

	private static void TestSme()
	{
		Console.WriteLine("---- SME2: whole operations in streaming mode ----");
		Check("SmeF64f64 has Sme", SmeF64f64.IsSupported, SmeF64f64.IsSupported && Sme.IsSupported);
		Check("Sme.Arm64", Sme.IsSupported, Sme.Arm64.IsSupported);
		Check("SmeF64f64.Arm64", SmeF64f64.IsSupported, SmeF64f64.Arm64.IsSupported);
		if (Sme.IsSupported) Console.Error.WriteLine("the registers of the streaming mode have " + Sme.StreamingVectorBits.ToString() + " bits");

		// rows, inner, columns: below one register, across several, and each of the three as the long one
		int[][] shapes = [[1, 1, 1], [3, 5, 7], [16, 16, 16], [17, 33, 18], [40, 3, 70], [5, 100, 5], [33, 1, 47], [64, 65, 66]];
		foreach (int[] shape in shapes)
		{
			int rows = shape[0], inner = shape[1], columns = shape[2];
			string name = rows.ToString() + " x " + inner.ToString() + " x " + columns.ToString();
			float[] left = Each(rows * inner, i => NextSingle()), right = Each(inner * columns, i => NextSingle()), start = Each(rows * columns, i => NextSingle());
			double[] leftDouble = Each(rows * inner, i => NextDouble()), rightDouble = Each(inner * columns, i => NextDouble()), startDouble = Each(rows * columns, i => NextDouble());

			float[] product = Multiply(left, right, start, rows, inner, columns, false), sum = Multiply(left, right, start, rows, inner, columns, true);
			double[] productDouble = Multiply(leftDouble, rightDouble, startDouble, rows, inner, columns, false), sumDouble = Multiply(leftDouble, rightDouble, startDouble, rows, inner, columns, true);
			ExpectHex("matrices " + name, [Fold(product), Fold(sum), Fold(productDouble), Fold(sumDouble)]);

			// the outer product of the first column of numbers and the first row
			float[] column0 = Part(left, 0, rows), row0 = Part(right, 0, columns);
			double[] columnDouble = Part(leftDouble, 0, rows), rowDouble = Part(rightDouble, 0, columns);
			float[] added = Outer(column0, row0, start, false), subtracted = Outer(column0, row0, start, true);
			double[] addedDouble = Outer(columnDouble, rowDouble, startDouble, false), subtractedDouble = Outer(columnDouble, rowDouble, startDouble, true);
			ExpectHex("outer products " + rows.ToString() + " x " + columns.ToString(), [Fold(added), Fold(subtracted), Fold(addedDouble), Fold(subtractedDouble)]);

			if (Sme.IsSupported)
			{
				// the destination begins with other numbers, which MatrixMultiply has to replace
				float[] result = (float[])start.Clone();
				Sme.MatrixMultiply(left, right, result, rows, inner, columns);
				CheckAll("Sme.MatrixMultiply " + name, product, result);
				result = (float[])start.Clone();
				Sme.MatrixMultiplyAdd(left, right, result, rows, inner, columns);
				CheckAll("Sme.MatrixMultiplyAdd " + name, sum, result);
				result = (float[])start.Clone();
				Sme.AddOuterProduct(column0, row0, result);
				CheckAll("Sme.AddOuterProduct " + name, added, result);
				result = (float[])start.Clone();
				Sme.SubtractOuterProduct(column0, row0, result);
				CheckAll("Sme.SubtractOuterProduct " + name, subtracted, result);
			}
			if (SmeF64f64.IsSupported)
			{
				double[] result = (double[])startDouble.Clone();
				SmeF64f64.MatrixMultiply(leftDouble, rightDouble, result, rows, inner, columns);
				CheckAll("SmeF64f64.MatrixMultiply " + name, productDouble, result);
				result = (double[])startDouble.Clone();
				SmeF64f64.MatrixMultiplyAdd(leftDouble, rightDouble, result, rows, inner, columns);
				CheckAll("SmeF64f64.MatrixMultiplyAdd " + name, sumDouble, result);
				result = (double[])startDouble.Clone();
				SmeF64f64.AddOuterProduct(columnDouble, rowDouble, result);
				CheckAll("SmeF64f64.AddOuterProduct " + name, addedDouble, result);
				result = (double[])startDouble.Clone();
				SmeF64f64.SubtractOuterProduct(columnDouble, rowDouble, result);
				CheckAll("SmeF64f64.SubtractOuterProduct " + name, subtractedDouble, result);
			}
		}

		// a matrix inside a longer span, and special numbers: an infinity times zero is no number, in its place only
		{
			float[] left = [1, float.PositiveInfinity, -0f, 3, 1e30f, 1e-30f, 99], right = [0, 2, 1e30f, -1e30f, float.NaN, 4, 5, 6, 77], start = new float[8];
			float[] product = Multiply(left, right, start, 2, 3, 2, false);
			Expect("special numbers", product);
			if (Sme.IsSupported)
			{
				float[] result = [9, 9, 9, 9, 9, 9, 9, 9];
				Sme.MatrixMultiply(left, right, result, 2, 3, 2);
				CheckAll("Sme.MatrixMultiply special numbers", product, result);
				Check("Sme.MatrixMultiply leaves the rest of the span", 9f, result[4] + result[5] + result[6] + result[7] - 27);
				Check("Sme.MatrixMultiply refuses a short span", true, Refuses(() => Sme.MatrixMultiply(new float[5], new float[6], new float[4], 2, 3, 2)));
				Check("Sme.MatrixMultiply refuses a short destination", true, Refuses(() => Sme.MatrixMultiply(new float[6], new float[6], new float[3], 2, 3, 2)));
				Check("Sme.MatrixMultiply refuses a negative count", true, Refuses(() => Sme.MatrixMultiply(new float[6], new float[6], new float[4], 2, -3, 2)));
				Check("Sme.AddOuterProduct refuses a short destination", true, Refuses(() => Sme.AddOuterProduct(new float[3], new float[3], new float[8])));
				Check("Sme.DotProduct refuses two lengths", true, Refuses(() => Sme.DotProduct(new float[3], new float[4])));
				Sme.MatrixMultiply(new float[0], new float[0], result, 0, 0, 0);
				Check("Sme.MatrixMultiply of nothing", product[0], result[0]);
			}
		}

		// dot products: lengths around the 16 sums, around one register and around four
		int[] lengths = [0, 1, 7, 15, 16, 17, 31, 63, 64, 65, 255, 256, 257, 1000, 4099];
		foreach (int length in lengths)
		{
			float[] left = Each(length, i => NextSingle()), right = Each(length, i => NextSingle());
			double[] leftDouble = Each(length, i => NextDouble()), rightDouble = Each(length, i => NextDouble());
			sbyte[] leftBytes = Each(length, i => (sbyte)Next()), rightBytes = Each(length, i => (sbyte)Next());
			byte[] leftUnsigned = Each(length, i => (byte)leftBytes[i]), rightUnsigned = Each(length, i => (byte)rightBytes[i]);
			short[] leftWords = Each(length, i => (short)Next()), rightWords = Each(length, i => (short)Next());
			ushort[] leftUnsignedWords = Each(length, i => (ushort)leftWords[i]), rightUnsignedWords = Each(length, i => (ushort)rightWords[i]);

			float dot = Dot(left, right);
			double dotDouble = Dot(leftDouble, rightDouble);
			long dotBytes = 0, dotWords = 0;
			ulong dotUnsigned = 0, dotUnsignedWords = 0;
			for (int i = 0; i < length; i++)
			{
				dotBytes += leftBytes[i] * rightBytes[i];
				dotUnsigned += (ulong)(leftUnsigned[i] * rightUnsigned[i]);
				dotWords += (long)leftWords[i] * rightWords[i];
				dotUnsignedWords += (ulong)leftUnsignedWords[i] * rightUnsignedWords[i];
			}
			Console.WriteLine("dot products of " + length.ToString() + ": " + Hex(Bits(dot), 8) + " " + Hex(Bits(dotDouble), 16) + " " + dotBytes.ToString() + " " + dotUnsigned.ToString()
				+ " " + dotWords.ToString() + " " + dotUnsignedWords.ToString());
			if (Sme.IsSupported)
			{
				string name = " of " + length.ToString();
				Check("Sme.DotProduct float" + name, dot, Sme.DotProduct(left, right));
				Check("Sme.DotProduct double" + name, dotDouble, Sme.DotProduct(leftDouble, rightDouble));
				Check("Sme.DotProduct sbyte" + name, dotBytes, Sme.DotProduct(leftBytes, rightBytes));
				Check("Sme.DotProduct byte" + name, (long)dotUnsigned, (long)Sme.DotProduct(leftUnsigned, rightUnsigned));
				Check("Sme.DotProduct short" + name, dotWords, Sme.DotProduct(leftWords, rightWords));
				Check("Sme.DotProduct ushort" + name, (long)dotUnsignedWords, (long)Sme.DotProduct(leftUnsignedWords, rightUnsignedWords));
			}
		}

		// the largest products, and more of them than a 32 bit sum holds
		{
			const int length = 3000000;
			sbyte[] lowest = Each(length, i => sbyte.MinValue);
			byte[] highest = Each(length, i => byte.MaxValue);
			short[] lowestWords = Each(length, i => short.MinValue);
			ushort[] highestWords = Each(length, i => ushort.MaxValue);
			long expected = 16384L * length, expectedWords = 1073741824L * length;
			ulong expectedUnsigned = 65025UL * length, expectedUnsignedWords = 4294836225UL * length;
			Console.WriteLine("the largest products: " + expected.ToString() + " " + expectedUnsigned.ToString() + " " + expectedWords.ToString() + " " + expectedUnsignedWords.ToString());
			if (Sme.IsSupported)
			{
				Check("Sme.DotProduct sbyte, the largest", expected, Sme.DotProduct(lowest, lowest));
				Check("Sme.DotProduct byte, the largest", (long)expectedUnsigned, (long)Sme.DotProduct(highest, highest));
				Check("Sme.DotProduct short, the largest", expectedWords, Sme.DotProduct(lowestWords, lowestWords));
				Check("Sme.DotProduct ushort, the largest", (long)expectedUnsignedWords, (long)Sme.DotProduct(highestWords, highestWords));
			}
		}
	}
}
