using System;
using System.Threading;

/// <summary>
/// Regression: a thread with a big stack exits, then default-size threads start and collect. NaCl newlib
/// hands the freed big block to the next thread, and pthread_get_stack_end_np then reports the end of the
/// whole block, far above the real stack. PortableGC must use the thread's own stack marker there; under
/// --gc-stress the entry-frame selfcheck aborts otherwise. The start argument and the objects that only
/// the new thread's stack holds must survive the collections.
/// </summary>
internal static class Program
{
	private const int Rounds = 4;
	private const int ThreadsPerRound = 3;

	private sealed class Payload
	{
		public int Id;
		public string Text = "";
		public int[] Values = Array.Empty<int>();
	}

	private static int s_failures;

	private static Payload Make(int id)
	{
		var payload = new Payload { Id = id, Text = "payload " + id.ToString(), Values = new int[16] };
		for (int i = 0; i < payload.Values.Length; i++) payload.Values[i] = id * 100 + i;
		return payload;
	}

	private static bool Check(Payload payload, int id)
	{
		if (payload.Id != id || payload.Text != "payload " + id.ToString() || payload.Values.Length != 16) return false;
		for (int i = 0; i < payload.Values.Length; i++)
			if (payload.Values[i] != id * 100 + i) return false;
		return true;
	}

	private static void BigStack()
	{
		Payload local = Make(-1);
		GC.Collect();
		if (!Check(local, -1)) Interlocked.Increment(ref s_failures);
	}

	private static void Reuser(object? argument)
	{
		var start = (Payload)argument!;
		Payload local = Make(start.Id + 1000);
		GC.Collect();
		GC.Collect();
		for (int i = 0; i < 64; i++)
		{
			object garbage = new byte[64];
			if (garbage == null) throw new Exception("alloc");
		}
		GC.Collect();
		if (!Check(start, start.Id) || !Check(local, start.Id + 1000)) Interlocked.Increment(ref s_failures);
	}

	private static int Main()
	{
		for (int round = 0; round < Rounds; round++)
		{
			var big = new Thread(BigStack, 8 * 1024 * 1024);
			big.Start();
			big.Join();

			var threads = new Thread[ThreadsPerRound];
			for (int t = 0; t < ThreadsPerRound; t++)
			{
				threads[t] = new Thread(Reuser);
				threads[t].Start(Make(round * 10 + t));
			}
			for (int t = 0; t < ThreadsPerRound; t++) threads[t].Join();
		}

		Console.WriteLine("rounds " + Rounds.ToString() + " failures " + s_failures.ToString());
		return s_failures == 0 ? 0 : 1;
	}
}
