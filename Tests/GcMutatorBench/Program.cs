using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

// In-process PortableGC mutator cost bench. Prints median ms over 3 timed repeats
// after a warm-up; compile time is outside this process. Exit 0 always if cases finish.
// Under IL2X_GC_STRESS, workloads shrink so collect-every-alloc finishes with checked output.
// As asm.js every case runs a quarter of its iterations and the output says so ("workload=1/4"):
// the times of an asm.js run compare with other asm.js runs only.
internal sealed class Box
{
	public object? A;
	public object? B;
}

internal struct WithRefs
{
	public object? X;
	public object? Y;
	public int Tag;
}

internal static class Program
{
	private static readonly object S0 = "s0";
	private static readonly object S1 = "s1";

	/// <summary>
	/// Whether the program was built as asm.js (Target.c: the C compiler knows, a program has no way to ask).
	/// </summary>
	[DllImport("Target", CallingConvention = CallingConvention.Cdecl)]
	private static extern int bench_is_asmjs();

	private static int Deep(object? a, object? b, int depth)
	{
		if (depth == 0) return (a == null ? 0 : 1) + (b == null ? 0 : 2);
		return Deep(b, a, depth - 1) + (a == null ? 0 : 1);
	}

	private static object? Call(object? x) => x;

	private static object? Tight(object? seed, int n)
	{
		object? cur = seed;
		for (int i = 0; i < n; ++i)
			cur = Call(cur);
		return cur;
	}

	private static int Alloc(int n)
	{
		int sum = 0;
		for (int i = 0; i < n; ++i)
		{
			var box = new Box { A = S0, B = S1 };
			sum += box.A == null ? 0 : 1;
			sum += box.B == null ? 0 : 2;
		}
		return sum;
	}

	private static int StructRefs(int n)
	{
		int sum = 0;
		WithRefs w;
		w.X = S0;
		w.Y = S1;
		w.Tag = 0;
		for (int i = 0; i < n; ++i)
		{
			w.Tag = i;
			object? a = w.X;
			object? b = w.Y;
			sum += a == null ? 0 : 1;
			sum += b == null ? 0 : 2;
			sum += Call(a) == null ? 0 : 4;
		}
		return sum + w.Tag;
	}

	private static long TimeMs(Action action, int repeats, out int checksum)
	{
		checksum = 0;
		// warm-up (not timed)
		action();
		long[] samples = new long[repeats];
		for (int r = 0; r < repeats; ++r)
		{
			var sw = Stopwatch.StartNew();
			action();
			sw.Stop();
			samples[r] = sw.ElapsedMilliseconds;
		}
		Array.Sort(samples);
		return samples[repeats / 2];
	}

	private static void Main()
	{
		const int repeats = 3;
		int sink = 0;
		bool stress = GC.StressActive;

		// Scale so each case runs for multiple seconds on a desktop Release build.
		// Stress collects on every alloc — keep workloads small enough to finish and report.
		// asm.js: the full workload takes 89 seconds in Firefox 147.0.4 and a test has 60, so every case runs
		// a quarter of the iterations, which takes about 23 seconds. The depth of the recursion stays.
		bool asmJs = bench_is_asmjs() != 0;
		int part = asmJs ? 4 : 1;
		int deepDepth = stress ? 64 : 512;
		int deepIters = stress ? 200 : 200000 / part;
		int tightIters = stress ? 20000 : 2000000000 / part;
		int allocIters = stress ? 2000 : 80000000 / part;
		int structIters = stress ? 20000 : 800000000 / part;

		var wall = Stopwatch.StartNew();
		ulong collectsBefore = GC.CollectionCount();

		long deepMs = TimeMs(() =>
		{
			int local = 0;
			for (int i = 0; i < deepIters; ++i)
				local += Deep(S0, S1, deepDepth);
			sink ^= local;
		}, repeats, out _);

		long tightMs = TimeMs(() =>
		{
			object? r = Tight(S0, tightIters);
			sink ^= r == null ? 0 : 1;
		}, repeats, out _);

		long allocMs = TimeMs(() => { sink ^= Alloc(allocIters); }, repeats, out _);
		long structMs = TimeMs(() => { sink ^= StructRefs(structIters); }, repeats, out _);

		wall.Stop();
		ulong collects = GC.CollectionCount() - collectsBefore;

		Console.WriteLine("GcMutatorBench");
		Console.WriteLine("deep_recursion_refs_ms=" + deepMs);
		Console.WriteLine("tight_ref_calls_ms=" + tightMs);
		Console.WriteLine("alloc_small_objects_ms=" + allocMs);
		Console.WriteLine("struct_with_refs_ms=" + structMs);
		Console.WriteLine("sink=" + sink);
		if (asmJs && !stress) Console.WriteLine("workload=1/4");
		if (stress)
		{
			Console.WriteLine("stress=1");
			Console.WriteLine("wall_ms=" + wall.ElapsedMilliseconds);
			Console.WriteLine("collections=" + collects);
			Console.Error.WriteLine("GcMutatorBench stress: wall_ms=" + wall.ElapsedMilliseconds
				+ " collections=" + collects);
		}
	}
}
