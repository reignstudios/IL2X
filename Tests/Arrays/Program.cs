using System;

// Arrays: element types of every size, initializers, jagged arrays, copying and bounds.
internal struct Cell
{
	public byte Kind;
	public int Value;
	public string? Label;
}

internal static class Program
{
	private static readonly int[] s_primes = { 2, 3, 5, 7, 11, 13, 17, 19, 23, 29 };
	private static readonly byte[] s_bytes = { 0, 1, 127, 128, 255 };
	private static readonly long[] s_longs = { long.MinValue, -1, 0, 1, long.MaxValue };
	private static readonly char[] s_chars = { 'I', 'L', '2', 'X' };
	private static readonly double[] s_doubles = { 0.5, 1.5, -2.25, 1e10 };
	private static readonly short[] s_shorts = { -32768, -1, 0, 32767 };
	private static readonly bool[] s_flags = { true, false, true, true };

	private static void Print(string label, long value)
	{
		Console.Write(label);
		Console.Write(": ");
		Console.WriteLine(value);
	}

	private static void Sort(int[] values)
	{
		for (int i = 1; i < values.Length; ++i)
		{
			int value = values[i];
			int j = i - 1;
			while (j >= 0 && values[j] > value)
			{
				values[j + 1] = values[j];
				--j;
			}
			values[j + 1] = value;
		}
	}

	private static void QuickSort(int[] values, int low, int high)
	{
		if (low >= high) return;
		int pivot = values[(low + high) / 2];
		int i = low;
		int j = high;
		while (i <= j)
		{
			while (values[i] < pivot) ++i;
			while (values[j] > pivot) --j;
			if (i <= j)
			{
				(values[i], values[j]) = (values[j], values[i]);
				++i;
				--j;
			}
		}
		QuickSort(values, low, j);
		QuickSort(values, i, high);
	}

	private static int Sum(params int[] values)
	{
		int sum = 0;
		foreach (int value in values) sum += value;
		return sum;
	}

	private static int[] Sieve(int limit)
	{
		bool[] composite = new bool[limit + 1];
		int count = 0;
		for (int i = 2; i <= limit; ++i)
		{
			if (composite[i]) continue;
			++count;
			for (int j = i * 2; j <= limit; j += i) composite[j] = true;
		}

		int[] primes = new int[count];
		int index = 0;
		for (int i = 2; i <= limit; ++i)
		{
			if (!composite[i]) primes[index++] = i;
		}
		return primes;
	}

	private static int Main()
	{
		// initializers of every element size
		Print("primes", Sum(s_primes));
		long total = 0;
		foreach (byte value in s_bytes) total += value;
		Print("bytes", total);
		Print("longs", s_longs[0] + s_longs[4] + s_longs[1]);
		Print("long max", s_longs[4]);
		Console.WriteLine(new string(s_chars));
		Print("doubles", (long)(s_doubles[0] + s_doubles[1] + s_doubles[2] + s_doubles[3]));
		Print("shorts", s_shorts[0] + s_shorts[3] + s_shorts[1]);
		int flags = 0;
		foreach (bool flag in s_flags) flags = flags * 2 + (flag ? 1 : 0);
		Print("flags", flags);

		// new arrays are zeroed
		int[] zeros = new int[8];
		string[] nulls = new string[3];
		Cell[] cells = new Cell[3];
		Print("zeros", Sum(zeros));
		Console.WriteLine(nulls[1] == null);
		Console.WriteLine(cells[2].Label == null && cells[2].Value == 0);
		Print("empty", new long[0].Length);

		// element access for every kind of element
		ushort[] words = new ushort[4];
		for (int i = 0; i < words.Length; ++i) words[i] = (ushort)(60000 + i * 2000);
		Print("words", words[0] + words[3]);
		sbyte[] signed = { -128, -1, 127 };
		Print("signed", signed[0] + signed[1] + signed[2]);
		float[] floats = { 1.5f, 2.5f };
		floats[0] *= 3;
		Print("floats", (int)(floats[0] + floats[1]));
		uint[] unsigned = { 4000000000u, 1 };
		Print("unsigned", unsigned[0] + unsigned[1]);

		cells[1].Kind = 9;
		cells[1].Value = -4;
		cells[1].Label = "cell";
		cells[2] = cells[1];
		cells[2].Value *= 2;
		ref Cell first = ref cells[0];
		first.Value = 100;
		Print("cells", cells[0].Value + cells[1].Value + cells[2].Value + cells[2].Kind);
		Console.WriteLine(cells[2].Label);

		string[] names = { "delta", "alpha", "charlie", "bravo" };
		names[0] = names[1] + names[3];
		Console.WriteLine(names[0]);
		Print("names", names.Length);

		object[] objects = { 1, "two", 3L, null!, new int[2] };
		int kinds = 0;
		foreach (object item in objects)
		{
			kinds *= 10;
			if (item is int) kinds += 1;
			else if (item is string) kinds += 2;
			else if (item is long) kinds += 3;
			else if (item is int[]) kinds += 4;
			else if (item is long[]) kinds += 5;
		}
		Print("kinds", kinds);

		// jagged arrays
		int[][] triangle = new int[5][];
		for (int row = 0; row < triangle.Length; ++row)
		{
			triangle[row] = new int[row + 1];
			triangle[row][0] = triangle[row][row] = 1;
			for (int column = 1; column < row; ++column)
			{
				triangle[row][column] = triangle[row - 1][column - 1] + triangle[row - 1][column];
			}
		}
		foreach (int[] row in triangle)
		{
			foreach (int value in row)
			{
				Console.Write(value);
				Console.Write(' ');
			}
			Console.WriteLine();
		}

		// copying, clearing and resizing
		int[] copy = new int[12];
		Array.Copy(s_primes, 0, copy, 1, 10);
		Print("copy", copy[0] + copy[1] + copy[10] + copy[11]);
		Array.Copy(copy, 1, copy, 3, 5); // overlapping
		Print("overlap", copy[3] * 1000 + copy[7] * 10 + copy[8]);
		Array.Clear(copy, 2, 8);
		Print("cleared", Sum(copy));
		Array.Resize(ref copy, 3);
		Print("resized", copy.Length * 100 + Sum(copy));
		string[] moreNames = new string[6];
		Array.Copy(names, moreNames, 4);
		Console.WriteLine(moreNames[3] + (moreNames[5] ?? "-"));

		// sorting and searching
		int[] unsorted = { 9, -3, 7, 0, 7, 100, -50, 4 };
		int[] second = new int[unsorted.Length];
		Array.Copy(unsorted, second, unsorted.Length);
		Sort(unsorted);
		QuickSort(second, 0, second.Length - 1);
		bool same = true;
		for (int i = 0; i < unsorted.Length; ++i)
		{
			Console.Write(unsorted[i]);
			Console.Write(i + 1 < unsorted.Length ? "," : "\n");
			same &= unsorted[i] == second[i];
		}
		Console.WriteLine(same);

		int[] primes = Sieve(1000);
		Print("prime count", primes.Length);
		Print("last prime", primes[primes.Length - 1]);
		Print("params", Sum(1, 2, 3) + Sum());

		// bounds are checked
		int caught = 0;
		int index = primes.Length;
		try
		{
			primes[index] = 1;
		}
		catch (IndexOutOfRangeException)
		{
			++caught;
		}
		try
		{
			caught += primes[-1 - (index & 0)];
		}
		catch (IndexOutOfRangeException)
		{
			++caught;
		}
		try
		{
			int[]? missing = index > 0 ? null : primes;
			caught += missing!.Length;
		}
		catch (NullReferenceException)
		{
			++caught;
		}
		try
		{
			caught += new int[index - 1000].Length;
		}
		catch (OverflowException)
		{
			++caught;
		}
		Print("caught", caught);

		return primes.Length;
	}
}
