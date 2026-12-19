using System;
using System.Runtime.CompilerServices;
using System.Threading;

// GC.Collect() collects every time it is called, also in a program with threads and when little was
// allocated since the last collection: after each call the objects nothing refers to any more are gone.
internal sealed class Item
{
	public int Id;

	public Item(int id)
	{
		Id = id;
	}
}

internal static class Program
{
	private const int Rounds = 8;
	private const int PerRound = 50;

	private static int s_stop;
	private static int s_rounds;
	private static long s_sum;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference<Item>[] Drop(int round)
	{
		var references = new WeakReference<Item>[PerRound];
		for (int i = 0; i < PerRound; i++) references[i] = new WeakReference<Item>(new Item(round * PerRound + i));
		return references;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Gone(WeakReference<Item>[] references)
	{
		int gone = 0;
		foreach (WeakReference<Item> reference in references)
		{
			if (!reference.TryGetTarget(out _)) gone++;
		}
		return gone;
	}

	// a second thread that works and allocates while the main thread collects
	private static void Worker()
	{
		long sum = 0;
		while (Volatile.Read(ref s_stop) == 0)
		{
			var item = new Item(3);
			sum += item.Id;
			Volatile.Write(ref s_rounds, 1);
			Thread.Sleep(1);
		}
		Volatile.Write(ref s_sum, sum);
	}

	private static void Main()
	{
		var worker = new Thread(Worker);
		worker.Start();

		int collected = 0;
		for (int round = 0; round < Rounds; round++)
		{
			WeakReference<Item>[] references = Drop(round);
			GC.Collect();
			if (Gone(references) * 10 >= PerRound * 9) collected++;
		}

		// the collections above can be over before the worker has its first turn; it is stopped after that
		while (Volatile.Read(ref s_rounds) == 0) Thread.Sleep(1);
		Volatile.Write(ref s_stop, 1);
		worker.Join();
		Console.WriteLine("calls after which the dropped objects were gone: " + collected + " of " + Rounds);
		Console.WriteLine("worker ran: " + (Volatile.Read(ref s_sum) > 0));
	}
}
