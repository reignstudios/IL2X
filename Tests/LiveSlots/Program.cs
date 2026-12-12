using System;
using System.Runtime.CompilerServices;

// PortableGC live-slots: a managed local that is dead in the IR must not keep its object alive
// across GC.Collect while the frame is still active. Boehm/none skip this project in the suite.
// Catch / finally / loop cases ensure roots stay live across protected regions and back-edges.
internal static class Program
{
	private const int BigSize = 4 * 1024 * 1024;
	private static int s_sink;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static byte[] NewBig() => new byte[BigSize];

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Holder NewHolder()
	{
		Holder holder;
		holder.Payload = NewBig();
		return holder;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ThrowNow() => throw new Exception("live-slots");

	/// <summary>
	/// Parameter form so the IL optimizer cannot elide the root: after the last use of
	/// <paramref name="big"/>, its shadow slot must clear before Collect.
	/// </summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MemoryAfterDeadLocal(byte[] big)
	{
		s_sink = big.Length;
		return GC.GetTotalMemory(true);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MemoryWithLiveLocal(byte[] big)
	{
		long memory = GC.GetTotalMemory(true);
		GC.KeepAlive(big);
		return memory;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MemoryAfterDeadStructField(Holder holder)
	{
		s_sink = holder.Payload!.Length;
		return GC.GetTotalMemory(true);
	}

	/// <summary>Object used only in catch must stay rooted across the try (calls may throw + collect).</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MemoryWithCatchOnlyUse(byte[] big)
	{
		try
		{
			ThrowNow();
			return long.MaxValue;
		}
		catch
		{
			long memory = GC.GetTotalMemory(true);
			GC.KeepAlive(big);
			return memory;
		}
	}

	/// <summary>Object used only in finally must stay rooted across the try.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MemoryWithFinallyOnlyUse(byte[] big)
	{
		long memory = -1;
		try
		{
			ThrowNow();
		}
		catch
		{
			// swallow so finally is the only consumer of big under KeepAlive
		}
		finally
		{
			memory = GC.GetTotalMemory(true);
			GC.KeepAlive(big);
		}
		return memory;
	}

	/// <summary>Object used only after a loop must stay rooted across back-edge safepoints / collects.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MemoryWithPostLoopUse(byte[] big)
	{
		int n = 0;
		for (int i = 0; i < 64; ++i)
		{
			n += i;
			if ((i & 7) == 7) GC.Collect();
		}
		s_sink = n;
		long memory = GC.GetTotalMemory(true);
		GC.KeepAlive(big);
		return memory;
	}

	/// <summary>
	/// fixed → pinned char&amp; is an interior pointer, not an object ref. Collect inside the fixed
	/// block must still find the array via the pinned local (raw byte* alone is not a root).
	/// </summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static unsafe long MemoryWithPinnedInterior(byte[] big)
	{
		long memory;
		fixed (byte* p = &big[0])
		{
			memory = GC.GetTotalMemory(true);
			s_sink = *p;
		}
		return memory;
	}

	internal struct Holder
	{
		public byte[]? Payload;
	}

	private static int OkLive(long memory) => memory >= 3L * 1024 * 1024 ? 1 : 0;
	private static int OkDead(long memory) => memory < 2L * 1024 * 1024 ? 1 : 0;

	private static int Main()
	{
		// Warm the allocator / explicit-collect floor so later Collect calls are meaningful.
		GC.Collect();

		int liveOk = OkLive(MemoryWithLiveLocal(NewBig()));
		int deadOk = OkDead(MemoryAfterDeadLocal(NewBig()));
		int structOk = OkDead(MemoryAfterDeadStructField(NewHolder()));
		int catchOk = OkLive(MemoryWithCatchOnlyUse(NewBig()));
		int finallyOk = OkLive(MemoryWithFinallyOnlyUse(NewBig()));
		int loopOk = OkLive(MemoryWithPostLoopUse(NewBig()));
		int pinnedOk = OkLive(MemoryWithPinnedInterior(NewBig()));

		Console.WriteLine(liveOk);
		Console.WriteLine(deadOk);
		Console.WriteLine(structOk);
		Console.WriteLine(catchOk);
		Console.WriteLine(finallyOk);
		Console.WriteLine(loopOk);
		Console.WriteLine(pinnedOk);
		return liveOk == 1 && deadOk == 1 && structOk == 1 && catchOk == 1 && finallyOk == 1 && loopOk == 1 && pinnedOk == 1 ? 0 : 1;
	}
}
