using System;
using System.Runtime.Intrinsics;

/// <summary>
/// Reduced gate for Vectors GCC single Optimized NaN (lanes 12–13 of Vector512 float Clamp).
/// Uninitialized IR temps/stack slots under InitLocals made those lanes NaN when GCC -O2
/// spilled around PortableGC retain_reset / gc-stress. Emitter now zeros temps and slots.
/// </summary>
internal static class Program
{
	private static string Format(Vector512<float> v)
	{
		Span<float> lanes = stackalloc float[Vector512<float>.Count];
		v.CopyTo(lanes);
		string s = "<";
		for (int i = 0; i < lanes.Length; i++)
		{
			if (i != 0) s += ", ";
			s += lanes[i].ToString();
		}
		return s + ">";
	}

	private static int Main()
	{
		float[] x =
		[
			float.NaN, float.NaN, 0f, float.PositiveInfinity, 1.25f, 12f, -12f, 3.5f,
			-10.75f, -3.25f, float.Epsilon, 142.1875f, -14.5f, 2.25f, 13.25f, -6.75f
		];
		float[] y =
		[
			float.NaN, 1f, 0f, float.PositiveInfinity, 2f, 10f, -8f, 4f,
			-9f, -2f, 0f, 100f, -20f, 3f, 14f, -5f
		];
		float[] p =
		[
			1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f,
			1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f
		];

		Vector512<float> a = Vector512.Create(x);
		Vector512<float> b = Vector512.Create(y);
		Vector512<float> positive = Vector512.Create(p);

		// Interleave clamps with allocations so --gc-stress perturbs the frame the way Vectors does.
		Vector512<float> last = default;
		for (int i = 0; i < 64; i++)
		{
			object keep = new string((char)('A' + (i & 15)), 8);
			last = Vector512.Clamp(a, Vector512.Min(b, positive), Vector512.Max(b, positive));
			if (keep.ToString()!.Length != 8) return 2;
		}

		Console.WriteLine("clamp: " + Format(last));
		Span<float> lanes = stackalloc float[Vector512<float>.Count];
		last.CopyTo(lanes);
		if (float.IsNaN(lanes[12]) || float.IsNaN(lanes[13])) return 1;
		if (lanes[12] != -14.5f || lanes[13] != 2.25f) return 1;
		return 0;
	}
}
