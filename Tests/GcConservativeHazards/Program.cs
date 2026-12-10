using System;
using System.Runtime.CompilerServices;

// PortableGC conservative root hazards (must stay alive at full opt):
// 1) managed ref only in callee-saved / register-spill path across Collect (Boehm deeper-SP park)
// 2) one-past-end interior pointer as the only derived root across Collect (alloc pad)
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
	/// Object lives only as a parameter across Collect. Callee-saved spills / jmp_buf must keep it.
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
	/// Keep only a byref one past the last element; pad must map that address to the array.
	/// </summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int SurviveOnePastEnd(int[] values)
	{
		ref int end = ref Unsafe.Add(ref values[0], values.Length);
		GC.Collect();
		GC.Collect();
		ref int last = ref Unsafe.Subtract(ref end, 1);
		s_sink = last;
		return last;
	}

	private static int Main()
	{
		byte[] a = NewPayload(4096);
		int sum = NestedSurvive(a);
		if (sum != 0xA5 + 0x5A) return 1;

		int[] values = new int[128];
		values[127] = 4242;
		if (SurviveOnePastEnd(values) != 4242) return 2;

		Console.WriteLine("ok");
		return 0;
	}
}
