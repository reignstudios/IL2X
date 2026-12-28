using System;
using System.Threading;

// A program that is built as a library of the Java target and runs until its host asks it to end: Host.java
// of this directory runs it on a thread of its own (IL2X.Main.IL2X_Main), calls IL2X.Main.IL2X_Shutdown a
// moment later from its first thread and waits for IL2X_Main to return.
//
// The program has two threads. Main and a thread it starts both look at Environment.HasShutdownStarted in a
// loop that calls nothing: the loop a compiler would most easily turn into one that never looks again, if the
// read were not a read of memory every time. Such a program never ends, and the test fails by its time limit.
//
// Main returns nothing and does not wait for the other thread, which is no background thread and prints its
// line only after Main is done. IL2X_Main returns when that thread has ended too, with Environment.ExitCode:
// the line of the host comes last.
//
// What is printed does not depend on how often the loops ran, which may be never.

internal static class Program
{
	private static readonly ManualResetEventSlim mainDone = new(false);

	private static void Main(string[] arguments)
	{
		Console.WriteLine("program: started with " + arguments.Length + " arguments");

		var worker = new Thread(() =>
		{
			uint work = 0;
			uint rounds = 0;
			while (!Environment.HasShutdownStarted)
			{
				++rounds;
				work = work * 31 + rounds;
			}
			bool saw = Environment.HasShutdownStarted;

			mainDone.Wait();
			Thread.Sleep(100);
			Console.WriteLine("program: the other thread saw the request: " + saw + (work == 1 && rounds == 2 ? "." : ""));
		});
		worker.Start();

		uint mine = 0;
		uint count = 0;
		while (!Environment.HasShutdownStarted)
		{
			++count;
			mine = mine * 31 + count;
		}

		// the numbers are used, so the loop is not one a compiler may drop
		Console.WriteLine("program: Main saw the request" + (mine == 1 && count == 2 ? "." : ""));
		Environment.ExitCode = 23;
		mainDone.Set();
	}
}
