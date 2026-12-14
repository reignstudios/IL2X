using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

// The thread pool, tasks and the loops of Parallel that go beyond the plain For. What threads print would
// come in any order, so they only compute and the main thread prints what came out of it.
internal static class Program
{
	private static void Print(string label, bool value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, long value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, string? value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value ?? "null");
	}

	/// <summary>Says how waiting for a task ends.</summary>
	private static void ReportWait(string what, Task task)
	{
		Console.Write(what);
		Console.Write(": ");
		try
		{
			task.Wait();
			Console.WriteLine("completed");
		}
		catch (AggregateException exception)
		{
			Console.Write("AggregateException with ");
			Console.Write(exception.InnerExceptions.Count);
			Console.Write(": ");
			for (int i = 0; i < exception.InnerExceptions.Count; i++)
			{
				if (i != 0) Console.Write(", ");
				Console.Write(Name(exception.InnerExceptions[i]));
				Console.Write(" (");
				Console.Write(exception.InnerExceptions[i].Message);
				Console.Write(")");
			}
			Console.WriteLine();
		}
	}

	private static string Name(Exception exception)
	{
		if (exception is TaskCanceledException) return "TaskCanceledException";
		if (exception is OperationCanceledException) return "OperationCanceledException";
		if (exception is InvalidOperationException) return "InvalidOperationException";
		if (exception is ArgumentException) return "ArgumentException";
		if (exception is NotSupportedException) return "NotSupportedException";
		if (exception is AggregateException) return "AggregateException";
		return "Exception";
	}

	private static void Report(string what, Action action)
	{
		Console.Write(what);
		Console.Write(": ");
		try
		{
			action();
			Console.WriteLine("no exception");
		}
		catch (AggregateException exception)
		{
			Console.Write("AggregateException with ");
			Console.Write(exception.InnerExceptions.Count);
			Console.Write(", first ");
			Console.WriteLine(Name(exception.InnerExceptions[0]));
		}
		catch (OperationCanceledException)
		{
			Console.WriteLine("OperationCanceledException");
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("ArgumentNullException");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}
	}

	// ---- the thread pool ----

	private static void Pool()
	{
		Console.WriteLine("-- ThreadPool --");

		const int Items = 200;
		var countdown = new CountdownEvent(Items);
		long sum = 0;
		int onPoolThreads = 0;
		int onBackgroundThreads = 0;
		for (int i = 1; i <= Items; i++)
		{
			ThreadPool.QueueUserWorkItem(state =>
			{
				Interlocked.Add(ref sum, (int)state!);
				if (Thread.CurrentThread.IsThreadPoolThread) Interlocked.Increment(ref onPoolThreads);
				if (Thread.CurrentThread.IsBackground) Interlocked.Increment(ref onBackgroundThreads);
				countdown.Signal();
			}, i);
		}
		countdown.Wait();
		Print("sum of the states", sum);
		Print("items on pool threads", onPoolThreads);
		Print("items on background threads", onBackgroundThreads);

		var done = new ManualResetEventSlim(false);
		object? seenState = "not called";
		Print("QueueUserWorkItem without state", ThreadPool.QueueUserWorkItem(state =>
		{
			seenState = state;
			done.Set();
		}));
		done.Wait();
		Print("state is null", seenState == null);

		done.Reset();
		Print("UnsafeQueueUserWorkItem", ThreadPool.UnsafeQueueUserWorkItem(state =>
		{
			seenState = state;
			done.Set();
		}, "unsafe"));
		done.Wait();
		Print("state", (string?)seenState);

		done.Reset();
		int typed = 0;
		ThreadPool.QueueUserWorkItem<int>(value =>
		{
			typed = value;
			done.Set();
		}, 42, false);
		done.Wait();
		Print("typed state", typed);

		// work that queues more work
		var nested = new CountdownEvent(50);
		int ran = 0;
		for (int i = 0; i < 10; i++)
		{
			ThreadPool.QueueUserWorkItem(_ =>
			{
				for (int j = 0; j < 4; j++)
				{
					ThreadPool.QueueUserWorkItem(_ =>
					{
						Interlocked.Increment(ref ran);
						nested.Signal();
					});
				}
				Interlocked.Increment(ref ran);
				nested.Signal();
			});
		}
		nested.Wait();
		Print("nested work items", ran);

		Report("QueueUserWorkItem(null)", () => ThreadPool.QueueUserWorkItem(null!));

		ThreadPool.GetMaxThreads(out int maxWorkers, out int maxCompletion);
		ThreadPool.GetMinThreads(out int minWorkers, out int minCompletion);
		ThreadPool.GetAvailableThreads(out int availableWorkers, out int availableCompletion);
		Print("maximum is at least one", maxWorkers >= 1 && maxCompletion >= 1);
		Print("minimum is at most the maximum", minWorkers >= 0 && minWorkers <= maxWorkers);
		Print("available is at most the maximum", availableWorkers >= 0 && availableWorkers <= maxWorkers && availableCompletion <= maxCompletion);
		Print("SetMaxThreads(0, 0)", ThreadPool.SetMaxThreads(0, 0));
		Print("SetMinThreads(-1, -1)", ThreadPool.SetMinThreads(-1, -1));
		Print("SetMinThreads to what it is", ThreadPool.SetMinThreads(minWorkers, minCompletion));
		Print("SetMaxThreads to what it is", ThreadPool.SetMaxThreads(maxWorkers, maxCompletion));
		Print("main is not a pool thread", !Thread.CurrentThread.IsThreadPoolThread);
	}

	// ---- tasks ----

	private static long Fibonacci(int n)
	{
		if (n < 2) return n;

		// tasks that wait for tasks: the pool must not run out of threads
		Task<long> left = Task.Run(() => Fibonacci(n - 1));
		Task<long> right = Task.Run(() => Fibonacci(n - 2));
		return left.Result + right.Result;
	}

	private static void Tasks()
	{
		Console.WriteLine("-- Task --");

		int ran = 0;
		Task simple = Task.Run(() => { Interlocked.Increment(ref ran); });
		simple.Wait();
		Print("Run ran the action", ran);
		Print("status after Wait", (int)simple.Status);
		Print("IsCompleted", simple.IsCompleted);
		Print("IsCompletedSuccessfully", simple.IsCompletedSuccessfully);
		Print("IsFaulted", simple.IsFaulted);
		Print("IsCanceled", simple.IsCanceled);
		Print("Exception is null", simple.Exception == null);
		Print("Wait(0) when completed", simple.Wait(0));

		Task<int> withResult = Task.Run(() => 6 * 7);
		Print("Result", withResult.Result);
		Print("Result again", withResult.Result);

		Task<string> text = Task.Run(() => "from " + "a task");
		Print("string result", text.Result);

		// created, then started
		var created = new Task(() => Interlocked.Increment(ref ran));
		Print("status when created", (int)created.Status);
		Print("IsCompleted when created", created.IsCompleted);
		created.Start();
		created.Wait();
		Print("status after Start and Wait", (int)created.Status);
		Print("action ran", ran);
		Report("Start twice", () => created.Start());
		Report("Start of the completed task", () => Task.CompletedTask.Start());

		var function = new Task<int>(() => 123);
		function.Start();
		Print("Task<int> started by hand", function.Result);

		var withState = new Task<string>(state => "state: " + (string)state!, "s");
		Print("AsyncState", (string?)withState.AsyncState);
		withState.Start();
		Print("function with state", withState.Result);

		var synchronous = new Task<int>(() => Environment.CurrentManagedThreadId);
		synchronous.RunSynchronously();
		Print("RunSynchronously ran on the calling thread", synchronous.Result == Environment.CurrentManagedThreadId);
		Print("RunSynchronously completed", synchronous.IsCompleted);

		// the factory
		Task fromFactory = Task.Factory.StartNew(() => { Interlocked.Increment(ref ran); });
		fromFactory.Wait();
		Print("StartNew ran the action", ran);
		Print("StartNew with a result", Task.Factory.StartNew(() => 5 + 5).Result);
		Print("StartNew with state", Task.Factory.StartNew(state => (int)state! * 2, 21).Result);
		Print("Task<int>.Factory", Task<int>.Factory.StartNew(() => 77).Result);
		Print("the scheduler", ReferenceEquals(TaskScheduler.Default, TaskScheduler.Current));
		Task withScheduler = Task.Factory.StartNew(() => { Interlocked.Increment(ref ran); }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
		withScheduler.Wait();
		Print("StartNew with the scheduler", ran);
		Print("StartNew with a result and the scheduler", Task.Factory.StartNew(() => 8 + 8, CancellationToken.None, TaskCreationOptions.None, TaskScheduler.Current).Result);
		Report("StartNew without a scheduler", () => Task.Factory.StartNew(() => { }, CancellationToken.None, TaskCreationOptions.None, null!));

		bool onPoolThread = false;
		Task.Run(() => onPoolThread = Thread.CurrentThread.IsThreadPoolThread).Wait();
		Print("tasks run on pool threads", onPoolThread);

		bool longRunningOnPool = true;
		bool longRunningBackground = false;
		Task longRunning = Task.Factory.StartNew(() =>
		{
			longRunningOnPool = Thread.CurrentThread.IsThreadPoolThread;
			longRunningBackground = Thread.CurrentThread.IsBackground;
		}, TaskCreationOptions.LongRunning);
		longRunning.Wait();
		Print("long running task on a pool thread", longRunningOnPool);
		Print("long running task on a background thread", longRunningBackground);
		Print("creation options", (int)longRunning.CreationOptions);

		// completed from the start
		Print("CompletedTask", Task.CompletedTask.IsCompleted && Task.CompletedTask.Status == TaskStatus.RanToCompletion);
		Task.CompletedTask.Wait();
		Task<int> ready = Task.FromResult(99);
		Print("FromResult is completed", ready.IsCompleted);
		Print("FromResult", ready.Result);
		Print("FromResult of a string", Task.FromResult("ready").Result);
		ReportWait("FromException", Task.FromException(new InvalidOperationException("made up")));
		ReportWait("FromException<int>", Task.FromException<int>(new ArgumentException("also made up")));
		ReportWait("FromCanceled", Task.FromCanceled(new CancellationToken(true)));

		// waiting with a timeout
		var release = new ManualResetEventSlim(false);
		Task blocked = Task.Run(() => release.Wait());
		Print("Wait(20) of a blocked task", blocked.Wait(20));
		Print("Wait(TimeSpan) of a blocked task", blocked.Wait(TimeSpan.FromMilliseconds(5)));
		Print("IsCompleted of a blocked task", blocked.IsCompleted);
		release.Set();
		Print("Wait(10000) once released", blocked.Wait(10000));

		// many tasks
		var many = new Task<long>[500];
		for (int i = 0; i < many.Length; i++)
		{
			int index = i;
			many[i] = Task.Run(() =>
			{
				long total = 0;
				for (int j = 0; j <= index; j++) total += j;
				return total;
			});
		}
		long sum = 0;
		for (int i = 0; i < many.Length; i++) sum += many[i].Result;
		Print("sum of 500 results", sum);

		Print("tasks that wait for tasks", Fibonacci(15));

		Print("task ids differ", simple.Id != created.Id && simple.Id != 0);
		Print("task id is stable", simple.Id == simple.Id);
		simple.Dispose();
	}

	// ---- exceptions ----

	private static void Failures()
	{
		Console.WriteLine("-- exceptions --");

		Task failing = Task.Run(() => { throw new InvalidOperationException("boom"); });
		ReportWait("Wait of a failed task", failing);
		ReportWait("Wait again", failing);
		Print("IsFaulted", failing.IsFaulted);
		Print("IsCompleted", failing.IsCompleted);
		Print("IsCompletedSuccessfully", failing.IsCompletedSuccessfully);
		Print("status", (int)failing.Status);
		Print("Exception message", failing.Exception!.Message);
		Print("inner exceptions", failing.Exception.InnerExceptions.Count);
		Print("InnerException", Name(failing.Exception.InnerException!));
		Print("Wait(0) of a failed task throws", Throws(() => failing.Wait(0)));

		Task<int> failingFunction = Task.Run(new Func<int>(() => throw new NotSupportedException("no result")));
		try
		{
			Print("Result of a failed task", failingFunction.Result);
		}
		catch (AggregateException exception)
		{
			Print("Result threw", Name(exception.InnerException!) + " (" + exception.InnerException!.Message + ")");
			Print("GetBaseException", exception.GetBaseException().Message);
		}

		// a task that throws an AggregateException itself
		Task nested = Task.Run(() => throw new AggregateException(new ArgumentException("inner")));
		ReportWait("nested AggregateException", nested);

		// WaitAll
		var release = new ManualResetEventSlim(false);
		long sum = 0;
		var tasks = new Task[8];
		for (int i = 0; i < tasks.Length; i++)
		{
			int index = i;
			tasks[i] = Task.Run(() =>
			{
				release.Wait();
				Interlocked.Add(ref sum, index + 1);
			});
		}
		Print("WaitAll(20) of blocked tasks", Task.WaitAll(tasks, 20));
		Print("WaitAny(20) of blocked tasks", Task.WaitAny(tasks, 20));
		release.Set();
		Task.WaitAll(tasks);
		Print("sum after WaitAll", sum);
		Print("WaitAll(0) of completed tasks", Task.WaitAll(tasks, 0));
		Task.WaitAll();
		Task.WaitAll(new Task[0]);
		Print("WaitAny of completed tasks", Task.WaitAny(tasks));

		var mixed = new Task[]
		{
			Task.Run(() => { }),
			Task.Run(() => { throw new InvalidOperationException("first failure"); }),
			Task.FromResult(1),
			Task.Run(() => { throw new ArgumentException("second failure"); }),
			Task.FromCanceled(new CancellationToken(true))
		};
		try
		{
			Task.WaitAll(mixed);
			Console.WriteLine("WaitAll did not throw");
		}
		catch (AggregateException exception)
		{
			Print("WaitAll failures", exception.InnerExceptions.Count);
			for (int i = 0; i < exception.InnerExceptions.Count; i++)
			{
				Print("  failure", Name(exception.InnerExceptions[i]) + " (" + exception.InnerExceptions[i].Message + ")");
			}
		}
		Report("WaitAll(null)", () => Task.WaitAll((Task[])null!));
		Report("WaitAll with a null task", () => Task.WaitAll(new Task[] { Task.CompletedTask, null! }));

		// WaitAny
		var first = new ManualResetEventSlim(false);
		var second = new ManualResetEventSlim(false);
		var third = new ManualResetEventSlim(false);
		var racers = new Task[]
		{
			Task.Run(() => first.Wait()),
			Task.Run(() => second.Wait()),
			Task.Run(() => { third.Wait(); throw new InvalidOperationException("racer failed"); })
		};
		second.Set();
		Print("WaitAny: second released", Task.WaitAny(racers));
		racers[1] = Task.Run(() => first.Wait());
		third.Set();
		Print("WaitAny: the failing one released", Task.WaitAny(racers, 10000));
		Print("WaitAny does not throw, the task is faulted", racers[2].IsFaulted);
		first.Set();
		Task.WaitAll(racers[0], racers[1]);
		Print("WaitAny: first of several completed", Task.WaitAny(racers));
	}

	private static bool Throws(Action action)
	{
		try
		{
			action();
			return false;
		}
		catch (AggregateException)
		{
			return true;
		}
	}

	// ---- continuations and completion sources ----

	private static void Continuations()
	{
		Console.WriteLine("-- ContinueWith --");

		Task<int> chain = Task.Run(() => 20).ContinueWith(task => task.Result * 2).ContinueWith(task => task.Result + 2);
		Print("chain", chain.Result);

		string order = "";
		Task ordered = Task.Run(() => { order += "a"; })
			.ContinueWith(_ => { order += "b"; })
			.ContinueWith(_ => { order += "c"; });
		ordered.Wait();
		Print("order", order);

		// the status of a continuation whose task has not completed
		var release = new ManualResetEventSlim(false);
		Task blocked = Task.Run(() => release.Wait());
		Task<string> after = blocked.ContinueWith(task => task.IsCompleted ? "after completion" : "too early");
		Print("status of a waiting continuation", (int)after.Status);
		Report("Start of a continuation", () => after.Start());
		release.Set();
		Print("continuation", after.Result);

		// a continuation of a task that has completed runs as well
		Task<int> done = Task.FromResult(5);
		Print("continuation of a completed task", done.ContinueWith(task => task.Result + 1).Result);

		// a continuation sees how its task ended
		Task failing = Task.Run(() => { throw new InvalidOperationException("antecedent failed"); });
		Task<string> observer = failing.ContinueWith(task => task.IsFaulted ? task.Exception!.InnerException!.Message : "not faulted");
		Print("continuation of a failed task", observer.Result);

		Task<int> failingContinuation = Task.Run(() => 1).ContinueWith<int>(task => throw new ArgumentException("continuation failed"));
		ReportWait("failing continuation", failingContinuation);

		// several continuations of one task
		var start = new ManualResetEventSlim(false);
		Task<int> source = Task.Run(() =>
		{
			start.Wait();
			return 10;
		});
		var branches = new Task<int>[5];
		for (int i = 0; i < branches.Length; i++)
		{
			int factor = i + 1;
			branches[i] = source.ContinueWith(task => task.Result * factor);
		}
		start.Set();
		int branchSum = 0;
		for (int i = 0; i < branches.Length; i++) branchSum += branches[i].Result;
		Print("sum of five continuations", branchSum);

		int sideEffect = 0;
		Task action = source.ContinueWith(task => { sideEffect = task.Result + 1; });
		action.Wait();
		Print("continuation without a result", sideEffect);

		Console.WriteLine("-- TaskCompletionSource --");

		var completion = new TaskCompletionSource<int>();
		Print("status at first", (int)completion.Task.Status);
		Print("Wait(10) at first", completion.Task.Wait(10));
		var setter = new Thread(() =>
		{
			Thread.Sleep(20);
			completion.SetResult(1234);
		});
		setter.Start();
		Print("result set by another thread", completion.Task.Result);
		setter.Join();
		Print("TrySetResult when set", completion.TrySetResult(1));
		Report("SetResult when set", () => completion.SetResult(1));
		Print("result is unchanged", completion.Task.Result);

		var failed = new TaskCompletionSource<string>();
		failed.SetException(new InvalidOperationException("set by hand"));
		ReportWait("SetException", failed.Task);
		Print("TrySetException when set", failed.TrySetException(new Exception()));

		var canceled = new TaskCompletionSource<string>();
		Print("TrySetCanceled", canceled.TrySetCanceled());
		Print("IsCanceled", canceled.Task.IsCanceled);
		ReportWait("SetCanceled", canceled.Task);

		var chained = new TaskCompletionSource<int>();
		Task<int> afterCompletion = chained.Task.ContinueWith(task => task.Result * 3);
		chained.SetResult(14);
		Print("continuation of a completion source", afterCompletion.Result);
	}

	// ---- cancellation ----

	private static void Cancellation()
	{
		Console.WriteLine("-- canceled tasks --");

		var source = new CancellationTokenSource();
		source.Cancel();
		int ran = 0;
		Task never = Task.Run(() => { ran++; }, source.Token);
		ReportWait("task with a canceled token", never);
		Print("IsCanceled", never.IsCanceled);
		Print("IsFaulted", never.IsFaulted);
		Print("IsCompleted", never.IsCompleted);
		Print("status", (int)never.Status);
		Print("Exception is null", never.Exception == null);
		Print("the action did not run", ran);

		// work that notices the cancellation and throws
		var stop = new CancellationTokenSource();
		var started = new ManualResetEventSlim(false);
		Task cooperative = Task.Run(() =>
		{
			started.Set();
			while (true)
			{
				stop.Token.ThrowIfCancellationRequested();
				Thread.Yield();
			}
		}, stop.Token);
		started.Wait();
		stop.Cancel();
		ReportWait("task that throws for its token", cooperative);
		Print("status of the cooperative task", (int)cooperative.Status);

		// an OperationCanceledException for another token is a failure
		var other = new CancellationTokenSource();
		other.Cancel();
		Task stranger = Task.Run(() => other.Token.ThrowIfCancellationRequested());
		ReportWait("task that throws for another token", stranger);
		Print("status of that task", (int)stranger.Status);

		// waiting can be canceled without the task
		var release = new ManualResetEventSlim(false);
		Task blocked = Task.Run(() => release.Wait());
		var impatient = new CancellationTokenSource();
		var canceler = new Thread(() =>
		{
			Thread.Sleep(30);
			impatient.Cancel();
		});
		canceler.Start();
		Report("Wait(token) that is canceled", () => blocked.Wait(impatient.Token));
		canceler.Join();
		Print("the task still runs", !blocked.IsCompleted);
		Report("WaitAll(token) that is canceled", () => Task.WaitAll(new[] { blocked }, impatient.Token));
		release.Set();
		blocked.Wait();
		Print("the task completed", blocked.IsCompletedSuccessfully);
	}

	// ---- Parallel ----

	private static IEnumerable<int> Numbers(int from, int count)
	{
		for (int i = 0; i < count; i++) yield return from + i;
	}

	private static void ParallelLoops()
	{
		Console.WriteLine("-- Parallel --");

		// thread local state
		long total = 0;
		int finals = 0;
		ParallelLoopResult result = Parallel.For(0, 10000, () => 0L, (i, state, local) => local + i, local =>
		{
			Interlocked.Add(ref total, local);
			Interlocked.Increment(ref finals);
		});
		Print("For with local state", total);
		Print("completed", result.IsCompleted);
		Print("no break", !result.LowestBreakIteration.HasValue);
		Print("localFinally ran", finals >= 1);

		total = 0;
		Parallel.For(5000000000L, 5000000100L, () => 0L, (i, state, local) => local + (i - 5000000000L), local => Interlocked.Add(ref total, local));
		Print("For with long indexes and local state", total);

		total = 0;
		var options = new ParallelOptions { MaxDegreeOfParallelism = 2 };
		Parallel.For(0, 1000, options, () => new int[1], (i, state, local) =>
		{
			local[0] += i;
			return local;
		}, local => Interlocked.Add(ref total, local[0]));
		Print("For with options and local state", total);

		// ParallelLoopState
		var visited = new bool[1000];
		result = Parallel.For(0, 1000, (i, state) =>
		{
			visited[i] = true;
			if (i == 500) state.Break();
		});
		bool allBelow = true;
		for (int i = 0; i <= 500; i++)
		{
			if (!visited[i]) allBelow = false;
		}
		Print("Break: completed", result.IsCompleted);
		Print("Break: lowest break iteration", result.LowestBreakIteration.GetValueOrDefault(-1));
		Print("Break: every iteration up to it ran", allBelow);

		int stoppedAt = -1;
		bool sawStopped = false;
		result = Parallel.For(0L, 100000L, (i, state) =>
		{
			if (i == 10)
			{
				state.Stop();
				sawStopped = state.IsStopped;
				Interlocked.Exchange(ref stoppedAt, (int)i);
			}
		});
		Print("Stop: completed", result.IsCompleted);
		Print("Stop: no break iteration", !result.LowestBreakIteration.HasValue);
		Print("Stop: IsStopped", sawStopped);
		Print("Stop: stopped at", stoppedAt);

		long plain = 0;
		result = Parallel.For(0, 100, (i, state) =>
		{
			if (!state.IsStopped && !state.IsExceptional && !state.ShouldExitCurrentIteration && state.LowestBreakIteration == null) Interlocked.Add(ref plain, i);
		});
		Print("state of a loop that runs to its end", plain);
		Print("completed", result.IsCompleted);

		// one thread: iterations in order
		string order = "";
		Parallel.For(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 1 }, i => order += i.ToString());
		Print("one thread", order);

		// ForEach
		var array = new int[200];
		for (int i = 0; i < array.Length; i++) array[i] = i + 1;
		total = 0;
		result = Parallel.ForEach(array, item => Interlocked.Add(ref total, item));
		Print("ForEach over an array", total);
		Print("completed", result.IsCompleted);

		var list = new List<string>();
		for (int i = 0; i < 100; i++) list.Add(i.ToString());
		total = 0;
		Parallel.ForEach(list, item => Interlocked.Add(ref total, item.Length));
		Print("ForEach over a list", total);

		total = 0;
		Parallel.ForEach(Numbers(1000, 300), item => Interlocked.Add(ref total, item));
		Print("ForEach over an iterator", total);

		total = 0;
		Parallel.ForEach(new int[0], item => Interlocked.Add(ref total, 1));
		Print("ForEach over nothing", total);

		long indexSum = 0;
		total = 0;
		Parallel.ForEach(Numbers(10, 50), (item, state, index) =>
		{
			Interlocked.Add(ref total, item);
			Interlocked.Add(ref indexSum, index);
		});
		Print("ForEach with index: items", total);
		Print("ForEach with index: indexes", indexSum);

		result = Parallel.ForEach(array, (item, state) =>
		{
			if (item == 100) state.Break();
		});
		Print("ForEach with Break: completed", result.IsCompleted);
		Print("ForEach with Break: lowest break iteration", result.LowestBreakIteration.GetValueOrDefault(-1));

		total = 0;
		Parallel.ForEach(list, options, () => 0, (item, state, local) => local + item.Length, local => Interlocked.Add(ref total, local));
		Print("ForEach with local state", total);

		total = 0;
		Parallel.ForEach(array, () => 0L, (item, state, local) => local + item, local => Interlocked.Add(ref total, local));
		Print("ForEach over an array with local state", total);

		// Invoke
		int invoked = 0;
		Parallel.Invoke(
			() => Interlocked.Add(ref invoked, 1),
			() => Interlocked.Add(ref invoked, 10),
			() => Interlocked.Add(ref invoked, 100));
		Print("Invoke", invoked);
		Parallel.Invoke(new ParallelOptions { MaxDegreeOfParallelism = 2 }, () => Interlocked.Add(ref invoked, 1000));
		Print("Invoke with options", invoked);
		Parallel.Invoke();
		Report("Invoke that fails", () => Parallel.Invoke(
			() => throw new InvalidOperationException("one"),
			() => Interlocked.Add(ref invoked, 10000),
			() => throw new InvalidOperationException("two")));
		Print("Invoke ran the action that did not fail", invoked);

		// exceptions and cancellation
		Report("For with local state that fails", () => Parallel.For(0, 100, new ParallelOptions { MaxDegreeOfParallelism = 1 }, () => 0, (i, state, local) =>
		{
			if (i == 3) throw new InvalidOperationException("iteration failed");
			return local;
		}, local => { }));
		Report("ForEach that fails", () => Parallel.ForEach(array, new ParallelOptions { MaxDegreeOfParallelism = 1 }, item =>
		{
			if (item == 7) throw new ArgumentException("item failed");
		}));

		var canceled = new CancellationTokenSource();
		canceled.Cancel();
		int ranCanceled = 0;
		Report("For with a canceled token", () => Parallel.For(0, 100, new ParallelOptions { CancellationToken = canceled.Token }, i => Interlocked.Increment(ref ranCanceled)));
		Print("iterations of the canceled loop", ranCanceled);

		var cancelLater = new CancellationTokenSource();
		Report("For canceled while it runs", () => Parallel.For(0, 1000000, new ParallelOptions { CancellationToken = cancelLater.Token }, i =>
		{
			if (i == 100) cancelLater.Cancel();
		}));
		Report("ForEach(null)", () => Parallel.ForEach((IEnumerable<int>)null!, item => { }));
	}

	private static int Main()
	{
		Pool();
		Tasks();
		Failures();
		Continuations();
		Cancellation();
		ParallelLoops();
		Console.WriteLine("done");
		return 0;
	}
}
