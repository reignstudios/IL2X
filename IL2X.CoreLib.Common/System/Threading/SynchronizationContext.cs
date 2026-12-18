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
	/// - The ExecutionContext carries nothing: the context is a property of the thread and nothing else. It
	///   does not flow to the thread pool, and an async method that changes it before its first await leaves
	///   the change behind for its caller (.NET undoes it).
	/// - Wait notification can be asked for and never happens, see <see cref="SetWaitNotificationRequired"/>.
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

		// ---- wait notification ----

		private bool _waitNotificationRequired;

		/// <summary>
		/// Asks for <see cref="Wait"/> to be called when a thread with this context blocks.
		/// Deviation from .NET: the request is remembered and nothing else. Blocking calls (locks, wait
		/// handles, Task.Wait) wait in the native runtime and never call <see cref="Wait"/>, so a context
		/// cannot keep a message loop running, or keep one from running, while its thread is blocked.
		/// </summary>
		protected void SetWaitNotificationRequired()
		{
			_waitNotificationRequired = true;
		}

		public bool IsWaitNotificationRequired() => _waitNotificationRequired;

		/// <summary>Waits for the handles: for one of them, or for all with waitAll. Never called by the runtime, see above.</summary>
		[CLSCompliant(false)]
		public virtual int Wait(IntPtr[] waitHandles, bool waitAll, int millisecondsTimeout)
		{
			return WaitHelper(waitHandles, waitAll, millisecondsTimeout);
		}

		/// <summary>Not supported: wait handles are objects of the native runtime and have no handle of the operating system.</summary>
		[CLSCompliant(false)]
		protected static int WaitHelper(IntPtr[] waitHandles, bool waitAll, int millisecondsTimeout)
		{
			if (waitHandles == null) throw new ArgumentNullException("waitHandles");
			throw new PlatformNotSupportedException("Wait handles have no handle of the operating system.");
		}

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
