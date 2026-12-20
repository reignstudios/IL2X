using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

// One thread moves references up and down inside one object[] and inside a List<object>, whose elements
// nothing else refers to, while other threads collect. A reference that is being moved is for a moment in
// neither of its two places: in a local, or, inside the copy of a range that overlaps itself, in whatever the
// copy keeps the words in. The element has to stay alive through that moment.
//
// The collecting threads allocate elements with the id -1 between the collections, so the memory of an
// element that was freed by mistake is soon one of those. Every move is undone within the round, so after any
// number of rounds each element is where it began.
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
	private const int Collections = 30;
	private const int Count = 2000;
	private const int Gap = 3;

	private static readonly int[] s_windows = { 2, 3, 4, 5, 8, 9, 16, 17, 33, 64 };

	private static volatile int s_stop;
	private static volatile int s_moved;
	private static int s_wrongSums;
	private static int s_arrayInPlace;
	private static int s_listInPlace;
	private static int s_listCount;
	private static int s_ended;

	// the window's elements go around once: each of them is first in turn, leaves the array for a local,
	// the others move down over its place, and it comes back as the last
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Rotate(object?[] slots, int at, int window)
	{
		for (int turn = 0; turn < window; turn++)
		{
			object? first = slots[at];
			Array.Copy(slots, at + 1, slots, at, window - 1);
			slots[at + window - 1] = first;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long SumOfIds(object?[] slots, List<object> list)
	{
		long sum = 0;
		for (int i = 0; i < Count; i++) sum += ((Item)slots[i]!).Id;
		for (int i = 0; i < list.Count; i++) sum += ((Item)list[i]).Id;
		return sum;
	}

	private static void Move()
	{
		// the array has room for the elements to move up by Gap; the list holds the ids after the array's
		var slots = new object?[Count + Gap];
		var list = new List<object>(Count);
		long expected = 0;
		for (int i = 0; i < Count; i++)
		{
			slots[i] = new Item(i);
			list.Add(new Item(Count + i));
			expected += i + Count + i;
		}

		int rounds = 0;
		int wrong = 0;
		while (s_stop == 0)
		{
			// all of them up, and down again
			Array.Copy(slots, 0, slots, Gap, Count);
			Array.Clear(slots, 0, Gap);
			Array.Copy(slots, Gap, slots, 0, Count);
			Array.Clear(slots, Count, Gap);

			// short ranges, which a copy may hold in registers as a whole
			for (int i = 0; i < s_windows.Length; i++)
			{
				int window = s_windows[i];
				Rotate(slots, (rounds * 7 + i * 131) % (Count - window), window);
			}

			// the last of the list to its front, and back
			object last = list[list.Count - 1];
			list.RemoveAt(list.Count - 1);
			list.Insert(0, last);
			object first = list[0];
			list.RemoveAt(0);
			list.Add(first);

			if ((rounds & 15) == 0 && SumOfIds(slots, list) != expected) wrong++;
			s_moved = ++rounds;
		}

		int arrayInPlace = 0;
		int listInPlace = 0;
		for (int i = 0; i < Count; i++)
		{
			if (slots[i] is Item inArray && inArray.Id == i) arrayInPlace++;
			if (i < list.Count && list[i] is Item inList && inList.Id == Count + i) listInPlace++;
		}
		s_wrongSums = wrong;
		s_arrayInPlace = arrayInPlace;
		s_listInPlace = listInPlace;
		s_listCount = list.Count;
		Interlocked.Increment(ref s_ended);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Garbage()
	{
		int total = 0;
		for (int i = 0; i < 200; i++) total += new Item(-1).Id;
		return total;
	}

	// a second thread that collects, at times of its own
	private static void Collect()
	{
		while (s_stop == 0)
		{
			Garbage();
			GC.Collect();
			Thread.Sleep(1);
		}
		Interlocked.Increment(ref s_ended);
	}

	private static void Main()
	{
		var threads = new[] { new Thread(Move), new Thread(Collect) };
		foreach (Thread thread in threads) thread.Start();

		int collections = 0;
		for (int round = 0; round < Collections; round++)
		{
			// the moving thread has been through a round since the last collection of this thread
			int moved = s_moved;
			while (s_moved == moved) Thread.Sleep(1);

			Garbage();
			GC.Collect();
			Garbage();
			collections++;
		}

		s_stop = 1;
		foreach (Thread thread in threads) thread.Join();

		Console.WriteLine("collections of the main thread while references moved: " + collections);
		Console.WriteLine("sums of the ids that were wrong on the way: " + s_wrongSums);
		Console.WriteLine("elements of the array in their places: " + s_arrayInPlace + " of " + Count);
		Console.WriteLine("elements of the list in their places: " + s_listInPlace + " of " + Count + ", count " + s_listCount);
		Console.WriteLine("threads that ended: " + s_ended);
	}
}
