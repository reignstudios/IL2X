namespace System.Threading
{
	public delegate void WaitCallback(object? state);

	/// <summary>A piece of work the thread pool can run without a delegate.</summary>
	public interface IThreadPoolWorkItem
	{
		void Execute();
	}

	/// <summary>
	/// A set of background threads that run short pieces of work: what tasks run on.
	///
	/// The pool starts a thread when work is queued and all of its threads are busy, until it has as many as
	/// the machine has processors (or as SetMaxThreads says). The threads take work in the order it was queued.
	/// They are never ended: an idle pool thread waits, and background threads do not keep the program running.
	///
	/// Deviations from .NET:
	/// - The pool never has more threads than its maximum, which is the number of processors by default and
	///   not 32767: it does not add threads when all of them are blocked. Work that blocks its pool thread
	///   until other queued work has run can therefore bring the pool to a halt. Waiting for a task that has
	///   not started runs the task on the waiting thread instead, as in .NET, which covers the common case.
	/// - There is one queue, no work stealing, no I/O completion threads and no RegisterWaitForSingleObject.
	///   Timers have a thread of their own (see Timer).
	/// - The minimum number of threads is only remembered: threads are started when there is work for them.
	/// - An exception that is not handled by a work item ends the program, like in .NET.
	/// </summary>
	public static class ThreadPool
	{
		private static readonly object s_lock = new object();

		// the work that waits for a thread, each an IThreadPoolWorkItem or an Action: a ring that grows when it
		// is full; guarded by s_lock like all that follows
		private static object?[] s_items = new object?[64];
		private static int s_first;
		private static int s_count;

		private static int s_threads;

		// threads that wait for work and have not been told about any; see Queue
		private static int s_idle;

		// 0 until asked for or set: the number of processors
		private static int s_maxThreads;
		private static int s_minThreads;

		// counted with Interlocked
		private static long s_completed;

		private static int MaxThreadsLocked
		{
			get
			{
				if (s_maxThreads == 0)
				{
					int n = Environment.ProcessorCount;
					/*
					 * Asm.js emulation is one OS thread with many logical workers; ProcessorCount is often 1.
					 * Blocked pool threads do not inject more workers, so a floor keeps WaitAny/async work
					 * from stalling when several tasks block at once.
					 */
					if (IL2X.Runtime.RuntimeNative.ThreadEmulation() && n < 64) n = 64;
					s_maxThreads = n;
				}
				return s_maxThreads;
			}
		}

		public static bool QueueUserWorkItem(WaitCallback callBack)
		{
			return QueueUserWorkItem(callBack, null);
		}

		/// <summary>Has a thread of the pool call the callback with the state.</summary>
		public static bool QueueUserWorkItem(WaitCallback callBack, object? state)
		{
			if (callBack == null) throw new ArgumentNullException("callBack");
			Queue(new CallbackItem(callBack, state));
			return true;
		}

		/// <summary>The preferLocal parameter has no meaning: there is one queue.</summary>
		public static bool QueueUserWorkItem<TState>(Action<TState> callBack, TState state, bool preferLocal)
		{
			if (callBack == null) throw new ArgumentNullException("callBack");
			Queue(new CallbackItem<TState>(callBack, state));
			return true;
		}

		/// <summary>The same as QueueUserWorkItem: there is no execution context that could flow or not.</summary>
		public static bool UnsafeQueueUserWorkItem(WaitCallback callBack, object? state)
		{
			return QueueUserWorkItem(callBack, state);
		}

		public static bool UnsafeQueueUserWorkItem<TState>(Action<TState> callBack, TState state, bool preferLocal)
		{
			return QueueUserWorkItem(callBack, state, preferLocal);
		}

		public static bool UnsafeQueueUserWorkItem(IThreadPoolWorkItem callBack, bool preferLocal)
		{
			if (callBack == null) throw new ArgumentNullException("callBack");
			Queue(callBack);
			return true;
		}

		/// <summary>The second number is for I/O completion threads, which do not exist; it is reported like the first.</summary>
		public static void GetMaxThreads(out int workerThreads, out int completionPortThreads)
		{
			lock (s_lock) workerThreads = MaxThreadsLocked;
			completionPortThreads = workerThreads;
		}

		/// <summary>Sets the most threads the pool may have. Threads that exist are not ended.</summary>
		public static bool SetMaxThreads(int workerThreads, int completionPortThreads)
		{
			if (workerThreads < 1 || completionPortThreads < 1) return false;

			lock (s_lock)
			{
				if (workerThreads < s_minThreads) return false;
				s_maxThreads = workerThreads;
			}
			return true;
		}

		public static void GetMinThreads(out int workerThreads, out int completionPortThreads)
		{
			lock (s_lock) workerThreads = s_minThreads != 0 ? s_minThreads : MaxThreadsLocked;
			completionPortThreads = workerThreads;
		}

		/// <summary>Only remembered, see the deviations of the class.</summary>
		public static bool SetMinThreads(int workerThreads, int completionPortThreads)
		{
			if (workerThreads < 0 || completionPortThreads < 0) return false;

			lock (s_lock)
			{
				if (workerThreads > MaxThreadsLocked) return false;
				s_minThreads = workerThreads;
			}
			return true;
		}

		/// <summary>How many more pieces of work could run at the same time right now.</summary>
		public static void GetAvailableThreads(out int workerThreads, out int completionPortThreads)
		{
			lock (s_lock)
			{
				// idle threads that have been told about work are busy
				int busy = s_threads - s_idle;
				int available = MaxThreadsLocked - busy;
				workerThreads = available < 0 ? 0 : available;
			}
			completionPortThreads = workerThreads;
		}

		/// <summary>The threads the pool has.</summary>
		public static int ThreadCount
		{
			get
			{
				lock (s_lock) return s_threads;
			}
		}

		/// <summary>The work that waits for a thread.</summary>
		public static long PendingWorkItemCount
		{
			get
			{
				lock (s_lock) return s_count;
			}
		}

		public static long CompletedWorkItemCount => Interlocked.Read(ref s_completed);

		/// <summary>Adds work to the queue and makes sure a thread will take it.</summary>
		internal static void Queue(IThreadPoolWorkItem item)
		{
			QueueObject(item);
		}

		/// <summary>Has a thread of the pool call the action: how the code after an await gets to the pool.</summary>
		internal static void Queue(Action action)
		{
			QueueObject(action);
		}

		private static void QueueObject(object item)
		{
			bool start = false;
			lock (s_lock)
			{
				if (s_count == s_items.Length) Grow();

				int index = s_first + s_count;
				if (index >= s_items.Length) index -= s_items.Length;
				s_items[index] = item;
				++s_count;

				if (s_idle != 0)
				{
					// The thread that is woken is not idle any more from here on, whenever it gets to run:
					// otherwise the next piece of work would count on the same thread.
					--s_idle;
					Monitor.Pulse(s_lock);
				}
				else if (s_threads < MaxThreadsLocked)
				{
					++s_threads;
					start = true;
				}
			}

			if (start) StartThread();
		}

		private static void Grow()
		{
			var items = new object?[s_items.Length * 2];
			for (int i = 0; i != s_count; ++i)
			{
				int index = s_first + i;
				if (index >= s_items.Length) index -= s_items.Length;
				items[i] = s_items[index];
			}
			s_items = items;
			s_first = 0;
		}

		private static void StartThread()
		{
			try
			{
				var thread = new Thread(Work);
				thread.IsBackground = true;
				thread.IsThreadPoolThread = true;
				thread.Start();
			}
			catch (OutOfMemoryException)
			{
				// the system has no more threads to give: the work waits for the threads the pool has
				bool none;
				lock (s_lock) none = --s_threads == 0;
				if (none) throw;
			}
		}

		/// <summary>What the threads of the pool run.</summary>
		private static void Work()
		{
			while (true)
			{
				object item;
				lock (s_lock)
				{
					while (s_count == 0)
					{
						// Queue takes the thread out of the idle ones when it wakes it
						++s_idle;
						Monitor.Wait(s_lock);
					}

					item = s_items[s_first]!;
					s_items[s_first] = null;
					if (++s_first == s_items.Length) s_first = 0;
					--s_count;
				}

				if (item is Action action) action();
				else ((IThreadPoolWorkItem)item).Execute();

				Interlocked.Increment(ref s_completed);
			}
		}

		private sealed class CallbackItem : IThreadPoolWorkItem
		{
			private readonly WaitCallback _callback;
			private readonly object? _state;

			internal CallbackItem(WaitCallback callback, object? state)
			{
				_callback = callback;
				_state = state;
			}

			public void Execute()
			{
				_callback(_state);
			}
		}

		private sealed class CallbackItem<TState> : IThreadPoolWorkItem
		{
			private readonly Action<TState> _callback;
			private readonly TState _state;

			internal CallbackItem(Action<TState> callback, TState state)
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
