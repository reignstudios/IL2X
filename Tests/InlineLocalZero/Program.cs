using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

/// <summary>
/// .NET zeroes InitLocals / default locals on every call. After inlining, that must remain
/// IRInitObject at the inline site each time — a single zero at the caller's declaration is
/// not enough when the inlined body runs in a loop.
/// </summary>
internal static class Program
{
	private struct Pair
	{
		public int A;
		public int B;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int UseDefaultLocal(int seed)
	{
		Pair local = default;
		int sum = local.A + local.B; /* must be 0 every call */
		local.A = seed;
		local.B = seed + 1;
		return sum;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int UseDefaultVector(int seed)
	{
		Vector128<int> local = default;
		int sum = local.GetElement(0) + local.GetElement(1) + local.GetElement(2) + local.GetElement(3);
		/* pollute the slot for the next inlined iteration if initobj was skipped */
		local = Vector128.Create(seed);
		return sum + local.GetElement(0) - seed; /* still just sum if Create worked */
	}

	private static int Main()
	{
		int total = 0;
		for (int i = 0; i < 32; i++)
		{
			total += UseDefaultLocal(i + 1);
			total += UseDefaultVector(i + 1);
		}

		/* Every call must contribute 0; pollution from prior iterations must not stick. */
		Console.WriteLine("total " + total.ToString());
		return total == 0 ? 0 : 1;
	}
}
