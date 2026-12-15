using System;
using System.Threading;

// Weak references used by several threads at once while collections run: targets that are referenced are
// never lost, and targets nothing refers to are gone in the end. The collections during the run are the ones
// allocating brings about; each thread allocates enough for several.
internal sealed class Node
{
	public int Id;
	public byte[] Payload = new byte[1000];

	public Node(int id)
	{
		Id = id;
	}
}

internal static class Program
{
	private const int Rounds = 20;
	private const int PerRound = 100;

	private static int s_lost;
	private static readonly WeakReference[][] s_dropped = new WeakReference[4][];
	private static readonly WeakReference<Node>?[] s_shared = new WeakReference<Node>?[64];

	private static void Worker(object? argument)
	{
		int seed = (int)argument!;
		var keep = new Node[PerRound];
		var kept = new WeakReference<Node>[PerRound];
		var dropped = new WeakReference[Rounds * PerRound];

		for (int round = 0; round < Rounds; round++)
		{
			for (int i = 0; i < PerRound; i++)
			{
				keep[i] = new Node(seed + i);
				kept[i] = new WeakReference<Node>(keep[i]);
				dropped[round * PerRound + i] = new WeakReference(new Node(i));
			}

			// references other threads read and replace
			int slot = (seed / 1000 * 16 + round) & 63;
			Volatile.Write(ref s_shared[slot], kept[round % PerRound]);
			WeakReference<Node>? other = Volatile.Read(ref s_shared[(slot + 16) & 63]);
			if (other != null && other.TryGetTarget(out Node? theirs) && theirs.Payload.Length != 1000) Interlocked.Increment(ref s_lost);

			for (int i = 0; i < PerRound; i++)
			{
				if (!kept[i].TryGetTarget(out Node? node) || !ReferenceEquals(node, keep[i]) || node.Id != seed + i) Interlocked.Increment(ref s_lost);
			}
		}

		s_dropped[seed / 1000] = dropped;
		GC.KeepAlive(keep);
	}

	private static void Main()
	{
		var threads = new Thread[4];
		for (int i = 0; i < threads.Length; i++)
		{
			threads[i] = new Thread(Worker);
			threads[i].Start(i * 1000);
		}
		for (int i = 0; i < threads.Length; i++) threads[i].Join();

		GC.Collect();
		int dropped = 0, gone = 0;
		foreach (WeakReference[] references in s_dropped)
		{
			foreach (WeakReference reference in references)
			{
				dropped++;
				if (!reference.IsAlive) gone++;
			}
		}
		Console.WriteLine("referenced targets lost: " + s_lost);
		Console.WriteLine("unreferenced targets that are gone: " + (gone * 10 >= dropped * 9 ? "most" : gone + " of " + dropped));
	}
}
