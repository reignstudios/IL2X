using System;

// Loops, branches, switches (jump tables, sparse, strings, patterns), goto and recursion.
internal static class Program
{
	private static int s_calls;

	private static bool Touch(bool value)
	{
		++s_calls;
		return value;
	}

	private static int Loops()
	{
		int sum = 0;
		for (int i = 0; i < 10; ++i)
		{
			if (i == 3) continue;
			if (i == 8) break;
			sum += i;
		}

		int n = 5;
		while (n > 0)
		{
			sum += n * 10;
			--n;
		}

		do
		{
			sum += 1000;
			++n;
		}
		while (n < 3);

		// nested loops with a labeled exit
		for (int y = 0; y < 5; ++y)
		{
			for (int x = 0; x < 5; ++x)
			{
				if (x * y == 6) goto done;
				sum += x * y;
			}
		}
	done:
		return sum;
	}

	private static string Dense(int value)
	{
		switch (value)
		{
			case 0: return "zero";
			case 1: return "one";
			case 2: return "two";
			case 3:
			case 4: return "three or four";
			case 6: return "six";
			default: return "other";
		}
	}

	private static int Sparse(int value)
	{
		switch (value)
		{
			case -1000: return 1;
			case 7: return 2;
			case 100: return 3;
			case 100000: return 4;
			case int.MaxValue: return 5;
			default: return 0;
		}
	}

	private static int Words(string word)
	{
		switch (word)
		{
			case "alpha": return 1;
			case "beta": return 2;
			case "gamma": return 3;
			case "delta": return 4;
			case "epsilon": return 5;
			case "zeta": return 6;
			case "eta": return 7;
			case "theta": return 8;
			default: return -1;
		}
	}

	private static string Classify(int value) => value switch
	{
		< 0 => "negative",
		0 => "zero",
		> 0 and < 10 => "small",
		>= 10 and < 100 => "medium",
		_ => "large"
	};

	private static int Fibonacci(int n) => n < 2 ? n : Fibonacci(n - 1) + Fibonacci(n - 2);

	private static int Ackermann(int m, int n)
	{
		if (m == 0) return n + 1;
		if (n == 0) return Ackermann(m - 1, 1);
		return Ackermann(m - 1, Ackermann(m, n - 1));
	}

	private static bool IsEven(int n) => n == 0 || IsOdd(n - 1);
	private static bool IsOdd(int n) => n != 0 && IsEven(n - 1);

	private static int Collatz(long n)
	{
		int steps = 0;
		while (n != 1)
		{
			n = (n & 1) == 0 ? n / 2 : n * 3 + 1;
			++steps;
		}
		return steps;
	}

	private static int Main()
	{
		Console.WriteLine(Loops());

		for (int i = -1; i <= 7; ++i) Console.WriteLine(Dense(i));

		int sparse = 0;
		int[] keys = { -1000, 7, 100, 100000, int.MaxValue, 8, -1 };
		foreach (int key in keys) sparse = sparse * 10 + Sparse(key);
		Console.WriteLine(sparse);

		string[] words = { "alpha", "theta", "zeta", "omega", "", "eta" };
		foreach (string word in words) Console.WriteLine(Words(word));

		int[] values = { -5, 0, 5, 50, 500 };
		foreach (int value in values) Console.WriteLine(Classify(value));

		// short circuit evaluation
		bool result = Touch(false) && Touch(true);
		result |= Touch(true) || Touch(false);
		result &= !(Touch(false) || Touch(false));
		Console.WriteLine(result);
		Console.WriteLine(s_calls);

		// conditional expressions that leave values on the evaluation stack across branches
		int a = s_calls;
		int b = (a > 3 ? a * 2 : a * 3) + (a < 3 ? 100 : 200) + (result ? 1 : 2);
		Console.WriteLine(b);
		Console.WriteLine(Math.Max(a > 4 ? a : -a, b > 4 ? 7 : 9));

		Console.WriteLine(Fibonacci(20));
		Console.WriteLine(Ackermann(2, 3));
		Console.WriteLine(IsEven(10));
		Console.WriteLine(IsOdd(7));
		Console.WriteLine(Collatz(27));

		return Fibonacci(10);
	}
}
