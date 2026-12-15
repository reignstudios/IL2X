using System;
using System.Runtime.CompilerServices;

// Weak references: a target stays as long as something else refers to it, and is gone after a collection
// once nothing does. A collector may find a stale pointer to a dead object on the stack, so the tests that
// expect targets to be collected use many of them and ask for most, not all.
internal sealed class Node
{
	public int Id;
	public Node? Next;
	public byte[] Payload = new byte[48];

	public Node(int id)
	{
		Id = id;
	}
}

internal static class Program
{
	private const int Count = 200;

	private static string Most(int collected, int of) => collected * 10 >= of * 9 ? "most" : collected + " of " + of;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference[] MakeWeak(Node[]? keep, int count, bool trackResurrection)
	{
		var references = new WeakReference[count];
		for (int i = 0; i < count; i++)
		{
			var node = new Node(i);
			if (keep != null) keep[i] = node;
			references[i] = new WeakReference(node, trackResurrection);
		}
		return references;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference<Node>[] MakeTyped(Node[]? keep, int count)
	{
		var references = new WeakReference<Node>[count];
		for (int i = 0; i < count; i++)
		{
			var node = new Node(i);
			if (keep != null) keep[i] = node;
			references[i] = new WeakReference<Node>(node);
		}
		return references;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int CountAlive(WeakReference[] references)
	{
		int alive = 0;
		for (int i = 0; i < references.Length; i++)
		{
			if (references[i].IsAlive) alive++;
		}
		return alive;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int CountAlive(WeakReference<Node>[] references)
	{
		int alive = 0;
		for (int i = 0; i < references.Length; i++)
		{
			if (references[i].TryGetTarget(out _)) alive++;
		}
		return alive;
	}

	// overwrites what earlier calls left on the stack
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Scrub(int depth)
	{
		Span<long> words = stackalloc long[32];
		words.Clear();
		return depth == 0 ? (int)words[0] : Scrub(depth - 1) + (int)words[depth & 31];
	}

	private static void Collect()
	{
		Scrub(24);
		GC.Collect();
		GC.Collect();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Referenced()
	{
		var keep = new Node[Count];
		WeakReference[] references = MakeWeak(keep, Count, false);
		Collect();

		int same = 0;
		for (int i = 0; i < Count; i++)
		{
			if (references[i].IsAlive && ReferenceEquals(references[i].Target, keep[i]) && ((Node)references[i].Target!).Id == i) same++;
		}
		Console.WriteLine("referenced targets that stay: " + same + " of " + Count);
		GC.KeepAlive(keep);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Unreferenced()
	{
		WeakReference[] references = MakeWeak(null, Count, false);
		Collect();

		int alive = CountAlive(references);
		int consistent = 0;
		for (int i = 0; i < Count; i++)
		{
			object? target = references[i].Target;
			if (target == null ? !references[i].IsAlive : ((Node)target).Id == i) consistent++;
		}
		Console.WriteLine("unreferenced targets that go: " + Most(Count - alive, Count));
		Console.WriteLine("references that agree with themselves: " + consistent + " of " + Count);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Released()
	{
		var keep = new Node[Count];
		WeakReference[] references = MakeWeak(keep, Count, true);
		Collect();
		Console.WriteLine("tracking resurrection: " + references[0].TrackResurrection + ", alive " + CountAlive(references) + " of " + Count);

		// every second target loses its only reference
		for (int i = 0; i < Count; i += 2) keep[i] = null!;
		Collect();

		int kept = 0, gone = 0;
		for (int i = 0; i < Count; i++)
		{
			if ((i & 1) != 0)
			{
				if (references[i].IsAlive) kept++;
			}
			else if (!references[i].IsAlive)
			{
				gone++;
			}
		}
		Console.WriteLine("after releasing every second target: " + kept + " of " + Count / 2 + " stay, " + Most(gone, Count / 2) + " go");
		GC.KeepAlive(keep);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Typed()
	{
		var keep = new Node[Count];
		WeakReference<Node>[] kept = MakeTyped(keep, Count);
		WeakReference<Node>[] dropped = MakeTyped(null, Count);
		Collect();

		int same = 0;
		for (int i = 0; i < Count; i++)
		{
			if (kept[i].TryGetTarget(out Node? node) && ReferenceEquals(node, keep[i])) same++;
		}
		Console.WriteLine("typed, referenced targets that stay: " + same + " of " + Count);
		Console.WriteLine("typed, unreferenced targets that go: " + Most(Count - CountAlive(dropped), Count));

		// a reference whose target is gone takes a new one
		for (int i = 0; i < Count; i++) dropped[i].SetTarget(keep[i]);
		Collect();
		Console.WriteLine("typed, after SetTarget: " + CountAlive(dropped) + " of " + Count);
		GC.KeepAlive(keep);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference[] MakeChains(int count)
	{
		// the head is only weakly referenced, and so is everything it refers to
		var references = new WeakReference[count * 2];
		for (int i = 0; i < count; i++)
		{
			var tail = new Node(i);
			var head = new Node(i) { Next = new Node(i) { Next = tail } };
			references[i * 2] = new WeakReference(head);
			references[i * 2 + 1] = new WeakReference(tail);
		}
		return references;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Chains()
	{
		WeakReference[] references = MakeChains(Count);
		Collect();
		Console.WriteLine("chains behind weak references that go: " + Most(Count * 2 - CountAlive(references), Count * 2));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Targets()
	{
		var node = new Node(7);
		var reference = new WeakReference(node);
		Console.WriteLine("target: " + ((Node)reference.Target!).Id + ", alive " + reference.IsAlive);

		reference.Target = null;
		Console.WriteLine("target set to null: " + (reference.Target == null) + ", alive " + reference.IsAlive);

		var other = new Node(8);
		reference.Target = other;
		Collect();
		Console.WriteLine("target set again: " + ((Node)reference.Target!).Id + ", alive " + reference.IsAlive);

		var none = new WeakReference(null);
		Console.WriteLine("no target: " + (none.Target == null) + ", alive " + none.IsAlive);

		var typed = new WeakReference<Node>(null!);
		Console.WriteLine("typed, no target: " + typed.TryGetTarget(out Node? nothing) + ", " + (nothing == null));

		// a string literal is part of the program and never collected
		var literal = new WeakReference("a literal");
		Collect();
		Console.WriteLine("literal: " + literal.Target + ", alive " + literal.IsAlive);

		GC.KeepAlive(node);
		GC.KeepAlive(other);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ManyReferences()
	{
		// references that are dropped themselves, with targets that stay and targets that go
		var keep = new Node(1);
		var last = new WeakReference(keep);
		for (int round = 0; round < 20; round++)
		{
			for (int i = 0; i < 500; i++)
			{
				last = new WeakReference((i & 1) == 0 ? keep : new Node(i));
				_ = new WeakReference<Node>(new Node(i));
			}
			GC.Collect();
		}
		last = new WeakReference(keep);
		Collect();
		Console.WriteLine("after 20000 dropped references: " + ReferenceEquals(last.Target, keep));
		GC.KeepAlive(keep);
	}

	private static void Main()
	{
		Referenced();
		Unreferenced();
		Released();
		Typed();
		Chains();
		Targets();
		ManyReferences();
	}
}
