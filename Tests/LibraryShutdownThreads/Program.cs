using System;
using System.Threading;

// The host application of the LibraryShutdown test (its Host.c) with a program that has two threads: Main
// and a foreground thread it starts both run until the host asks the program to end, each looking at
// Environment.HasShutdownStarted in a loop that calls nothing. Main then waits for the other thread and
// returns, and IL2X_Main returns to the host.
//
// What it prints does not depend on how often the loops ran.

internal static class Program
{
	private static uint s_workerRounds;
	private static bool s_workerSaw;

	private static int Main()
	{
		Console.WriteLine("program: started");

		var worker = new Thread(() =>
		{
			uint rounds = 0;
			while (!Environment.HasShutdownStarted) ++rounds;
			s_workerRounds = rounds;
			s_workerSaw = Environment.HasShutdownStarted;
		});
		worker.Start();

		uint work = 0;
		uint mine = 0;
		while (!Environment.HasShutdownStarted)
		{
			++mine;
			work = work * 31 + mine;
		}
		Console.WriteLine("program: Main saw the request" + (work == 1 && mine == 2 ? "." : ""));

		worker.Join();
		Console.WriteLine("program: the other thread saw the request: " + s_workerSaw + (s_workerRounds == uint.MaxValue ? "." : ""));
		return 23;
	}
}
