using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

// Finalizers in a program that starts no thread. .NET runs them on a thread of its own; a program like
// this one gets them run on its main thread: when it waits for them, at the end of a collection it asked
// for, and when it creates the next object that has one - the last two never while it is inside a lock.
//
// A collector may find a stale pointer to a dead object on the stack, so the tests use many objects and
// ask for most of them, not all. Objects that have to be dead are made in methods of their own, which
// leave nothing of them behind in the method that collects.
internal class Tracked
{
	public static readonly int[] Ran = new int[16];

	public readonly int Group;
	public readonly int Id;

	public Tracked(int group, int id)
	{
		Group = group;
		Id = id;
	}

	public Tracked Copy() => (Tracked)MemberwiseClone();

	~Tracked()
	{
		Ran[Group]++;
	}
}

internal sealed class Phoenix
{
	// With room for all of them from the start: a list that grows leaves its smaller arrays behind with what
	// they held, and one stale pointer to such an array keeps as many objects as it has places (32 of 200 on RISC-V).
	public static List<Phoenix> Saved = new List<Phoenix>(256);

	public int Value;
	public int Runs;

	~Phoenix()
	{
		Runs++;
		Saved.Add(this);
	}
}

internal sealed class Child
{
	public int Value;
	public byte[] Payload = new byte[32];
}

internal sealed class Parent
{
	public static int Ran;
	public static int Intact;

	private readonly int id;
	private readonly Child child;

	public Parent(int id)
	{
		this.id = id;
		child = new Child { Value = id + 1000 };
		child.Payload[31] = (byte)id;
	}

	~Parent()
	{
		Ran++;
		if (child.Value == id + 1000 && child.Payload.Length == 32 && child.Payload[31] == (byte)id) Intact++;
	}
}

internal class Animal
{
	public static int InOrder;
	public static int Wrong;

	protected int stage;

	~Animal()
	{
		if (stage == 1) InOrder++;
		else Wrong++;
	}
}

internal sealed class Dog : Animal
{
	~Dog()
	{
		stage = 1;
	}
}

internal sealed class Spawner
{
	public static readonly int[] Ran = new int[3];

	private readonly int generation;

	public Spawner(int generation)
	{
		this.generation = generation;
	}

	~Spawner()
	{
		Ran[generation]++;

		// a finalizer may create objects, also ones with a finalizer
		var text = new string('x', 20 + generation);
		if (text.Length != 20 + generation) Ran[generation] += 1000;
		if (generation < 2) new Spawner(generation + 1);
	}
}

internal sealed class Guarded
{
	public static readonly object Gate = new object();
	public static bool HalfDone;
	public static int Seen;
	public static int SawHalfDone;

	~Guarded()
	{
		lock (Gate)
		{
			Seen++;
			if (HalfDone) SawHalfDone++;
		}
	}
}

internal sealed class Resource : IDisposable
{
	public static int Disposed;
	public static int Leaked;

	public void Dispose()
	{
		Disposed++;
		GC.SuppressFinalize(this);
	}

	~Resource()
	{
		Leaked++;
	}
}

internal sealed class Holder<T>
{
	public static int Ran;

	public T? Value;

	~Holder()
	{
		Ran++;
	}
}

internal sealed class Careful
{
	public static int Caught;

	~Careful()
	{
		try
		{
			throw new InvalidOperationException("inside");
		}
		catch (InvalidOperationException)
		{
			Caught++;
		}
	}
}

internal sealed class HalfBuilt
{
	public static int Ran;

	public HalfBuilt(bool fail)
	{
		if (fail) throw new ArgumentException("no");
	}

	~HalfBuilt()
	{
		Ran++;
	}
}

internal static class Program
{
	private const int Count = 200;

	private static string Most(int ran, int of) => ran <= of && ran * 10 >= of * 9 ? "most" : ran + " of " + of;

	private static void Collect()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Make(int group, Tracked[]? keep)
	{
		for (int i = 0; i < Count; i++)
		{
			var tracked = new Tracked(group, i);
			if (keep != null) keep[i] = tracked;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Kept()
	{
		var keep = new Tracked[Count];
		Make(1, keep);
		Collect();
		Console.WriteLine("kept: " + Tracked.Ran[1] + " ran");

		// emptied, because a stale pointer to the array itself would keep all of them
		Array.Clear(keep, 0, keep.Length);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeSuppressed(int group, bool again)
	{
		for (int i = 0; i < Count; i++)
		{
			var tracked = new Tracked(group, i);
			GC.SuppressFinalize(tracked);
			GC.SuppressFinalize(tracked);
			if (again) GC.ReRegisterForFinalize(tracked);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeCopies()
	{
		for (int i = 0; i < Count / 2; i++)
		{
			var tracked = new Tracked(4, i);

			// the copy is an object of its own: suppressing the original does not suppress it
			GC.SuppressFinalize(tracked);
			tracked.Copy();
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakePhoenixes()
	{
		for (int i = 0; i < Count; i++) new Phoenix { Value = i * 3 + 1 };
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int CheckPhoenixes(int runs, bool again)
	{
		var saved = Phoenix.Saved;
		Phoenix.Saved = new List<Phoenix>(256);

		int good = 0;
		foreach (var phoenix in saved)
		{
			// one that a stale pointer kept the first time is a round behind
			if (phoenix.Value % 3 == 1 && phoenix.Runs >= 1 && phoenix.Runs <= runs) good++;
			if (again) GC.ReRegisterForFinalize(phoenix);
		}
		Console.WriteLine("  as they were: " + (good == saved.Count));

		// emptied, because a stale pointer to the list itself would keep all of them
		int count = saved.Count;
		saved.Clear();
		return count;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeParents()
	{
		for (int i = 0; i < Count; i++) new Parent(i);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeDogs()
	{
		for (int i = 0; i < Count; i++) new Dog();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeSpawners()
	{
		for (int i = 0; i < Count; i++) new Spawner(0);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeGuarded()
	{
		for (int i = 0; i < Count; i++) new Guarded();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeResources(bool dispose)
	{
		for (int i = 0; i < Count; i++)
		{
			var resource = new Resource();
			if (dispose) resource.Dispose();
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeHolders<T>(T value)
	{
		for (int i = 0; i < Count; i++) new Holder<T> { Value = value };
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeCareful()
	{
		for (int i = 0; i < Count; i++) new Careful();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int MakeHalfBuilt()
	{
		int failed = 0;
		for (int i = 0; i < Count; i++)
		{
			try
			{
				new HalfBuilt(true);
			}
			catch (ArgumentException)
			{
				failed++;
			}
		}
		return failed;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Churn()
	{
		// nothing asks for a collection or waits here: the finalizers run because the program goes on
		int made = 0;
		while (Tracked.Ran[5] == 0 && made < 400000)
		{
			var tracked = new Tracked(5, made++);
			if (tracked.Id < 0) return -1;
			var payload = new byte[16 * 1024];
			payload[made & 1023] = 1;
		}
		return made;
	}

	private static int Main()
	{
		Make(0, null);
		Collect();
		Console.WriteLine("finalized: " + Most(Tracked.Ran[0], Count));

		Kept();
		Collect();
		Console.WriteLine("dropped: " + Most(Tracked.Ran[1], Count));

		MakeSuppressed(2, false);
		Collect();
		Console.WriteLine("suppressed: " + Tracked.Ran[2] + " ran");

		MakeSuppressed(3, true);
		Collect();
		Console.WriteLine("registered again: " + Most(Tracked.Ran[3], Count));

		MakeCopies();
		Collect();
		Console.WriteLine("copies: " + Most(Tracked.Ran[4], Count / 2));

		// a finalizer that keeps its object: the object is as it was, and stays until it is let go again
		MakePhoenixes();
		Collect();
		Console.WriteLine("came back: " + Most(Phoenix.Saved.Count, Count));
		int back = CheckPhoenixes(1, true);
		Collect();
		Console.WriteLine("came back again: " + Most(Phoenix.Saved.Count, Count) + (back * 10 >= Count * 9 ? "" : " after " + back));
		CheckPhoenixes(2, false);
		Collect();
		Console.WriteLine("a third time: " + (Phoenix.Saved.Count * 10 <= Count ? "no" : Phoenix.Saved.Count.ToString()));

		// what an object with a finalizer refers to is still there when the finalizer runs
		MakeParents();
		Collect();
		Console.WriteLine("parents: " + Most(Parent.Ran, Count) + ", children intact: " + (Parent.Intact == Parent.Ran));

		MakeDogs();
		Collect();
		Console.WriteLine("derived before base: " + Most(Animal.InOrder, Count) + ", wrong: " + Animal.Wrong);

		MakeSpawners();
		Collect();
		Collect();
		Collect();
		Console.WriteLine("generations: " + Most(Spawner.Ran[0], Count) + ", " + Most(Spawner.Ran[1], Count) + ", " + Most(Spawner.Ran[2], Count));

		// a finalizer that takes a lock never finds what the lock guards half changed
		lock (Guarded.Gate)
		{
			Guarded.HalfDone = true;
			MakeGuarded();
			GC.Collect();
			MakeGuarded();
			GC.Collect();
			Guarded.HalfDone = false;
		}
		Collect();
		Console.WriteLine("with a lock: " + Most(Guarded.Seen, Count * 2) + ", saw it half done: " + Guarded.SawHalfDone);

		// a program that waits for its finalizers while it is inside a lock gets them run there, as the
		// finalizer thread of .NET runs them during that wait (these do not take the lock)
		int inside;
		lock (Guarded.Gate)
		{
			Make(6, null);
			GC.Collect();
			GC.WaitForPendingFinalizers();
			inside = Tracked.Ran[6];
		}
		Console.WriteLine("waited for inside a lock: " + Most(inside, Count));

		MakeResources(true);
		Collect();
		Console.WriteLine("disposed: " + Resource.Disposed + ", leaked: " + Resource.Leaked);
		MakeResources(false);
		Collect();
		Console.WriteLine("not disposed: " + Most(Resource.Leaked, Count));

		MakeHolders(7);
		MakeHolders("text");
		Collect();
		Console.WriteLine("generic: " + Most(Holder<int>.Ran, Count) + ", " + Most(Holder<string>.Ran, Count));

		MakeCareful();
		Collect();
		Console.WriteLine("caught inside: " + Most(Careful.Caught, Count));

		int failed = MakeHalfBuilt();
		Collect();
		Console.WriteLine("constructor threw: " + failed + ", finalized: " + Most(HalfBuilt.Ran, Count));

		Console.WriteLine("without being asked: " + (Churn() > 0 && Tracked.Ran[5] > 0));

		try
		{
			GC.SuppressFinalize(null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("suppress null: " + exception.ParamName);
		}
		try
		{
			GC.ReRegisterForFinalize(null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("register null: " + exception.ParamName);
		}

		// objects without a finalizer take both
		GC.SuppressFinalize("text");
		GC.ReRegisterForFinalize(new object());
		Console.WriteLine("done");
		return 0;
	}
}
