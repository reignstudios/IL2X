using System;
using System.Threading;

internal static class Program
{
	private static int Main()
	{
		int value = 0;
		var t = new Thread(() => { value = 7; });
		t.Start();
		t.Join();
		Console.WriteLine("value = " + value);

		Thread.Sleep(40);
		Console.WriteLine("main slept = True");

		var a = new Thread(() => Thread.Sleep(30));
		var b = new Thread(() => Thread.Sleep(30));
		a.Start();
		b.Start();
		a.Join();
		b.Join();
		Console.WriteLine("sleep peers joined = True");

		// Timed Join while peer only Yields (no Sleep).
		int stopSpinner = 0;
		var spinner = new Thread(() =>
		{
			while (Interlocked.CompareExchange(ref stopSpinner, 0, 0) == 0)
				Thread.Yield();
		});
		spinner.IsBackground = true;
		spinner.Start();
		Console.WriteLine("yield join timeout = " + (!spinner.Join(30)));
		Console.WriteLine("spinner alive = " + spinner.IsAlive);
		Interlocked.Exchange(ref stopSpinner, 1);
		spinner.Join();
		Console.WriteLine("spinner joined = True");

		int release = 0;
		var waiting = new Thread(() =>
		{
			while (Interlocked.CompareExchange(ref release, 0, 0) == 0) Thread.Sleep(1);
		});
		waiting.Start();
		Console.WriteLine("join times out = " + (!waiting.Join(25)));
		Console.WriteLine("still alive = " + waiting.IsAlive);
		Interlocked.Exchange(ref release, 1);
		waiting.Join();
		Console.WriteLine("join after end = True");
		Console.WriteLine("PASS");
		return 0;
	}
}
