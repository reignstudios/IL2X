using System;
using System.Threading;

/// <summary>
/// Deep recursion that allocates and returns managed refs and structs-with-refs each frame.
/// Under PortableGC --gc-stress, retain bridges must grow with nesting (no fixed abortable cap)
/// and every entry must still have a defined publish/DROP.
/// Runs on a worker thread with a large stack so a few thousand frames fit.
/// </summary>
internal static class Program
{
	private const int Depth = 3000;
	private const int StackSize = 16 * 1024 * 1024;

	private struct Box
	{
		public string? Label;
		public object? Payload;
	}

	private static object RecurseRef(int n)
	{
		if (n <= 0) return "leaf";
		object inner = RecurseRef(n - 1);
		/* Fresh allocation each frame so retain bridges are distinct pointers. */
		return new object[] { inner, n };
	}

	private static Box RecurseStruct(int n)
	{
		if (n <= 0) return new Box { Label = "leaf", Payload = 0 };
		Box inner = RecurseStruct(n - 1);
		return new Box { Label = "n", Payload = inner.Payload };
	}

	private static int CheckRef(object root)
	{
		int steps = 0;
		object? current = root;
		while (current is object[] pair && pair.Length == 2)
		{
			steps += 1;
			current = pair[0];
		}
		if (current as string != "leaf") return -1;
		return steps;
	}

	private static int Run()
	{
		object refs = RecurseRef(Depth);
		int refSteps = CheckRef(refs);
		if (refSteps != Depth) return 1;

		Box box = RecurseStruct(Depth);
		if (box.Label != "n") return 2;
		if (box.Payload as int? != 0) return 3;

		Console.WriteLine("depth " + Depth.ToString() + " refs " + refSteps.ToString() + " struct ok");
		return 0;
	}

	private static int Main()
	{
		int result = 4;
		var thread = new Thread(() => { result = Run(); }, StackSize);
		thread.IsBackground = false;
		thread.Start();
		thread.Join();
		return result;
	}
}
