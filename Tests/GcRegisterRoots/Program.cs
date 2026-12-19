using System;
using System.Runtime.CompilerServices;
using System.Threading;

// A thread whose only references to a chain of objects, to an array of numbers and to an array of objects are
// locals of a loop that runs while other threads collect. Where the compiler keeps such a local is its choice:
// a register, or a place on the stack. A collection has to find it in both.
//
// The main thread allocates objects and arrays of the same sizes with other contents between the collections,
// so memory of an object that was freed by mistake is soon handed out again, and the loop then sums something
// else. Under --gc-stress a freed object is overwritten at once.
internal sealed class Node
{
	public int Value;
	public Node? Next;

	public Node(int value, Node? next)
	{
		Value = value;
		Next = next;
	}
}

internal static class Program
{
	private const int Collections = 30;
	private const int Holders = 2;
	private const int Length = 500;
	private const int Passes = 20;

	private static volatile int s_stop;
	private static volatile int s_roundsFirst;
	private static volatile int s_roundsSecond;
	private static int s_rounds;
	private static int s_wrong;
	private static int s_ended;

	private static void HoldFirst() => Hold(0);
	private static void HoldSecond() => Hold(1);

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Hold(int which)
	{
		// nothing but the three locals refers to any of this
		Node? chain = null;
		var numbers = new int[Length];
		var nodes = new Node[Length];
		long expected = 0;
		for (int i = 0; i < Length; i++)
		{
			chain = new Node(i + 1 + which, chain);
			numbers[i] = i * 2 + which;
			nodes[i] = new Node(i * 5 + which, null);
			expected += chain.Value + numbers[i] + nodes[i].Value;
		}
		expected *= Passes;

		int rounds = 0;
		int wrong = 0;
		while (s_stop == 0)
		{
			long sum = 0;
			for (int pass = 0; pass < Passes; pass++)
			{
				for (Node? node = chain; node != null; node = node.Next) sum += node.Value;
				for (int i = 0; i < numbers.Length; i++) sum += numbers[i];
				for (int i = 0; i < nodes.Length; i++) sum += nodes[i].Value;
			}
			if (sum != expected) wrong++;
			rounds++;
			if (which == 0) s_roundsFirst = rounds;
			else s_roundsSecond = rounds;
		}

		Interlocked.Add(ref s_rounds, rounds);
		Interlocked.Add(ref s_wrong, wrong);
		Interlocked.Increment(ref s_ended);
	}

	// what the holders have, in size, with contents that no sum expects
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Garbage()
	{
		Node? chain = null;
		var numbers = new int[Length];
		var nodes = new Node[Length];
		for (int i = 0; i < Length; i++)
		{
			chain = new Node(1 << 20, chain);
			numbers[i] = 1 << 21;
			nodes[i] = new Node(1 << 22, null);
		}
		return chain!.Value + numbers[0] + nodes[0].Value;
	}

	private static void Main()
	{
		var threads = new[] { new Thread(HoldFirst), new Thread(HoldSecond) };
		foreach (Thread thread in threads) thread.Start();

		int collections = 0;
		for (int round = 0; round < Collections; round++)
		{
			// both holders are in their loops, and have been through them since the last collection
			int first = s_roundsFirst;
			int second = s_roundsSecond;
			while (s_roundsFirst == first || s_roundsSecond == second) Thread.Sleep(1);

			Garbage();
			GC.Collect();
			Garbage();
			collections++;
		}

		s_stop = 1;
		foreach (Thread thread in threads) thread.Join();

		Console.WriteLine("collections while " + Holders + " threads held their objects in locals: " + collections);
		Console.WriteLine("each thread summed them between the collections: " + (s_rounds >= Collections * Holders));
		Console.WriteLine("sums that were wrong: " + s_wrong);
		Console.WriteLine("threads that ended: " + s_ended);
	}
}
