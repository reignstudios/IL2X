namespace System.Threading
{
	public delegate void SendOrPostCallback(object? state);

	/// <summary>
	/// Where the code after an await runs: a thread that has a context gets the rest of the async methods it
	/// awaits in posted to that context, instead of having it run by whichever thread completes the awaited
	/// task. A program with a loop of its own (a user interface, a game) makes a subclass whose
	/// <see cref="Post"/> hands the work to that loop.
	///
	/// Deviations from .NET:
	/// - There is no ExecutionContext: the context is a property of the thread and nothing else. It does not
	///   flow to the thread pool, and an async method that changes it before its first await leaves the
	///   change behind for its caller (.NET undoes it).
	/// - No wait notification (SetWaitNotificationRequired, Wait).
	/// </summary>
	public class SynchronizationContext
	{
		public SynchronizationContext()
		{
		}

		/// <summary>The context of the calling thread; null when it has none, which is how threads start.</summary>
		public static SynchronizationContext? Current => Thread.CurrentThread.SynchronizationContext;

		public static void SetSynchronizationContext(SynchronizationContext? syncContext)
		{
			Thread.CurrentThread.SynchronizationContext = syncContext;
		}

		/// <summary>Runs the callback and returns when it has run. The base class calls it right away.</summary>
		public virtual void Send(SendOrPostCallback d, object? state)
		{
			d(state);
		}

		/// <summary>Has the callback run later. The base class queues it to the thread pool.</summary>
		public virtual void Post(SendOrPostCallback d, object? state)
		{
			ThreadPool.Queue(new PostItem(d, state));
		}

		/// <summary>An async method that returns void has started in this context.</summary>
		public virtual void OperationStarted()
		{
		}

		/// <summary>An async method that returns void has ended.</summary>
		public virtual void OperationCompleted()
		{
		}

		public virtual SynchronizationContext CreateCopy() => new SynchronizationContext();

		private sealed class PostItem : IThreadPoolWorkItem
		{
			private readonly SendOrPostCallback _callback;
			private readonly object? _state;

			internal PostItem(SendOrPostCallback callback, object? state)
			{
				_callback = callback;
				_state = state;
			}

			public void Execute()
			{
				_callback(_state);
			}
		}
	}
}
