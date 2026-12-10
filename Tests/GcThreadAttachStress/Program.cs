using System;
using System.Threading;

/// <summary>
/// Regression: start threads while the main thread allocates under PortableGC --gc-stress.
/// Interleaved Start+alloc forces attach during STW (HttpServer null-slots class:
/// cooperate early-return on collecting&amp;&amp;SAFEPOINT → Thread_Run → frame_push).
/// </summary>
internal static class Program
{
	private const int Rounds = 30;
	private const int ThreadsPerRound = 6;
	private const int AllocsPerThread = 32;
	private const int AllocsBetweenStarts = 8;

	private static void Worker()
	{
		for (int i = 0; i < AllocsPerThread; i++)
		{
			object keep = new object();
			if (keep == null) throw new Exception("alloc");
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
				/* STW while CreateThread/attach is in flight. */
				for (int i = 0; i < AllocsBetweenStarts; i++)
				{
					object o = new byte[16];
					if (o == null) return 2;
				}
			}
			for (int i = 0; i < AllocsPerThread; i++)
			{
				object o = new byte[16];
				if (o == null) return 3;
			}
			for (int t = 0; t < ThreadsPerRound; t++)
				threads[t].Join();
		}
		Console.WriteLine("rounds " + Rounds.ToString() + " threads " + ThreadsPerRound.ToString() + " ok");
		return 0;
	}
}
