using System.Threading.Tasks;

namespace System.Threading
{
	/// <summary>
	/// An event that, once set, lets all threads through until it is reset; waits for a moment without
	/// blocking in the operating system because it is meant for events that are set soon.
	///
	/// Deviations from .NET: there is no WaitHandle property, and the event holds nothing that has to be
	/// released, so Dispose only marks it as disposed.
	/// </summary>
	public class ManualResetEventSlim : IDisposable
	{
		private const int DefaultSpinCount = 10;

		// 1 while the event is set; changed by the native runtime under its lock
		private int _state;
		private readonly int _spinCount;
		private bool _disposed;

		public ManualResetEventSlim() : this(false)
		{
		}

		public ManualResetEventSlim(bool initialState)
		{
			_state = initialState ? 1 : 0;
			_spinCount = SpinWait.IsSingleProcessor ? 1 : DefaultSpinCount;
		}

		/// <summary>spinCount is how often a wait looks at the event before it blocks.</summary>
		public ManualResetEventSlim(bool initialState, int spinCount)
		{
			if (spinCount < 0 || spinCount > 2047) throw new ArgumentOutOfRangeException("spinCount");
			_state = initialState ? 1 : 0;
			_spinCount = spinCount;
		}

		public bool IsSet => Volatile.Read(ref _state) != 0;

		public int SpinCount => _spinCount;

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("ManualResetEventSlim");
		}

		/// <summary>Sets the event: the threads that wait for it, and all that will, carry on.</summary>
		public void Set()
		{
			SyncNative.CountSet(ref _state, 1);
		}

		public void Reset()
		{
			ThrowIfDisposed();
			SyncNative.CountSet(ref _state, 0);
		}

		public void Wait()
		{
			Wait(Timeout.Infinite, CancellationToken.None);
		}

		public void Wait(CancellationToken cancellationToken)
		{
			Wait(Timeout.Infinite, cancellationToken);
		}

		public bool Wait(TimeSpan timeout)
		{
			return Wait(SyncNative.ToMilliseconds(timeout, "timeout"), CancellationToken.None);
		}

		public bool Wait(TimeSpan timeout, CancellationToken cancellationToken)
		{
			return Wait(SyncNative.ToMilliseconds(timeout, "timeout"), cancellationToken);
		}

		public bool Wait(int millisecondsTimeout)
		{
			return Wait(millisecondsTimeout, CancellationToken.None);
		}

		/// <summary>
		/// Waits until the event is set or the time is over; returns whether it was set. Throws an
		/// OperationCanceledException when the token is cancelled first.
		/// </summary>
		public bool Wait(int millisecondsTimeout, CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			cancellationToken.ThrowIfCancellationRequested();
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			if (IsSet) return true;
			if (millisecondsTimeout == 0) return false;

			var spinner = new SpinWait();
			for (int i = 0; i < _spinCount; ++i)
			{
				spinner.SpinOnce(-1);
				if (IsSet) return true;
			}
			return WaitHandle.WaitCount(ref _state, 0, millisecondsTimeout, cancellationToken);
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			_disposed = true;
		}
	}

	/// <summary>
	/// Lets a limited number of threads in at the same time; the light semaphore for use within one program.
	/// Threads are let in in the order they started to wait.
	///
	/// Async code waits with <see cref="WaitAsync()"/>, which takes no thread; those waits are served in their
	/// order too, before threads that wait.
	///
	/// Deviations from .NET: no AvailableWaitHandle, and Dispose only marks the semaphore as disposed.
	/// </summary>
	public class SemaphoreSlim : IDisposable
	{
		// how many more threads may enter; changed by the native runtime under its lock
		private int _count;
		private readonly int _maximumCount;
		private bool _disposed;

		// The waits of WaitAsync that have not been let in, oldest first; guarded by the lock of this object.
		// Read without the lock by Release, which only takes the lock when there are such waits.
		private AsyncWaiter? _firstWaiter;
		private AsyncWaiter? _lastWaiter;

		public SemaphoreSlim(int initialCount) : this(initialCount, int.MaxValue)
		{
		}

		public SemaphoreSlim(int initialCount, int maxCount)
		{
			if (initialCount < 0 || initialCount > maxCount) throw new ArgumentOutOfRangeException("initialCount", "The initialCount argument must be non-negative and less than or equal to the maximumCount.");
			if (maxCount <= 0) throw new ArgumentOutOfRangeException("maxCount", "The maximumCount argument must be a positive number. If a maximum is not required, use the constructor without a maxCount parameter.");

			_count = initialCount;
			_maximumCount = maxCount;
		}

		/// <summary>How many more threads the semaphore lets in right now.</summary>
		public int CurrentCount => Volatile.Read(ref _count);

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("SemaphoreSlim");
		}

		public void Wait()
		{
			Wait(Timeout.Infinite, CancellationToken.None);
		}

		public void Wait(CancellationToken cancellationToken)
		{
			Wait(Timeout.Infinite, cancellationToken);
		}

		public bool Wait(TimeSpan timeout)
		{
			return Wait(SyncNative.ToMilliseconds(timeout, "timeout"), CancellationToken.None);
		}

		public bool Wait(TimeSpan timeout, CancellationToken cancellationToken)
		{
			return Wait(SyncNative.ToMilliseconds(timeout, "timeout"), cancellationToken);
		}

		public bool Wait(int millisecondsTimeout)
		{
			return Wait(millisecondsTimeout, CancellationToken.None);
		}

		/// <summary>
		/// Waits until the semaphore lets the thread in or the time is over; returns whether the thread is in.
		/// Throws an OperationCanceledException when the token is cancelled first.
		/// </summary>
		public bool Wait(int millisecondsTimeout, CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			cancellationToken.ThrowIfCancellationRequested();

			return WaitHandle.WaitCount(ref _count, 1, millisecondsTimeout, cancellationToken);
		}

		/// <summary>Lets one more thread in. Returns the count before the call.</summary>
		public int Release()
		{
			return Release(1);
		}

		/// <summary>Lets the given number of threads in. Returns the count before the call.</summary>
		public int Release(int releaseCount)
		{
			ThrowIfDisposed();
			if (releaseCount < 1) throw new ArgumentOutOfRangeException("releaseCount", "The releaseCount argument must be greater than zero.");

			int previous = SyncNative.CountAdd(ref _count, releaseCount, _maximumCount);
			if (previous < 0) throw new SemaphoreFullException();

			// WaitAsync adds its wait before it looks at the count, and the count was raised before this
			// looks for waits: one of the two sees the other
			if (Volatile.Read(ref _firstWaiter) != null) ServeWaiters();
			return previous;
		}

		/// <summary>Lets waits of WaitAsync in for as long as the count allows.</summary>
		private void ServeWaiters()
		{
			while (true)
			{
				AsyncWaiter? waiter;
				lock (this)
				{
					waiter = _firstWaiter;
					if (waiter == null) return;
					if (SyncNative.CountWait(ref _count, 1, 0) != SyncNative.Ok) return;
					RemoveWaiter(waiter);
				}
				waiter.Complete(true);
			}
		}

		/// <summary>Takes a wait out of the list. Called with the lock held. Returns false when it is not in the list any more.</summary>
		private bool RemoveWaiter(AsyncWaiter waiter)
		{
			if (!waiter.Queued) return false;

			if (waiter.Previous != null) waiter.Previous.Next = waiter.Next;
			else _firstWaiter = waiter.Next;
			if (waiter.Next != null) waiter.Next.Previous = waiter.Previous;
			else _lastWaiter = waiter.Previous;

			waiter.Next = null;
			waiter.Previous = null;
			waiter.Queued = false;
			return true;
		}

		/// <summary>A task that completes when the semaphore lets the caller in.</summary>
		public Task WaitAsync() => WaitAsync(Timeout.Infinite, CancellationToken.None);

		public Task WaitAsync(CancellationToken cancellationToken) => WaitAsync(Timeout.Infinite, cancellationToken);

		public Task<bool> WaitAsync(int millisecondsTimeout) => WaitAsync(millisecondsTimeout, CancellationToken.None);

		public Task<bool> WaitAsync(TimeSpan timeout) => WaitAsync(SyncNative.ToMilliseconds(timeout, "timeout"), CancellationToken.None);

		public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) => WaitAsync(SyncNative.ToMilliseconds(timeout, "timeout"), cancellationToken);

		/// <summary>
		/// A task that completes with true when the semaphore lets the caller in, with false when the time is
		/// over first, and as cancelled when the token is cancelled first.
		/// </summary>
		public Task<bool> WaitAsync(int millisecondsTimeout, CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<bool>(cancellationToken);

			AsyncWaiter waiter;
			lock (this)
			{
				// in line behind the waits that are there already
				if (_firstWaiter == null && SyncNative.CountWait(ref _count, 1, 0) == SyncNative.Ok) return s_entered;
				if (millisecondsTimeout == 0) return s_notEntered;

				waiter = new AsyncWaiter(this, cancellationToken);
				waiter.Previous = _lastWaiter;
				if (_lastWaiter != null) _lastWaiter.Next = waiter;
				else Volatile.Write(ref _firstWaiter, waiter);
				_lastWaiter = waiter;
				waiter.Queued = true;
			}

			// a Release that came before the wait was in the list did not see it
			ServeWaiters();
			waiter.Begin(millisecondsTimeout);
			return waiter;
		}

		private static readonly Task<bool> s_entered = Task.FromResult(true);
		private static readonly Task<bool> s_notEntered = Task.FromResult(false);

		/// <summary>A wait of WaitAsync that could not be let in at once; also its task.</summary>
		private sealed class AsyncWaiter : Task<bool>
		{
			private static readonly Action<object?> s_canceled = Canceled;

			private readonly SemaphoreSlim _semaphore;
			private readonly CancellationToken _cancellationToken;
			private Limit? _limit;
			private CancellationTokenRegistration _registration;

			// the list of the semaphore, guarded by its lock
			internal AsyncWaiter? Next;
			internal AsyncWaiter? Previous;
			internal bool Queued;

			// the code that awaits is not run by the thread that calls Release, like in .NET
			internal AsyncWaiter(SemaphoreSlim semaphore, CancellationToken cancellationToken) : base(TaskCreationOptions.RunContinuationsAsynchronously, null)
			{
				_semaphore = semaphore;
				_cancellationToken = cancellationToken;
			}

			/// <summary>Starts the time limit and listens to the token.</summary>
			internal void Begin(int millisecondsTimeout)
			{
				if (millisecondsTimeout != Timeout.Infinite)
				{
					_limit = new Limit(this);
					TimerQueue.Schedule(_limit, millisecondsTimeout, 0);
				}
				if (_cancellationToken.CanBeCanceled) _registration = _cancellationToken.UnsafeRegister(s_canceled, this);

				// the wait may have ended before everything was in place
				if (IsCompleted) Release();
			}

			private void Release()
			{
				Limit? limit = _limit;
				if (limit != null) TimerQueue.Cancel(limit);
				_registration.Dispose();
			}

			/// <summary>Ends the wait, which has been taken out of the list.</summary>
			internal void Complete(bool entered)
			{
				if (TrySetResult(entered)) Release();
			}

			private bool Leave()
			{
				lock (_semaphore) return _semaphore.RemoveWaiter(this);
			}

			private static void Canceled(object? state)
			{
				var waiter = (AsyncWaiter)state!;
				if (waiter.Leave() && waiter.TrySetCanceled(waiter._cancellationToken, null))
				{
					Limit? limit = waiter._limit;
					if (limit != null) TimerQueue.Cancel(limit);
				}
			}

			private sealed class Limit : TimerQueueEntry
			{
				private readonly AsyncWaiter _waiter;

				internal Limit(AsyncWaiter waiter)
				{
					_waiter = waiter;
				}

				internal override void Fire()
				{
					AsyncWaiter waiter = _waiter;
					if (waiter.Leave() && waiter.TrySetResult(false)) waiter._registration.Dispose();
				}
			}
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			_disposed = true;
		}
	}

	/// <summary>
	/// An event that is set once it has been signaled a given number of times, for a thread that waits for
	/// several others to finish.
	///
	/// Deviations from .NET: no WaitHandle property; Dispose only marks the event as disposed.
	/// </summary>
	public class CountdownEvent : IDisposable
	{
		private int _initialCount;

		// how many signals are still missing; changed with Interlocked
		private int _currentCount;

		// 1 once the count is zero; changed by the native runtime under its lock
		private int _done;
		private bool _disposed;

		public CountdownEvent(int initialCount)
		{
			if (initialCount < 0) throw new ArgumentOutOfRangeException("initialCount");

			_initialCount = initialCount;
			_currentCount = initialCount;
			_done = initialCount == 0 ? 1 : 0;
		}

		/// <summary>The signals still missing.</summary>
		public int CurrentCount
		{
			get
			{
				int count = Volatile.Read(ref _currentCount);
				return count < 0 ? 0 : count;
			}
		}

		public int InitialCount => _initialCount;

		public bool IsSet => Volatile.Read(ref _currentCount) <= 0;

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("CountdownEvent");
		}

		/// <summary>Counts one signal. Returns whether the event became set.</summary>
		public bool Signal()
		{
			return Signal(1);
		}

		/// <summary>Counts several signals at once. Returns whether the event became set.</summary>
		public bool Signal(int signalCount)
		{
			if (signalCount <= 0) throw new ArgumentOutOfRangeException("signalCount");
			ThrowIfDisposed();

			int observed = Volatile.Read(ref _currentCount);
			while (true)
			{
				if (observed < signalCount) throw new InvalidOperationException("Invalid attempt made to decrement the event's count below zero.");

				int previous = Interlocked.CompareExchange(ref _currentCount, observed - signalCount, observed);
				if (previous == observed) break;
				observed = previous;
			}

			if (observed != signalCount) return false;
			SyncNative.CountSet(ref _done, 1);
			return true;
		}

		/// <summary>Makes the event wait for one more signal.</summary>
		public void AddCount()
		{
			AddCount(1);
		}

		public void AddCount(int signalCount)
		{
			if (!TryAddCount(signalCount)) throw new InvalidOperationException("The event is already signaled and cannot be incremented.");
		}

		public bool TryAddCount()
		{
			return TryAddCount(1);
		}

		/// <summary>Makes the event wait for more signals, unless it is set already. Returns whether it did.</summary>
		public bool TryAddCount(int signalCount)
		{
			if (signalCount <= 0) throw new ArgumentOutOfRangeException("signalCount");
			ThrowIfDisposed();

			int observed = Volatile.Read(ref _currentCount);
			while (true)
			{
				if (observed <= 0) return false;
				if (observed > int.MaxValue - signalCount) throw new InvalidOperationException("The increment operation would cause the CurrentCount to overflow.");

				int previous = Interlocked.CompareExchange(ref _currentCount, observed + signalCount, observed);
				if (previous == observed) return true;
				observed = previous;
			}
		}

		/// <summary>Starts over with the initial count.</summary>
		public void Reset()
		{
			Reset(_initialCount);
		}

		/// <summary>Starts over with a new initial count. Must not be called while other threads signal the event.</summary>
		public void Reset(int count)
		{
			ThrowIfDisposed();
			if (count < 0) throw new ArgumentOutOfRangeException("count");

			_initialCount = count;
			Volatile.Write(ref _currentCount, count);
			SyncNative.CountSet(ref _done, count == 0 ? 1 : 0);
		}

		public void Wait()
		{
			Wait(Timeout.Infinite, CancellationToken.None);
		}

		public void Wait(CancellationToken cancellationToken)
		{
			Wait(Timeout.Infinite, cancellationToken);
		}

		public bool Wait(TimeSpan timeout)
		{
			return Wait(SyncNative.ToMilliseconds(timeout, "timeout"), CancellationToken.None);
		}

		public bool Wait(TimeSpan timeout, CancellationToken cancellationToken)
		{
			return Wait(SyncNative.ToMilliseconds(timeout, "timeout"), cancellationToken);
		}

		public bool Wait(int millisecondsTimeout)
		{
			return Wait(millisecondsTimeout, CancellationToken.None);
		}

		/// <summary>
		/// Waits until the event is set or the time is over; returns whether it was set. Throws an
		/// OperationCanceledException when the token is cancelled first.
		/// </summary>
		public bool Wait(int millisecondsTimeout, CancellationToken cancellationToken)
		{
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			ThrowIfDisposed();
			cancellationToken.ThrowIfCancellationRequested();

			return WaitHandle.WaitCount(ref _done, 0, millisecondsTimeout, cancellationToken);
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			_disposed = true;
		}
	}

	/// <summary>
	/// Lets several threads work in phases: each thread calls <see cref="SignalAndWait()"/> when it is done
	/// with a phase, and all of them carry on with the next one when the last thread has arrived.
	///
	/// Deviations from .NET: waits cannot be cancelled (there are no overloads with a CancellationToken), and
	/// a thread that gives up waiting after a timeout is not counted as arrived any more.
	/// </summary>
	public class Barrier : IDisposable
	{
		private readonly object _lock = new object();
		private readonly Action<Barrier>? _postPhaseAction;

		private int _participantCount;

		// threads that have arrived at the end of the current phase
		private int _arrived;
		private long _phase;

		// what the post-phase action of the phase before _failedPhase + 1 threw
		private Exception? _failure;
		private long _failedPhase = -1;

		private bool _inPostPhaseAction;
		private bool _disposed;

		public Barrier(int participantCount) : this(participantCount, null)
		{
		}

		/// <summary>The action runs after each phase, on the thread that arrived last, while the others still wait.</summary>
		public Barrier(int participantCount, Action<Barrier>? postPhaseAction)
		{
			if (participantCount < 0 || participantCount > short.MaxValue) throw new ArgumentOutOfRangeException("participantCount");
			_participantCount = participantCount;
			_postPhaseAction = postPhaseAction;
		}

		public int ParticipantCount => _participantCount;

		/// <summary>The threads that have not arrived at the end of the current phase yet.</summary>
		public int ParticipantsRemaining
		{
			get
			{
				lock (_lock) return _participantCount - _arrived;
			}
		}

		public long CurrentPhaseNumber
		{
			get
			{
				lock (_lock) return _phase;
			}
		}

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("Barrier");
		}

		/// <summary>Adds a thread to the ones the barrier waits for. Returns the number of the current phase.</summary>
		public long AddParticipant()
		{
			return AddParticipants(1);
		}

		public long AddParticipants(int participantCount)
		{
			ThrowIfDisposed();
			if (participantCount < 1) throw new ArgumentOutOfRangeException("participantCount");

			lock (_lock)
			{
				if (_inPostPhaseAction) throw new InvalidOperationException("This method may not be called from within the postPhaseAction.");
				if (participantCount > short.MaxValue - _participantCount) throw new ArgumentOutOfRangeException("participantCount");
				_participantCount += participantCount;
				return _phase;
			}
		}

		public void RemoveParticipant()
		{
			RemoveParticipants(1);
		}

		/// <summary>The barrier stops waiting for that many threads; the phase ends when all others have arrived.</summary>
		public void RemoveParticipants(int participantCount)
		{
			ThrowIfDisposed();
			if (participantCount < 1) throw new ArgumentOutOfRangeException("participantCount");

			lock (_lock)
			{
				if (_inPostPhaseAction) throw new InvalidOperationException("This method may not be called from within the postPhaseAction.");
				if (participantCount > _participantCount) throw new ArgumentOutOfRangeException("participantCount", "The participantCount argument must be less than or equal the number of participants.");
				if (_participantCount - participantCount < _arrived) throw new InvalidOperationException("The participantCount argument is greater than the number of participants that haven't yet arrived at the barrier in this phase.");

				_participantCount -= participantCount;
				if (_participantCount != 0 && _arrived == _participantCount) FinishPhase();
			}
		}

		/// <summary>Tells the barrier that the thread is done with the phase and waits for the other threads.</summary>
		public void SignalAndWait()
		{
			SignalAndWait(Timeout.Infinite);
		}

		public bool SignalAndWait(TimeSpan timeout)
		{
			return SignalAndWait(SyncNative.ToMilliseconds(timeout, "timeout"));
		}

		/// <summary>
		/// Like <see cref="SignalAndWait()"/>, but gives up when the time is over; returns whether all threads
		/// arrived. Throws a <see cref="BarrierPostPhaseException"/> when the post-phase action failed.
		/// </summary>
		public bool SignalAndWait(int millisecondsTimeout)
		{
			ThrowIfDisposed();
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			lock (_lock)
			{
				if (_inPostPhaseAction) throw new InvalidOperationException("This method may not be called from within the postPhaseAction.");
				if (_participantCount == 0) throw new InvalidOperationException("The barrier has no registered participants.");
				if (_arrived == _participantCount) throw new InvalidOperationException("The number of threads using the barrier exceeded the total number of registered participants.");

				long phase = _phase;
				if (++_arrived == _participantCount)
				{
					FinishPhase();
				}
				else
				{
					var clock = new TimeoutClock(millisecondsTimeout);
					while (_phase == phase)
					{
						int remaining = clock.Remaining;
						if (remaining == 0)
						{
							--_arrived;
							return false;
						}
						Monitor.Wait(_lock, remaining);
					}
				}

				if (_failedPhase == phase) throw new BarrierPostPhaseException(_failure);
				return true;
			}
		}

		/// <summary>Called with the lock held when the last thread has arrived.</summary>
		private void FinishPhase()
		{
			if (_postPhaseAction != null)
			{
				_inPostPhaseAction = true;
				try
				{
					_postPhaseAction(this);
				}
				catch (Exception exception)
				{
					_failure = exception;
					_failedPhase = _phase;
				}
				_inPostPhaseAction = false;
			}

			_arrived = 0;
			++_phase;
			Monitor.PulseAll(_lock);
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (_inPostPhaseAction) throw new InvalidOperationException("This method may not be called from within the postPhaseAction.");
			_disposed = true;
		}
	}
}
