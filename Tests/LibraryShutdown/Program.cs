using System;

// A program that is built as a library and runs until its host asks it to end: Host.c of this directory
// starts it on a thread of its own, calls IL2X_Shutdown a moment later and waits for Main to return.
//
// The program starts no thread, and its loop calls nothing: it is the loop a C compiler would most easily
// turn into one that never looks again, if the read of Environment.HasShutdownStarted were not a read of
// memory every time. Such a program never ends, and the test fails by its time limit.
//
// What it prints does not depend on how often the loop ran, which may be never: the host may have asked
// before Main looked for the first time.

internal static class Program
{
	private static int Main()
	{
		Console.WriteLine("program: started");

		uint work = 0;
		uint rounds = 0;
		while (!Environment.HasShutdownStarted)
		{
			++rounds;
			work = work * 31 + rounds;
		}

		// the numbers are used, so the loop is not one a compiler may drop
		Console.WriteLine("program: saw the request" + (work == 1 && rounds == 2 ? "." : ""));
		return 23;
	}
}
