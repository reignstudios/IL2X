using System;
using System.Diagnostics;
using System.Threading;

// Stopwatch and Thread.Sleep. Durations differ from run to run, so only what must always hold is printed.
internal static class Program
{
	private static void Print(string label, bool value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static int Main()
	{
		Print("Frequency > 0", Stopwatch.Frequency > 0);

		long first = Stopwatch.GetTimestamp();
		long second = Stopwatch.GetTimestamp();
		Print("timestamps do not go back", second >= first);

		var watch = new Stopwatch();
		Print("new: running", watch.IsRunning);
		Print("new: no time", watch.ElapsedTicks == 0 && watch.ElapsedMilliseconds == 0);

		watch.Start();
		Print("started: running", watch.IsRunning);
		Thread.Sleep(100);
		watch.Stop();
		Print("stopped: running", watch.IsRunning);

		// timers are allowed to wake a little early, and a busy machine wakes late
		long milliseconds = watch.ElapsedMilliseconds;
		Print("slept about 100 ms", milliseconds >= 80 && milliseconds < 10000);
		Print("ticks match milliseconds", watch.ElapsedTicks * 1000 / Stopwatch.Frequency == milliseconds);
		Print("stopped: time stands still", watch.ElapsedTicks == watch.ElapsedTicks);

		// time accumulates over several runs
		long before = watch.ElapsedTicks;
		watch.Start();
		Thread.Sleep(20);
		watch.Stop();
		Print("accumulates", watch.ElapsedTicks > before);

		watch.Reset();
		Print("reset: no time", watch.ElapsedTicks == 0 && !watch.IsRunning);

		watch.Restart();
		Thread.Sleep(0);
		Print("restarted: running", watch.IsRunning);
		watch.Stop();

		var started = Stopwatch.StartNew();
		Print("StartNew: running", started.IsRunning);
		Thread.Sleep(1);
		Print("running: time passes", started.ElapsedTicks > 0);

		try
		{
			Thread.Sleep(-2);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("negative timeouts are rejected");
		}

		Console.WriteLine("seconds: " + (1500L / 1000d).ToString());
		return 0;
	}
}
