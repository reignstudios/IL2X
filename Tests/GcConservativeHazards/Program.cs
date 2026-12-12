using System;
using System.Runtime.CompilerServices;

// PortableGC conservative root hazards (must stay alive at full opt):
// 1) managed ref only as a parameter across Collect (register / jmp_buf / deeper-SP park)
// 2) one-past-end address as the only derived root across Collect (alloc pad) — no live array local
internal static class Program
{
	private static int s_sink;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static byte[] NewPayload(int size)
	{
		byte[] data = new byte[size];
		data[0] = 0xA5;
		data[size - 1] = 0x5A;
		return data;
	}

	/// <summary>
	/// Object lives only as a parameter across Collect. Callee-saved spills / jmp_buf / deeper SP must keep it.
	/// </summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int SurviveAcrossCollect(byte[] live)
	{
		GC.Collect();
		GC.Collect();
		s_sink = live[0] + live[live.Length - 1];
		return s_sink;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int NestedSurvive(byte[] live)
	{
		return SurviveAcrossCollect(live);
	}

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

	/// <summary>Overwrite stale stack slots so a prior array local cannot false-positive-root hazard 2.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ScrubStack()
	{
		Span<byte> scrub = stackalloc byte[16384];
		scrub.Clear();
		s_sink = scrub[0] + scrub[scrub.Length - 1];
	}

	private static int Main()
	{
		byte[] a = NewPayload(4096);
		int sum = NestedSurvive(a);
		if (sum != 0xA5 + 0x5A) return 1;

		IntPtr end = MakeOnePastEnd();
		ScrubStack();
		if (SurviveOnePastEnd(end) != 4242) return 2;

		Console.WriteLine("ok");
		return 0;
	}
}
