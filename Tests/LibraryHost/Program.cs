using System;
using System.Text;

// A program that is built as a library: Host.c of this directory is the application that hosts it. The host
// starts a thread of its own, calls IL2X_Main on it with two arguments and returns what IL2X_Main returned,
// which is what Main returns here.
//
// The program prints its arguments, so the test shows that they arrive (the second one has characters outside
// ASCII, which the host gives as UTF-8 on every system), and it creates enough objects for the collector to
// run several times on the thread of the host, with objects that have to stay alive across the collections.

internal static class Program
{
	private sealed class Node
	{
		public Node? Next;
		public int[] Values = new int[0];
		public string Text = "";
	}

	// a build that collects at every allocation (--gc-stress) gets through far fewer
	private static readonly int Rounds = GC.StressActive ? 3000 : 400000;
	private const int Kept = 1000;

	private static int Main(string[] args)
	{
		Console.WriteLine("program: " + args.Length + " arguments");
		for (int i = 0; i != args.Length; ++i) Console.WriteLine("program: argument " + i + " is '" + Describe(args[i]) + "'");

		// a list of the newest objects stays alive, everything older is garbage: about 80 MB in all
		Node? newest = null;
		int length = 0;
		for (int round = 0; round != Rounds; ++round)
		{
			var node = new Node { Next = newest, Values = new int[16 + round % 32], Text = "node " + round };
			for (int i = 0; i != node.Values.Length; ++i) node.Values[i] = round + i;
			newest = node;
			if (++length > Kept)
			{
				// cut the list behind the newest objects
				Node last = newest;
				for (int i = 1; i != Kept; ++i) last = last.Next!;
				last.Next = null;
				length = Kept;
			}
		}
		Console.WriteLine("program: kept the newest " + length + " of its nodes");
		Console.WriteLine("program: the kept nodes are " + (Check(newest) ? "intact" : "DAMAGED"));
		return 42;
	}

	/// <summary>Whether the kept list is what was put into it: the newest nodes, each with its numbers and its text.</summary>
	private static bool Check(Node? newest)
	{
		int round = Rounds - 1;
		int count = 0;
		for (Node? node = newest; node != null; node = node.Next, --round, ++count)
		{
			if (node.Values.Length != 16 + round % 32 || node.Text != "node " + round) return false;
			for (int i = 0; i != node.Values.Length; ++i)
			{
				if (node.Values[i] != round + i) return false;
			}
		}
		return count == Kept;
	}

	/// <summary>A text with every character outside ASCII as its number, so the output is the same whatever a console does with it.</summary>
	private static string Describe(string text)
	{
		var builder = new StringBuilder();
		foreach (char c in text)
		{
			if (c >= ' ' && c < 127) builder.Append(c);
			else builder.Append("\\u").Append(((int)c).ToString("X4"));
		}
		return builder.ToString();
	}
}
