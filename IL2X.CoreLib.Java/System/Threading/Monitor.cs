using IL2X;
using IL2X.Java.Lang;

namespace System.Threading
{
	/// <summary>
	/// The lock every object has; the C# lock statement is Enter and Exit around its block.
	///
	/// The lock is the monitor the JVM has for every object, and <see cref="Enter(object)"/> and
	/// <see cref="Exit"/> are the two instructions of the JVM, written where the call stands.
	///
	/// Deviations from .NET:
	/// - The JVM gives a monitor back to the method that took it: a method that returns with a monitor it
	///   entered, or exits one it did not enter itself, throws SynchronizationLockException. The lock
	///   statement never does either.
	/// - There is no TryEnter: the JVM cannot ask for a monitor without waiting for it. The methods throw
	///   PlatformNotSupportedException. System.Threading.Lock has TryEnter.
	/// - A method that takes the monitor of an object twice (a lock statement inside another on the same
	///   variable) works, but the JVM does not compile such a method to machine code.
	/// </summary>
	public static class Monitor
	{
		[NativeExtern(NativeTarget.Java, "monitorenter")]
		public static extern void Enter(object obj);

		/// <summary>Sets <paramref name="lockTaken"/> when the monitor is held.</summary>
		[NativeExtern(NativeTarget.Java, "monitorenter")]
		public static extern void Enter(object obj, ref bool lockTaken);

		[NativeExtern(NativeTarget.Java, "monitorexit")]
		public static extern void Exit(object obj);

		/// <summary>Called by the code the compiler writes for Enter and Exit, with the object, before the instruction.</summary>
		[NativeExport(NativeTarget.Java, "monitor.object")]
		internal static void Check(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
		}

		public static bool TryEnter(object obj) => TryEnter(obj, 0);

		public static void TryEnter(object obj, ref bool lockTaken) => TryEnter(obj, 0, ref lockTaken);

		public static bool TryEnter(object obj, int millisecondsTimeout)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			throw new PlatformNotSupportedException("Monitor.TryEnter is not supported on the Java target: the JVM cannot ask for the monitor of an object without waiting for it. System.Threading.Lock has TryEnter.");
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
			return JavaThread.HoldsLock(obj);
		}

		/// <summary>
		/// Gives the monitor up and waits until another thread calls <see cref="Pulse"/> or <see cref="PulseAll"/>
		/// for the object; the thread holds the monitor again when the call returns.
		/// </summary>
		public static bool Wait(object obj) => Wait(obj, Timeout.Infinite);

		// Object.wait of Java does not say whether the thread was woken or the time ran out, it may return
		// without either, and notify wakes any one of the waiting threads. So the threads that wait are kept
		// here, for each object in the order they began to wait: a pulse marks the first one and wakes all,
		// and a thread that finds itself unmarked goes on waiting for the rest of its time.
		private sealed class Waiter
		{
			internal bool Pulsed;
			internal Waiter? Next;
		}

		private sealed class Waiters
		{
			internal Waiter? First;
			internal Waiter? Last;
		}

		// by the object that is waited for; guarded by its own monitor, which is taken while the monitor of
		// that object is held and never the other way round
		private static readonly IL2X.Java.Util.IdentityHashMap s_waiting = IL2X.Java.Util.IdentityHashMap.Create();

		/// <summary>
		/// Like <see cref="Wait(object)"/>, but for the given time at most. Returns false when the time ran out
		/// before the thread was pulsed; it holds the monitor again either way.
		/// </summary>
		public static bool Wait(object obj, int millisecondsTimeout)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			if (!JavaThread.HoldsLock(obj)) throw new SynchronizationLockException();

			Waiter waiter = new Waiter();
			lock (s_waiting)
			{
				Waiters? waiters = (Waiters?)s_waiting.Get(obj);
				if (waiters == null)
				{
					waiters = new Waiters();
					s_waiting.Put(obj, waiters);
				}
				if (waiters.Last == null) waiters.First = waiter;
				else waiters.Last.Next = waiter;
				waiters.Last = waiter;
			}

			long start = JavaSystem.NanoTime();
			long left = millisecondsTimeout;
			while (true)
			{
				// (0 is "without a limit" to Java: the shortest wait gives the monitor up and takes it again)
				JavaMonitor.Wait(obj, millisecondsTimeout == Timeout.Infinite ? 0 : left <= 0 ? 1 : left);
				lock (s_waiting)
				{
					if (waiter.Pulsed) return true;
					if (millisecondsTimeout == Timeout.Infinite) continue;

					left = millisecondsTimeout - (JavaSystem.NanoTime() - start) / 1000000;
					if (left > 0) continue;
					Forget(obj, waiter);
					return false;
				}
			}
		}

		// Called with the monitor of s_waiting held.
		private static void Forget(object obj, Waiter waiter)
		{
			Waiters? waiters = (Waiters?)s_waiting.Get(obj);
			if (waiters == null) return;

			Waiter? before = null;
			for (Waiter? at = waiters.First; at != null; before = at, at = at.Next)
			{
				if (at != waiter) continue;
				if (before == null) waiters.First = at.Next;
				else before.Next = at.Next;
				if (waiters.Last == at) waiters.Last = before;
				break;
			}
			if (waiters.First == null) s_waiting.Remove(obj);
		}

		public static bool Wait(object obj, TimeSpan timeout) => Wait(obj, SyncNative.ToMilliseconds(timeout, "timeout"));

		/// <summary>The same as <see cref="Wait(object, int)"/>: there are no synchronization domains to leave.</summary>
		public static bool Wait(object obj, int millisecondsTimeout, bool exitContext) => Wait(obj, millisecondsTimeout);

		public static bool Wait(object obj, TimeSpan timeout, bool exitContext) => Wait(obj, timeout);

		/// <summary>Wakes the thread that waits longest for the object. The calling thread has to hold the monitor.</summary>
		public static void Pulse(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (!JavaThread.HoldsLock(obj)) throw new SynchronizationLockException();

			lock (s_waiting)
			{
				Waiters? waiters = (Waiters?)s_waiting.Get(obj);
				if (waiters == null) return;

				Waiter first = waiters.First!;
				first.Pulsed = true;
				waiters.First = first.Next;
				if (waiters.First == null) s_waiting.Remove(obj);
			}
			JavaMonitor.NotifyAll(obj);
		}

		/// <summary>Wakes all threads that wait for the object. The calling thread has to hold the monitor.</summary>
		public static void PulseAll(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (!JavaThread.HoldsLock(obj)) throw new SynchronizationLockException();

			lock (s_waiting)
			{
				Waiters? waiters = (Waiters?)s_waiting.Remove(obj);
				if (waiters == null) return;
				for (Waiter? at = waiters.First; at != null; at = at.Next) at.Pulsed = true;
			}
			JavaMonitor.NotifyAll(obj);
		}

		/// <summary>Deviation from .NET: nothing is counted, the result is 0.</summary>
		public static long LockContentionCount => 0;
	}

	/// <summary>
	/// A lock that is an object of its own (.NET 9). The C# compiler calls <see cref="EnterScope"/> for a lock
	/// statement on an expression of this type.
	///
	/// It is a <c>java.util.concurrent.locks.ReentrantLock</c>, not the monitor of the object: a monitor of
	/// the JVM belongs to the method that took it, and this lock is taken in one method and given back in
	/// another. So Monitor.Enter on a Lock takes another lock than <see cref="Enter"/>, which the C#
	/// compiler warns about.
	/// </summary>
	public sealed class Lock
	{
		private readonly IL2X.Java.Util.ReentrantLock _lock = IL2X.Java.Util.ReentrantLock.Create();

		public Lock()
		{
		}

		/// <summary>Takes the lock, waiting for it when another thread holds it. A thread may take it several times.</summary>
		public void Enter()
		{
			_lock.Lock();
		}

		/// <summary>Takes the lock; disposing the result gives it up again.</summary>
		public Scope EnterScope()
		{
			_lock.Lock();
			return new Scope(this);
		}

		public bool TryEnter() => _lock.TryLock();

		public bool TryEnter(int millisecondsTimeout)
		{
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			if (millisecondsTimeout == Timeout.Infinite)
			{
				_lock.Lock();
				return true;
			}
			return millisecondsTimeout == 0 ? _lock.TryLock() : _lock.TryLock(millisecondsTimeout, IL2X.Java.Util.TimeUnit.Milliseconds);
		}

		public bool TryEnter(TimeSpan timeout) => TryEnter(SyncNative.ToMilliseconds(timeout, "timeout"));

		public void Exit()
		{
			if (!_lock.IsHeldByCurrentThread()) throw new SynchronizationLockException("The calling thread does not hold the lock.");
			_lock.Unlock();
		}

		public bool IsHeldByCurrentThread => _lock.IsHeldByCurrentThread();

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
