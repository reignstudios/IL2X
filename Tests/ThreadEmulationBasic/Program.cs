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

		// Monitor contention: many logical threads under one lock.
		object gate = new object();
		int counter = 0;
		var workers = new Thread[4];
		for (int i = 0; i < workers.Length; i++)
		{
			workers[i] = new Thread(() =>
			{
				for (int n = 0; n < 200; n++)
				{
					lock (gate) { counter++; }
				}
			});
			workers[i].Start();
		}
		for (int i = 0; i < workers.Length; i++) workers[i].Join();
		Console.WriteLine("monitor counter = " + counter);

		// Wait/Pulse hand-off.
		object pulseGate = new object();
		int pulseSeen = 0;
		var waiter = new Thread(() =>
		{
			lock (pulseGate)
			{
				Monitor.Wait(pulseGate);
				pulseSeen = 1;
			}
		});
		waiter.Start();
		Thread.Sleep(20);
		lock (pulseGate) { Monitor.Pulse(pulseGate); }
		waiter.Join();
		Console.WriteLine("monitor pulse = " + (pulseSeen == 1));

		// AutoResetEvent ping-pong (wait-handle counters).
		var ping = new AutoResetEvent(false);
		var pong = new AutoResetEvent(false);
		int ball = 0;
		var peer = new Thread(() =>
		{
			for (int i = 0; i < 50; i++)
			{
				ping.WaitOne();
				ball++;
				pong.Set();
			}
		});
		peer.Start();
		for (int i = 0; i < 50; i++)
		{
			ping.Set();
			pong.WaitOne();
			ball++;
		}
		peer.Join();
		Console.WriteLine("event ball = " + ball);

		Console.WriteLine("PASS");
		return 0;
	}
}
