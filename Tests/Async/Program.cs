using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

// async and await: the state machines the C# compiler makes of async methods, the builders and awaiters they
// use, and what async code builds on (tasks that other code completes, delays, timers, WhenAll and WhenAny,
// cancellation, ValueTask, async iterators, synchronization contexts).
//
// Nothing that differs from run to run is printed: no thread numbers and no times, only whether they are as
// they should be. ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal struct Point
{
	public int X;
	public int Y;

	public Point(int x, int y)
	{
		X = x;
		Y = y;
	}

	public override string ToString() => "(" + X + ", " + Y + ")";

	// an async method of a struct works on a copy of the struct
	public async Task<int> SumLaterAsync()
	{
		await Task.Yield();
		X += 100;
		return X + Y;
	}
}

internal sealed class Repository<T>
{
	private readonly Dictionary<string, T> items = new Dictionary<string, T>();

	public async Task StoreAsync(string key, T value)
	{
		await Task.Delay(1);
		lock (items) items[key] = value;
	}

	public async Task<T?> FindAsync(string key)
	{
		await Task.Yield();
		lock (items) return items.TryGetValue(key, out T? value) ? value : default;
	}

	public async ValueTask<int> CountAsync(bool wait)
	{
		if (wait) await Task.Delay(1);
		lock (items) return items.Count;
	}
}

/// <summary>Something to await that is not a task: completes when Set is called.</summary>
internal sealed class Signal
{
	private Action? continuation;
	private bool set;
	private int value;

	public SignalAwaiter GetAwaiter() => new SignalAwaiter(this);

	public void Set(int result)
	{
		Action? run;
		lock (this)
		{
			set = true;
			value = result;
			run = continuation;
			continuation = null;
		}
		run?.Invoke();
	}

	public readonly struct SignalAwaiter : INotifyCompletion
	{
		private readonly Signal signal;

		public SignalAwaiter(Signal signal)
		{
			this.signal = signal;
		}

		public bool IsCompleted
		{
			get
			{
				lock (signal) return signal.set;
			}
		}

		public void OnCompleted(Action continuation)
		{
			bool now;
			lock (signal)
			{
				now = signal.set;
				if (!now) signal.continuation = continuation;
			}
			if (now) continuation();
		}

		public int GetResult() => signal.value;
	}
}

internal static class Extensions
{
	// makes a TimeSpan something that can be awaited
	public static TaskAwaiter GetAwaiter(this TimeSpan time) => Task.Delay(time).GetAwaiter();
}

internal sealed class Resource : IAsyncDisposable
{
	private readonly string name;
	private readonly List<string> log;

	public Resource(string name, List<string> log)
	{
		this.name = name;
		this.log = log;
		log.Add("open " + name);
	}

	public async ValueTask DisposeAsync()
	{
		await Task.Delay(1);
		log.Add("close " + name);
	}
}

/// <summary>A synchronization context with a queue that the thread that calls Run works through.</summary>
internal sealed class PumpContext : SynchronizationContext
{
	private readonly Queue<KeyValuePair<SendOrPostCallback, object?>> queue = new Queue<KeyValuePair<SendOrPostCallback, object?>>();
	private int operations;

	public int Posts;
	public int Started;
	public int Completed;
	public List<string> Errors = new List<string>();

	public override void Post(SendOrPostCallback d, object? state)
	{
		lock (queue)
		{
			++Posts;
			queue.Enqueue(new KeyValuePair<SendOrPostCallback, object?>(d, state));
			Monitor.Pulse(queue);
		}
	}

	public override void OperationStarted()
	{
		lock (queue)
		{
			++Started;
			++operations;
		}
	}

	public override void OperationCompleted()
	{
		lock (queue)
		{
			++Completed;
			--operations;
			Monitor.Pulse(queue);
		}
	}

	/// <summary>Runs what is posted until the task has completed and no async void method is running.</summary>
	public void Run(Func<Task> main)
	{
		SynchronizationContext? previous = Current;
		SetSynchronizationContext(this);
		try
		{
			Task task = main();
			while (true)
			{
				KeyValuePair<SendOrPostCallback, object?> item;
				lock (queue)
				{
					while (queue.Count == 0)
					{
						if (task.IsCompleted && operations == 0) return;
						Monitor.Wait(queue, 5);
					}
					item = queue.Dequeue();
				}

				try
				{
					item.Key(item.Value);
				}
				catch (Exception exception)
				{
					Errors.Add(exception.GetType().Name + ": " + exception.Message);
				}
			}
		}
		finally
		{
			SetSynchronizationContext(previous);
		}
	}
}

internal static class Program
{
	private static void Section(string name)
	{
		Console.WriteLine();
		Console.WriteLine("-- " + name + " --");
	}

	// ---- the basics ----

	private static async Task<int> AddAsync(int a, int b)
	{
		await Task.Yield();
		return a + b;
	}

	private static async Task<int> NoWaitAsync(int a)
	{
		// never waits: runs to its end on the thread of the caller
		int doubled = await Task.FromResult(a * 2);
		await Task.CompletedTask;
		return doubled + 1;
	}

	private static async Task NothingAsync()
	{
		await Task.CompletedTask;
	}

	private static async Task<string> LocalsAsync(int count)
	{
		// what is alive across an await becomes a field of the state machine
		var text = new System.Text.StringBuilder();
		var point = new Point(1, 2);
		int[] numbers = new int[count];
		long total = 0;
		double half = 0.5;
		string? last = null;

		for (int i = 0; i < count; ++i)
		{
			numbers[i] = await AddAsync(i, i);
			total += numbers[i];
			point.X += i;
			half *= 2;
			if (i % 2 == 0)
			{
				await Task.Delay(1);
				last = "even " + i;
			}
			else
			{
				last = await Task.Run(() => "odd " + i);
			}
			text.Append(i).Append(':').Append(numbers[i]).Append(' ');
		}
		return text.ToString() + "total " + total + ", point " + point + ", half " + half + ", last " + last;
	}

	private static async Task<T> EchoAsync<T>(T value)
	{
		await Task.Delay(1);
		return value;
	}

	private static async Task<(int Quotient, int Remainder)> DivideAsync(int a, int b)
	{
		await Task.Yield();
		return (a / b, a % b);
	}

	private static async Task Basics()
	{
		Section("async methods");

		Task<int> pending = AddAsync(2, 3);
		Console.WriteLine("AddAsync: " + await pending + ", status " + pending.Status);

		Task<int> noWait = NoWaitAsync(20);
		Console.WriteLine("without waiting: completed = " + noWait.IsCompleted + ", status " + noWait.Status + ", result " + noWait.Result);
		Console.WriteLine("a Task without waiting is Task.CompletedTask = " + ReferenceEquals(NothingAsync(), Task.CompletedTask));

		Console.WriteLine(await LocalsAsync(5));
		Console.WriteLine("generic: " + await EchoAsync(42) + " " + await EchoAsync("text") + " " + await EchoAsync(new Point(3, 4)) + " " + await EchoAsync<int?>(null).ContinueWith(t => t.Result.HasValue));
		var division = await DivideAsync(17, 5);
		Console.WriteLine("tuple: " + division.Quotient + " remainder " + division.Remainder);

		var point = new Point(1, 2);
		Console.WriteLine("struct method: " + await point.SumLaterAsync() + ", the struct is unchanged = " + (point.X == 1));

		// lambdas and local functions
		int factor = 3;
		Func<int, Task<int>> multiply = async x =>
		{
			await Task.Delay(1);
			return x * factor;
		};
		async Task<int> Twice(int x) => await multiply(x) + await multiply(x);
		factor = 4;
		Console.WriteLine("lambda: " + await multiply(5) + ", local function: " + await Twice(5));

		// Task.Run with async functions: the task stands for the task of the function
		Task<int> run = Task.Run(async () =>
		{
			await Task.Delay(1);
			return 7;
		});
		Task runVoid = Task.Run(async () => await Task.Delay(1));
		await runVoid;
		Console.WriteLine("Task.Run: " + await run + ", " + runVoid.Status);

		Task<Task<int>> nested = Task.Factory.StartNew(() => AddAsync(1, 1));
		Console.WriteLine("Unwrap: " + await nested.Unwrap());

		var repository = new Repository<string>();
		await repository.StoreAsync("a", "first");
		await repository.StoreAsync("b", "second");
		Console.WriteLine("generic class: " + await repository.FindAsync("b") + ", " + (await repository.FindAsync("c") ?? "nothing") + ", count " + await repository.CountAsync(false) + " " + await repository.CountAsync(true));
	}

	// ---- exceptions ----

	private static async Task<int> FailAsync(bool early, string message)
	{
		if (early) throw new InvalidOperationException(message);
		await Task.Delay(1);
		throw new InvalidOperationException(message);
	}

	private static async Task<string> CatchAndFinallyAsync(List<string> log)
	{
		try
		{
			try
			{
				await Task.Delay(1);
				throw new ArgumentException("inner");
			}
			catch (ArgumentException exception)
			{
				// an await in a catch block, and the exception goes on afterwards
				await Task.Delay(1);
				log.Add("caught " + exception.Message);
				throw;
			}
			finally
			{
				// an await in a finally block while an exception is on its way
				await Task.Yield();
				log.Add("finally");
			}
		}
		catch (Exception exception) when (exception.Message == "inner")
		{
			await Task.Yield();
			return "outer caught " + exception.GetType().Name;
		}
	}

	private static async Task<int> FinallyWithoutExceptionAsync(List<string> log)
	{
		int result = 0;
		for (int i = 0; i < 3; ++i)
		{
			try
			{
				if (i == 1) continue;
				result += await AddAsync(i, 10);
			}
			finally
			{
				await Task.Delay(1);
				log.Add("finally " + i);
			}
		}
		return result;
	}

	private static async Task Exceptions()
	{
		Section("exceptions");

		// thrown before the first await: still in the task, not at the call
		Task<int> early = FailAsync(true, "early");
		Console.WriteLine("early: status " + early.Status + ", " + early.Exception!.InnerException!.GetType().Name + ": " + early.Exception.InnerException.Message);

		Task<int> late = FailAsync(false, "late");
		Console.WriteLine("late: completed at the call = " + late.IsCompleted);
		try
		{
			await late;
			Console.WriteLine("not thrown");
		}
		catch (InvalidOperationException exception)
		{
			Console.WriteLine("await throws " + exception.GetType().Name + ": " + exception.Message + ", the same object = " + ReferenceEquals(exception, late.Exception!.InnerException));
		}

		try
		{
			late.Wait();
		}
		catch (AggregateException exception)
		{
			Console.WriteLine("Wait throws AggregateException with " + exception.InnerExceptions.Count + " " + exception.InnerException!.GetType().Name);
		}

		try
		{
			late.GetAwaiter().GetResult();
		}
		catch (InvalidOperationException exception)
		{
			Console.WriteLine("GetAwaiter().GetResult() throws " + exception.Message);
		}

		var log = new List<string>();
		Console.WriteLine(await CatchAndFinallyAsync(log) + " after " + string.Join(", ", log));

		log.Clear();
		Console.WriteLine("finally without exception: " + await FinallyWithoutExceptionAsync(log) + " after " + string.Join(", ", log));

		// through several methods
		async Task<int> Outer()
		{
			try
			{
				return await FailAsync(false, "deep");
			}
			finally
			{
				log.Add("outer finally");
			}
		}
		try
		{
			await Outer();
		}
		catch (Exception exception)
		{
			Console.WriteLine("through two methods: " + exception.Message + ", " + log[log.Count - 1]);
		}
	}

	// ---- tasks that other code completes ----

	private static async Task CompletionSources()
	{
		Section("TaskCompletionSource");
		var log = new List<string>();

		var source = new TaskCompletionSource<int>();
		async Task WaitForIt()
		{
			log.Add("waiting");
			int value = await source.Task;
			log.Add("got " + value);
		}
		Task waiting = WaitForIt();
		log.Add("status " + source.Task.Status);
		log.Add("setting");

		// the method that awaits goes on inside SetResult
		source.SetResult(5);
		log.Add("set");
		await waiting;
		Console.WriteLine(string.Join(", ", log));
		Console.WriteLine("again: " + source.TrySetResult(6) + ", result " + source.Task.Result);

		// completed by another thread
		var fromThread = new TaskCompletionSource<string>();
		var thread = new Thread(() =>
		{
			Thread.Sleep(20);
			fromThread.SetResult("from a thread");
		});
		thread.Start();
		Console.WriteLine("completed yet = " + fromThread.Task.IsCompleted + ", then: " + await fromThread.Task);

		// this method goes on inside SetResult, on that thread: it must not wait for the thread here
		Console.WriteLine("on the thread that set the result = " + (Thread.CurrentThread == thread));

		var failing = new TaskCompletionSource<int>();
		failing.SetException(new FormatException("bad"));
		try
		{
			await failing.Task;
		}
		catch (FormatException exception)
		{
			Console.WriteLine("SetException: " + exception.Message + ", status " + failing.Task.Status);
		}

		var canceled = new TaskCompletionSource();
		canceled.SetCanceled();
		try
		{
			await canceled.Task;
		}
		catch (OperationCanceledException exception)
		{
			Console.WriteLine("SetCanceled: " + exception.GetType().Name + ", status " + canceled.Task.Status);
		}

		// with this option the method that awaits does not run inside SetResult
		var later = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		int setter = 0;
		int awaiter = 0;
		async Task WaitLater()
		{
			await later.Task;
			awaiter = Environment.CurrentManagedThreadId;
		}
		Task waitLater = WaitLater();
		var setting = new Thread(() =>
		{
			setter = Environment.CurrentManagedThreadId;
			later.SetResult();
		});
		setting.Start();
		setting.Join();
		await waitLater;
		Console.WriteLine("RunContinuationsAsynchronously: on another thread = " + (awaiter != setter && awaiter != 0));

		// something to await that is not a task
		var signal = new Signal();
		async Task<int> WaitForSignal() => await signal + 1;
		Task<int> signaled = WaitForSignal();
		Console.WriteLine("own awaiter: waiting = " + !signaled.IsCompleted);
		signal.Set(41);
		Console.WriteLine("own awaiter: " + await signaled + ", again " + await WaitForSignal());

		var watch = Stopwatch.StartNew();
		await TimeSpan.FromMilliseconds(30);
		Console.WriteLine("await of a TimeSpan: waited = " + (watch.ElapsedMilliseconds >= 10));
	}

	// ---- time ----

	private static async Task<int> ValueAfter(int milliseconds, int value)
	{
		await Task.Delay(milliseconds);
		return value;
	}

	private static async Task FailAfter(int milliseconds, string message)
	{
		await Task.Delay(milliseconds);
		throw new InvalidOperationException(message);
	}

	private static async Task Time()
	{
		Section("time");

		// the clock of timers is coarse (16 milliseconds on Windows), so a time can be over that much early
		var watch = Stopwatch.StartNew();
		Task delay = Task.Delay(50);
		Console.WriteLine("Delay: completed at once = " + delay.IsCompleted);
		await delay;
		Console.WriteLine("Delay: waited = " + (watch.ElapsedMilliseconds >= 25 && watch.ElapsedMilliseconds < 5000) + ", status " + delay.Status);
		Console.WriteLine("Delay(0) is completed = " + Task.Delay(0).IsCompleted);

		// several at once take as long as the longest
		watch.Restart();
		await Task.WhenAll(Task.Delay(60), Task.Delay(30), Task.Delay(45));
		Console.WriteLine("three delays: " + (watch.ElapsedMilliseconds >= 35 && watch.ElapsedMilliseconds < 5000));

		// delays end in the order of their times
		var order = new List<int>();
		async Task Note(int milliseconds)
		{
			await Task.Delay(milliseconds);
			lock (order) order.Add(milliseconds);
		}
		await Task.WhenAll(Note(120), Note(10), Note(240), Note(60));
		Console.WriteLine("order: " + string.Join(" ", order));

		// a timer
		int ticks = 0;
		var third = new TaskCompletionSource();
		var timer = new Timer(_ =>
		{
			if (Interlocked.Increment(ref ticks) == 3) third.TrySetResult();
		}, null, 10, 10);
		await third.Task;
		timer.Dispose();
		int seen = Volatile.Read(ref ticks);
		await Task.Delay(60);
		Console.WriteLine("Timer: at least three ticks = " + (seen >= 3) + ", stopped by Dispose = " + (Volatile.Read(ref ticks) <= seen + 1) + ", Change after Dispose = " + timer.Change(10, 10));

		var once = new TaskCompletionSource<string>();
		using (var single = new Timer(state => once.TrySetResult((string)state!), "the state", 20, Timeout.Infinite))
		{
			Console.WriteLine("Timer once: " + await once.Task);
		}

		using (var periodic = new PeriodicTimer(TimeSpan.FromMilliseconds(15)))
		{
			int count = 0;
			watch.Restart();
			while (await periodic.WaitForNextTickAsync())
			{
				if (++count == 4) break;
			}
			Console.WriteLine("PeriodicTimer: " + count + " ticks, took their time = " + (watch.ElapsedMilliseconds >= 30));
		}
	}

	// ---- several tasks ----

	private static async Task Combinators()
	{
		Section("WhenAll and WhenAny");

		int[] results = await Task.WhenAll(ValueAfter(30, 1), ValueAfter(10, 2), ValueAfter(20, 3));
		Console.WriteLine("WhenAll: " + string.Join(" ", results));

		var list = new List<Task<int>>();
		for (int i = 0; i < 100; ++i) list.Add(ValueAfter(i % 7, i));
		int sum = 0;
		foreach (int value in await Task.WhenAll(list)) sum += value;
		Console.WriteLine("WhenAll of a list: " + sum);
		Console.WriteLine("WhenAll of nothing: " + Task.WhenAll().IsCompleted + " " + (await Task.WhenAll(new Task<int>[0])).Length);

		Task failed = Task.WhenAll(FailAfter(250, "second"), Task.Delay(5), FailAfter(5, "first"));
		try
		{
			await failed;
		}
		catch (InvalidOperationException exception)
		{
			// the one that failed first; with results (Task<int>) it would be the first in the order of the tasks
			Console.WriteLine("WhenAll that fails: await throws '" + exception.Message + "', the task has " + failed.Exception!.InnerExceptions.Count + " exceptions, status " + failed.Status);
		}

		async Task<int> FailLater(int milliseconds, string message)
		{
			await Task.Delay(milliseconds);
			throw new InvalidOperationException(message);
		}
		try
		{
			await Task.WhenAll(FailLater(40, "first of the tasks"), ValueAfter(1, 1), FailLater(1, "first in time"));
		}
		catch (InvalidOperationException exception)
		{
			Console.WriteLine("WhenAll with results that fails: await throws '" + exception.Message + "'");
		}

		Task canceledAll = Task.WhenAll(Task.Delay(5), Task.FromCanceled(new CancellationToken(true)));
		try
		{
			await canceledAll;
		}
		catch (OperationCanceledException exception)
		{
			Console.WriteLine("WhenAll with a cancelled task: " + exception.GetType().Name + ", status " + canceledAll.Status);
		}

		Task<int> slow = ValueAfter(800, 1);
		Task<int> fast = ValueAfter(10, 2);
		Task<int> first = await Task.WhenAny(slow, fast);
		Console.WriteLine("WhenAny: the fast one = " + (first == fast) + ", result " + await first + ", the slow one still runs = " + !slow.IsCompleted);

		Task<Task> any = Task.WhenAny(FailAfter(5, "any"), Task.Delay(800));
		Task ended = await any;
		Console.WriteLine("WhenAny with a task that fails: " + any.Status + ", the task " + ended.Status);

		Task done = Task.CompletedTask;
		Console.WriteLine("WhenAny with a completed task: " + ((await Task.WhenAny(Task.Delay(800), done)) == done));

		// giving up after a time
		Task<int> work = ValueAfter(800, 9);
		Task winner = await Task.WhenAny(work, Task.Delay(20));
		Console.WriteLine("time limit with WhenAny: the work won = " + (winner == work));
		try
		{
			await work.WaitAsync(TimeSpan.FromMilliseconds(20));
		}
		catch (TimeoutException)
		{
			Console.WriteLine("WaitAsync: TimeoutException, the work still runs = " + !work.IsCompleted);
		}
		Console.WriteLine("WaitAsync in time: " + await ValueAfter(5, 8).WaitAsync(TimeSpan.FromSeconds(30)));
		await slow;
		await work;
	}

	// ---- cancellation ----

	private static async Task<int> CountUntilCanceled(CancellationToken token)
	{
		int count = 0;
		while (true)
		{
			token.ThrowIfCancellationRequested();
			await Task.Delay(1);
			++count;
		}
	}

	private static async Task Cancellation()
	{
		Section("cancellation");

		var source = new CancellationTokenSource();
		Task<int> counting = CountUntilCanceled(source.Token);
		await Task.Delay(30);
		source.Cancel();
		try
		{
			await counting;
		}
		catch (OperationCanceledException exception)
		{
			Console.WriteLine("a method that gives up: " + exception.GetType().Name + ", its token = " + (exception.CancellationToken == source.Token) + ", status " + counting.Status);
		}
		try
		{
			counting.Wait();
		}
		catch (AggregateException exception)
		{
			Console.WriteLine("Wait: " + exception.InnerException!.GetType().Name);
		}

		// a delay that is cancelled
		var delaySource = new CancellationTokenSource();
		Task delay = Task.Delay(30000, delaySource.Token);
		delaySource.Cancel();
		try
		{
			await delay;
		}
		catch (OperationCanceledException exception)
		{
			Console.WriteLine("Delay: " + exception.GetType().Name + ", its token = " + (exception.CancellationToken == delaySource.Token) + ", status " + delay.Status);
		}
		Console.WriteLine("Delay with a cancelled token: " + Task.Delay(10, new CancellationToken(true)).Status);

		// cancelled after a time
		var watch = Stopwatch.StartNew();
		var timed = new CancellationTokenSource();
		timed.CancelAfter(60);
		try
		{
			await Task.Delay(30000, timed.Token);
		}
		catch (OperationCanceledException)
		{
			Console.WriteLine("CancelAfter: " + (watch.ElapsedMilliseconds >= 35 && watch.ElapsedMilliseconds < 20000) + ", requested = " + timed.IsCancellationRequested);
		}

		using (var fromStart = new CancellationTokenSource(TimeSpan.FromMilliseconds(20)))
		{
			var called = new TaskCompletionSource<string>();
			fromStart.Token.Register(() => called.TrySetResult("callback"));
			Console.WriteLine("a source with a time: " + await called.Task);
		}

		var never = new CancellationTokenSource();
		never.CancelAfter(20);
		never.CancelAfter(Timeout.Infinite);
		await Task.Delay(60);
		Console.WriteLine("CancelAfter taken back: requested = " + never.IsCancellationRequested);

		// a wait that is cancelled, not the task
		Task<int> work = ValueAfter(300, 3);
		var waitSource = new CancellationTokenSource();
		Task<int> wait = work.WaitAsync(waitSource.Token);
		waitSource.Cancel();
		try
		{
			await wait;
		}
		catch (OperationCanceledException)
		{
			Console.WriteLine("WaitAsync: the wait is " + wait.Status + ", the work goes on: " + await work);
		}

		var linked = CancellationTokenSource.CreateLinkedTokenSource(source.Token, never.Token);
		Console.WriteLine("linked to a cancelled one: " + linked.IsCancellationRequested);
	}

	// ---- ValueTask ----

	private static async ValueTask<int> CachedOrLoadedAsync(Dictionary<int, int> cache, int key)
	{
		if (cache.TryGetValue(key, out int value)) return value;
		await Task.Delay(1);
		cache[key] = key * key;
		return key * key;
	}

	private static async ValueTask TouchAsync(int[] counter, bool wait)
	{
		if (wait) await Task.Yield();
		++counter[0];
	}

	private static async Task ValueTasks()
	{
		Section("ValueTask");
		var cache = new Dictionary<int, int>();

		ValueTask<int> loaded = CachedOrLoadedAsync(cache, 7);
		Console.WriteLine("first: completed = " + loaded.IsCompleted + ", " + await loaded);
		ValueTask<int> cached = CachedOrLoadedAsync(cache, 7);
		Console.WriteLine("second: completed = " + cached.IsCompletedSuccessfully + ", " + cached.Result);

		var counter = new int[1];
		await TouchAsync(counter, false);
		await TouchAsync(counter, true);
		ValueTask touch = TouchAsync(counter, false);
		Console.WriteLine("without a result: " + counter[0] + ", completed = " + touch.IsCompletedSuccessfully);

		Task<int> asTask = CachedOrLoadedAsync(cache, 8).AsTask();
		Console.WriteLine("AsTask: " + await asTask + " " + await asTask + ", of a completed one: " + new ValueTask<int>(5).AsTask().Result);
		Console.WriteLine("made of a result: " + await new ValueTask<string>("direct") + ", of a task: " + await new ValueTask<int>(ValueAfter(1, 6)) + ", default: " + default(ValueTask).IsCompleted);

		ValueTask<int> failed = ValueTask.FromException<int>(new FormatException("value"));
		try
		{
			await failed;
		}
		catch (FormatException exception)
		{
			Console.WriteLine("failed: " + exception.Message + ", " + failed.IsFaulted);
		}

		int sum = 0;
		for (int i = 0; i < 1000; ++i) sum += await CachedOrLoadedAsync(cache, i % 10).ConfigureAwait(false);
		Console.WriteLine("a thousand: " + sum);
	}

	// ---- async iterators ----

	private static async IAsyncEnumerable<int> SquaresAsync(int count, List<string> log, [EnumeratorCancellation] CancellationToken token = default)
	{
		log.Add("start");
		try
		{
			for (int i = 1; i <= count; ++i)
			{
				await Task.Delay(1, token);
				yield return i * i;
			}
		}
		finally
		{
			log.Add("finally");
		}
	}

	private static async IAsyncEnumerable<string> MixedAsync()
	{
		// some elements are there at once, some have to be waited for
		yield return "a";
		yield return "b";
		await Task.Yield();
		yield return "c";
		await Task.CompletedTask;
		yield return "d";
	}

	private static async IAsyncEnumerable<int> FailingAsync()
	{
		yield return 1;
		await Task.Delay(1);
		throw new InvalidOperationException("in the iterator");
	}

	private static async Task Iterators()
	{
		Section("async iterators");
		var log = new List<string>();

		int sum = 0;
		await foreach (int square in SquaresAsync(5, log)) sum += square;
		Console.WriteLine("await foreach: " + sum + " (" + string.Join(", ", log) + ")");

		// nothing runs before the first MoveNextAsync
		log.Clear();
		IAsyncEnumerable<int> lazy = SquaresAsync(3, log);
		Console.WriteLine("before the loop: " + log.Count);
		await foreach (int square in lazy)
		{
			if (square > 3) break;
		}
		Console.WriteLine("left early: " + string.Join(", ", log));

		var text = "";
		await foreach (string item in MixedAsync()) text += item;
		Console.WriteLine("mixed: " + text);

		log.Clear();
		var source = new CancellationTokenSource();
		int seen = 0;
		try
		{
			await foreach (int square in SquaresAsync(1000, log).WithCancellation(source.Token))
			{
				if (++seen == 4) source.Cancel();
			}
		}
		catch (OperationCanceledException exception)
		{
			Console.WriteLine("cancelled after " + seen + ": " + exception.GetType().Name + " (" + string.Join(", ", log) + ")");
		}

		try
		{
			await foreach (int value in FailingAsync()) Console.WriteLine("element " + value);
		}
		catch (InvalidOperationException exception)
		{
			Console.WriteLine("thrown " + exception.Message);
		}

		// by hand
		IAsyncEnumerator<string> enumerator = MixedAsync().GetAsyncEnumerator();
		ValueTask<bool> move = enumerator.MoveNextAsync();
		Console.WriteLine("by hand: the first element is there at once = " + move.IsCompleted + ", " + await move + " " + enumerator.Current);
		await enumerator.DisposeAsync();

		log.Clear();
		await using (var outer = new Resource("outer", log))
		await using (var inner = new Resource("inner", log))
		{
			log.Add("work");
		}
		Console.WriteLine("await using: " + string.Join(", ", log));
	}

	// ---- many at once ----

	private static async Task<int> DepthAsync(int depth)
	{
		if (depth == 0)
		{
			await Task.Yield();
			return 0;
		}
		return 1 + await DepthAsync(depth - 1);
	}

	private static async Task Concurrency()
	{
		Section("many at once");

		// a lock for async code
		var semaphore = new SemaphoreSlim(1, 1);
		int shared = 0;
		int inside = 0;
		int most = 0;
		async Task Worker()
		{
			for (int i = 0; i < 50; ++i)
			{
				await semaphore.WaitAsync();
				try
				{
					int now = Interlocked.Increment(ref inside);
					if (now > most) most = now;
					int value = shared;
					await Task.Yield();
					shared = value + 1;
					Interlocked.Decrement(ref inside);
				}
				finally
				{
					semaphore.Release();
				}
			}
		}
		var workers = new Task[8];
		for (int i = 0; i < workers.Length; ++i) workers[i] = Task.Run(Worker);
		await Task.WhenAll(workers);
		Console.WriteLine("SemaphoreSlim.WaitAsync: " + shared + ", at most " + most + " inside, count " + semaphore.CurrentCount);

		Console.WriteLine("WaitAsync with a time: " + await semaphore.WaitAsync(20) + " " + await semaphore.WaitAsync(20) + " " + await semaphore.WaitAsync(0));
		var waitSource = new CancellationTokenSource();
		Task waitCanceled = semaphore.WaitAsync(waitSource.Token);
		waitSource.Cancel();
		try
		{
			await waitCanceled;
		}
		catch (OperationCanceledException)
		{
			Console.WriteLine("WaitAsync cancelled: " + waitCanceled.Status);
		}
		Task<bool> waitInLine = semaphore.WaitAsync(30000);
		semaphore.Release();
		Console.WriteLine("WaitAsync let in by Release: " + await waitInLine + ", count " + semaphore.CurrentCount);

		// producers and a consumer
		var items = new Queue<int>();
		var available = new SemaphoreSlim(0);
		async Task Produce(int first)
		{
			for (int i = 0; i < 100; ++i)
			{
				if (i % 10 == 0) await Task.Yield();
				lock (items) items.Enqueue(first + i);
				available.Release();
			}
		}
		async Task<long> Consume(int count)
		{
			long total = 0;
			for (int i = 0; i < count; ++i)
			{
				await available.WaitAsync();
				lock (items) total += items.Dequeue();
			}
			return total;
		}
		Task<long> consumer = Consume(400);
		await Task.WhenAll(Task.Run(() => Produce(0)), Task.Run(() => Produce(1000)), Task.Run(() => Produce(2000)), Task.Run(() => Produce(3000)));
		Console.WriteLine("producers and a consumer: " + await consumer);

		// many tasks
		var tasks = new Task<int>[2000];
		for (int i = 0; i < tasks.Length; ++i)
		{
			int id = i;
			tasks[i] = Task.Run(async () =>
			{
				if (id % 3 == 0) await Task.Delay(id % 5);
				else await Task.Yield();
				return id;
			});
		}
		long sum = 0;
		foreach (int value in await Task.WhenAll(tasks)) sum += value;
		Console.WriteLine("2000 tasks: " + sum);

		// awaits that never wait, and ones that always do
		long quick = 0;
		for (int i = 0; i < 200000; ++i)
		{
			quick += await Task.FromResult(i);
			await Task.CompletedTask;
		}
		int yields = 0;
		for (int i = 0; i < 20000; ++i)
		{
			await Task.Yield();
			++yields;
		}
		Console.WriteLine("awaits in a loop: " + quick + ", " + yields);

		// methods that wait for each other: the innermost one completes all of them.
		// PortableGC shadow frames make each level heavier; MSVC's 1MB default stack overflows at 400.
		int depthResult = -1;
		var depthThread = new Thread(() =>
		{
			depthResult = DepthAsync(400).GetAwaiter().GetResult();
		}, 8 * 1024 * 1024);
		depthThread.Start();
		depthThread.Join();
		Console.WriteLine("depth: " + depthResult);

		// a long chain of tasks that complete each other
		var first = new TaskCompletionSource<int>();
		Task<int> chain = first.Task;
		for (int i = 0; i < 5000; ++i)
		{
			Task<int> previous = chain;
			chain = Next(previous);
		}
		static async Task<int> Next(Task<int> previous) => await previous + 1;
		first.SetResult(0);
		Console.WriteLine("chain: " + await chain);
	}

	// ---- synchronization contexts ----

	private static async void FireAndForget(List<string> log, bool fail)
	{
		await Task.Delay(5);
		log.Add(fail ? "failing" : "fired");
		if (fail) throw new InvalidOperationException("from async void");
	}

	private static void Contexts()
	{
		Section("synchronization context");
		Console.WriteLine("without one: " + (SynchronizationContext.Current == null));

		var context = new PumpContext();
		var log = new List<string>();
		int main = Environment.CurrentManagedThreadId;

		context.Run(async () =>
		{
			log.Add("has the context = " + (SynchronizationContext.Current == context));

			await Task.Delay(10);
			log.Add("after Delay: back on the thread = " + (Environment.CurrentManagedThreadId == main) + ", context = " + (SynchronizationContext.Current == context));

			await Task.Yield();
			log.Add("after Yield: back on the thread = " + (Environment.CurrentManagedThreadId == main));

			int value = await Task.Run(() => Environment.CurrentManagedThreadId);
			log.Add("Task.Run ran elsewhere = " + (value != main) + ", back = " + (Environment.CurrentManagedThreadId == main));

			await new ValueTask<int>(ValueAfter(5, 1));
			log.Add("after a ValueTask: back = " + (Environment.CurrentManagedThreadId == main));

			await foreach (string item in MixedAsync())
			{
				if (Environment.CurrentManagedThreadId != main) log.Add("iterator: not back");
			}

			await Task.Delay(10).ConfigureAwait(false);
			log.Add("ConfigureAwait(false): elsewhere = " + (Environment.CurrentManagedThreadId != main) + ", no context = " + (SynchronizationContext.Current == null));
		});
		foreach (string line in log) Console.WriteLine(line);
		Console.WriteLine("posted = " + (context.Posts >= 5) + ", restored = " + (SynchronizationContext.Current == null));

		// async void: the context is told when such a method starts and ends, and gets its exception
		log.Clear();
		context = new PumpContext();
		context.Run(() =>
		{
			FireAndForget(log, false);
			FireAndForget(log, true);
			return Task.CompletedTask;
		});
		log.Sort(StringComparer.Ordinal);
		Console.WriteLine("async void: " + string.Join(", ", log) + "; started " + context.Started + ", completed " + context.Completed + "; " + string.Join(", ", context.Errors));

		// Send and Post of the base class
		var plain = new SynchronizationContext();
		string sent = "";
		plain.Send(state => sent = "sent " + state, 1);
		var posted = new TaskCompletionSource<string>();
		plain.Post(state => posted.SetResult("posted " + state), 2);
		Console.WriteLine("base class: " + sent + ", " + posted.Task.GetAwaiter().GetResult());
	}

	private static async Task<int> Main()
	{
		await Basics();
		await Exceptions();
		await CompletionSources();
		await Time();
		await Combinators();
		await Cancellation();
		await ValueTasks();
		await Iterators();
		await Concurrency();

		// on a thread that stays the same: after the awaits above this is a thread of the pool
		var thread = new Thread(Contexts);
		thread.Start();
		thread.Join();

		Section("the end");
		Console.WriteLine("Main is async and returns the exit code");
		return 3;
	}
}
