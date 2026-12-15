using System;
using System.Runtime.CompilerServices;
using System.Threading;

// Memory from stackalloc stays what it is while the method that asked for it calls other methods, in a
// program with threads too: where threads are emulated (asm.js) a method leaves the C stack for every call.
internal static unsafe class Program
{
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Fill(int* values, int count, int seed)
	{
		for (int i = 0; i < count; i++) values[i] = seed + i;
	}

	// uses a lot of stack of its own
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Churn(int depth)
	{
		int* scratch = stackalloc int[32];
		Fill(scratch, 32, depth * 7);
		int sum = 0;
		for (int i = 0; i < 32; i++) sum += scratch[i];
		return depth == 0 ? sum : sum + Churn(depth - 1);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long Sum(int* values, int count)
	{
		long sum = 0;
		for (int i = 0; i < count; i++) sum += values[i];
		return sum;
	}

	private static string Buffers(int seed)
	{
		int* first = stackalloc int[100];
		Fill(first, 100, seed);
		long* second = stackalloc long[10];
		for (int i = 0; i < 10; i++) second[i] = seed * 1000000000L + i;
		int churned = Churn(20);
		Span<byte> bytes = stackalloc byte[seed + 20];
		bytes.Fill((byte)seed);
		Thread.Yield();
		int wrong = 0;
		for (int i = 0; i < 10; i++)
		{
			if (second[i] != seed * 1000000000L + i) wrong++;
		}
		foreach (byte value in bytes)
		{
			if (value != seed) wrong++;
		}
		return "sum " + Sum(first, 100) + ", churned " + churned + ", wrong " + wrong;
	}

	private static string InLoop()
	{
		long total = 0;
		for (int round = 0; round < 50; round++)
		{
			int* values = stackalloc int[16];
			Fill(values, 16, round);
			total += Churn(2) + Sum(values, 16);
		}
		return "total " + total;
	}

	private static string Caught()
	{
		int* values = stackalloc int[8];
		Fill(values, 8, 40);
		try
		{
			int* inner = stackalloc int[8];
			Fill(inner, 8, 50);
			if (Sum(inner, 8) > 0) throw new InvalidOperationException("thrown");
		}
		catch (InvalidOperationException e)
		{
			return e.Message + ", sum " + Sum(values, 8) + ", churned " + Churn(3);
		}
		return "not thrown";
	}

	// decimal arithmetic is built on stackalloc in the core library of IL2X
	private static string Decimals(int seed)
	{
		decimal value = seed + 0.25m;
		decimal product = value * 1.5m;
		decimal quotient = product / 7;
		return value + ", " + product + ", " + quotient + ", " + (value - 100.125m) + ", " + decimal.Round(quotient, 3);
	}

	private static void All(string who, int seed)
	{
		Console.WriteLine(who + " buffers: " + Buffers(seed));
		Console.WriteLine(who + " in a loop: " + InLoop());
		Console.WriteLine(who + " caught: " + Caught());
		Console.WriteLine(who + " decimals: " + Decimals(seed));
	}

	private static void Main()
	{
		All("main", 1);
		var thread = new Thread(() => All("thread", 2));
		thread.Start();
		thread.Join();

		var threads = new Thread[4];
		var results = new string[threads.Length];
		for (int i = 0; i < threads.Length; i++)
		{
			int index = i;
			threads[i] = new Thread(() =>
			{
				string? result = null;
				for (int round = 0; round < 20; round++)
				{
					string now = Buffers(index + 3) + "; " + Decimals(index + 3);
					if (result != null && result != now) now = "changed between rounds";
					result = now;
				}
				results[index] = result!;
			});
			threads[i].Start();
		}
		foreach (Thread each in threads) each.Join();
		for (int i = 0; i < results.Length; i++) Console.WriteLine("together " + i + ": " + results[i]);
		All("main again", 9);
	}
}