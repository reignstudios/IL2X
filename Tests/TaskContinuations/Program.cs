using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

// ContinueWith with options, a token and a scheduler, and the scheduler of a SynchronizationContext.
internal static class Program
{
	// a context whose callbacks run on the thread that calls RunUntil, like the loop of a user interface
	private sealed class LoopContext : SynchronizationContext
	{
		private readonly Queue<(SendOrPostCallback, object?)> _queue = new Queue<(SendOrPostCallback, object?)>();

		public int Posted;

		public override void Post(SendOrPostCallback d, object? state)
		{
			lock (_queue)
			{
				++Posted;
				_queue.Enqueue((d, state));
				Monitor.Pulse(_queue);
			}
		}

		public void RunUntil(Task task)
		{
			while (!task.IsCompleted)
			{
				(SendOrPostCallback, object?) item;
				lock (_queue)
				{
					if (_queue.Count == 0)
					{
						Monitor.Wait(_queue, 20);
						continue;
					}
					item = _queue.Dequeue();
				}
				item.Item1(item.Item2);
			}
		}
	}

	private static void Main()
	{
		Options();
		Synchronous();
		Tokens();
		States();
		Schedulers();
		Arguments();
	}

	private static string End(Task task)
	{
		try
		{
			task.Wait();
		}
		catch (AggregateException e)
		{
			return task.Status + " (" + e.InnerException!.GetType().Name + ")";
		}
		return task.Status.ToString();
	}

	private static void Options()
	{
		Console.WriteLine("-- options --");
		Task done = Task.CompletedTask;
		Task failed = Task.FromException(new InvalidOperationException("failed"));
		Task canceled = Task.FromCanceled(new CancellationToken(true));

		var all = new (string, TaskContinuationOptions)[]
		{
			("None", TaskContinuationOptions.None),
			("OnlyOnRanToCompletion", TaskContinuationOptions.OnlyOnRanToCompletion),
			("OnlyOnFaulted", TaskContinuationOptions.OnlyOnFaulted),
			("OnlyOnCanceled", TaskContinuationOptions.OnlyOnCanceled),
			("NotOnRanToCompletion", TaskContinuationOptions.NotOnRanToCompletion),
			("NotOnFaulted", TaskContinuationOptions.NotOnFaulted),
			("NotOnCanceled", TaskContinuationOptions.NotOnCanceled)
		};
		foreach ((string name, TaskContinuationOptions options) in all)
		{
			int ran = 0;
			Task a = done.ContinueWith(_ => { Interlocked.Increment(ref ran); }, options);
			Task b = failed.ContinueWith(_ => { Interlocked.Add(ref ran, 10); }, options);
			Task c = canceled.ContinueWith(_ => { Interlocked.Add(ref ran, 100); }, options);
			Console.WriteLine(name + ": " + End(a) + ", " + End(b) + ", " + End(c) + ", ran " + ran);
		}

		// of a task that completes later, with a result
		var source = new TaskCompletionSource<int>();
		Task<string> onSuccess = source.Task.ContinueWith(task => "result " + task.Result, TaskContinuationOptions.OnlyOnRanToCompletion);
		Task<string> onFailure = source.Task.ContinueWith(task => "failure " + task.Exception!.InnerException!.Message, TaskContinuationOptions.OnlyOnFaulted);
		Console.WriteLine("before: " + onSuccess.Status + ", " + onFailure.Status);
		source.SetResult(42);
		Console.WriteLine("after: " + onSuccess.Result + ", " + End(onFailure));

		var failing = new TaskCompletionSource<int>();
		onSuccess = failing.Task.ContinueWith(task => "result " + task.Result, TaskContinuationOptions.OnlyOnRanToCompletion);
		onFailure = failing.Task.ContinueWith(task => "failure " + task.Exception!.InnerException!.Message, TaskContinuationOptions.OnlyOnFaulted);
		failing.SetException(new ArgumentException("no result"));
		Console.WriteLine("after: " + End(onSuccess) + ", " + onFailure.Result);

		// a continuation of a continuation that was cancelled by its options
		Task<int> skipped = Task.CompletedTask.ContinueWith(_ => 1, TaskContinuationOptions.OnlyOnFaulted);
		Task<string> next = skipped.ContinueWith(task => "the one before was " + task.Status);
		Console.WriteLine(next.Result);
		Console.WriteLine("creation options: " + skipped.CreationOptions);
	}

	private static void Synchronous()
	{
		Console.WriteLine("-- ExecuteSynchronously --");
		int main = Environment.CurrentManagedThreadId;

		// runs on the thread that completes the task
		var source = new TaskCompletionSource<int>();
		int ranOn = 0;
		Task continuation = source.Task.ContinueWith(_ => { ranOn = Environment.CurrentManagedThreadId; }, TaskContinuationOptions.ExecuteSynchronously);
		source.SetResult(1);
		Console.WriteLine("completed by this thread: " + (ranOn == main) + ", " + continuation.Status);

		// and on the calling thread when the task has completed already
		ranOn = 0;
		continuation = Task.CompletedTask.ContinueWith(_ => { ranOn = Environment.CurrentManagedThreadId; }, TaskContinuationOptions.ExecuteSynchronously);
		Console.WriteLine("of a completed task: " + (ranOn == main) + ", " + continuation.Status);

		// without the option another thread runs it
		ranOn = 0;
		continuation = Task.CompletedTask.ContinueWith(_ => { ranOn = Environment.CurrentManagedThreadId; });
		continuation.Wait();
		Console.WriteLine("without: " + (ranOn != main && ranOn != 0));

		// completed by another thread
		source = new TaskCompletionSource<int>();
		int completedOn = 0;
		Task<bool> same = source.Task.ContinueWith(_ => Environment.CurrentManagedThreadId == completedOn, TaskContinuationOptions.ExecuteSynchronously);
		var thread = new Thread(() =>
		{
			completedOn = Environment.CurrentManagedThreadId;
			source.SetResult(2);
		});
		thread.Start();
		thread.Join();
		Console.WriteLine("completed by a thread: " + same.Result);

		// an exception of the continuation is its own
		Task<int> throwing = Task.CompletedTask.ContinueWith<int>(_ => throw new FormatException("thrown"), TaskContinuationOptions.ExecuteSynchronously);
		Console.WriteLine("throwing: " + throwing.Status + ", " + throwing.Exception!.InnerException!.Message);
	}

	private static void Tokens()
	{
		Console.WriteLine("-- tokens --");

		// cancelled as soon as the token is, also before the task has completed
		var source = new TaskCompletionSource<int>();
		var cancellation = new CancellationTokenSource();
		bool ran = false;
		Task continuation = source.Task.ContinueWith(_ => { ran = true; }, cancellation.Token);
		Console.WriteLine("before: " + continuation.Status);
		cancellation.Cancel();
		Console.WriteLine("cancelled: " + continuation.Status);
		source.SetResult(1);
		Console.WriteLine("completed: " + End(continuation) + ", ran " + ran);

		// with LazyCancellation only when the task has completed
		source = new TaskCompletionSource<int>();
		cancellation = new CancellationTokenSource();
		continuation = source.Task.ContinueWith(_ => { ran = true; }, cancellation.Token, TaskContinuationOptions.LazyCancellation, TaskScheduler.Default);
		cancellation.Cancel();
		Console.WriteLine("lazy, cancelled: " + continuation.Status);
		source.SetResult(1);
		Console.WriteLine("lazy, completed: " + End(continuation) + ", ran " + ran);

		// a token that is cancelled already
		continuation = Task.CompletedTask.ContinueWith(_ => { ran = true; }, new CancellationToken(true));
		Console.WriteLine("cancelled token: " + continuation.Status + ", ran " + ran);

		// a token that is not cancelled
		cancellation = new CancellationTokenSource();
		Task<int> result = Task.FromResult(20).ContinueWith(task => task.Result + 1, cancellation.Token);
		Console.WriteLine("not cancelled: " + result.Result);
		cancellation.Cancel();
		Console.WriteLine("cancelled afterwards: " + result.Status);
	}

	private static void States()
	{
		Console.WriteLine("-- state --");
		Task action = Task.CompletedTask.ContinueWith((task, state) => Console.WriteLine("action with " + state + " after " + task.Status), "a state");
		action.Wait();
		Console.WriteLine("AsyncState: " + action.AsyncState);

		Task<string> function = Task.CompletedTask.ContinueWith((task, state) => "function with " + state, (object)12);
		Console.WriteLine(function.Result + ", AsyncState: " + function.AsyncState);

		Task<int> number = Task.FromResult(5);
		Task withResult = number.ContinueWith((task, state) => Console.WriteLine("action with " + state + " and " + task.Result), "b",
			CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
		Console.WriteLine(withResult.Status);

		Task<int> sum = number.ContinueWith((task, state) => task.Result + (int)state!, 7, TaskContinuationOptions.OnlyOnRanToCompletion);
		Console.WriteLine("sum: " + sum.Result);
		Task<int> never = number.ContinueWith((task, state) => task.Result + (int)state!, 7, TaskContinuationOptions.NotOnRanToCompletion);
		Console.WriteLine("never: " + End(never));
	}

	private static void Schedulers()
	{
		Console.WriteLine("-- schedulers --");
		int main = Environment.CurrentManagedThreadId;

		try
		{
			TaskScheduler.FromCurrentSynchronizationContext();
			Console.WriteLine("no exception");
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("no context: InvalidOperationException");
		}

		var context = new LoopContext();
		SynchronizationContext.SetSynchronizationContext(context);
		TaskScheduler scheduler = TaskScheduler.FromCurrentSynchronizationContext();
		Console.WriteLine("concurrency: " + scheduler.MaximumConcurrencyLevel + ", default: " + (TaskScheduler.Default.MaximumConcurrencyLevel > 1)
			+ ", other id: " + (scheduler.Id != TaskScheduler.Default.Id));

		// the task completes on a thread of the pool, its continuation runs in the loop of this thread
		Task<int> work = Task.Run(() => Environment.CurrentManagedThreadId);
		Task<string> continuation = work.ContinueWith(
			task => "work on this thread: " + (task.Result == main) + ", continuation on this thread: " + (Environment.CurrentManagedThreadId == main), scheduler);
		context.RunUntil(continuation);
		Console.WriteLine(continuation.Result);
		Console.WriteLine("posted: " + context.Posted);

		// ExecuteSynchronously: in the context right away, from another thread through the loop
		Task<bool> inline = Task.CompletedTask.ContinueWith(_ => Environment.CurrentManagedThreadId == main,
			CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, scheduler);
		Console.WriteLine("inline: " + inline.Status + ", posted: " + context.Posted);

		var source = new TaskCompletionSource<int>();
		Task<bool> posted = source.Task.ContinueWith(_ => Environment.CurrentManagedThreadId == main,
			CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, scheduler);
		var thread = new Thread(() => source.SetResult(1));
		thread.Start();
		context.RunUntil(posted);
		thread.Join();
		Console.WriteLine("from a thread: " + posted.Result + ", posted: " + context.Posted);

		// a task that is started with the scheduler
		Task<bool> started = Task.Factory.StartNew(() => Environment.CurrentManagedThreadId == main, CancellationToken.None, TaskCreationOptions.None, scheduler);
		Console.WriteLine("started: " + started.Status);
		context.RunUntil(started);
		Console.WriteLine("started: " + started.Result + ", posted: " + context.Posted);

		// a continuation that its options cancel is not posted
		Task skipped = Task.CompletedTask.ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, scheduler);
		Console.WriteLine("skipped: " + skipped.Status + ", posted: " + context.Posted);

		SynchronizationContext.SetSynchronizationContext(null);
	}

	private static void Arguments()
	{
		Console.WriteLine("-- arguments --");
		Task task = Task.CompletedTask;
		Check("no action", () => task.ContinueWith((Action<Task>)null!));
		Check("no function", () => task.ContinueWith((Func<Task, int>)null!, TaskContinuationOptions.None));
		Check("no scheduler", () => task.ContinueWith(_ => { }, (TaskScheduler)null!));
		Check("nothing left", () => task.ContinueWith(_ => { },
			TaskContinuationOptions.NotOnRanToCompletion | TaskContinuationOptions.NotOnFaulted | TaskContinuationOptions.NotOnCanceled));
		Check("long and synchronous", () => task.ContinueWith(_ => { }, TaskContinuationOptions.LongRunning | TaskContinuationOptions.ExecuteSynchronously));
		Check("unknown option", () => task.ContinueWith(_ => { }, (TaskContinuationOptions)0x4000));
		Check("long running", () => task.ContinueWith(_ => { }, TaskContinuationOptions.LongRunning).Wait());
	}

	private static void Check(string label, Action action)
	{
		try
		{
			action();
			Console.WriteLine(label + ": no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine(label + ": " + e.GetType().Name);
		}
	}
}
