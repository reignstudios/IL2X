using System;
using System.Runtime.CompilerServices;

// PortableGC conservative root hazard (must stay alive at full opt):
// a one-past-end address as the only derived root across Collect (alloc pad), with no live array local.
// Only a collector that reads the stacks word by word can pass: a number is no reference, so the test is
// skipped where the roots are frames (the shadow stack, --gc-roots precise of the LLVM target). The hazard
// that holds everywhere, an object that lives only as a parameter, is GcParameterRoots.
internal static class Program
{
	private static int s_sink;

	/// <summary>
	/// Build a one-past-end address and return it; the array must not escape.
	/// </summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static unsafe IntPtr MakeOnePastEnd()
	{
		int[] values = new int[128];
		values[127] = 4242;
		fixed (int* p = &values[0])
			return (IntPtr)(p + values.Length);
	}

	/// <summary>
	/// Only <paramref name="onePastEnd"/> roots the array (conservative word). Pad must map it.
	/// </summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static unsafe int SurviveOnePastEnd(IntPtr onePastEnd)
	{
		GC.Collect();
		GC.Collect();
		int* last = (int*)onePastEnd - 1;
		s_sink = *last;
		return *last;
	}

	/// <summary>Overwrite stale stack slots so a prior array local cannot false-positive-root the hazard.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ScrubStack()
	{
		Span<byte> scrub = stackalloc byte[16384];
		scrub.Clear();
		s_sink = scrub[0] + scrub[scrub.Length - 1];
	}

	private static int Main()
	{
		IntPtr end = MakeOnePastEnd();
		ScrubStack();
		if (SurviveOnePastEnd(end) != 4242) return 2;

		Console.WriteLine("ok");
		return 0;
	}
}
