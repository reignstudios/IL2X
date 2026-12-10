using System;
using System.Threading;

/// <summary>
/// Regression: start threads while the main thread keeps allocating under PortableGC --gc-stress.
/// Interleaved Start+alloc and alloc-during-join force attach during STW (HttpServer null-slots:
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

	private static void AllocBurst(int count)
	{
		for (int i = 0; i < count; i++)
		{
			object o = new byte[16];
			if (o == null) throw new Exception("burst");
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
				/* Widen mid-STW attach window for ATTACH_RACE proofs (Collect then Start). */
				GC.Collect();
				threads[t].Start();
				AllocBurst(AllocsBetweenStarts);
			}
			AllocBurst(AllocsPerThread);
			/* Join without stalling STW: keep allocating until every worker finishes. */
			for (;;)
			{
				bool alive = false;
				for (int t = 0; t < ThreadsPerRound; t++)
				{
					if (threads[t].IsAlive)
					{
						alive = true;
						break;
					}
				}
				if (!alive) break;
				AllocBurst(4);
				Thread.Sleep(0);
			}
		}
		Console.WriteLine("rounds " + Rounds.ToString() + " threads " + ThreadsPerRound.ToString() + " ok");
		return 0;
	}
}
