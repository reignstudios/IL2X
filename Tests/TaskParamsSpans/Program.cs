using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

// Task.WhenAll, WhenAny and WaitAll with the tasks written out. Since C# 13 such a call is compiled to the
// overload that takes a span of the tasks (params ReadOnlySpan<Task>), in a program built against .NET 9 or
// later as in one built against the core library, so these are the overloads a program names.
internal static class Program
{
	private static async Task<int> After(int milliseconds, int result)
	{
		await Task.Delay(milliseconds);
		return result;
	}

	private static void Throws() => throw new InvalidOperationException("in a task");

	private static async Task<int> Run()
	{
		// the tasks written out
		Task<int> first = After(20, 1), second = After(5, 2), third = After(10, 3);
		await Task.WhenAll((Task)first, second, third);
		Console.WriteLine("WhenAll: " + first.IsCompletedSuccessfully + " " + second.IsCompletedSuccessfully + " " + third.IsCompletedSuccessfully);

		int[] results = await Task.WhenAll(After(15, 10), After(1, 20), After(8, 30));
		Console.WriteLine("WhenAll<int>: " + string.Join(",", results));

		// a span of tasks, which is no array
		ReadOnlySpan<Task<int>> span = new[] { After(5, 4), After(1, 5), After(3, 6), After(2, 7) };
		Task<int[]> ofSpan = Task.WhenAll(span.Slice(1, 2));
		Console.WriteLine("WhenAll of a span: " + string.Join(",", await ofSpan));

		// none
		Task none = Task.WhenAll(ReadOnlySpan<Task>.Empty);
		Console.WriteLine("WhenAll of none: " + none.IsCompletedSuccessfully);
		Console.WriteLine("WhenAll<int> of none: " + (await Task.WhenAll(ReadOnlySpan<Task<int>>.Empty)).Length);

		// one fails, one is cancelled
		var cancelled = new TaskCompletionSource<int>();
		cancelled.SetCanceled();
		var failsFirst = new TaskCompletionSource();
		var failsSecond = new TaskCompletionSource();
		Task all = Task.WhenAll(After(5, 1), failsFirst.Task, cancelled.Task, failsSecond.Task);
		failsFirst.SetException(new InvalidOperationException("first"));
		failsSecond.SetException(new InvalidOperationException("second"));
		try
		{
			await all;
			Console.WriteLine("no exception");
		}
		catch (InvalidOperationException exception)
		{
			Console.WriteLine("WhenAll failed: " + exception.Message + ", " + all.Exception!.InnerExceptions.Count + " exceptions, " + all.Status);
		}

		// WhenAny: three tasks, so that it is not the overload for two
		var never = new TaskCompletionSource<int>();
		var neither = new TaskCompletionSource<int>();
		Task<int> quick = After(1, 42);
		Task<Task<int>> any = Task.WhenAny(never.Task, quick, neither.Task);
		Console.WriteLine("WhenAny<int>: " + ((await any) == quick) + " " + quick.Result);

		Task done = Task.CompletedTask;
		Task picked = await Task.WhenAny(never.Task, done, (Task)quick);
		Console.WriteLine("WhenAny: " + (picked == done));

		ReadOnlySpan<Task> plain = new Task[] { never.Task, quick };
		Console.WriteLine("WhenAny of a span: " + ((await Task.WhenAny(plain)) == quick));

		// what the array forms throw
		try
		{
			_ = Task.WhenAll(first, null!, second);
			Console.WriteLine("no exception");
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("WhenAll with null: " + exception.GetType().Name + " " + exception.ParamName);
		}
		try
		{
			_ = Task.WhenAny(first, null!, second);
			Console.WriteLine("no exception");
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("WhenAny with null: " + exception.GetType().Name + " " + exception.ParamName);
		}
		try
		{
			_ = Task.WhenAny(ReadOnlySpan<Task>.Empty);
			Console.WriteLine("no exception");
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("WhenAny of none: " + exception.GetType().Name + " " + exception.ParamName);
		}

		// the arrays and lists still go where they went
		var list = new List<Task<int>> { After(3, 100), After(1, 200) };
		Console.WriteLine("WhenAll of a list: " + string.Join(",", await Task.WhenAll(list)));
		Console.WriteLine("WhenAll of an array: " + string.Join(",", await Task.WhenAll(list.ToArray())));
		return 0;
	}

	private static int Main()
	{
		// WaitAll on the thread of Main, where nothing is awaited
		Task<int> a = Task.Run(() => { Thread.Sleep(10); return 1; });
		Task<int> b = Task.Run(() => 2);
		Task.WaitAll(a, b);
		Console.WriteLine("WaitAll: " + (a.Result + b.Result));

		var tasks = new List<Task> { Task.Run(() => { }), Task.CompletedTask };
		Task.WaitAll(tasks);
		Console.WriteLine("WaitAll of a list: " + tasks[0].IsCompletedSuccessfully);

		try
		{
			Task.WaitAll(a, Task.Run(new Action(Throws)));
			Console.WriteLine("no exception");
		}
		catch (AggregateException exception)
		{
			Console.WriteLine("WaitAll failed: " + exception.InnerExceptions.Count + " " + exception.InnerException!.Message);
		}

		return Run().GetAwaiter().GetResult();
	}
}
