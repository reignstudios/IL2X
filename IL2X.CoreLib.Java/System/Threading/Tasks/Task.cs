using System.Collections.Generic;

namespace System.Threading.Tasks
{
	/// <summary>Where a task is on its way from creation to completion.</summary>
	public enum TaskStatus
	{
		Created = 0,
		WaitingForActivation = 1,
		WaitingToRun = 2,
		Running = 3,
		WaitingForChildrenToComplete = 4,
		RanToCompletion = 5,
		Canceled = 6,
		Faulted = 7
	}

	/// <summary>
	/// How a task is created. Only <see cref="LongRunning"/> has an effect: the task gets a thread of its own
	/// instead of one of the thread pool. The other options are accepted and ignored.
	/// </summary>
	[Flags]
	public enum TaskCreationOptions
	{
		None = 0,
		PreferFairness = 1,
		LongRunning = 2,
		AttachedToParent = 4,
		DenyChildAttach = 8,
		HideScheduler = 16,
		RunContinuationsAsynchronously = 64
	}

	/// <summary>
	/// When and how a continuation of ContinueWith runs. The options that say after which ends of the task
	/// the continuation runs, ExecuteSynchronously, LazyCancellation and LongRunning have an effect; the
	/// others are accepted and ignored, like those of <see cref="TaskCreationOptions"/>.
	/// </summary>
	[Flags]
	public enum TaskContinuationOptions
	{
		None = 0,
		PreferFairness = 1,
		LongRunning = 2,
		AttachedToParent = 4,
		DenyChildAttach = 8,
		HideScheduler = 16,
		LazyCancellation = 32,
		RunContinuationsAsynchronously = 64,
		NotOnRanToCompletion = 0x10000,
		NotOnFaulted = 0x20000,
		NotOnCanceled = 0x40000,
		OnlyOnRanToCompletion = NotOnFaulted | NotOnCanceled,
		OnlyOnFaulted = NotOnRanToCompletion | NotOnCanceled,
		OnlyOnCanceled = NotOnRanToCompletion | NotOnFaulted,
		ExecuteSynchronously = 0x80000
	}

	/// <summary>The result of tasks that have none: the task of an async method that returns Task is a Task&lt;VoidTaskResult&gt;.</summary>
	internal struct VoidTaskResult
	{
	}

	/// <summary>Something a task tells when it completes, on the thread that completes it. Must be short and must not block.</summary>
	internal interface ITaskCompletionAction
	{
		void Invoke(Task completedTask);
	}

	/// <summary>A task was cancelled: what waiting for a cancelled task throws, inside an AggregateException.</summary>
	public class TaskCanceledException : OperationCanceledException
	{
		private readonly Task? _task;

		public TaskCanceledException() : base("A task was canceled.") { }
		public TaskCanceledException(string? message) : base(message) { }
		public TaskCanceledException(string? message, Exception? innerException) : base(message, innerException) { }
		public TaskCanceledException(string? message, Exception? innerException, CancellationToken token) : base(message, innerException, token) { }

		public TaskCanceledException(Task? task) : base("A task was canceled.", task != null ? task.Token : default)
		{
			_task = task;
		}

		public Task? Task => _task;
	}

	/// <summary>
	/// A piece of work that runs on a thread of the <see cref="ThreadPool"/>, or the promise of a result that
	/// other code delivers (an async method, a TaskCompletionSource, Task.Delay, ...). Other threads can wait
	/// for a task, and async methods can await it.
	///
	/// Deviations from .NET:
	/// - There are two task schedulers, the one of the thread pool (TaskScheduler.Default) and the one of a
	///   SynchronizationContext, and a program cannot write its own. A task runs on the thread pool, or on
	///   a thread of its own when it is created with TaskCreationOptions.LongRunning, unless it is started
	///   with the scheduler of a context. TaskScheduler.Current is always the default one, so a
	///   continuation that is given no scheduler runs on the pool also when it is added by a task of a
	///   context.
	/// - The code after an await runs on the thread that completes the awaited task, like in .NET, but only
	///   up to a fixed depth of such completions inside each other (.NET looks at the room on the stack
	///   instead); beyond that, and for tasks created with RunContinuationsAsynchronously, it is queued to
	///   the thread pool. With a SynchronizationContext it is posted to the context.
	/// - There is no ExecutionContext, so nothing flows with it (no AsyncLocal&lt;T&gt;).
	/// - A thread of the pool that waits for a task that has not started runs it itself. .NET does so only
	///   when the task is in the queue of the waiting thread; here it is what keeps tasks that wait for tasks
	///   from using up the threads of the pool, which does not grow (see ThreadPool).
	/// - Tasks have no children: AttachedToParent is ignored and the status is never
	///   WaitingForChildrenToComplete.
	/// - An exception of a task that nobody looks at is dropped silently (as in .NET since 4.5).
	/// - Task.CurrentId is not available.
	/// </summary>
	public partial class Task : IDisposable, IThreadPoolWorkItem
	{
		/// <summary>
		/// The result of a task that has run to its end, for code that has a task of a type it does not know
		/// (a handler of a web request that is called by its description); null for a task without a result.
		/// </summary>
		internal virtual object? ResultAsObject => null;

		// what _continuations holds once the task has completed and its continuations have been taken
		private static readonly object s_completedMark = new object();

		// also what an async method that returns Task and never waits returns, like in .NET
		internal static readonly Task<VoidTaskResult> s_completedTask = new Task<VoidTaskResult>(default(VoidTaskResult));
		private static readonly TaskFactory s_factory = new TaskFactory();
		private static int s_lastId;

		private Action? _action;
		private Action<object?>? _actionWithState;
		private object? _state;
		private readonly TaskCreationOptions _options;

		/// <summary>
		/// In the options of a task that is run by another scheduler than the one of the thread pool: a thread
		/// that waits for the task must not run it.
		/// </summary>
		internal const TaskCreationOptions OwnScheduler = (TaskCreationOptions)0x1000000;

		// the token the task was created with; for a task that was cancelled, the token it was cancelled through
		private CancellationToken _token;

		// a TaskStatus; changed with Interlocked until the task completes
		private int _status;

		// 1 once the task has completed, for the threads that wait for it; changed by the native runtime under its lock
		private int _done;

		// what the task threw, set before the status says so
		private Exception[]? _faults;
		private AggregateException? _exception;

		// the exception a cancelled task was cancelled with, which awaiting the task throws again; set before the status says so
		private OperationCanceledException? _cancellation;

		// What happens when the task completes: nothing (null), one continuation, several (a ContinuationList),
		// or s_completedMark. A continuation is an Action (the rest of an async method that awaits the task), an
		// ITaskCompletionAction, or a Task to start (ContinueWith).
		private object? _continuations;

		private int _id;

		// ---- construction ----

		public Task(Action action) : this(action, default, TaskCreationOptions.None)
		{
		}

		public Task(Action action, CancellationToken cancellationToken) : this(action, cancellationToken, TaskCreationOptions.None)
		{
		}

		public Task(Action action, TaskCreationOptions creationOptions) : this(action, default, creationOptions)
		{
		}

		public Task(Action action, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
		{
			if (action == null) throw new ArgumentNullException("action");
			_action = action;
			_token = cancellationToken;
			_options = creationOptions;
		}

		public Task(Action<object?> action, object? state) : this(action, state, default, TaskCreationOptions.None)
		{
		}

		public Task(Action<object?> action, object? state, CancellationToken cancellationToken) : this(action, state, cancellationToken, TaskCreationOptions.None)
		{
		}

		public Task(Action<object?> action, object? state, TaskCreationOptions creationOptions) : this(action, state, default, creationOptions)
		{
		}

		public Task(Action<object?> action, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
		{
			if (action == null) throw new ArgumentNullException("action");
			_actionWithState = action;
			_state = state;
			_token = cancellationToken;
			_options = creationOptions;
		}

		/// <summary>A task whose work is the <see cref="Invoke"/> of a subclass.</summary>
		internal Task(TaskStatus status, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
		{
			_status = (int)status;
			_state = state;
			_token = cancellationToken;
			_options = creationOptions;
		}

		/// <summary>A task that has completed already.</summary>
		internal Task(TaskStatus status, Exception[]? faults, CancellationToken cancellationToken)
		{
			_status = (int)status;
			_faults = faults;
			_token = cancellationToken;
			_done = 1;
			_continuations = s_completedMark;
		}

		// ---- state ----

		public TaskStatus Status => (TaskStatus)Volatile.Read(ref _status);

		/// <summary>The task has ended: it ran to its end, threw an exception or was cancelled.</summary>
		public bool IsCompleted => Volatile.Read(ref _status) >= (int)TaskStatus.RanToCompletion;

		public bool IsCompletedSuccessfully => Volatile.Read(ref _status) == (int)TaskStatus.RanToCompletion;

		/// <summary>The task ended with an exception; see <see cref="Exception"/>.</summary>
		public bool IsFaulted => Volatile.Read(ref _status) == (int)TaskStatus.Faulted;

		public bool IsCanceled => Volatile.Read(ref _status) == (int)TaskStatus.Canceled;

		/// <summary>What the task threw, wrapped in an AggregateException; null for tasks that did not fail.</summary>
		public AggregateException? Exception
		{
			get
			{
				if (!IsFaulted) return null;

				// two threads may each create one; they hold the same exceptions
				AggregateException? exception = _exception;
				if (exception == null)
				{
					exception = new AggregateException(_faults!);
					_exception = exception;
				}
				return exception;
			}
		}

		/// <summary>The state object the task was created with.</summary>
		public object? AsyncState => _state;

		public TaskCreationOptions CreationOptions => _options & ~OwnScheduler;

		/// <summary>A number that tells tasks apart, handed out when it is first asked for.</summary>
		public int Id
		{
			get
			{
				if (Volatile.Read(ref _id) == 0)
				{
					int id = Interlocked.Increment(ref s_lastId);
					if (id == 0) id = Interlocked.Increment(ref s_lastId);
					Interlocked.CompareExchange(ref _id, id, 0);
				}
				return _id;
			}
		}

		internal CancellationToken Token => _token;

		/// <summary>A task that has completed. Always the same one, like in .NET.</summary>
		public static Task CompletedTask => s_completedTask;

		public static TaskFactory Factory => s_factory;

		// ---- running ----

		/// <summary>The work of the task. Subclasses that produce a result or wrap other delegates override it.</summary>
		internal virtual void Invoke()
		{
			if (_action != null) _action();
			else _actionWithState!(_state);
		}

		/// <summary>Drops what the task does not need once it has run, which may keep a lot of memory alive.</summary>
		internal virtual void ReleaseWork()
		{
			_action = null;
			_actionWithState = null;
		}

		/// <summary>Queues the task to the thread pool. A task can only be started once.</summary>
		public void Start()
		{
			int status = Interlocked.CompareExchange(ref _status, (int)TaskStatus.WaitingToRun, (int)TaskStatus.Created);
			if (status != (int)TaskStatus.Created)
			{
				if (status >= (int)TaskStatus.RanToCompletion) throw new InvalidOperationException("Start may not be called on a task that has completed.");
				if (status == (int)TaskStatus.WaitingForActivation) throw new InvalidOperationException("Start may not be called on a continuation task.");
				throw new InvalidOperationException("Start may not be called on a task that was already started.");
			}
			Schedule();
		}

		/// <summary>Runs the task on the calling thread.</summary>
		public void RunSynchronously()
		{
			int status = Interlocked.CompareExchange(ref _status, (int)TaskStatus.WaitingToRun, (int)TaskStatus.Created);
			if (status != (int)TaskStatus.Created)
			{
				if (status >= (int)TaskStatus.RanToCompletion) throw new InvalidOperationException("RunSynchronously may not be called on a task that has already completed.");
				if (status == (int)TaskStatus.WaitingForActivation) throw new InvalidOperationException("RunSynchronously may not be called on a continuation task.");
				throw new InvalidOperationException("RunSynchronously may not be called on a task that was already started.");
			}
			Execute();
		}

		/// <summary>Starts a new task: its status goes from Created or WaitingForActivation to WaitingToRun.</summary>
		internal void Activate()
		{
			Volatile.Write(ref _status, (int)TaskStatus.WaitingToRun);
			if (_token.IsCancellationRequested)
			{
				// cancelled before it could start
				if (Interlocked.CompareExchange(ref _status, (int)TaskStatus.Running, (int)TaskStatus.WaitingToRun) == (int)TaskStatus.WaitingToRun)
				{
					Finish(TaskStatus.Canceled, null);
				}
				return;
			}
			Schedule();
		}

		/// <summary>Like <see cref="Activate()"/>, for a task that the scheduler runs.</summary>
		internal void Activate(TaskScheduler scheduler)
		{
			if (scheduler == TaskScheduler.Default)
			{
				Activate();
				return;
			}

			Volatile.Write(ref _status, (int)TaskStatus.WaitingToRun);
			scheduler.Queue(this);
		}

		/// <summary>Has the thread pool run the task, or a thread of its own.</summary>
		internal void Schedule()
		{
			if ((_options & TaskCreationOptions.LongRunning) != 0)
			{
				var thread = new Thread(Execute);
				thread.IsBackground = true;
				thread.Start();
			}
			else
			{
				ThreadPool.Queue(this);
			}
		}

		void IThreadPoolWorkItem.Execute()
		{
			Execute();
		}

		/// <summary>
		/// Runs the task unless another thread has started to: a task that is waited for may be run by the
		/// waiting thread while it is still in the queue of the pool.
		/// </summary>
		internal void Execute()
		{
			if (Interlocked.CompareExchange(ref _status, (int)TaskStatus.Running, (int)TaskStatus.WaitingToRun) != (int)TaskStatus.WaitingToRun) return;

			if (_token.IsCancellationRequested)
			{
				Finish(TaskStatus.Canceled, null);
				return;
			}

			try
			{
				Invoke();
			}
			catch (Exception exception)
			{
				// work that gives up because its own token was cancelled is cancelled, like in .NET; everything else is a failure
				if (exception is OperationCanceledException canceled && _token.IsCancellationRequested && canceled.CancellationToken == _token)
				{
					Finish(TaskStatus.Canceled, null);
				}
				else
				{
					Finish(TaskStatus.Faulted, new[] { exception });
				}
				return;
			}
			Finish(TaskStatus.RanToCompletion, null);
		}

		/// <summary>
		/// Makes the calling thread the one that completes a task without work of its own (the task of a
		/// TaskCompletionSource). Returns false when the task has been or is being completed.
		/// </summary>
		internal bool TryBeginCompletion()
		{
			return Interlocked.CompareExchange(ref _status, (int)TaskStatus.Running, (int)TaskStatus.WaitingForActivation) == (int)TaskStatus.WaitingForActivation;
		}

		/// <summary>Completes the task; called once, by the thread that moved the status to Running.</summary>
		internal void Finish(TaskStatus status, Exception[]? faults)
		{
			ReleaseWork();
			_faults = faults;
			Volatile.Write(ref _status, (int)status);
			SyncNative.CountSet(ref _done, 1);

			// continuations added from here on are run by the thread that adds them
			object? continuations = Interlocked.Exchange(ref _continuations, s_completedMark);
			if (continuations == null) return;

			ContinuationList? list = continuations as ContinuationList;
			if (list == null)
			{
				RunContinuation(continuations);
				return;
			}

			// a thread that was adding to the list when the mark was set has finished once the lock is free
			object?[] items;
			int count;
			lock (list)
			{
				items = list.Items;
				count = list.Count;
			}

			// in the order they were added
			for (int i = 0; i != count; ++i)
			{
				object? continuation = items[i];
				if (continuation != null) RunContinuation(continuation);
			}
		}

		private void RunContinuation(object continuation)
		{
			if (continuation is Action action)
			{
				AwaitContinuation.Run(action, (_options & TaskCreationOptions.RunContinuationsAsynchronously) == 0);
			}
			else if (continuation is ITaskCompletionAction completionAction)
			{
				completionAction.Invoke(this);
			}
			else
			{
				((Task)continuation).Activate();
			}
		}

		// ---- waiting ----

		/// <summary>
		/// Waits until the task has completed. Throws an AggregateException with what the task threw, or with
		/// a TaskCanceledException when it was cancelled.
		/// </summary>
		public void Wait()
		{
			Wait(Timeout.Infinite, CancellationToken.None);
		}

		public bool Wait(TimeSpan timeout)
		{
			return Wait(SyncNative.ToMilliseconds(timeout, "timeout"), CancellationToken.None);
		}

		public bool Wait(TimeSpan timeout, CancellationToken cancellationToken)
		{
			return Wait(SyncNative.ToMilliseconds(timeout, "timeout"), cancellationToken);
		}

		public void Wait(CancellationToken cancellationToken)
		{
			Wait(Timeout.Infinite, cancellationToken);
		}

		/// <summary>Like <see cref="Wait()"/>, but for the given time at most. Returns whether the task has completed.</summary>
		public bool Wait(int millisecondsTimeout)
		{
			return Wait(millisecondsTimeout, CancellationToken.None);
		}

		/// <summary>
		/// Like <see cref="Wait(int)"/>; the wait (not the task) ends with an OperationCanceledException when
		/// the token is cancelled.
		/// </summary>
		public bool Wait(int millisecondsTimeout, CancellationToken cancellationToken)
		{
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			if (!WaitForCompletion(millisecondsTimeout, cancellationToken)) return false;
			ThrowIfFailed();
			return true;
		}

		/// <summary>Waits without looking at how the task ended.</summary>
		internal bool WaitForCompletion(int millisecondsTimeout, CancellationToken cancellationToken)
		{
			if (IsCompleted) return true;

			// see the deviations of the class
			if (Volatile.Read(ref _status) == (int)TaskStatus.WaitingToRun
				&& (_options & (TaskCreationOptions.LongRunning | OwnScheduler)) == 0
				&& Thread.CurrentThread.IsThreadPoolThread)
			{
				Execute();
				if (IsCompleted) return true;
			}

			cancellationToken.ThrowIfCancellationRequested();
			return WaitHandle.WaitCount(ref _done, 0, millisecondsTimeout, cancellationToken);
		}

		/// <summary>Whether the task has completed, read like a thread that waits for one of several tasks has to.</summary>
		private bool IsCompletedForWaitAny => SyncNative.CountGet(ref _done) != 0;

		internal void ThrowIfFailed()
		{
			int status = Volatile.Read(ref _status);
			if (status == (int)TaskStatus.Faulted) throw new AggregateException(_faults!);
			if (status == (int)TaskStatus.Canceled) throw new AggregateException(new TaskCanceledException(this));
		}

		/// <summary>Adds how the task failed, if it did, to the exceptions WaitAll throws.</summary>
		private void CollectFailures(ref List<Exception>? exceptions)
		{
			int status = Volatile.Read(ref _status);
			if (status == (int)TaskStatus.Faulted)
			{
				exceptions ??= new List<Exception>();
				Exception[] faults = _faults!;
				for (int i = 0; i != faults.Length; ++i) exceptions.Add(faults[i]);
			}
			else if (status == (int)TaskStatus.Canceled)
			{
				exceptions ??= new List<Exception>();
				exceptions.Add(new TaskCanceledException(this));
			}
		}

		private static void Validate(Task[] tasks)
		{
			if (tasks == null) throw new ArgumentNullException("tasks");
			for (int i = 0; i != tasks.Length; ++i)
			{
				if (tasks[i] == null) throw new ArgumentException("The tasks array included at least one null element.", "tasks");
			}
		}

		/// <summary>
		/// Waits until all tasks have completed. Throws one AggregateException with the exceptions of all
		/// tasks that failed, in the order of the array, and a TaskCanceledException for each cancelled one.
		/// </summary>
		public static void WaitAll(params Task[] tasks)
		{
			WaitAll(tasks, Timeout.Infinite, CancellationToken.None);
		}

		/// <summary>
		/// Like <see cref="WaitAll(Task[])"/>. The form a call with the tasks written out is compiled to since
		/// C# 13 (<c>Task.WaitAll(first, second)</c>).
		/// </summary>
		public static void WaitAll(params ReadOnlySpan<Task> tasks)
		{
			WaitAll(tasks.ToArray(), Timeout.Infinite, CancellationToken.None);
		}

		public static void WaitAll(IEnumerable<Task> tasks, CancellationToken cancellationToken = default)
		{
			if (tasks == null) throw new ArgumentNullException("tasks");
			WaitAll(new List<Task>(tasks).ToArray(), Timeout.Infinite, cancellationToken);
		}

		public static bool WaitAll(Task[] tasks, TimeSpan timeout)
		{
			return WaitAll(tasks, SyncNative.ToMilliseconds(timeout, "timeout"), CancellationToken.None);
		}

		public static bool WaitAll(Task[] tasks, int millisecondsTimeout)
		{
			return WaitAll(tasks, millisecondsTimeout, CancellationToken.None);
		}

		public static void WaitAll(Task[] tasks, CancellationToken cancellationToken)
		{
			WaitAll(tasks, Timeout.Infinite, cancellationToken);
		}

		/// <summary>Like <see cref="WaitAll(Task[])"/>, but for the given time at most. Returns whether all tasks have completed.</summary>
		public static bool WaitAll(Task[] tasks, int millisecondsTimeout, CancellationToken cancellationToken)
		{
			Validate(tasks);
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			cancellationToken.ThrowIfCancellationRequested();

			var clock = new TimeoutClock(millisecondsTimeout);
			for (int i = 0; i != tasks.Length; ++i)
			{
				if (!tasks[i].WaitForCompletion(clock.Remaining, cancellationToken)) return false;
			}

			List<Exception>? exceptions = null;
			for (int i = 0; i != tasks.Length; ++i) tasks[i].CollectFailures(ref exceptions);
			if (exceptions != null) throw new AggregateException(exceptions.ToArray());
			return true;
		}

		/// <summary>Waits until one of the tasks has completed, however it ended. Returns its index in the array.</summary>
		public static int WaitAny(params Task[] tasks)
		{
			return WaitAny(tasks, Timeout.Infinite, CancellationToken.None);
		}

		public static int WaitAny(Task[] tasks, TimeSpan timeout)
		{
			return WaitAny(tasks, SyncNative.ToMilliseconds(timeout, "timeout"), CancellationToken.None);
		}

		public static int WaitAny(Task[] tasks, int millisecondsTimeout)
		{
			return WaitAny(tasks, millisecondsTimeout, CancellationToken.None);
		}

		public static int WaitAny(Task[] tasks, CancellationToken cancellationToken)
		{
			return WaitAny(tasks, Timeout.Infinite, cancellationToken);
		}

		/// <summary>Like <see cref="WaitAny(Task[])"/>, but for the given time at most; -1 when the time ran out.</summary>
		public static int WaitAny(Task[] tasks, int millisecondsTimeout, CancellationToken cancellationToken)
		{
			Validate(tasks);
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			cancellationToken.ThrowIfCancellationRequested();

			for (int i = 0; i != tasks.Length; ++i)
			{
				if (tasks[i].IsCompleted) return i;
			}
			if (tasks.Length == 0 || millisecondsTimeout == 0) return -1;

			// from here on the native runtime tells this thread whenever a task completes or a token is cancelled
			CancellationTokenSource? source = cancellationToken.Source;
			var clock = new TimeoutClock(millisecondsTimeout);
			int ticket = SyncNative.AnyBegin();
			try
			{
				while (true)
				{
					for (int i = 0; i != tasks.Length; ++i)
					{
						if (tasks[i].IsCompletedForWaitAny) return i;
					}
					if (source != null && source.IsSignaled) cancellationToken.ThrowIfCancellationRequested();

					int remaining = clock.Remaining;
					if (remaining == 0) return -1;

					ticket = SyncNative.AnyWait(ticket, remaining);

					// tasks only complete on other threads, so the program has threads and the ticket is valid
					if (ticket < 0) return -1;
				}
			}
			finally
			{
				SyncNative.AnyEnd();
			}
		}

		// ---- creating tasks that run ----

		/// <summary>Queues the action to the thread pool. Returns the task that stands for it.</summary>
		public static Task Run(Action action)
		{
			return Run(action, default);
		}

		public static Task Run(Action action, CancellationToken cancellationToken)
		{
			var task = new Task(action, cancellationToken, TaskCreationOptions.DenyChildAttach);
			task.Activate();
			return task;
		}

		/// <summary>Queues the function to the thread pool. Returns the task that will have its result.</summary>
		public static Task<TResult> Run<TResult>(Func<TResult> function)
		{
			return Run(function, default);
		}

		public static Task<TResult> Run<TResult>(Func<TResult> function, CancellationToken cancellationToken)
		{
			var task = new Task<TResult>(function, cancellationToken, TaskCreationOptions.DenyChildAttach);
			task.Activate();
			return task;
		}

		/// <summary>A task that has completed with the result.</summary>
		public static Task<TResult> FromResult<TResult>(TResult result)
		{
			return new Task<TResult>(result);
		}

		/// <summary>A task that has failed with the exception.</summary>
		public static Task FromException(Exception exception)
		{
			if (exception == null) throw new ArgumentNullException("exception");
			return new Task(TaskStatus.Faulted, new[] { exception }, default);
		}

		public static Task<TResult> FromException<TResult>(Exception exception)
		{
			if (exception == null) throw new ArgumentNullException("exception");
			return new Task<TResult>(TaskStatus.Faulted, new[] { exception }, default);
		}

		/// <summary>A task that was cancelled through the token, which has to be cancelled.</summary>
		public static Task FromCanceled(CancellationToken cancellationToken)
		{
			if (!cancellationToken.IsCancellationRequested) throw new ArgumentOutOfRangeException("cancellationToken");
			return new Task(TaskStatus.Canceled, null, cancellationToken);
		}

		public static Task<TResult> FromCanceled<TResult>(CancellationToken cancellationToken)
		{
			if (!cancellationToken.IsCancellationRequested) throw new ArgumentOutOfRangeException("cancellationToken");
			return new Task<TResult>(TaskStatus.Canceled, null, cancellationToken);
		}

		// ---- continuations ----

		/// <summary>Has the task (which waits for activation) started when this one completes: right away when it has.</summary>
		internal void AddContinuation(Task continuation)
		{
			if (!TryAddContinuation(continuation)) continuation.Activate();
		}

		/// <summary>Has the action called when this task completes: right away, by the calling thread, when it has.</summary>
		internal void AddCompletionAction(ITaskCompletionAction action)
		{
			if (!TryAddContinuation(action)) action.Invoke(this);
		}

		/// <summary>Adds a continuation (see _continuations). Returns false when the task has completed: the caller runs it then.</summary>
		private bool TryAddContinuation(object continuation)
		{
			while (true)
			{
				object? current = Volatile.ReadObject(ref _continuations);
				if (current == s_completedMark) return false;

				if (current == null)
				{
					if (Interlocked.CompareExchange(ref _continuations, continuation, null) == null) return true;
					continue;
				}

				ContinuationList? list = current as ContinuationList;
				if (list == null)
				{
					// the second continuation: from here on there is a list
					list = new ContinuationList(current);
					if (Interlocked.CompareExchange(ref _continuations, list, current) != current) continue;
				}

				lock (list)
				{
					// Finish sets the mark first and reads the list under this lock afterwards
					if (Volatile.ReadObject(ref _continuations) == s_completedMark) return false;
					list.Add(continuation);
					return true;
				}
			}
		}

		/// <summary>Takes a continuation back that has not run; for those that wait for the first of several tasks.</summary>
		internal void RemoveContinuation(object continuation)
		{
			object? current = Volatile.ReadObject(ref _continuations);
			if (current == s_completedMark) return;

			if (current == continuation)
			{
				if (Interlocked.CompareExchange(ref _continuations, null, continuation) == continuation) return;
				current = Volatile.ReadObject(ref _continuations);
			}

			if (current is ContinuationList list)
			{
				lock (list) list.Remove(continuation);
			}
		}

		/// <summary>The continuations of a task that has more than one; guarded by its lock.</summary>
		private sealed class ContinuationList
		{
			internal object?[] Items = new object?[4];
			internal int Count;

			internal ContinuationList(object first)
			{
				Items[0] = first;
				Count = 1;
			}

			internal void Add(object continuation)
			{
				// room that Remove left behind is used again, so a task that many wait for in turn does not grow
				if (Count == Items.Length)
				{
					int used = 0;
					for (int i = 0; i != Count; ++i)
					{
						object? item = Items[i];
						if (item != null) Items[used++] = item;
					}
					for (int i = used; i != Count; ++i) Items[i] = null;
					Count = used;

					if (Count > Items.Length / 2)
					{
						var items = new object?[Items.Length * 2];
						Array.Copy(Items, items, Count);
						Items = items;
					}
				}
				Items[Count++] = continuation;
			}

			internal void Remove(object continuation)
			{
				for (int i = 0; i != Count; ++i)
				{
					if (Items[i] == continuation)
					{
						Items[i] = null;
						return;
					}
				}
			}
		}

		/// <summary>Does nothing: tasks hold nothing that has to be released.</summary>
		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
		}

		/// <summary>The task of ContinueWith with an action: one of the two delegates is given.</summary>
		private sealed class ContinuationAction : Task
		{
			private Task? _antecedent;
			private Action<Task>? _continuation;
			private Action<Task, object?>? _continuationWithState;

			internal ContinuationAction(Task antecedent, Action<Task>? continuation, Action<Task, object?>? continuationWithState, object? state,
				CancellationToken cancellationToken, TaskCreationOptions creationOptions)
				: base(TaskStatus.WaitingForActivation, state, cancellationToken, creationOptions)
			{
				_antecedent = antecedent;
				_continuation = continuation;
				_continuationWithState = continuationWithState;
			}

			internal override void Invoke()
			{
				if (_continuation != null) _continuation(_antecedent!);
				else _continuationWithState!(_antecedent!, AsyncState);
			}

			internal override void ReleaseWork()
			{
				_antecedent = null;
				_continuation = null;
				_continuationWithState = null;
			}
		}
	}

	/// <summary>A task that produces a result. See <see cref="Task"/> for the deviations from .NET.</summary>
	public partial class Task<TResult> : Task
	{
		private static readonly TaskFactory<TResult> s_factory = new TaskFactory<TResult>();

		private Func<TResult>? _function;
		private Func<object?, TResult>? _functionWithState;

		// written before the status says that the task has completed
		private TResult? _result;

		public Task(Func<TResult> function) : this(function, default, TaskCreationOptions.None)
		{
		}

		public Task(Func<TResult> function, CancellationToken cancellationToken) : this(function, cancellationToken, TaskCreationOptions.None)
		{
		}

		public Task(Func<TResult> function, TaskCreationOptions creationOptions) : this(function, default, creationOptions)
		{
		}

		public Task(Func<TResult> function, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
			: base(TaskStatus.Created, null, cancellationToken, creationOptions)
		{
			if (function == null) throw new ArgumentNullException("function");
			_function = function;
		}

		public Task(Func<object?, TResult> function, object? state) : this(function, state, default, TaskCreationOptions.None)
		{
		}

		public Task(Func<object?, TResult> function, object? state, CancellationToken cancellationToken) : this(function, state, cancellationToken, TaskCreationOptions.None)
		{
		}

		public Task(Func<object?, TResult> function, object? state, TaskCreationOptions creationOptions) : this(function, state, default, creationOptions)
		{
		}

		public Task(Func<object?, TResult> function, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
			: base(TaskStatus.Created, state, cancellationToken, creationOptions)
		{
			if (function == null) throw new ArgumentNullException("function");
			_functionWithState = function;
		}

		/// <summary>A task whose result is set by other code: a continuation, or the task of a TaskCompletionSource.</summary>
		internal Task(TaskCreationOptions creationOptions, object? state) : base(TaskStatus.WaitingForActivation, state, default, creationOptions)
		{
		}

		/// <summary>A continuation, which waits for activation and can be cancelled through the token until it runs.</summary>
		internal Task(TaskCreationOptions creationOptions, object? state, CancellationToken cancellationToken)
			: base(TaskStatus.WaitingForActivation, state, cancellationToken, creationOptions)
		{
		}

		/// <summary>A task that has completed with the result.</summary>
		internal Task(TResult result) : base(TaskStatus.RanToCompletion, null, default)
		{
			_result = result;
		}

		/// <summary>A task that has failed or was cancelled.</summary>
		internal Task(TaskStatus status, Exception[]? faults, CancellationToken cancellationToken) : base(status, faults, cancellationToken)
		{
		}

		public static new TaskFactory<TResult> Factory => s_factory;

		/// <summary>
		/// The result of the task; waits until the task has completed. Throws an AggregateException when the
		/// task failed or was cancelled, like <see cref="Task.Wait()"/>.
		/// </summary>
		public TResult Result
		{
			get
			{
				if (!IsCompletedSuccessfully) Wait();
				return _result!;
			}
		}

		internal override void Invoke()
		{
			_result = _function != null ? _function() : _functionWithState!(AsyncState);
		}

		internal override void ReleaseWork()
		{
			_function = null;
			_functionWithState = null;
		}

		/// <summary>Sets the result of a task that is being completed by the calling thread.</summary>
		internal void SetResult(TResult result)
		{
			_result = result;
		}

		/// <summary>Completes a task without work of its own with the result. Returns false when it has been completed before.</summary>
		internal bool TrySetResult(TResult result)
		{
			if (!TryBeginCompletion()) return false;
			_result = result;
			Finish(TaskStatus.RanToCompletion, null);
			return true;
		}

		/// <summary>The result of a task that is known to have run to its end.</summary>
		internal TResult ResultOnSuccess => _result!;

		internal override object? ResultAsObject => _result;

		private sealed class ResultContinuationAction : Task
		{
			private Task<TResult>? _antecedent;
			private Action<Task<TResult>>? _continuation;
			private Action<Task<TResult>, object?>? _continuationWithState;

			internal ResultContinuationAction(Task<TResult> antecedent, Action<Task<TResult>>? continuation, Action<Task<TResult>, object?>? continuationWithState,
				object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
				: base(TaskStatus.WaitingForActivation, state, cancellationToken, creationOptions)
			{
				_antecedent = antecedent;
				_continuation = continuation;
				_continuationWithState = continuationWithState;
			}

			internal override void Invoke()
			{
				if (_continuation != null) _continuation(_antecedent!);
				else _continuationWithState!(_antecedent!, AsyncState);
			}

			internal override void ReleaseWork()
			{
				_antecedent = null;
				_continuation = null;
				_continuationWithState = null;
			}
		}
	}

	/// <summary>The task of Task.ContinueWith(Func&lt;Task, TResult&gt;).</summary>
	internal sealed class ContinuationFunction<TResult> : Task<TResult>
	{
		private Task? _antecedent;
		private Func<Task, TResult>? _continuation;
		private Func<Task, object?, TResult>? _continuationWithState;

		internal ContinuationFunction(Task antecedent, Func<Task, TResult>? continuation, Func<Task, object?, TResult>? continuationWithState, object? state,
			CancellationToken cancellationToken, TaskCreationOptions creationOptions)
			: base(creationOptions, state, cancellationToken)
		{
			_antecedent = antecedent;
			_continuation = continuation;
			_continuationWithState = continuationWithState;
		}

		internal override void Invoke()
		{
			SetResult(_continuation != null ? _continuation(_antecedent!) : _continuationWithState!(_antecedent!, AsyncState));
		}

		internal override void ReleaseWork()
		{
			_antecedent = null;
			_continuation = null;
			_continuationWithState = null;
		}
	}

	/// <summary>The task of Task&lt;TAntecedent&gt;.ContinueWith(Func&lt;Task&lt;TAntecedent&gt;, TResult&gt;).</summary>
	internal sealed class ResultContinuationFunction<TAntecedent, TResult> : Task<TResult>
	{
		private Task<TAntecedent>? _antecedent;
		private Func<Task<TAntecedent>, TResult>? _continuation;
		private Func<Task<TAntecedent>, object?, TResult>? _continuationWithState;

		internal ResultContinuationFunction(Task<TAntecedent> antecedent, Func<Task<TAntecedent>, TResult>? continuation,
			Func<Task<TAntecedent>, object?, TResult>? continuationWithState, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
			: base(creationOptions, state, cancellationToken)
		{
			_antecedent = antecedent;
			_continuation = continuation;
			_continuationWithState = continuationWithState;
		}

		internal override void Invoke()
		{
			SetResult(_continuation != null ? _continuation(_antecedent!) : _continuationWithState!(_antecedent!, AsyncState));
		}

		internal override void ReleaseWork()
		{
			_antecedent = null;
			_continuation = null;
			_continuationWithState = null;
		}
	}

	/// <summary>
	/// Creates tasks and starts them; what <see cref="Task.Factory"/> returns.
	/// Deviation from .NET: a factory has no settings; the scheduler and the options are given to StartNew.
	/// </summary>
	public class TaskFactory
	{
		public TaskFactory()
		{
		}

		public Task StartNew(Action action)
		{
			return StartNew(action, default, TaskCreationOptions.None);
		}

		public Task StartNew(Action action, CancellationToken cancellationToken)
		{
			return StartNew(action, cancellationToken, TaskCreationOptions.None);
		}

		public Task StartNew(Action action, TaskCreationOptions creationOptions)
		{
			return StartNew(action, default, creationOptions);
		}

		public Task StartNew(Action action, CancellationToken cancellationToken, TaskCreationOptions creationOptions, TaskScheduler scheduler)
		{
			var task = new Task(action, cancellationToken, creationOptions | TaskScheduler.Check(scheduler));
			task.Activate(scheduler);
			return task;
		}

		private static Task StartNew(Action action, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
		{
			var task = new Task(action, cancellationToken, creationOptions);
			task.Activate();
			return task;
		}

		public Task StartNew(Action<object?> action, object? state)
		{
			return StartNew(action, state, default, TaskCreationOptions.None);
		}

		public Task StartNew(Action<object?> action, object? state, CancellationToken cancellationToken)
		{
			return StartNew(action, state, cancellationToken, TaskCreationOptions.None);
		}

		public Task StartNew(Action<object?> action, object? state, TaskCreationOptions creationOptions)
		{
			return StartNew(action, state, default, creationOptions);
		}

		public Task StartNew(Action<object?> action, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions, TaskScheduler scheduler)
		{
			var task = new Task(action, state, cancellationToken, creationOptions | TaskScheduler.Check(scheduler));
			task.Activate(scheduler);
			return task;
		}

		private static Task StartNew(Action<object?> action, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
		{
			var task = new Task(action, state, cancellationToken, creationOptions);
			task.Activate();
			return task;
		}

		public Task<TResult> StartNew<TResult>(Func<TResult> function)
		{
			return TaskFactory<TResult>.Start(function, default, TaskCreationOptions.None);
		}

		public Task<TResult> StartNew<TResult>(Func<TResult> function, CancellationToken cancellationToken)
		{
			return TaskFactory<TResult>.Start(function, cancellationToken, TaskCreationOptions.None);
		}

		public Task<TResult> StartNew<TResult>(Func<TResult> function, TaskCreationOptions creationOptions)
		{
			return TaskFactory<TResult>.Start(function, default, creationOptions);
		}

		public Task<TResult> StartNew<TResult>(Func<TResult> function, CancellationToken cancellationToken, TaskCreationOptions creationOptions, TaskScheduler scheduler)
		{
			var task = new Task<TResult>(function, cancellationToken, creationOptions | TaskScheduler.Check(scheduler));
			task.Activate(scheduler);
			return task;
		}

		public Task<TResult> StartNew<TResult>(Func<object?, TResult> function, object? state)
		{
			return TaskFactory<TResult>.Start(function, state, default, TaskCreationOptions.None);
		}

		public Task<TResult> StartNew<TResult>(Func<object?, TResult> function, object? state, CancellationToken cancellationToken)
		{
			return TaskFactory<TResult>.Start(function, state, cancellationToken, TaskCreationOptions.None);
		}

		public Task<TResult> StartNew<TResult>(Func<object?, TResult> function, object? state, TaskCreationOptions creationOptions)
		{
			return TaskFactory<TResult>.Start(function, state, default, creationOptions);
		}

		public Task<TResult> StartNew<TResult>(Func<object?, TResult> function, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions, TaskScheduler scheduler)
		{
			var task = new Task<TResult>(function, state, cancellationToken, creationOptions | TaskScheduler.Check(scheduler));
			task.Activate(scheduler);
			return task;
		}
	}

	/// <summary>Creates tasks with a result and starts them; what <see cref="Task{TResult}.Factory"/> returns.</summary>
	public class TaskFactory<TResult>
	{
		public TaskFactory()
		{
		}

		public Task<TResult> StartNew(Func<TResult> function)
		{
			return Start(function, default, TaskCreationOptions.None);
		}

		public Task<TResult> StartNew(Func<TResult> function, CancellationToken cancellationToken)
		{
			return Start(function, cancellationToken, TaskCreationOptions.None);
		}

		public Task<TResult> StartNew(Func<TResult> function, TaskCreationOptions creationOptions)
		{
			return Start(function, default, creationOptions);
		}

		public Task<TResult> StartNew(Func<TResult> function, CancellationToken cancellationToken, TaskCreationOptions creationOptions, TaskScheduler scheduler)
		{
			var task = new Task<TResult>(function, cancellationToken, creationOptions | TaskScheduler.Check(scheduler));
			task.Activate(scheduler);
			return task;
		}

		public Task<TResult> StartNew(Func<object?, TResult> function, object? state)
		{
			return Start(function, state, default, TaskCreationOptions.None);
		}

		public Task<TResult> StartNew(Func<object?, TResult> function, object? state, CancellationToken cancellationToken)
		{
			return Start(function, state, cancellationToken, TaskCreationOptions.None);
		}

		public Task<TResult> StartNew(Func<object?, TResult> function, object? state, TaskCreationOptions creationOptions)
		{
			return Start(function, state, default, creationOptions);
		}

		public Task<TResult> StartNew(Func<object?, TResult> function, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions, TaskScheduler scheduler)
		{
			var task = new Task<TResult>(function, state, cancellationToken, creationOptions | TaskScheduler.Check(scheduler));
			task.Activate(scheduler);
			return task;
		}

		internal static Task<TResult> Start(Func<TResult> function, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
		{
			var task = new Task<TResult>(function, cancellationToken, creationOptions);
			task.Activate();
			return task;
		}

		internal static Task<TResult> Start(Func<object?, TResult> function, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
		{
			var task = new Task<TResult>(function, state, cancellationToken, creationOptions);
			task.Activate();
			return task;
		}
	}
}
