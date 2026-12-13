using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Garbage collection: lots of short lived objects while live data, reachable in different ways, must survive.
internal sealed class Node
{
	public int Value;
	public Node? Next;
	public int[]? Payload;
}

internal struct Slot
{
	public long Id;
	public string? Name;
	public Node? Node;
}

[StructLayout(LayoutKind.Explicit)]
internal struct Tagged
{
	[FieldOffset(0)] public long Number;
	[FieldOffset(0)] public double Real;
	[FieldOffset(8)] public object? Reference;
	[FieldOffset(16)] public int Kind;
}

internal static class Program
{
	private static Tagged[] s_tagged = new Tagged[16];
	private static object? s_boxedTagged;
	private static Node? s_list;
	private static readonly List<string> s_names = new List<string>();
	private static Slot[] s_slots = new Slot[16];
	private static object? s_boxed;

	private static Node BuildList(int length, int payloadSize)
	{
		Node? head = null;
		for (int i = 0; i < length; ++i)
		{
			Node node = new Node { Value = i, Next = head };
			if (payloadSize != 0)
			{
				node.Payload = new int[payloadSize];
				node.Payload[payloadSize - 1] = i;
			}
			head = node;
		}
		return head!;
	}

	private static long Checksum(Node? node)
	{
		long sum = 0;
		for (; node != null; node = node.Next)
		{
			sum += node.Value;
			if (node.Payload != null) sum += node.Payload[node.Payload.Length - 1];
		}
		return sum;
	}

	private static int Churn(int rounds, int length, int payloadSize)
	{
		// every round drops the previous list
		int survivors = 0;
		long expected = (long)length * (length - 1); // Value=i and Payload[last]=i for each node
		for (int round = 0; round < rounds; ++round)
		{
			Node list = BuildList(length, payloadSize);
			string text = "round " + round.ToString();
			if (Checksum(list) == expected && text.Length >= 7) ++survivors;
		}
		return survivors;
	}

	private static int Main()
	{
		bool stress = GC.StressActive;
		int churnRounds = stress ? 20 : 700;
		int churnLength = stress ? 50 : 1000;
		int churnPayload = stress ? 4 : 20;
		int blockIters = stress ? 200 : 2000;
		int blockLimit = stress ? 20 : 200;

		// live data reachable from static fields, through arrays of structs, lists and boxes
		s_list = BuildList(2000, 8);
		for (int i = 0; i < 100; ++i) s_names.Add("name " + i.ToString());
		for (int i = 0; i < s_slots.Length; ++i)
		{
			s_slots[i].Id = i * 1000000007L;
			s_slots[i].Name = "slot " + i.ToString();
			s_slots[i].Node = BuildList(i + 1, 4);
		}
		s_boxed = 123456789L;

		// references in structs with an explicit layout: in an array, in a box and in a local
		for (int i = 0; i < s_tagged.Length; ++i)
		{
			s_tagged[i].Number = i;
			s_tagged[i].Reference = "tagged " + i.ToString();
			s_tagged[i].Kind = i % 3;
		}
		s_boxedTagged = new Tagged { Number = 1000, Reference = new int[] { 5, 6, 7 } };
		Tagged localTagged = default;
		localTagged.Reference = BuildList(40, 2);
		localTagged.Kind = 7;

		// live data reachable only from locals of this frame
		Node local = BuildList(500, 0);
		string[] words = new string[50];
		for (int i = 0; i < words.Length; ++i) words[i] = new string((char)('a' + i % 26), i + 1);
		int[][] jagged = new int[32][];
		for (int i = 0; i < jagged.Length; ++i)
		{
			jagged[i] = new int[i * 10 + 1];
			jagged[i][i * 10] = i;
		}

		Console.WriteLine(Churn(churnRounds, churnLength, churnPayload));
		GC.Collect();
		Console.WriteLine(Churn(churnRounds, churnLength, churnPayload));
		GC.Collect();

		// everything that was live is still intact
		Console.WriteLine(Checksum(s_list));
		Console.WriteLine(s_names.Count);
		Console.WriteLine(s_names[99]);
		long slots = 0;
		for (int i = 0; i < s_slots.Length; ++i) slots += s_slots[i].Id % 1000 + s_slots[i].Name!.Length + Checksum(s_slots[i].Node);
		Console.WriteLine(slots);
		Console.WriteLine((long)s_boxed);
		Console.WriteLine(Checksum(local));
		int letters = 0;
		for (int i = 0; i < words.Length; ++i) letters += words[i].Length + words[i][i] - 'a';
		Console.WriteLine(letters);
		int diagonal = 0;
		for (int i = 0; i < jagged.Length; ++i) diagonal += jagged[i][i * 10] + jagged[i].Length;
		Console.WriteLine(diagonal);
		long tagged = 0;
		for (int i = 0; i < s_tagged.Length; ++i) tagged += s_tagged[i].Number + s_tagged[i].Kind + ((string)s_tagged[i].Reference!).Length;
		Tagged unboxed = (Tagged)s_boxedTagged;
		Console.WriteLine(tagged + " " + (unboxed.Number + ((int[])unboxed.Reference!)[2]) + " " + (Checksum((Node)localTagged.Reference) + localTagged.Kind));

		// growing structures that are rebuilt while older versions become garbage
		List<int[]> blocks = new List<int[]>();
		for (int i = 0; i < blockIters; ++i)
		{
			blocks.Add(new int[64]);
			blocks[blocks.Count - 1][63] = i;
			if (blocks.Count == blockLimit)
			{
				int kept = blocks[blockLimit - 1][63];
				blocks = new List<int[]>();
				blocks.Add(new int[64]);
				blocks[0][63] = kept;
			}
		}
		Console.WriteLine(blocks.Count);
		Console.WriteLine(blocks[0][63]);

		// the settings of the .NET collector: they are kept, and change nothing here
		Console.WriteLine(System.Runtime.GCSettings.IsServerGC);
		Console.WriteLine(System.Runtime.GCSettings.LatencyMode);
		System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.LowLatency;
		Console.WriteLine(System.Runtime.GCSettings.LatencyMode);

		if (stress)
			Console.Error.WriteLine("GarbageCollection stress: collections=" + GC.CollectionCount());

		return 0;
	}
}
