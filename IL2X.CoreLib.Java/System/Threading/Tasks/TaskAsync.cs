using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Threading.Tasks
{
	// What async methods need of a task: awaiting it, completing it from other code, and the tasks that stand
	// for a time, for other tasks or for a function that returns a task.
	public partial class Task
	{
		// ---- tasks that other code completes ----

		/// <summary>A task without work of its own: it waits for activation until one of the TrySet methods completes it.</summary>
		internal Task(TaskCreationOptions creationOptions) : this(TaskStatus.WaitingForActivation, null, default, creationOptions)
		{
		}

		/// <summary>Completes a task without work of its own. Returns false when it has been completed before.</summary>
		internal bool TrySetCompleted()
		{
			if (!TryBeginCompletion()) return false;
			Finish(TaskStatus.RanToCompletion, null);
			return true;
		}

		internal bool TrySetException(Exception exception)
		{
			if (!TryBeginCompletion()) return false;
			Finish(TaskStatus.Faulted, new[] { exception });
			return true;
		}

		internal bool TrySetExceptions(Exception[] exceptions)
		{
			if (!TryBeginCompletion()) return false;
			Finish(TaskStatus.Faulted, exceptions);
			return true;
		}

		/// <summary>Completes the task as cancelled through the token; awaiting it throws the exception (a TaskCanceledException without one).</summary>
		internal bool TrySetCanceled(CancellationToken token, OperationCanceledException? exception)
		{
			if (!TryBeginCompletion()) return false;
			_token = token;
			_cancellation = exception;
			Finish(TaskStatus.Canceled, null);
			return true;
		}

		/// <summary>How the task of an async method ends when the method throws: cancelled for an OperationCanceledException, failed otherwise.</summary>
		internal bool TrySetFromException(Exception exception)
		{
			if (exception is OperationCanceledException canceled) return TrySetCanceled(canceled.CancellationToken, canceled);
			return TrySetException(exception);
		}

		/// <summary>Ends this task the way the other one, which has completed without success, ended.</summary>
		internal bool TrySetFromUnsuccessful(Task completed)
		{
			if (completed.IsFaulted) return TrySetExceptions(completed._faults!);
			return TrySetCanceled(completed._token, completed._cancellation);
		}

		internal Exception[]? Faults => _faults;

		// ---- await ----

		/// <summary>What the C# compiler calls for <c>await task</c>.</summary>
		public TaskAwaiter GetAwaiter() => new TaskAwaiter(this);

		/// <summary>
		/// With false, the code after the await does not go back to the SynchronizationContext of the thread
		/// that awaits.
		/// </summary>
		public ConfiguredTaskAwaitable ConfigureAwait(bool continueOnCapturedContext) => new ConfiguredTaskAwaitable(this, continueOnCapturedContext);

		/// <summary>Has the continuation of an await called when the task completes.</summary>
		internal void OnAwaitCompleted(Action continuation, bool continueOnCapturedContext)
		{
			if (continuation == null) throw new ArgumentNullException("continuation");

			if (continueOnCapturedContext)
			{
				SynchronizationContext? context = SynchronizationContext.Current;
				if (context != null)
				{
					// posted to the context whenever the task completes, also when it already has
					AddCompletionAction(new ContextContinuation(context, continuation));
					return;
				}
			}

			// A task that completed since the awaiter looked: the continuation is not called from here, as the
			// method that awaits has not returned yet.
			if (!TryAddContinuation(continuation)) ThreadPool.Queue(continuation);
		}

		/// <summary>
		/// What GetResult of an awaiter does: waits when the task has not completed (it has when the compiler
		/// calls it for an await), and throws what the task threw, not wrapped in an AggregateException.
		/// </summary>
		internal void GetResultForAwait()
		{
			while (!IsCompleted) WaitForCompletion(Timeout.Infinite, CancellationToken.None);
			if (Volatile.Read(ref _status) != (int)TaskStatus.RanToCompletion) ThrowForAwait();
		}

		private void ThrowForAwait()
		{
			if (Volatile.Read(ref _status) == (int)TaskStatus.Faulted) throw _faults![0];

			OperationCanceledException? cancellation = _cancellation;
			if (cancellation != null) throw cancellation;
			throw new TaskCanceledException(this);
		}

		/// <summary>Awaiting the result lets other work run first: the rest of the method is queued to the thread pool (or posted to the SynchronizationContext).</summary>
		public static YieldAwaitable Yield() => default;

		// ---- time ----

		/// <summary>A task that completes after the given number of milliseconds; -1 for one that never does.</summary>
		public static Task Delay(int millisecondsDelay) => Delay(millisecondsDelay, default);

		public static Task Delay(TimeSpan delay) => Delay(delay, default);

		public static Task Delay(TimeSpan delay, CancellationToken cancellationToken)
		{
			long milliseconds = (long)delay.TotalMilliseconds;
			if (milliseconds < -1 || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException("delay");
			return Delay((int)milliseconds, cancellationToken);
		}

		/// <summary>Like <see cref="Delay(int)"/>; the task ends as cancelled when the token is cancelled first.</summary>
		public static Task Delay(int millisecondsDelay, CancellationToken cancellationToken)
		{
			if (millisecondsDelay < -1) throw new ArgumentOutOfRangeException("millisecondsDelay");
			if (cancellationToken.IsCancellationRequested) return FromCanceled(cancellationToken);
			if (millisecondsDelay == 0) return CompletedTask;

			var promise = new DelayPromise(cancellationToken);
			promise.Begin(millisecondsDelay);
			return promise;
		}

		private sealed class DelayPromise : Task<VoidTaskResult>
		{
			private static readonly Action<object?> s_canceled = Canceled;

			private readonly CancellationToken _cancellationToken;
			private readonly Entry _entry;
			private CancellationTokenRegistration _registration;

			internal DelayPromise(CancellationToken cancellationToken) : base(TaskCreationOptions.None, null)
			{
				_cancellationToken = cancellationToken;
				_entry = new Entry(this);
			}

			internal void Begin(int milliseconds)
			{
				if (milliseconds != Timeout.Infinite) TimerQueue.Schedule(_entry, milliseconds, 0);

				if (_cancellationToken.CanBeCanceled)
				{
					_registration = _cancellationToken.UnsafeRegister(s_canceled, this);

					// the time may have passed before the registration was stored
					if (IsCompleted) _registration.Dispose();
				}
			}

			private static void Canceled(object? state)
			{
				var promise = (DelayPromise)state!;
				if (promise.TrySetCanceled(promise._cancellationToken, null)) TimerQueue.Cancel(promise._entry);
			}

			private sealed class Entry : TimerQueueEntry
			{
				private readonly DelayPromise _promise;

				internal Entry(DelayPromise promise)
				{
					_promise = promise;
				}

				// On the thread of the timers, which runs no code that awaits: that is queued to the thread pool.
				internal override void Fire()
				{
					DelayPromise promise = _promise;
					if (promise.TrySetResult(default)) promise._registration.Dispose();
				}
			}
		}

		// ---- functions that return tasks ----

		/// <summary>
		/// Queues the function to the thread pool. The task that is returned stands for the task the function
		/// returns: it completes when that one does, the way that one does. What <c>Task.Run(async () => ...)</c> calls.
		/// </summary>
		public static Task Run(Func<Task?> function) => Run(function, default);

		public static Task Run(Func<Task?> function, CancellationToken cancellationToken)
		{
			if (function == null) throw new ArgumentNullException("function");
			if (cancellationToken.IsCancellationRequested) return FromCanceled(cancellationToken);

			var promise = new UnwrapPromise<VoidTaskResult>();
			promise.Follow(Run<Task?>(function, cancellationToken));
			return promise;
		}

		public static Task<TResult> Run<TResult>(Func<Task<TResult>?> function) => Run(function, default);

		public static Task<TResult> Run<TResult>(Func<Task<TResult>?> function, CancellationToken cancellationToken)
		{
			if (function == null) throw new ArgumentNullException("function");
			if (cancellationToken.IsCancellationRequested) return FromCanceled<TResult>(cancellationToken);

			var promise = new UnwrapPromise<TResult>();
			promise.Follow(Run<Task<TResult>?>(function, cancellationToken));
			return promise;
		}

		// ---- several tasks ----

		private static Task[] Copy(Task[] tasks)
		{
			if (tasks == null) throw new ArgumentNullException("tasks");

			var copy = new Task[tasks.Length];
			for (int i = 0; i != tasks.Length; ++i)
			{
				copy[i] = tasks[i] ?? throw new ArgumentException("The tasks argument included a null value.", "tasks");
			}
			return copy;
		}

		private static Task[] Copy(ReadOnlySpan<Task> tasks)
		{
			var copy = new Task[tasks.Length];
			for (int i = 0; i != tasks.Length; ++i)
			{
				copy[i] = tasks[i] ?? throw new ArgumentException("The tasks argument included a null value.", "tasks");
			}
			return copy;
		}

		private static Task<TResult>[] Copy<TResult>(ReadOnlySpan<Task<TResult>> tasks)
		{
			var copy = new Task<TResult>[tasks.Length];
			for (int i = 0; i != tasks.Length; ++i)
			{
				copy[i] = tasks[i] ?? throw new ArgumentException("The tasks argument included a null value.", "tasks");
			}
			return copy;
		}

		private static Task[] Copy(IEnumerable<Task> tasks)
		{
			if (tasks == null) throw new ArgumentNullException("tasks");

			var list = new List<Task>();
			foreach (Task task in tasks)
			{
				list.Add(task ?? throw new ArgumentException("The tasks argument included a null value.", "tasks"));
			}
			return list.ToArray();
		}

		/// <summary>
		/// A task that completes when all of the tasks have. It fails with the exceptions of all tasks that
		/// failed (awaiting it throws the first one), is cancelled when none failed and one was cancelled,
		/// and runs to completion otherwise.
		/// </summary>
		public static Task WhenAll(params Task[] tasks) => WhenAllCore(Copy(tasks));

		/// <summary>
		/// Like <see cref="WhenAll(Task[])"/>. The form a call with the tasks written out is compiled to since
		/// C# 13 (<c>Task.WhenAll(first, second)</c>), which needs no array for them.
		/// </summary>
		public static Task WhenAll(params ReadOnlySpan<Task> tasks) => WhenAllCore(Copy(tasks));

		public static Task WhenAll(IEnumerable<Task> tasks)
		{
			return WhenAllCore(tasks is Task[] array ? Copy(array) : Copy(tasks));
		}

		private static Task WhenAllCore(Task[] tasks)
		{
			if (tasks.Length == 0) return CompletedTask;

			var promise = new WhenAllPromise(tasks);
			for (int i = 0; i != tasks.Length; ++i) tasks[i].AddCompletionAction(promise);
			return promise;
		}

		/// <summary>Like <see cref="WhenAll(Task[])"/>; the result is the results of the tasks, in their order.</summary>
		public static Task<TResult[]> WhenAll<TResult>(params Task<TResult>[] tasks)
		{
			if (tasks == null) throw new ArgumentNullException("tasks");

			var copy = new Task<TResult>[tasks.Length];
			for (int i = 0; i != tasks.Length; ++i)
			{
				copy[i] = tasks[i] ?? throw new ArgumentException("The tasks argument included a null value.", "tasks");
			}
			return WhenAllCore(copy);
		}

		public static Task<TResult[]> WhenAll<TResult>(params ReadOnlySpan<Task<TResult>> tasks) => WhenAllCore(Copy(tasks));

		public static Task<TResult[]> WhenAll<TResult>(IEnumerable<Task<TResult>> tasks)
		{
			if (tasks == null) throw new ArgumentNullException("tasks");
			if (tasks is Task<TResult>[] array) return WhenAll(array);

			var list = new List<Task<TResult>>();
			foreach (Task<TResult> task in tasks)
			{
				list.Add(task ?? throw new ArgumentException("The tasks argument included a null value.", "tasks"));
			}
			return WhenAllCore(list.ToArray());
		}

		private static Task<TResult[]> WhenAllCore<TResult>(Task<TResult>[] tasks)
		{
			if (tasks.Length == 0) return FromResult(new TResult[0]);

			var promise = new WhenAllPromise<TResult>(tasks);
			for (int i = 0; i != tasks.Length; ++i) tasks[i].AddCompletionAction(promise);
			return promise;
		}

		/// <summary>How a task that stands for all of the tasks, which have completed, ends when not all of them succeeded. Returns false when they did.</summary>
		internal static bool TrySetFromAll(Task promise, Task[] tasks)
		{
			List<Exception>? exceptions = null;
			Task? canceled = null;
			for (int i = 0; i != tasks.Length; ++i)
			{
				Task task = tasks[i];
				if (task.IsFaulted)
				{
					exceptions ??= new List<Exception>();
					Exception[] faults = task._faults!;
					for (int j = 0; j != faults.Length; ++j) exceptions.Add(faults[j]);
				}
				else if (task.IsCanceled && canceled == null)
				{
					canceled = task;
				}
			}

			if (exceptions != null)
			{
				promise.TrySetExceptions(exceptions.ToArray());
				return true;
			}
			if (canceled != null)
			{
				promise.TrySetCanceled(canceled._token, canceled._cancellation);
				return true;
			}
			return false;
		}

		private sealed class WhenAllPromise : Task<VoidTaskResult>, ITaskCompletionAction
		{
			// The tasks that did not succeed, in the order in which they completed: like in .NET that is the
			// order of the exceptions of this task (the one with results has them in the order of the tasks).
			// Guarded by the lock of this object.
			private List<Task>? _unsuccessful;
			private int _remaining;

			internal WhenAllPromise(Task[] tasks) : base(TaskCreationOptions.None, null)
			{
				_remaining = tasks.Length;
			}

			public void Invoke(Task completedTask)
			{
				if (!completedTask.IsCompletedSuccessfully)
				{
					lock (this) (_unsuccessful ??= new List<Task>()).Add(completedTask);
				}
				if (Interlocked.Decrement(ref _remaining) != 0) return;

				List<Task>? unsuccessful;
				lock (this) unsuccessful = _unsuccessful;
				if (unsuccessful == null || !TrySetFromAll(this, unsuccessful.ToArray())) TrySetResult(default);
			}
		}

		/// <summary>
		/// A task that completes when one of the tasks has, however that one ended. Its result is that task.
		/// </summary>
		public static Task<Task> WhenAny(params Task[] tasks) => WhenAnyCore(Copy(tasks));

		/// <summary>Like <see cref="WhenAny(Task[])"/>; see <see cref="WhenAll(ReadOnlySpan{Task})"/>.</summary>
		public static Task<Task> WhenAny(params ReadOnlySpan<Task> tasks) => WhenAnyCore(Copy(tasks));

		public static Task<Task> WhenAny(Task task1, Task task2)
		{
			if (task1 == null) throw new ArgumentNullException("task1");
			if (task2 == null) throw new ArgumentNullException("task2");
			return WhenAnyCore(new[] { task1, task2 });
		}

		public static Task<Task> WhenAny(IEnumerable<Task> tasks)
		{
			return WhenAnyCore(tasks is Task[] array ? Copy(array) : Copy(tasks));
		}

		public static Task<Task<TResult>> WhenAny<TResult>(params Task<TResult>[] tasks)
		{
			if (tasks == null) throw new ArgumentNullException("tasks");

			var copy = new Task<TResult>[tasks.Length];
			for (int i = 0; i != tasks.Length; ++i)
			{
				copy[i] = tasks[i] ?? throw new ArgumentException("The tasks argument included a null value.", "tasks");
			}
			return WhenAnyCore(copy);
		}

		public static Task<Task<TResult>> WhenAny<TResult>(params ReadOnlySpan<Task<TResult>> tasks) => WhenAnyCore(Copy(tasks));

		public static Task<Task<TResult>> WhenAny<TResult>(Task<TResult> task1, Task<TResult> task2)
		{
			if (task1 == null) throw new ArgumentNullException("task1");
			if (task2 == null) throw new ArgumentNullException("task2");
			return WhenAnyCore(new[] { task1, task2 });
		}

		public static Task<Task<TResult>> WhenAny<TResult>(IEnumerable<Task<TResult>> tasks)
		{
			if (tasks == null) throw new ArgumentNullException("tasks");
			if (tasks is Task<TResult>[] array) return WhenAny(array);

			var list = new List<Task<TResult>>();
			foreach (Task<TResult> task in tasks)
			{
				list.Add(task ?? throw new ArgumentException("The tasks argument included a null value.", "tasks"));
			}
			return WhenAnyCore(list.ToArray());
		}

		private static Task<TTask> WhenAnyCore<TTask>(TTask[] tasks) where TTask : Task
		{
			if (tasks.Length == 0) throw new ArgumentException("The tasks argument contains no tasks.", "tasks");

			// the first in the order of the array when several have completed already
			for (int i = 0; i != tasks.Length; ++i)
			{
				if (tasks[i].IsCompleted) return FromResult(tasks[i]);
			}

			var promise = new WhenAnyPromise<TTask>(tasks);
			for (int i = 0; i != tasks.Length; ++i)
			{
				tasks[i].AddCompletionAction(promise);
				if (promise.IsCompleted) break;
			}
			return promise;
		}

		// ---- a task that ends like another one, or gives up waiting for it ----

		/// <summary>
		/// A task that ends like this one, but as cancelled when the token is cancelled first. This task
		/// keeps running then.
		/// </summary>
		public Task WaitAsync(CancellationToken cancellationToken) => WaitAsync(Timeout.Infinite, cancellationToken);

		/// <summary>A task that ends like this one, but with a TimeoutException when the time is over first.</summary>
		public Task WaitAsync(TimeSpan timeout) => WaitAsync(SyncNative.ToMilliseconds(timeout, "timeout"), default);

		public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) => WaitAsync(SyncNative.ToMilliseconds(timeout, "timeout"), cancellationToken);

		private Task WaitAsync(int milliseconds, CancellationToken cancellationToken)
		{
			if (IsCompleted || (milliseconds == Timeout.Infinite && !cancellationToken.CanBeCanceled)) return this;
			if (cancellationToken.IsCancellationRequested) return FromCanceled(cancellationToken);
			if (milliseconds == 0) return FromException(new TimeoutException());

			var promise = new WaitAsyncPromise<VoidTaskResult>(this, cancellationToken);
			promise.Begin(milliseconds);
			return promise;
		}
	}

	public partial class Task<TResult>
	{
		/// <summary>What the C# compiler calls for <c>await task</c>.</summary>
		public new TaskAwaiter<TResult> GetAwaiter() => new TaskAwaiter<TResult>(this);

		public new ConfiguredTaskAwaitable<TResult> ConfigureAwait(bool continueOnCapturedContext) => new ConfiguredTaskAwaitable<TResult>(this, continueOnCapturedContext);

		/// <summary>See <see cref="Task.WaitAsync(CancellationToken)"/>.</summary>
		public new Task<TResult> WaitAsync(CancellationToken cancellationToken) => WaitAsync(Timeout.Infinite, cancellationToken);

		public new Task<TResult> WaitAsync(TimeSpan timeout) => WaitAsync(SyncNative.ToMilliseconds(timeout, "timeout"), default);

		public new Task<TResult> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) => WaitAsync(SyncNative.ToMilliseconds(timeout, "timeout"), cancellationToken);

		private Task<TResult> WaitAsync(int milliseconds, CancellationToken cancellationToken)
		{
			if (IsCompleted || (milliseconds == Timeout.Infinite && !cancellationToken.CanBeCanceled)) return this;
			if (cancellationToken.IsCancellationRequested) return FromCanceled<TResult>(cancellationToken);
			if (milliseconds == 0) return FromException<TResult>(new TimeoutException());

			var promise = new WaitAsyncPromise<TResult>(this, cancellationToken);
			promise.Begin(milliseconds);
			return promise;
		}
	}

	/// <summary>The task of WhenAll for tasks with results.</summary>
	internal sealed class WhenAllPromise<TResult> : Task<TResult[]>, ITaskCompletionAction
	{
		private Task<TResult>[]? _tasks;
		private int _remaining;

		internal WhenAllPromise(Task<TResult>[] tasks) : base(TaskCreationOptions.None, null)
		{
			_tasks = tasks;
			_remaining = tasks.Length;
		}

		public void Invoke(Task completedTask)
		{
			if (Interlocked.Decrement(ref _remaining) != 0) return;

			Task<TResult>[] tasks = _tasks!;
			_tasks = null;
			if (TrySetFromAll(this, tasks)) return;

			var results = new TResult[tasks.Length];
			for (int i = 0; i != tasks.Length; ++i) results[i] = tasks[i].ResultOnSuccess;
			TrySetResult(results);
		}
	}

	/// <summary>The task of WhenAny: its result is the first of the tasks that completes.</summary>
	internal sealed class WhenAnyPromise<TTask> : Task<TTask>, ITaskCompletionAction where TTask : Task
	{
		private TTask[]? _tasks;
		private int _decided;

		internal WhenAnyPromise(TTask[] tasks) : base(TaskCreationOptions.None, null)
		{
			_tasks = tasks;
		}

		public void Invoke(Task completedTask)
		{
			if (Interlocked.Exchange(ref _decided, 1) != 0) return;

			TTask[] tasks = _tasks!;
			_tasks = null;
			TrySetResult((TTask)completedTask);

			// the other tasks may live long: they do not have to keep this one
			for (int i = 0; i != tasks.Length; ++i)
			{
				if (!tasks[i].IsCompleted) tasks[i].RemoveContinuation(this);
			}
		}
	}

	/// <summary>
	/// A task that stands for the task another task has as its result: of Task.Run with a function that
	/// returns a task, and of Unwrap.
	/// </summary>
	internal sealed class UnwrapPromise<TResult> : Task<TResult>, ITaskCompletionAction
	{
		// the task whose result is the task this one stands for: one of the two; null once it has completed
		private Task<Task?>? _outer;
		private Task<Task<TResult>?>? _outerWithResult;

		internal UnwrapPromise() : base(TaskCreationOptions.None, null)
		{
		}

		internal void Follow(Task<Task?> outer)
		{
			_outer = outer;
			outer.AddCompletionAction(this);
		}

		internal void Follow(Task<Task<TResult>?> outer)
		{
			_outerWithResult = outer;
			outer.AddCompletionAction(this);
		}

		public void Invoke(Task completedTask)
		{
			Task<Task?>? outer = _outer;
			Task<Task<TResult>?>? outerWithResult = _outerWithResult;
			if (completedTask == outer || completedTask == outerWithResult)
			{
				_outer = null;
				_outerWithResult = null;
				if (!completedTask.IsCompletedSuccessfully)
				{
					TrySetFromUnsuccessful(completedTask);
					return;
				}

				Task? inner = outer != null ? outer.ResultOnSuccess : outerWithResult!.ResultOnSuccess;
				if (inner == null)
				{
					// like .NET: a function that returns no task was cancelled
					TrySetCanceled(default, null);
					return;
				}
				inner.AddCompletionAction(this);
				return;
			}

			// the inner task
			if (!completedTask.IsCompletedSuccessfully) TrySetFromUnsuccessful(completedTask);
			else if (completedTask is Task<TResult> withResult) TrySetResult(withResult.ResultOnSuccess);
			else TrySetResult(default!);
		}
	}

	/// <summary>The task of Task.WaitAsync: ends like another task, or earlier with a timeout or as cancelled.</summary>
	internal sealed class WaitAsyncPromise<TResult> : Task<TResult>, ITaskCompletionAction
	{
		private static readonly Action<object?> s_canceled = Canceled;

		private readonly Task _task;
		private readonly CancellationToken _cancellationToken;
		private Entry? _entry;
		private CancellationTokenRegistration _registration;

		internal WaitAsyncPromise(Task task, CancellationToken cancellationToken) : base(TaskCreationOptions.None, null)
		{
			_task = task;
			_cancellationToken = cancellationToken;
		}

		internal void Begin(int milliseconds)
		{
			if (milliseconds != Timeout.Infinite)
			{
				_entry = new Entry(this);
				TimerQueue.Schedule(_entry, milliseconds, 0);
			}
			if (_cancellationToken.CanBeCanceled) _registration = _cancellationToken.UnsafeRegister(s_canceled, this);
			_task.AddCompletionAction(this);

			// whatever ended the wait may have done so before everything was in place
			if (IsCompleted) Release();
		}

		private void Release()
		{
			Entry? entry = _entry;
			if (entry != null) TimerQueue.Cancel(entry);
			_registration.Dispose();
		}

		public void Invoke(Task completedTask)
		{
			bool set;
			if (!completedTask.IsCompletedSuccessfully) set = TrySetFromUnsuccessful(completedTask);
			else if (completedTask is Task<TResult> withResult) set = TrySetResult(withResult.ResultOnSuccess);
			else set = TrySetResult(default!);

			if (set) Release();
		}

		private static void Canceled(object? state)
		{
			var promise = (WaitAsyncPromise<TResult>)state!;
			if (promise.TrySetCanceled(promise._cancellationToken, null))
			{
				promise._task.RemoveContinuation(promise);
				Entry? entry = promise._entry;
				if (entry != null) TimerQueue.Cancel(entry);
			}
		}

		private sealed class Entry : TimerQueueEntry
		{
			private readonly WaitAsyncPromise<TResult> _promise;

			internal Entry(WaitAsyncPromise<TResult> promise)
			{
				_promise = promise;
			}

			internal override void Fire()
			{
				WaitAsyncPromise<TResult> promise = _promise;
				if (promise.TrySetException(new TimeoutException()))
				{
					promise._task.RemoveContinuation(promise);
					promise._registration.Dispose();
				}
			}
		}
	}

	/// <summary>Runs the code after an await when the awaited task completes.</summary>
	internal static class AwaitContinuation
	{
		/// <summary>
		/// How many completions may run inside each other on one thread: a task that completes runs the rest
		/// of the method that awaits it, which may complete the task of that method, and so on. Deeper
		/// than this, the rest is queued to the thread pool, so the stack does not grow without a limit.
		/// </summary>
		private const int MaxDepth = 24;

		/// <summary>What a thread that never runs code that awaits has as its depth: the threads of the runtime that complete tasks.</summary>
		internal const int NeverInline = int.MaxValue / 2;

		internal static readonly SendOrPostCallback InvokeAction = Invoke;
		internal static readonly Action<object?> InvokeActionObject = Invoke;

		private static void Invoke(object? state)
		{
			((Action)state!)();
		}

		internal static void Run(Action continuation, bool allowInlining)
		{
			if (allowInlining)
			{
				Thread thread = Thread.CurrentThread;
				if (thread.ContinuationDepth < MaxDepth)
				{
					++thread.ContinuationDepth;
					try
					{
						continuation();
					}
					catch (Exception exception)
					{
						// not the business of whoever completed the task: like in .NET it ends the program
						ThrowAsync(exception);
					}
					--thread.ContinuationDepth;
					return;
				}
			}
			ThreadPool.Queue(continuation);
		}

		/// <summary>Throws the exception on a thread of the pool, where nothing handles it.</summary>
		internal static void ThrowAsync(Exception exception)
		{
			ThreadPool.Queue(new Rethrow(exception));
		}

		private sealed class Rethrow : IThreadPoolWorkItem
		{
			private readonly Exception _exception;

			internal Rethrow(Exception exception)
			{
				_exception = exception;
			}

			public void Execute()
			{
				throw _exception;
			}
		}
	}

	/// <summary>The code after an await that goes back to the SynchronizationContext of the thread that awaited.</summary>
	internal sealed class ContextContinuation : ITaskCompletionAction
	{
		private readonly SynchronizationContext _context;
		private readonly Action _continuation;

		internal ContextContinuation(SynchronizationContext context, Action continuation)
		{
			_context = context;
			_continuation = continuation;
		}

		public void Invoke(Task completedTask)
		{
			_context.Post(AwaitContinuation.InvokeAction, _continuation);
		}
	}

	/// <summary>
	/// Hands out a task that other code completes: with a result, an exception or as cancelled.
	/// </summary>
	public class TaskCompletionSource<TResult>
	{
		private readonly Task<TResult> _task;

		public TaskCompletionSource()
		{
			_task = new Task<TResult>(TaskCreationOptions.None, null);
		}

		public TaskCompletionSource(TaskCreationOptions creationOptions)
		{
			_task = new Task<TResult>(creationOptions, null);
		}

		public TaskCompletionSource(object? state)
		{
			_task = new Task<TResult>(TaskCreationOptions.None, state);
		}

		public TaskCompletionSource(object? state, TaskCreationOptions creationOptions)
		{
			_task = new Task<TResult>(creationOptions, state);
		}

		public Task<TResult> Task => _task;

		/// <summary>Completes the task with the result. Returns false when the task has been completed before.</summary>
		public bool TrySetResult(TResult result) => _task.TrySetResult(result);

		public void SetResult(TResult result)
		{
			if (!TrySetResult(result)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		/// <summary>Completes the task as failed. Returns false when the task has been completed before.</summary>
		public bool TrySetException(Exception exception)
		{
			if (exception == null) throw new ArgumentNullException("exception");
			return _task.TrySetException(exception);
		}

		public bool TrySetException(IEnumerable<Exception> exceptions) => _task.TrySetExceptions(TaskCompletionSource.Copy(exceptions));

		public void SetException(Exception exception)
		{
			if (!TrySetException(exception)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		public void SetException(IEnumerable<Exception> exceptions)
		{
			if (!TrySetException(exceptions)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		/// <summary>Completes the task as cancelled. Returns false when the task has been completed before.</summary>
		public bool TrySetCanceled() => _task.TrySetCanceled(default, null);

		public bool TrySetCanceled(CancellationToken cancellationToken) => _task.TrySetCanceled(cancellationToken, null);

		public void SetCanceled() => SetCanceled(default);

		public void SetCanceled(CancellationToken cancellationToken)
		{
			if (!TrySetCanceled(cancellationToken)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}
	}

	/// <summary>Hands out a task without a result that other code completes.</summary>
	public class TaskCompletionSource
	{
		private readonly Task _task;

		public TaskCompletionSource()
		{
			_task = new Task(TaskCreationOptions.None);
		}

		public TaskCompletionSource(TaskCreationOptions creationOptions)
		{
			_task = new Task(creationOptions);
		}

		public TaskCompletionSource(object? state) : this(state, TaskCreationOptions.None)
		{
		}

		public TaskCompletionSource(object? state, TaskCreationOptions creationOptions)
		{
			_task = new Task(TaskStatus.WaitingForActivation, state, default, creationOptions);
		}

		public Task Task => _task;

		/// <summary>Completes the task. Returns false when the task has been completed before.</summary>
		public bool TrySetResult() => _task.TrySetCompleted();

		public void SetResult()
		{
			if (!TrySetResult()) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		public bool TrySetException(Exception exception)
		{
			if (exception == null) throw new ArgumentNullException("exception");
			return _task.TrySetException(exception);
		}

		public bool TrySetException(IEnumerable<Exception> exceptions) => _task.TrySetExceptions(Copy(exceptions));

		public void SetException(Exception exception)
		{
			if (!TrySetException(exception)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		public void SetException(IEnumerable<Exception> exceptions)
		{
			if (!TrySetException(exceptions)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		public bool TrySetCanceled() => _task.TrySetCanceled(default, null);

		public bool TrySetCanceled(CancellationToken cancellationToken) => _task.TrySetCanceled(cancellationToken, null);

		public void SetCanceled() => SetCanceled(default);

		public void SetCanceled(CancellationToken cancellationToken)
		{
			if (!TrySetCanceled(cancellationToken)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		internal static Exception[] Copy(IEnumerable<Exception> exceptions)
		{
			if (exceptions == null) throw new ArgumentNullException("exceptions");

			var list = new List<Exception>();
			foreach (Exception exception in exceptions)
			{
				list.Add(exception ?? throw new ArgumentException("The exceptions collection included at least one null element.", "exceptions"));
			}
			if (list.Count == 0) throw new ArgumentException("The exceptions collection was empty.", "exceptions");
			return list.ToArray();
		}
	}

	public static class TaskExtensions
	{
		/// <summary>A task that stands for the task this one has as its result.</summary>
		public static Task Unwrap(this Task<Task> task)
		{
			if (task == null) throw new ArgumentNullException("task");

			var promise = new UnwrapPromise<VoidTaskResult>();
			promise.Follow(task!);
			return promise;
		}

		public static Task<TResult> Unwrap<TResult>(this Task<Task<TResult>> task)
		{
			if (task == null) throw new ArgumentNullException("task");

			var promise = new UnwrapPromise<TResult>();
			promise.Follow(task!);
			return promise;
		}
	}
}
