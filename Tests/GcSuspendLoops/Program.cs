using System;
using System.Runtime.CompilerServices;
using System.Threading;

// Threads that stay in loops which call nothing and allocate nothing, while the main thread collects a fixed
// number of times. A collection has to stop each of them inside its loop, and the program has to end.
//
// The threads say how far they are through volatile fields, which are read and written in place, so that the
// loops stay free of calls. The main thread waits for each of them before it collects: a collection that
// comes before a thread runs would show nothing.
internal static class Program
{
	private const int Collections = 20;
	private const int Steps = 200000;
	private const int Length = 4096;
	private const int Passes = 50;

	private static volatile int s_stop;
	private static volatile int s_signal;
	private static volatile int s_counted;
	private static volatile int s_summed;
	private static volatile int s_spun;
	private static int s_wrongCounts;
	private static int s_wrongSums;
	private static int s_ended;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static uint CountUp(int steps)
	{
		uint value = 1;
		for (int i = 0; i < steps; i++) value = value * 31 + (uint)i;
		return value;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long SumAll(int[] numbers, int passes)
	{
		long sum = 0;
		for (int pass = 0; pass < passes; pass++)
		{
			for (int i = 0; i < numbers.Length; i++) sum += numbers[i];
		}
		return sum;
	}

	// counts, and nothing else
	private static void Count()
	{
		uint expected = CountUp(Steps);
		int rounds = 0;
		int wrong = 0;
		while (s_stop == 0)
		{
			if (CountUp(Steps) != expected) wrong++;
			s_counted = ++rounds;
		}
		Interlocked.Add(ref s_wrongCounts, wrong);
		Interlocked.Increment(ref s_ended);
	}

	// sums an array that only this thread knows
	private static void Sum()
	{
		var numbers = new int[Length];
		long expected = 0;
		for (int i = 0; i < numbers.Length; i++)
		{
			numbers[i] = i * 3 + 1;
			expected += numbers[i];
		}
		expected *= Passes;

		int rounds = 0;
		int wrong = 0;
		while (s_stop == 0)
		{
			if (SumAll(numbers, Passes) != expected) wrong++;
			s_summed = ++rounds;
		}
		Interlocked.Add(ref s_wrongSums, wrong);
		Interlocked.Increment(ref s_ended);
	}

	// does nothing but read a volatile field until the main thread changes it
	private static void Spin()
	{
		int seen = 0;
		int rounds = 0;
		while (true)
		{
			while (s_signal == seen) { }
			seen = s_signal;
			if (seen < 0) break;
			s_spun = ++rounds;
		}
		Interlocked.Increment(ref s_ended);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Garbage(int round)
	{
		int total = 0;
		for (int i = 0; i < 100; i++)
		{
			var numbers = new int[16 + i];
			numbers[0] = round;
			total += numbers.Length;
		}
		return total;
	}

	private static void Main()
	{
		var threads = new[] { new Thread(Count), new Thread(Sum), new Thread(Spin) };
		foreach (Thread thread in threads) thread.Start();

		int collections = 0;
		int spun = 0;
		for (int round = 1; round <= Collections; round++)
		{
			// every thread is in its loop again, and the spinning one has nothing to leave it for
			int counted = s_counted;
			int summed = s_summed;
			while (s_counted == counted || s_summed == summed) Thread.Sleep(1);

			Garbage(round);
			GC.Collect();
			collections++;

			s_signal = round;
			while (s_spun != round) Thread.Sleep(1);
			spun++;
		}

		s_stop = 1;
		s_signal = -1;
		foreach (Thread thread in threads) thread.Join();

		Console.WriteLine("collections while three threads were in loops without a call: " + collections);
		Console.WriteLine("rounds of the counting loop with a wrong result: " + s_wrongCounts);
		Console.WriteLine("rounds of the summing loop with a wrong sum: " + s_wrongSums);
		Console.WriteLine("times the spinning loop saw the field change: " + spun);
		Console.WriteLine("threads that ended: " + s_ended);
	}
}
