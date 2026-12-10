using System;
using System.Threading;

/// <summary>
/// Regression: start threads while another thread keeps allocating under PortableGC --gc-stress.
/// Thread.Start waits for attach, so the starter cannot collect during that window — a dedicated
/// allocator thread keeps STW alive for ATTACH_RACE proofs (mid-STW attach → cooperate owner skip).
/// </summary>
internal static class Program
{
	private const int Rounds = 30;
	private const int ThreadsPerRound = 6;
	private const int AllocsPerThread = 32;
	private const int AllocsBetweenStarts = 8;

	private static volatile bool s_allocStop;

	private static void AllocWorker()
	{
		while (!s_allocStop)
		{
			object keep = new byte[64];
			if (keep == null) throw new Exception("alloc-worker");
		}
	}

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
		s_allocStop = false;
		var allocThread = new Thread(AllocWorker);
		allocThread.IsBackground = true;
		allocThread.Start();

		try
		{
			for (int round = 0; round < Rounds; round++)
			{
				var threads = new Thread[ThreadsPerRound];
				for (int t = 0; t < ThreadsPerRound; t++)
				{
					threads[t] = new Thread(Worker);
					threads[t].IsBackground = false;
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
		}
		finally
		{
			s_allocStop = true;
			allocThread.Join();
		}

		Console.WriteLine("rounds " + Rounds.ToString() + " threads " + ThreadsPerRound.ToString() + " ok");
		return 0;
	}
}
