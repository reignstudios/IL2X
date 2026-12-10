using System;
using System.Threading;

/// <summary>
/// Regression: many short-lived threads allocating under PortableGC --gc-stress.
/// Catches cooperate early-return on (collecting &amp;&amp; SAFEPOINT) that let Thread_Run
/// frame_push mid-mark (HttpServer null-slots / mutator-while-stopped at attach).
/// </summary>
internal static class Program
{
	private const int Rounds = 40;
	private const int ThreadsPerRound = 8;
	private const int AllocsPerThread = 64;

	private static void Worker()
	{
		for (int i = 0; i < AllocsPerThread; i++)
		{
			object keep = new object();
			if (keep == null) throw new Exception("alloc");
			/* Fresh string so the next alloc under --gc-stress can STW with this frame live. */
			string s = new string((char)('A' + (i & 15)), 1);
			if (s.Length != 1) throw new Exception("str");
			keep = s;
			if (keep == null) throw new Exception("box");
		}
	}

	private static int Main()
	{
		for (int round = 0; round < Rounds; round++)
		{
			var threads = new Thread[ThreadsPerRound];
			for (int t = 0; t < ThreadsPerRound; t++)
			{
				threads[t] = new Thread(Worker);
				threads[t].IsBackground = false;
				threads[t].Start();
			}
			/* Main allocates too so STW is not only on workers. */
			for (int i = 0; i < AllocsPerThread; i++)
			{
				object o = new byte[16];
				if (o == null) return 2;
			}
			for (int t = 0; t < ThreadsPerRound; t++)
				threads[t].Join();
		}
		Console.WriteLine("rounds " + Rounds.ToString() + " threads " + ThreadsPerRound.ToString() + " ok");
		return 0;
	}
}
