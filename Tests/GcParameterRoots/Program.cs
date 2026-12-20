using System;
using System.Runtime.CompilerServices;

// An object that lives only as a parameter across a collection must stay alive, however the roots of the
// stacks are found: with a conservative scan it is in a register, a spill slot or what the thread left when
// it stopped; with frames (--gc-roots precise of the LLVM target, the shadow stack) it is a slot of the frame.
// At full optimization. The other half of what this test was is GcConservativeHazards.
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

	private static int Main()
	{
		byte[] a = NewPayload(4096);
		int sum = NestedSurvive(a);
		if (sum != 0xA5 + 0x5A) return 1;

		Console.WriteLine("ok");
		return 0;
	}
}
