namespace System.Threading.Tasks
{
	// ContinueWith: work that follows a task.
	//
	// The continuation is a task of its own, which waits for activation until the task it follows has
	// completed. Without options, token and scheduler it is queued to the thread pool then. Otherwise a
	// ContinuationStarter decides what becomes of it: it is cancelled when the options exclude the way the
	// task ended or when its token has been cancelled, it runs on the thread that completes the task with
	// ExecuteSynchronously, and it is given to its scheduler otherwise.
	//
	// Deviation from .NET: a continuation that is given no scheduler uses TaskScheduler.Default, since
	// TaskScheduler.Current is always the default one.
	public partial class Task
	{
		private const TaskContinuationOptions NotOnAny = TaskContinuationOptions.NotOnRanToCompletion | TaskContinuationOptions.NotOnFaulted | TaskContinuationOptions.NotOnCanceled;

		private const TaskContinuationOptions CreationOptionsOfContinuations = TaskContinuationOptions.PreferFairness | TaskContinuationOptions.LongRunning
			| TaskContinuationOptions.AttachedToParent | TaskContinuationOptions.DenyChildAttach | TaskContinuationOptions.HideScheduler
			| TaskContinuationOptions.RunContinuationsAsynchronously;

		private static readonly Action<object?> s_cancelContinuation = CancelContinuation;

		/// <summary>Checks the options and the scheduler of a continuation. Returns the creation options of its task.</summary>
		internal static TaskCreationOptions ContinuationCreationOptions(TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (scheduler == null) throw new ArgumentNullException("scheduler");

			const TaskContinuationOptions longAndSynchronous = TaskContinuationOptions.LongRunning | TaskContinuationOptions.ExecuteSynchronously;
			if ((continuationOptions & longAndSynchronous) == longAndSynchronous)
			{
				throw new ArgumentOutOfRangeException("continuationOptions", "The specified TaskContinuationOptions combined LongRunning and ExecuteSynchronously.  Synchronous continuations should not be long running.");
			}
			if ((continuationOptions & ~(CreationOptionsOfContinuations | NotOnAny | TaskContinuationOptions.LazyCancellation | TaskContinuationOptions.ExecuteSynchronously)) != 0)
			{
				throw new ArgumentOutOfRangeException("continuationOptions");
			}
			if ((continuationOptions & NotOnAny) == NotOnAny)
			{
				throw new ArgumentOutOfRangeException("continuationOptions", "The specified TaskContinuationOptions excluded all continuation kinds.");
			}

			return (TaskCreationOptions)(continuationOptions & CreationOptionsOfContinuations) | TaskScheduler.Check(scheduler);
		}

		/// <summary>Has the continuation, a task that waits for activation, become what its options say when this task has completed.</summary>
		internal void AddContinuation(Task continuation, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (continuationOptions == TaskContinuationOptions.None && scheduler == TaskScheduler.Default && !cancellationToken.CanBeCanceled)
			{
				AddContinuation(continuation);
				return;
			}

			var starter = new ContinuationStarter(continuation, continuationOptions, scheduler);

			// like .NET: the continuation is cancelled as soon as its token is, unless it is asked to wait for the task
			if (cancellationToken.CanBeCanceled && (continuationOptions & TaskContinuationOptions.LazyCancellation) == 0)
			{
				starter.Registration = cancellationToken.Register(s_cancelContinuation, continuation);
			}
			AddCompletionAction(starter);
		}

		private static void CancelContinuation(object? continuation)
		{
			var task = (Task)continuation!;
			if (task.TryBeginCompletion()) task.Finish(TaskStatus.Canceled, null);
		}

		private sealed class ContinuationStarter : ITaskCompletionAction
		{
			private readonly Task _continuation;
			private readonly TaskContinuationOptions _options;
			private readonly TaskScheduler _scheduler;
			internal CancellationTokenRegistration Registration;

			internal ContinuationStarter(Task continuation, TaskContinuationOptions options, TaskScheduler scheduler)
			{
				_continuation = continuation;
				_options = options;
				_scheduler = scheduler;
			}

			public void Invoke(Task completedTask)
			{
				Registration.Unregister();

				TaskStatus status = completedTask.Status;
				TaskContinuationOptions excluded = status == TaskStatus.RanToCompletion ? TaskContinuationOptions.NotOnRanToCompletion
					: status == TaskStatus.Faulted ? TaskContinuationOptions.NotOnFaulted
					: TaskContinuationOptions.NotOnCanceled;

				Task continuation = _continuation;
				if ((_options & excluded) != 0)
				{
					if (continuation.TryBeginCompletion()) continuation.Finish(TaskStatus.Canceled, null);
					return;
				}

				// not when the token has cancelled it in the meantime
				if (Interlocked.CompareExchange(ref continuation._status, (int)TaskStatus.WaitingToRun, (int)TaskStatus.WaitingForActivation) != (int)TaskStatus.WaitingForActivation) return;

				// Execute looks at the token before it runs anything
				if (continuation._token.IsCancellationRequested
					|| ((_options & TaskContinuationOptions.ExecuteSynchronously) != 0 && _scheduler.CanRunInline))
				{
					continuation.Execute();
				}
				else
				{
					_scheduler.Queue(continuation);
				}
			}
		}

		// ---- an action ----

		public Task ContinueWith(Action<Task> continuationAction)
		{
			return ContinueWith(continuationAction, default, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task> continuationAction, CancellationToken cancellationToken)
		{
			return ContinueWith(continuationAction, cancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task> continuationAction, TaskScheduler scheduler)
		{
			return ContinueWith(continuationAction, default, TaskContinuationOptions.None, scheduler);
		}

		public Task ContinueWith(Action<Task> continuationAction, TaskContinuationOptions continuationOptions)
		{
			return ContinueWith(continuationAction, default, continuationOptions, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task> continuationAction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (continuationAction == null) throw new ArgumentNullException("continuationAction");

			var continuation = new ContinuationAction(this, continuationAction, null, null, cancellationToken, ContinuationCreationOptions(continuationOptions, scheduler));
			AddContinuation(continuation, cancellationToken, continuationOptions, scheduler);
			return continuation;
		}

		public Task ContinueWith(Action<Task, object?> continuationAction, object? state)
		{
			return ContinueWith(continuationAction, state, default, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task, object?> continuationAction, object? state, CancellationToken cancellationToken)
		{
			return ContinueWith(continuationAction, state, cancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task, object?> continuationAction, object? state, TaskScheduler scheduler)
		{
			return ContinueWith(continuationAction, state, default, TaskContinuationOptions.None, scheduler);
		}

		public Task ContinueWith(Action<Task, object?> continuationAction, object? state, TaskContinuationOptions continuationOptions)
		{
			return ContinueWith(continuationAction, state, default, continuationOptions, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task, object?> continuationAction, object? state, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (continuationAction == null) throw new ArgumentNullException("continuationAction");

			var continuation = new ContinuationAction(this, null, continuationAction, state, cancellationToken, ContinuationCreationOptions(continuationOptions, scheduler));
			AddContinuation(continuation, cancellationToken, continuationOptions, scheduler);
			return continuation;
		}

		// ---- a function ----

		public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction)
		{
			return ContinueWith<TResult>(continuationFunction, default, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction, CancellationToken cancellationToken)
		{
			return ContinueWith<TResult>(continuationFunction, cancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction, TaskScheduler scheduler)
		{
			return ContinueWith<TResult>(continuationFunction, default, TaskContinuationOptions.None, scheduler);
		}

		public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction, TaskContinuationOptions continuationOptions)
		{
			return ContinueWith<TResult>(continuationFunction, default, continuationOptions, TaskScheduler.Default);
		}

		public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (continuationFunction == null) throw new ArgumentNullException("continuationFunction");

			var continuation = new ContinuationFunction<TResult>(this, continuationFunction, null, null, cancellationToken, ContinuationCreationOptions(continuationOptions, scheduler));
			AddContinuation(continuation, cancellationToken, continuationOptions, scheduler);
			return continuation;
		}

		public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state)
		{
			return ContinueWith<TResult>(continuationFunction, state, default, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state, CancellationToken cancellationToken)
		{
			return ContinueWith<TResult>(continuationFunction, state, cancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state, TaskScheduler scheduler)
		{
			return ContinueWith<TResult>(continuationFunction, state, default, TaskContinuationOptions.None, scheduler);
		}

		public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state, TaskContinuationOptions continuationOptions)
		{
			return ContinueWith<TResult>(continuationFunction, state, default, continuationOptions, TaskScheduler.Default);
		}

		public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (continuationFunction == null) throw new ArgumentNullException("continuationFunction");

			var continuation = new ContinuationFunction<TResult>(this, null, continuationFunction, state, cancellationToken, ContinuationCreationOptions(continuationOptions, scheduler));
			AddContinuation(continuation, cancellationToken, continuationOptions, scheduler);
			return continuation;
		}
	}

	public partial class Task<TResult>
	{
		// ---- an action ----

		public Task ContinueWith(Action<Task<TResult>> continuationAction)
		{
			return ContinueWith(continuationAction, default, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task<TResult>> continuationAction, CancellationToken cancellationToken)
		{
			return ContinueWith(continuationAction, cancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task<TResult>> continuationAction, TaskScheduler scheduler)
		{
			return ContinueWith(continuationAction, default, TaskContinuationOptions.None, scheduler);
		}

		public Task ContinueWith(Action<Task<TResult>> continuationAction, TaskContinuationOptions continuationOptions)
		{
			return ContinueWith(continuationAction, default, continuationOptions, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task<TResult>> continuationAction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (continuationAction == null) throw new ArgumentNullException("continuationAction");

			var continuation = new ResultContinuationAction(this, continuationAction, null, null, cancellationToken, ContinuationCreationOptions(continuationOptions, scheduler));
			AddContinuation(continuation, cancellationToken, continuationOptions, scheduler);
			return continuation;
		}

		public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state)
		{
			return ContinueWith(continuationAction, state, default, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state, CancellationToken cancellationToken)
		{
			return ContinueWith(continuationAction, state, cancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state, TaskScheduler scheduler)
		{
			return ContinueWith(continuationAction, state, default, TaskContinuationOptions.None, scheduler);
		}

		public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state, TaskContinuationOptions continuationOptions)
		{
			return ContinueWith(continuationAction, state, default, continuationOptions, TaskScheduler.Default);
		}

		public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (continuationAction == null) throw new ArgumentNullException("continuationAction");

			var continuation = new ResultContinuationAction(this, null, continuationAction, state, cancellationToken, ContinuationCreationOptions(continuationOptions, scheduler));
			AddContinuation(continuation, cancellationToken, continuationOptions, scheduler);
			return continuation;
		}

		// ---- a function ----

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction)
		{
			return ContinueWith<TNewResult>(continuationFunction, default, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction, CancellationToken cancellationToken)
		{
			return ContinueWith<TNewResult>(continuationFunction, cancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction, TaskScheduler scheduler)
		{
			return ContinueWith<TNewResult>(continuationFunction, default, TaskContinuationOptions.None, scheduler);
		}

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction, TaskContinuationOptions continuationOptions)
		{
			return ContinueWith<TNewResult>(continuationFunction, default, continuationOptions, TaskScheduler.Default);
		}

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (continuationFunction == null) throw new ArgumentNullException("continuationFunction");

			var continuation = new ResultContinuationFunction<TResult, TNewResult>(this, continuationFunction, null, null, cancellationToken, ContinuationCreationOptions(continuationOptions, scheduler));
			AddContinuation(continuation, cancellationToken, continuationOptions, scheduler);
			return continuation;
		}

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state)
		{
			return ContinueWith<TNewResult>(continuationFunction, state, default, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state, CancellationToken cancellationToken)
		{
			return ContinueWith<TNewResult>(continuationFunction, state, cancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
		}

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state, TaskScheduler scheduler)
		{
			return ContinueWith<TNewResult>(continuationFunction, state, default, TaskContinuationOptions.None, scheduler);
		}

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state, TaskContinuationOptions continuationOptions)
		{
			return ContinueWith<TNewResult>(continuationFunction, state, default, continuationOptions, TaskScheduler.Default);
		}

		public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler)
		{
			if (continuationFunction == null) throw new ArgumentNullException("continuationFunction");

			var continuation = new ResultContinuationFunction<TResult, TNewResult>(this, null, continuationFunction, state, cancellationToken, ContinuationCreationOptions(continuationOptions, scheduler));
			AddContinuation(continuation, cancellationToken, continuationOptions, scheduler);
			return continuation;
		}
	}
}
