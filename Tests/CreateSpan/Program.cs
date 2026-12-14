using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// Constant data as a span: RuntimeHelpers.CreateSpan<T>(RuntimeFieldHandle), which is what the C# compiler
// calls for 'stackalloc T[] { ... }', for a collection expression and for an array initializer that become
// a ReadOnlySpan<T> of constants. ExpectedOutput.txt is what .NET prints.
internal static unsafe class Program
{
	private enum Level : short
	{
		Low = -2,
		Middle = 300,
		High = 32000
	}

	private static ReadOnlySpan<int> Primes => [2, 3, 5, 7, 11, 13, 17, 19, 23, 29];

	private static ReadOnlySpan<ushort> Table => new ushort[] { 0x0001, 0x0203, 0x0405, 0xFFFE, 0x8000 };

	private static ReadOnlySpan<long> Powers =>
	[
		1, 10, 100, 1000, 10000, 100000, 1000000, 10000000, 100000000, 1000000000, 10000000000, 100000000000,
		1000000000000, 10000000000000, 100000000000000, 1000000000000000, 10000000000000000, 100000000000000000,
		1000000000000000000
	];

	private static int Main()
	{
		Stackalloc();
		CollectionExpressions();
		ArrayInitializers();
		Properties();
		Memory();
		return 0;
	}

	private static void Stackalloc()
	{
		Console.WriteLine("== stackalloc");

		Span<int> numbers = stackalloc int[] { 3, 9, 1 };
		Console.WriteLine(Join(numbers));
		numbers[1] = -numbers[1];
		numbers.Sort();
		Console.WriteLine(Join(numbers));

		Span<char> letters = stackalloc char[] { 'I', 'L', '2', 'X', '\u00e9', '\uffff' };
		Console.WriteLine(letters.Length + " " + new string(letters.Slice(0, 4)) + " " + (int)letters[4] + " " + (int)letters[5]);

		Span<double> reals = stackalloc[] { 1.5, -2.25, 1e300, double.Epsilon };
		Console.WriteLine(Join(reals));

		Span<long> large = stackalloc long[] { long.MinValue, -1, 0, 0x0102030405060708, long.MaxValue };
		Console.WriteLine(Join(large));

		Span<short> small = stackalloc short[] { -32768, 258, 32767 };
		Console.WriteLine(Join(small));

		Span<float> singles = stackalloc float[] { 0.5f, -3f, 16777216f };
		Console.WriteLine(Join(singles));

		Span<byte> bytes = stackalloc byte[] { 1, 2, 3, 250, 255 };
		Console.WriteLine(Join(bytes));

		uint* pointer = stackalloc uint[] { 0xDEADBEEF, 7, 0x80000000 };
		Console.WriteLine(pointer[0].ToString("X") + " " + pointer[1] + " " + pointer[2]);

		// every call gets its own copy
		Console.WriteLine(Counter(1) + " " + Counter(10) + " " + Counter(100));
	}

	private static int Counter(int add)
	{
		Span<int> values = stackalloc int[] { 1, 2, 3, 4 };
		for (int i = 0; i != values.Length; ++i) values[i] += add;
		int sum = 0;
		foreach (int value in values) sum += value;
		return sum;
	}

	private static void CollectionExpressions()
	{
		Console.WriteLine("== collection expressions");

		ReadOnlySpan<int> numbers = [1, 2, 3];
		Console.WriteLine(Join(numbers));

		ReadOnlySpan<char> letters = ['s', 'p', 'a', 'n'];
		Console.WriteLine(letters.Length + " " + new string(letters));

		ReadOnlySpan<double> reals = [0.1, 2.5, -1e-10];
		Console.WriteLine(Join(reals));

		ReadOnlySpan<ulong> large = [ulong.MaxValue, 1, 0x8000000000000000];
		Console.WriteLine(Join(large));

		ReadOnlySpan<sbyte> signed = [-128, -1, 127];
		Console.WriteLine(Join(signed));

		ReadOnlySpan<bool> flags = [true, false, true, true];
		Console.WriteLine(Join(flags));

		ReadOnlySpan<Level> levels = [Level.High, Level.Low, Level.Middle];
		Console.WriteLine(levels.Length + " " + (int)levels[0] + " " + (int)levels[1] + " " + (int)levels[2]);

		ReadOnlySpan<int> one = [42];
		Console.WriteLine(one.Length + " " + one[0]);
	}

	private static void ArrayInitializers()
	{
		Console.WriteLine("== array initializers");

		ReadOnlySpan<int> numbers = new int[] { 10, -20, 30, int.MinValue };
		Console.WriteLine(Join(numbers));

		ReadOnlySpan<char> letters = new[] { 'a', 'b', 'c' };
		Console.WriteLine(letters.Length + " " + new string(letters));

		ReadOnlySpan<float> singles = new float[] { 1.25f, float.MaxValue };
		Console.WriteLine(Join(singles));

		ReadOnlySpan<ushort> words = new ushort[] { 65535, 256, 1 };
		Console.WriteLine(Join(words));

		ReadOnlySpan<byte> bytes = new byte[] { 9, 8, 7 };
		Console.WriteLine(Join(bytes));

		// parts of the data
		Console.WriteLine(Join(numbers.Slice(1, 2)) + " | " + numbers.IndexOf(30) + " " + numbers.Contains(31));
		int[] copy = numbers.ToArray();
		copy[0] = 11;
		Console.WriteLine(copy[0] + " " + numbers[0]);
	}

	private static void Properties()
	{
		Console.WriteLine("== properties");

		Console.WriteLine(Join(Primes));
		int sum = 0;
		foreach (int prime in Primes) sum += prime;
		Console.WriteLine(Primes.Length + " " + sum + " " + Primes[Primes.Length - 1]);

		Console.WriteLine(Join(Table));
		Console.WriteLine(Powers.Length + " " + Powers[18] + " " + Powers[9] * Powers[9] + " " + Powers.BinarySearch(1000000L));

		long total = 0;
		for (int i = 0; i != Powers.Length; ++i) total += Powers[i] % 7;
		Console.WriteLine(total);
	}

	private static void Memory()
	{
		Console.WriteLine("== memory");

		// the span is the data of the program: the same every time, and nothing is allocated
		ReadOnlySpan<int> first = Primes;
		ReadOnlySpan<int> second = Primes;
		Console.WriteLine(Unsafe.AreSame(ref MemoryMarshal.GetReference(first), ref MemoryMarshal.GetReference(second)));

		// aligned for its elements
		fixed (long* powers = Powers)
		fixed (int* primes = Primes)
		fixed (ushort* table = Table)
		{
			Console.WriteLine(((nuint)powers % sizeof(long) == 0) + " " + ((nuint)primes % sizeof(int) == 0) + " " + ((nuint)table % sizeof(ushort) == 0));
			Console.WriteLine(powers[3] + " " + primes[9] + " " + table[4]);
		}

		// the bytes of the elements
		ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(Table);
		Console.WriteLine(bytes.Length + " " + Join(bytes));
	}

	private static string Join<T>(ReadOnlySpan<T> values)
	{
		string text = "";
		for (int i = 0; i != values.Length; ++i) text += (i == 0 ? "" : " ") + values[i]!.ToString();
		return text;
	}

	private static string Join<T>(Span<T> values) => Join((ReadOnlySpan<T>)values);
}
