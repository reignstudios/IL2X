using System;
using System.Threading;

// An exception nobody catches on a thread ends the whole program, also while other threads are still
// running: handlers of the thread that started it do not see the exception.
internal static class Program
{
	private static void Fail()
	{
		throw new InvalidOperationException("nobody catches this");
	}

	private static int Main()
	{
		Console.WriteLine("before");

		var busy = new Thread(() =>
		{
			while (true) Thread.Sleep(10);
		});
		busy.Start();

		try
		{
			var thread = new Thread(Fail);
			thread.Start();
			thread.Join();
			Thread.Sleep(10000);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("wrong thread");
		}
		Console.WriteLine("not reached");
		return 0;
	}
}
