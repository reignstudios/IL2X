namespace System.Threading
{
	/// <summary>
	/// Mutual exclusion on any object; what the C# lock statement compiles to.
	///
	/// Objects have no field for their monitor. The native runtime keeps the monitors that are held or waited
	/// for in a table that is looked up by the address of the object (il2x_sync.c), so an object costs nothing
	/// until it is locked, and nothing again once it is unlocked. Locking an object takes one lookup under a
	/// short lock; code that locks very often on a path that is hardly ever contended is better off with
	/// <see cref="SpinLock"/> or <see cref="Interlocked"/>.
	///
	/// In a program that never starts a thread the same calls only count how often the monitor was taken.
	///
	/// Deviations from .NET:
	/// - Threads cannot be interrupted, so no call throws ThreadInterruptedException.
	/// - A thread that ends while it holds a monitor leaves it locked for good, like in .NET.
	/// - <see cref="LockContentionCount"/> is always 0.
	/// </summary>
	public static class Monitor
	{
		/// <summary>Takes the monitor of the object, waiting for it when another thread holds it.</summary>
		public static void Enter(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (SyncNative.MonitorEnter(obj, Timeout.Infinite) != SyncNative.Ok) throw new OutOfMemoryException();
		}

		/// <summary>Takes the monitor and sets lockTaken, which has to be false, once the thread holds it.</summary>
		public static void Enter(object obj, ref bool lockTaken)
		{
			if (lockTaken) throw new ArgumentException("Argument must be initialized to false", "lockTaken");
			Enter(obj);
			lockTaken = true;
		}

		/// <summary>Gives the monitor up; a thread that has taken it several times has to do so as often.</summary>
		public static void Exit(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (SyncNative.MonitorExit(obj) != SyncNative.Ok) throw new SynchronizationLockException();
		}

		/// <summary>Takes the monitor when no other thread holds it.</summary>
		public static bool TryEnter(object obj) => TryEnter(obj, 0);

		public static void TryEnter(object obj, ref bool lockTaken)
		{
			if (lockTaken) throw new ArgumentException("Argument must be initialized to false", "lockTaken");
			lockTaken = TryEnter(obj, 0);
		}

		/// <summary>Takes the monitor, waiting for it at most the given time. Returns whether the thread holds it.</summary>
		public static bool TryEnter(object obj, int millisecondsTimeout)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			int result = SyncNative.MonitorEnter(obj, millisecondsTimeout);
			if (result == SyncNative.OutOfMemory) throw new OutOfMemoryException();
			return result == SyncNative.Ok;
		}

		public static bool TryEnter(object obj, TimeSpan timeout) => TryEnter(obj, SyncNative.ToMilliseconds(timeout, "timeout"));

		public static void TryEnter(object obj, int millisecondsTimeout, ref bool lockTaken)
		{
			if (lockTaken) throw new ArgumentException("Argument must be initialized to false", "lockTaken");
			lockTaken = TryEnter(obj, millisecondsTimeout);
		}

		public static void TryEnter(object obj, TimeSpan timeout, ref bool lockTaken)
		{
			if (lockTaken) throw new ArgumentException("Argument must be initialized to false", "lockTaken");
			lockTaken = TryEnter(obj, SyncNative.ToMilliseconds(timeout, "timeout"));
		}

		/// <summary>Whether the calling thread holds the monitor of the object.</summary>
		public static bool IsEntered(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			return SyncNative.MonitorIsEntered(obj);
		}

		/// <summary>
		/// Gives the monitor up and waits until another thread calls <see cref="Pulse"/> or <see cref="PulseAll"/>
		/// for the object; the thread holds the monitor again when the call returns.
		/// </summary>
		public static bool Wait(object obj) => Wait(obj, Timeout.Infinite);

		/// <summary>
		/// Like <see cref="Wait(object)"/>, but for the given time at most. Returns false when the time ran out
		/// before the thread was pulsed; it holds the monitor again either way.
		/// </summary>
		public static bool Wait(object obj, int millisecondsTimeout)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			int result = SyncNative.MonitorWait(obj, millisecondsTimeout);
			if (result == SyncNative.NotOwner) throw new SynchronizationLockException();
			if (result == SyncNative.Alone)
			{
				// no thread exists that could pulse
				SyncNative.WaitAlone(millisecondsTimeout);
				return false;
			}
			return result == SyncNative.Ok;
		}

		public static bool Wait(object obj, TimeSpan timeout) => Wait(obj, SyncNative.ToMilliseconds(timeout, "timeout"));

		/// <summary>The exitContext parameter has no meaning without remoting contexts.</summary>
		public static bool Wait(object obj, int millisecondsTimeout, bool exitContext) => Wait(obj, millisecondsTimeout);

		/// <summary>The exitContext parameter has no meaning without remoting contexts.</summary>
		public static bool Wait(object obj, TimeSpan timeout, bool exitContext) => Wait(obj, timeout);

		/// <summary>Lets the thread that has waited longest in <see cref="Wait(object)"/> carry on once the caller gives the monitor up.</summary>
		public static void Pulse(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (SyncNative.MonitorPulse(obj, false) != SyncNative.Ok) throw new SynchronizationLockException();
		}

		/// <summary>Lets all threads that wait in <see cref="Wait(object)"/> carry on, one after the other.</summary>
		public static void PulseAll(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (SyncNative.MonitorPulse(obj, true) != SyncNative.Ok) throw new SynchronizationLockException();
		}

		/// <summary>Always 0: contention is not counted.</summary>
		public static long LockContentionCount => 0;
	}

	/// <summary>
	/// A lock that is an object of its own (.NET 9). The C# compiler calls <see cref="EnterScope"/> for a lock
	/// statement on an expression of this type.
	///
	/// Deviation from .NET: implemented with the monitor of the object, so it is no faster than locking any
	/// other object, and Monitor.Enter on a Lock takes the same lock.
	/// </summary>
	public sealed class Lock
	{
#pragma warning disable CS9216 // the monitor of the Lock object is what this class is made of

		public Lock()
		{
		}

		/// <summary>Takes the lock, waiting for it when another thread holds it. A thread may take it several times.</summary>
		public void Enter()
		{
			if (SyncNative.MonitorEnter(this, Timeout.Infinite) != SyncNative.Ok) throw new OutOfMemoryException();
		}

		/// <summary>Takes the lock; disposing the result gives it up again.</summary>
		public Scope EnterScope()
		{
			Enter();
			return new Scope(this);
		}

		public bool TryEnter() => TryEnter(0);

		public bool TryEnter(int millisecondsTimeout)
		{
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			int result = SyncNative.MonitorEnter(this, millisecondsTimeout);
			if (result == SyncNative.OutOfMemory) throw new OutOfMemoryException();
			return result == SyncNative.Ok;
		}

		public bool TryEnter(TimeSpan timeout) => TryEnter(SyncNative.ToMilliseconds(timeout, "timeout"));

		public void Exit()
		{
			if (SyncNative.MonitorExit(this) != SyncNative.Ok) throw new SynchronizationLockException("The calling thread does not hold the lock.");
		}

		public bool IsHeldByCurrentThread => SyncNative.MonitorIsEntered(this);

#pragma warning restore CS9216

		/// <summary>What <see cref="EnterScope"/> returns: holds the lock until it is disposed.</summary>
		public ref struct Scope
		{
			private Lock? _lock;

			internal Scope(Lock @lock)
			{
				_lock = @lock;
			}

			public void Dispose()
			{
				Lock? held = _lock;
				if (held != null)
				{
					_lock = null;
					held.Exit();
				}
			}
		}
	}
}
