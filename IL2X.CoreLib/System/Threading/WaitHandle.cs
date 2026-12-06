namespace System.Threading
{
	/// <summary>
	/// The base of the objects threads wait for: events, semaphores and mutexes.
	///
	/// They are not objects of the operating system here. The state of a wait handle is a counter in the
	/// handle itself, and the native runtime (il2x_sync.c) keeps the threads that wait for it in a queue for
	/// as long as they wait. So there is nothing to release: <see cref="Dispose()"/> and <see cref="Close"/>
	/// only mark the handle as closed, and handles that are never disposed leak nothing.
	///
	/// Deviations from .NET:
	/// - No named (system wide) handles, no SafeWaitHandle or Handle, and a subclass cannot bring a handle of
	///   the operating system: a type derived from WaitHandle outside the core library cannot be waited for.
	/// - <see cref="WaitAll(WaitHandle[], int)"/> takes the handles one after the other, in the order of the
	///   array, instead of all at once; see there.
	/// - Waits cannot be interrupted, and a mutex whose thread ended is not reported as abandoned.
	/// - In a program that never starts a thread, waiting for a handle that is not signaled returns false
	///   when the time is over; without a timeout the program hangs, like it would in .NET.
	/// </summary>
	public abstract class WaitHandle : IDisposable
	{
		/// <summary>What <see cref="WaitAny(WaitHandle[], int)"/> returns when the time ran out.</summary>
		public const int WaitTimeout = 0x102;

		private const int MaxWaitHandles = 64;

		private bool _disposed;

		protected WaitHandle()
		{
		}

		/// <summary>Waits for the handle; a timeout of 0 only looks whether it is signaled.</summary>
		internal virtual bool WaitOneCore(int millisecondsTimeout)
		{
			throw new NotSupportedException("Only the wait handles of the core library can be waited for.");
		}

		/// <summary>Gives back what a successful <see cref="WaitOneCore"/> took.</summary>
		internal virtual void UndoWait()
		{
		}

		/// <summary>What SignalAndWait does to the handle it signals: sets an event, releases a semaphore or a mutex.</summary>
		internal virtual void Signal()
		{
			throw new NotSupportedException("Only the wait handles of the core library can be signaled.");
		}

		/// <summary>Waits for a counter of the native runtime and takes <paramref name="take"/> from it.</summary>
		internal static bool WaitCount(ref int count, int take, int millisecondsTimeout)
		{
			int result = SyncNative.CountWait(ref count, take, millisecondsTimeout);
			if (result == SyncNative.Alone)
			{
				// no thread exists that could raise the counter
				SyncNative.WaitAlone(millisecondsTimeout);
				return false;
			}
			return result == SyncNative.Ok;
		}

		/// <summary>
		/// Like <see cref="WaitCount(ref int, int, int)"/>, but the wait ends with an OperationCanceledException
		/// when the token is cancelled.
		/// </summary>
		internal static bool WaitCount(ref int count, int take, int millisecondsTimeout, CancellationToken token)
		{
			CancellationTokenSource? source = token.Source;
			if (source == null) return WaitCount(ref count, take, millisecondsTimeout);

			// from here on the native runtime tells this thread whenever a counter is raised: the one it waits
			// for, or the one of the source of the token
			var clock = new TimeoutClock(millisecondsTimeout);
			int ticket = SyncNative.AnyBegin();
			try
			{
				while (true)
				{
					if (source.IsSignaled) token.ThrowIfCancellationRequested();
					if (SyncNative.CountWait(ref count, take, 0) == SyncNative.Ok) return true;

					int remaining = clock.Remaining;
					if (remaining == 0) return false;

					int next = SyncNative.AnyWait(ticket, remaining);
					if (next < 0)
					{
						// a program without threads: nobody is there to raise the counter or to cancel
						SyncNative.WaitAlone(remaining);
						return false;
					}
					ticket = next;
				}
			}
			finally
			{
				SyncNative.AnyEnd();
			}
		}

		internal void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(null, "Safe handle has been closed.");
		}

		/// <summary>Waits until the handle is signaled.</summary>
		public virtual bool WaitOne()
		{
			return WaitOne(Timeout.Infinite);
		}

		/// <summary>Waits until the handle is signaled or the time is over. Returns whether it was signaled.</summary>
		public virtual bool WaitOne(int millisecondsTimeout)
		{
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			ThrowIfDisposed();
			return WaitOneCore(millisecondsTimeout);
		}

		public virtual bool WaitOne(TimeSpan timeout)
		{
			return WaitOne(SyncNative.ToMilliseconds(timeout, "timeout"));
		}

		/// <summary>The exitContext parameter has no meaning without remoting contexts.</summary>
		public virtual bool WaitOne(int millisecondsTimeout, bool exitContext)
		{
			return WaitOne(millisecondsTimeout);
		}

		/// <summary>The exitContext parameter has no meaning without remoting contexts.</summary>
		public virtual bool WaitOne(TimeSpan timeout, bool exitContext)
		{
			return WaitOne(timeout);
		}

		public virtual void Close()
		{
			Dispose();
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool explicitDisposing)
		{
			_disposed = true;
		}

		// ---- several handles ----

		private static void Validate(WaitHandle[] waitHandles)
		{
			if (waitHandles == null) throw new ArgumentNullException("waitHandles");
			if (waitHandles.Length == 0) throw new ArgumentException("Waithandle array may not be empty.", "waitHandles");
			if (waitHandles.Length > MaxWaitHandles) throw new NotSupportedException("The number of WaitHandles must be less than or equal to 64.");

			for (int i = 0; i != waitHandles.Length; ++i)
			{
				WaitHandle handle = waitHandles[i];
				if (handle == null) throw new ArgumentNullException("waitHandles[" + i.ToString() + "]", "At least one element in the specified array was null.");
				handle.ThrowIfDisposed();
			}
		}

		public static bool WaitAll(WaitHandle[] waitHandles)
		{
			return WaitAll(waitHandles, Timeout.Infinite);
		}

		public static bool WaitAll(WaitHandle[] waitHandles, TimeSpan timeout)
		{
			return WaitAll(waitHandles, SyncNative.ToMilliseconds(timeout, "timeout"));
		}

		/// <summary>
		/// Waits until all handles are signaled or the time is over. Returns whether they all were.
		///
		/// Deviation from .NET: the handles are waited for one after the other, in the order of the array, and
		/// each is taken when its turn comes (an event that resets itself is reset, a semaphore entered, a
		/// mutex locked) instead of all in one step once every handle is signaled. When the time runs out, what
		/// was taken is given back. The result is the same unless other threads depend on a handle staying
		/// signaled while this thread waits for the rest. The array may hold a handle twice, which .NET rejects.
		/// </summary>
		public static bool WaitAll(WaitHandle[] waitHandles, int millisecondsTimeout)
		{
			Validate(waitHandles);
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			var clock = new TimeoutClock(millisecondsTimeout);
			for (int i = 0; i != waitHandles.Length; ++i)
			{
				if (waitHandles[i].WaitOneCore(clock.Remaining)) continue;

				while (i != 0) waitHandles[--i].UndoWait();
				return false;
			}
			return true;
		}

		public static bool WaitAll(WaitHandle[] waitHandles, int millisecondsTimeout, bool exitContext)
		{
			return WaitAll(waitHandles, millisecondsTimeout);
		}

		public static bool WaitAll(WaitHandle[] waitHandles, TimeSpan timeout, bool exitContext)
		{
			return WaitAll(waitHandles, timeout);
		}

		public static int WaitAny(WaitHandle[] waitHandles)
		{
			return WaitAny(waitHandles, Timeout.Infinite);
		}

		public static int WaitAny(WaitHandle[] waitHandles, TimeSpan timeout)
		{
			return WaitAny(waitHandles, SyncNative.ToMilliseconds(timeout, "timeout"));
		}

		/// <summary>
		/// Waits until one of the handles is signaled and takes it. Returns its index, the lowest one when
		/// several are signaled, or <see cref="WaitTimeout"/> when the time ran out.
		/// </summary>
		public static int WaitAny(WaitHandle[] waitHandles, int millisecondsTimeout)
		{
			Validate(waitHandles);
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			// from here on the native runtime tells this thread whenever a handle is signaled
			var clock = new TimeoutClock(millisecondsTimeout);
			int ticket = SyncNative.AnyBegin();
			try
			{
				while (true)
				{
					for (int i = 0; i != waitHandles.Length; ++i)
					{
						if (waitHandles[i].WaitOneCore(0)) return i;
					}

					int remaining = clock.Remaining;
					if (remaining == 0) return WaitTimeout;

					int next = SyncNative.AnyWait(ticket, remaining);
					if (next < 0)
					{
						// a program without threads: nobody is there to signal a handle
						SyncNative.WaitAlone(remaining);
						return WaitTimeout;
					}
					ticket = next;
				}
			}
			finally
			{
				SyncNative.AnyEnd();
			}
		}

		public static int WaitAny(WaitHandle[] waitHandles, int millisecondsTimeout, bool exitContext)
		{
			return WaitAny(waitHandles, millisecondsTimeout);
		}

		public static int WaitAny(WaitHandle[] waitHandles, TimeSpan timeout, bool exitContext)
		{
			return WaitAny(waitHandles, timeout);
		}

		/// <summary>Signals one handle and waits for another. Deviation from .NET: in two steps.</summary>
		public static bool SignalAndWait(WaitHandle toSignal, WaitHandle toWaitOn)
		{
			return SignalAndWait(toSignal, toWaitOn, Timeout.Infinite, false);
		}

		public static bool SignalAndWait(WaitHandle toSignal, WaitHandle toWaitOn, int millisecondsTimeout, bool exitContext)
		{
			if (toSignal == null) throw new ArgumentNullException("toSignal");
			if (toWaitOn == null) throw new ArgumentNullException("toWaitOn");
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			toSignal.ThrowIfDisposed();
			toWaitOn.ThrowIfDisposed();
			toSignal.Signal();
			return toWaitOn.WaitOneCore(millisecondsTimeout);
		}
	}

	/// <summary>Whether an event stays signaled or resets itself when it lets a thread through.</summary>
	public enum EventResetMode
	{
		AutoReset = 0,
		ManualReset = 1
	}

	/// <summary>
	/// An event threads wait for until another thread sets it.
	///
	/// With <see cref="EventResetMode.ManualReset"/> the event stays set and lets every thread through until
	/// it is reset. With <see cref="EventResetMode.AutoReset"/> it lets one thread through and resets itself;
	/// threads are served in the order they started to wait.
	/// </summary>
	public class EventWaitHandle : WaitHandle
	{
		// 1 while the event is set; changed by the native runtime under its lock
		private int _state;
		private readonly bool _manualReset;

		public EventWaitHandle(bool initialState, EventResetMode mode)
		{
			if (mode != EventResetMode.AutoReset && mode != EventResetMode.ManualReset) throw new ArgumentException("Value of flags is invalid.", "mode");
			_manualReset = mode == EventResetMode.ManualReset;
			_state = initialState ? 1 : 0;
		}

		/// <summary>Named events are shared between processes, which is not supported: the name has to be null.</summary>
		public EventWaitHandle(bool initialState, EventResetMode mode, string? name) : this(initialState, mode)
		{
			if (name != null) throw new PlatformNotSupportedException("Named synchronization primitives are not supported.");
		}

		/// <summary>Sets the event: threads that wait for it carry on (one of them when the event resets itself).</summary>
		public bool Set()
		{
			ThrowIfDisposed();
			SyncNative.CountSet(ref _state, 1);
			return true;
		}

		public bool Reset()
		{
			ThrowIfDisposed();
			SyncNative.CountSet(ref _state, 0);
			return true;
		}

		internal override bool WaitOneCore(int millisecondsTimeout)
		{
			return WaitCount(ref _state, _manualReset ? 0 : 1, millisecondsTimeout);
		}

		internal override void UndoWait()
		{
			// an event that stays set gave nothing away
			if (!_manualReset) SyncNative.CountSet(ref _state, 1);
		}

		internal override void Signal()
		{
			Set();
		}
	}

	/// <summary>An event that lets one waiting thread through each time it is set.</summary>
	public sealed class AutoResetEvent : EventWaitHandle
	{
		public AutoResetEvent(bool initialState) : base(initialState, EventResetMode.AutoReset)
		{
		}
	}

	/// <summary>An event that, once set, lets all threads through until it is reset.</summary>
	public sealed class ManualResetEvent : EventWaitHandle
	{
		public ManualResetEvent(bool initialState) : base(initialState, EventResetMode.ManualReset)
		{
		}
	}

	/// <summary>
	/// Lets a limited number of threads in at the same time. Threads are let in in the order they started
	/// to wait. Any thread may release a semaphore.
	/// </summary>
	public sealed class Semaphore : WaitHandle
	{
		// how many more threads may enter; changed by the native runtime under its lock
		private int _count;
		private readonly int _maximumCount;

		public Semaphore(int initialCount, int maximumCount)
		{
			if (initialCount < 0) throw new ArgumentOutOfRangeException("initialCount", "Non-negative number required.");
			if (maximumCount < 1) throw new ArgumentOutOfRangeException("maximumCount", "Positive number required.");
			if (initialCount > maximumCount) throw new ArgumentException("The initial count for the semaphore must be greater than or equal to zero and less than the maximum count.");

			_count = initialCount;
			_maximumCount = maximumCount;
		}

		/// <summary>Named semaphores are shared between processes, which is not supported: the name has to be null.</summary>
		public Semaphore(int initialCount, int maximumCount, string? name) : this(initialCount, maximumCount)
		{
			if (name != null) throw new PlatformNotSupportedException("Named synchronization primitives are not supported.");
		}

		/// <summary>Lets one more thread in. Returns the count before the call.</summary>
		public int Release()
		{
			return Release(1);
		}

		/// <summary>Lets the given number of threads in. Returns the count before the call.</summary>
		public int Release(int releaseCount)
		{
			if (releaseCount < 1) throw new ArgumentOutOfRangeException("releaseCount", "Non-negative number required.");
			ThrowIfDisposed();

			int previous = SyncNative.CountAdd(ref _count, releaseCount, _maximumCount);
			if (previous < 0) throw new SemaphoreFullException();
			return previous;
		}

		internal override bool WaitOneCore(int millisecondsTimeout)
		{
			return WaitCount(ref _count, 1, millisecondsTimeout);
		}

		internal override void UndoWait()
		{
			Release(1);
		}

		internal override void Signal()
		{
			Release(1);
		}
	}

	/// <summary>
	/// A lock that is a wait handle: only the thread that took it can release it, and that thread may take
	/// it several times.
	///
	/// Deviations from .NET: no named mutexes, and a mutex whose owner ended without releasing it stays
	/// locked instead of being handed to the next thread with an AbandonedMutexException.
	/// </summary>
	public sealed class Mutex : WaitHandle
	{
		// 1 while the mutex is free; changed by the native runtime under its lock
		private int _free;

		// the number of the thread that holds the mutex, 0 when it is free
		private int _owner;

		// how often the owner has taken it; only the owner reads and writes this
		private int _recursion;

		public Mutex() : this(false)
		{
		}

		public Mutex(bool initiallyOwned)
		{
			if (initiallyOwned)
			{
				_owner = Environment.CurrentManagedThreadId;
				_recursion = 1;
			}
			else
			{
				_free = 1;
			}
		}

		/// <summary>Named mutexes are shared between processes, which is not supported: the name has to be null.</summary>
		public Mutex(bool initiallyOwned, string? name) : this(initiallyOwned)
		{
			if (name != null) throw new PlatformNotSupportedException("Named synchronization primitives are not supported.");
		}

		/// <summary>Gives the mutex up; a thread that has taken it several times has to do so as often.</summary>
		public void ReleaseMutex()
		{
			if (Volatile.Read(ref _owner) != Environment.CurrentManagedThreadId)
			{
				throw new ApplicationException("Object synchronization method was called from an unsynchronized block of code.");
			}

			if (--_recursion == 0)
			{
				Volatile.Write(ref _owner, 0);
				SyncNative.CountAdd(ref _free, 1, 1);
			}
		}

		internal override bool WaitOneCore(int millisecondsTimeout)
		{
			// no other thread can make the owner look like this thread
			int thread = Environment.CurrentManagedThreadId;
			if (Volatile.Read(ref _owner) == thread)
			{
				++_recursion;
				return true;
			}

			if (!WaitCount(ref _free, 1, millisecondsTimeout)) return false;

			_recursion = 1;
			Volatile.Write(ref _owner, thread);
			return true;
		}

		internal override void UndoWait()
		{
			ReleaseMutex();
		}

		internal override void Signal()
		{
			ReleaseMutex();
		}
	}
}
