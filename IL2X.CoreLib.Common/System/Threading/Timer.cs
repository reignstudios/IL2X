using System.Threading.Tasks;

namespace System.Threading
{
	public delegate void TimerCallback(object? state);

	/// <summary>Something that happens at a time: an entry of the <see cref="TimerQueue"/>.</summary>
	internal abstract class TimerQueueEntry
	{
		// the state of the entry in the queue, guarded by the lock of the queue
		internal long Due;
		internal long Period;
		internal int Index = -1;

		/// <summary>
		/// Called on the thread of the timers when the time has come. Must be short and must not block: what
		/// takes longer or is code of the program goes to the thread pool.
		/// </summary>
		internal abstract void Fire();
	}

	/// <summary>
	/// What happens later: the entries of all timers, delays and time limits of the program, and the one
	/// thread that waits for the next of them. The thread is started with the first entry and is a
	/// background thread, so it does not keep the program running.
	/// </summary>
	internal static class TimerQueue
	{
		private static readonly object s_lock = new object();

		// a heap: the entry that is due first is the first one; guarded by s_lock like all that follows
		private static TimerQueueEntry?[] s_entries = new TimerQueueEntry?[16];
		private static int s_count;
		private static bool s_started;

		/// <summary>Milliseconds on the clock the queue uses, which never goes backwards.</summary>
		internal static long Now => TimeoutClock.Now;

		internal static int Count
		{
			get
			{
				lock (s_lock) return s_count;
			}
		}

		/// <summary>
		/// Has the entry fire in the given number of milliseconds, and with a period every so many
		/// milliseconds from then on. An entry that is in the queue gets the new times.
		/// </summary>
		internal static void Schedule(TimerQueueEntry entry, long milliseconds, long period)
		{
			bool start = false;
			lock (s_lock)
			{
				if (entry.Index >= 0) RemoveAt(entry.Index);

				entry.Due = Now + milliseconds;
				entry.Period = period;
				Insert(entry);

				if (!s_started)
				{
					s_started = true;
					start = true;
				}
				else if (entry.Index == 0)
				{
					// the thread waits for an entry that is due later
					Monitor.Pulse(s_lock);
				}
			}

			if (start)
			{
				var thread = new Thread(Run);
				thread.IsBackground = true;
				thread.Name = "Timers";
				thread.Start();
			}
		}

		/// <summary>Takes the entry out of the queue. Returns false when it was not in it: it has fired, or fires right now.</summary>
		internal static bool Cancel(TimerQueueEntry entry)
		{
			lock (s_lock)
			{
				if (entry.Index < 0) return false;
				RemoveAt(entry.Index);
				return true;
			}
		}

		private static void Run()
		{
			// what completes on this thread is never continued on it
			Thread.CurrentThread.ContinuationDepth = AwaitContinuation.NeverInline;

			while (true)
			{
				TimerQueueEntry entry;
				lock (s_lock)
				{
					while (true)
					{
						if (s_count == 0)
						{
							Monitor.Wait(s_lock);
							continue;
						}

						TimerQueueEntry first = s_entries[0]!;
						long now = Now;
						long wait = first.Due - now;
						if (wait <= 0)
						{
							RemoveAt(0);
							if (first.Period > 0)
							{
								// from the time it was due, unless that is too long ago to catch up
								first.Due = first.Due + first.Period > now ? first.Due + first.Period : now + first.Period;
								Insert(first);
							}
							entry = first;
							break;
						}
						Monitor.Wait(s_lock, wait > int.MaxValue ? int.MaxValue : (int)wait);
					}
				}
				entry.Fire();
			}
		}

		private static void Insert(TimerQueueEntry entry)
		{
			if (s_count == s_entries.Length)
			{
				var entries = new TimerQueueEntry?[s_entries.Length * 2];
				Array.Copy(s_entries, entries, s_count);
				s_entries = entries;
			}

			int index = s_count++;
			s_entries[index] = entry;
			entry.Index = index;
			MoveUp(index);
		}

		private static void RemoveAt(int index)
		{
			TimerQueueEntry entry = s_entries[index]!;
			entry.Index = -1;

			int last = --s_count;
			TimerQueueEntry moved = s_entries[last]!;
			s_entries[last] = null;
			if (index == last) return;

			s_entries[index] = moved;
			moved.Index = index;
			MoveUp(index);
			MoveDown(moved.Index);
		}

		private static void MoveUp(int index)
		{
			TimerQueueEntry entry = s_entries[index]!;
			while (index > 0)
			{
				int parent = (index - 1) / 2;
				TimerQueueEntry other = s_entries[parent]!;
				if (other.Due <= entry.Due) break;

				s_entries[index] = other;
				other.Index = index;
				index = parent;
			}
			s_entries[index] = entry;
			entry.Index = index;
		}

		private static void MoveDown(int index)
		{
			TimerQueueEntry entry = s_entries[index]!;
			while (true)
			{
				int child = index * 2 + 1;
				if (child >= s_count) break;
				if (child + 1 < s_count && s_entries[child + 1]!.Due < s_entries[child]!.Due) ++child;

				TimerQueueEntry other = s_entries[child]!;
				if (entry.Due <= other.Due) break;

				s_entries[index] = other;
				other.Index = index;
				index = child;
			}
			s_entries[index] = entry;
			entry.Index = index;
		}
	}

	/// <summary>
	/// Calls a method on a thread of the thread pool after a time, once or again and again.
	///
	/// Deviations from .NET:
	/// - A timer runs until it is disposed, also when the program does not keep it: .NET stops a timer that
	///   the garbage collector has found unused, which needs finalizers.
	/// - Times are in milliseconds and limited to int.MaxValue milliseconds for periods longer than that.
	/// - Dispose(WaitHandle) is not there; DisposeAsync does not wait for a callback that is running.
	/// </summary>
	public sealed class Timer : IDisposable, IAsyncDisposable
	{
		private const long MaxTime = 4294967294;

		private readonly Entry _entry;

		/// <summary>A timer that is not running until <see cref="Change(int, int)"/> starts it; its state is the timer itself.</summary>
		public Timer(TimerCallback callback)
		{
			if (callback == null) throw new ArgumentNullException("callback");
			_entry = new Entry(callback, this);
		}

		/// <summary>
		/// A timer that calls the callback after dueTime milliseconds and every period milliseconds from then
		/// on. Timeout.Infinite as the due time does not start it; as the period (or 0) it fires once.
		/// </summary>
		public Timer(TimerCallback callback, object? state, int dueTime, int period)
		{
			if (callback == null) throw new ArgumentNullException("callback");
			if (dueTime < -1) throw new ArgumentOutOfRangeException("dueTime");
			if (period < -1) throw new ArgumentOutOfRangeException("period");

			_entry = new Entry(callback, state);
			_entry.Change(dueTime, period);
		}

		public Timer(TimerCallback callback, object? state, long dueTime, long period)
		{
			if (callback == null) throw new ArgumentNullException("callback");
			if (dueTime < -1 || dueTime > MaxTime) throw new ArgumentOutOfRangeException("dueTime");
			if (period < -1 || period > MaxTime) throw new ArgumentOutOfRangeException("period");

			_entry = new Entry(callback, state);
			_entry.Change(dueTime, period);
		}

		public Timer(TimerCallback callback, object? state, uint dueTime, uint period)
			: this(callback, state, dueTime == uint.MaxValue ? -1L : dueTime, period == uint.MaxValue ? -1L : period)
		{
		}

		public Timer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
			: this(callback, state, (long)dueTime.TotalMilliseconds, (long)period.TotalMilliseconds)
		{
		}

		/// <summary>The timers of the program that are waiting for their time.</summary>
		public static long ActiveCount => TimerQueue.Count;

		/// <summary>Sets the times anew, like the constructor. Returns false when the timer was disposed.</summary>
		public bool Change(int dueTime, int period)
		{
			if (dueTime < -1) throw new ArgumentOutOfRangeException("dueTime");
			if (period < -1) throw new ArgumentOutOfRangeException("period");
			return _entry.Change(dueTime, period);
		}

		public bool Change(long dueTime, long period)
		{
			if (dueTime < -1 || dueTime > MaxTime) throw new ArgumentOutOfRangeException("dueTime");
			if (period < -1 || period > MaxTime) throw new ArgumentOutOfRangeException("period");
			return _entry.Change(dueTime, period);
		}

		public bool Change(uint dueTime, uint period)
		{
			return Change(dueTime == uint.MaxValue ? -1L : dueTime, period == uint.MaxValue ? -1L : period);
		}

		public bool Change(TimeSpan dueTime, TimeSpan period)
		{
			return Change((long)dueTime.TotalMilliseconds, (long)period.TotalMilliseconds);
		}

		/// <summary>Stops the timer for good. A callback that is running or already queued to the thread pool is not waited for.</summary>
		public void Dispose()
		{
			_entry.Close();
		}

		public ValueTask DisposeAsync()
		{
			_entry.Close();
			return default;
		}

		private sealed class Entry : TimerQueueEntry, IThreadPoolWorkItem
		{
			private readonly TimerCallback _callback;
			private readonly object? _state;
			private volatile bool _closed;

			internal Entry(TimerCallback callback, object? state)
			{
				_callback = callback;
				_state = state;
			}

			internal bool Change(long dueTime, long period)
			{
				// Close and Change of other threads one after the other
				lock (this)
				{
					if (_closed) return false;

					if (dueTime == Timeout.Infinite) TimerQueue.Cancel(this);
					else TimerQueue.Schedule(this, dueTime, period == Timeout.Infinite ? 0 : period);
					return true;
				}
			}

			internal void Close()
			{
				lock (this)
				{
					_closed = true;
					TimerQueue.Cancel(this);
				}
			}

			internal override void Fire()
			{
				ThreadPool.Queue(this);
			}

			public void Execute()
			{
				if (!_closed) _callback(_state);
			}
		}
	}

	/// <summary>
	/// A timer for async code: <see cref="WaitForNextTickAsync"/> completes once per period. Ticks that pass
	/// while nobody waits are not counted: one of them is remembered.
	/// </summary>
	public sealed class PeriodicTimer : IDisposable
	{
		private readonly Entry _entry;

		public PeriodicTimer(TimeSpan period)
		{
			long milliseconds = (long)period.TotalMilliseconds;
			if (milliseconds < 1 || milliseconds > 4294967294) throw new ArgumentOutOfRangeException("period");

			_entry = new Entry();
			TimerQueue.Schedule(_entry, milliseconds, milliseconds);
		}

		/// <summary>
		/// Waits for the next tick: true when it came, false when the timer was disposed. Only one wait at a
		/// time is allowed. The wait ends as cancelled when the token is cancelled first.
		/// </summary>
		public ValueTask<bool> WaitForNextTickAsync(CancellationToken cancellationToken = default)
		{
			return _entry.Wait(cancellationToken);
		}

		/// <summary>Stops the timer; a wait that is going on ends with false.</summary>
		public void Dispose()
		{
			_entry.Close();
		}

		private sealed class Entry : TimerQueueEntry
		{
			private static readonly Action<object?> s_canceled = Canceled;

			// guarded by the lock of this object
			private bool _ticked;
			private bool _closed;
			private TaskCompletionSource<bool>? _waiter;
			private CancellationToken _waiterToken;
			private CancellationTokenRegistration _registration;

			internal ValueTask<bool> Wait(CancellationToken cancellationToken)
			{
				TaskCompletionSource<bool> waiter;
				lock (this)
				{
					if (_waiter != null) throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
					if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<bool>(cancellationToken);
					if (_ticked)
					{
						_ticked = false;
						return new ValueTask<bool>(true);
					}
					if (_closed) return new ValueTask<bool>(false);

					waiter = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
					_waiter = waiter;
					_waiterToken = cancellationToken;
				}

				if (cancellationToken.CanBeCanceled)
				{
					CancellationTokenRegistration registration = cancellationToken.UnsafeRegister(s_canceled, this);
					bool waiting;
					lock (this)
					{
						waiting = _waiter == waiter;
						if (waiting) _registration = registration;
					}
					if (!waiting) registration.Dispose();
				}
				return new ValueTask<bool>(waiter.Task);
			}

			/// <summary>Ends the wait that is going on, if there is one. Called with the lock held.</summary>
			private TaskCompletionSource<bool>? TakeWaiter(out CancellationTokenRegistration registration)
			{
				TaskCompletionSource<bool>? waiter = _waiter;
				registration = _registration;
				_waiter = null;
				_registration = default;
				return waiter;
			}

			internal override void Fire()
			{
				TaskCompletionSource<bool>? waiter;
				CancellationTokenRegistration registration;
				lock (this)
				{
					if (_closed) return;
					waiter = TakeWaiter(out registration);
					if (waiter == null) _ticked = true;
				}

				if (waiter != null)
				{
					registration.Dispose();
					waiter.TrySetResult(true);
				}
			}

			internal void Close()
			{
				TaskCompletionSource<bool>? waiter;
				CancellationTokenRegistration registration;
				lock (this)
				{
					_closed = true;
					waiter = TakeWaiter(out registration);
				}
				TimerQueue.Cancel(this);

				if (waiter != null)
				{
					registration.Dispose();
					waiter.TrySetResult(false);
				}
			}

			private static void Canceled(object? state)
			{
				var entry = (Entry)state!;
				TaskCompletionSource<bool>? waiter;
				CancellationToken token;
				lock (entry)
				{
					token = entry._waiterToken;
					waiter = entry.TakeWaiter(out _);
				}
				if (waiter != null) waiter.TrySetCanceled(token);
			}
		}
	}
}
