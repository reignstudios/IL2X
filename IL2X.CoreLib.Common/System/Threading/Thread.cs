using IL2X.Runtime;

namespace System.Threading
{
	public static class Timeout
	{
		public const int Infinite = -1;

		/// <summary>The timeout of -1 milliseconds: wait without limit.</summary>
		public static readonly TimeSpan InfiniteTimeSpan = new TimeSpan(-TimeSpan.TicksPerMillisecond);
	}

	public delegate void ThreadStart();
	public delegate void ParameterizedThreadStart(object? obj);

	/// <summary>Kept for catch clauses of libraries; threads are never aborted in IL2X.</summary>
	public class ThreadAbortException : SystemException
	{
		public ThreadAbortException() : base("Thread was being aborted.") { }
		public ThreadAbortException(string? message) : base(message) { }
		public ThreadAbortException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class ThreadStateException : SystemException
	{
		public ThreadStateException() : base("Thread was in an invalid state for the operation being executed.") { }
		public ThreadStateException(string? message) : base(message) { }
	}

	/// <summary>
	/// A thread of the operating system that runs managed code.
	///
	/// A program only gets the thread safe variant of the runtime (locking in the garbage collector, thread safe
	/// static constructors, ...) when it can reach <see cref="Start()"/>; everything else in this class also
	/// works in programs that only ever have their main thread.
	///
	/// What threads coordinate with is in this namespace as well: Monitor (the C# lock statement), Lock, the
	/// wait handles (events, semaphores, mutexes) and their slim variants, SpinLock, SpinWait, Interlocked and
	/// Volatile; ThreadPool and System.Threading.Tasks build on them. Only starting a thread makes a program
	/// one with threads: a program that locks but never starts a thread does not pay for thread safety.
	///
	/// Deviations from .NET:
	/// - Threads cannot be interrupted or aborted. All threads share one culture, and the execution context
	///   carries nothing (see <see cref="ExecutionContext"/>).
	/// - The apartment state is what the program declared; the runtime does not initialize COM (see
	///   <see cref="GetApartmentState"/>).
	/// - <see cref="Priority"/> is remembered and has no effect: all threads run with the priority the
	///   operating system gives them.
	/// - An exception that is not handled on a thread ends the program, like in .NET, but without running
	///   the finally blocks of other threads.
	/// - There is no ThreadState property; <see cref="IsAlive"/> and <see cref="IsBackground"/> tell what a
	///   program usually asks it for.
	/// </summary>
	public sealed unsafe class Thread
	{
		private const int MainThreadId = 1;

		// The main thread is 1; threads are numbered in the order their objects are created.
		private static int s_lastId;

		// Keeps the object of the main thread alive: the native runtime remembers it where the garbage collector does not look.
		private static Thread? s_mainThread;

		// The same for the threads native code started, once they asked for their object: a list through
		// _nextForeign, which a thread leaves when native code says that it ends (Detach). s_foreignLock is 1
		// while a thread takes its object out of the list.
		private static Thread? s_foreignThreads;
		private static int s_foreignLock;
		private Thread? _nextForeign;

		private ThreadStart? _start;
		private ParameterizedThreadStart? _parameterizedStart;
		private object? _parameter;
		private string? _name;

		// System.Diagnostics.Activity.Current of this thread
		internal object? _currentActivity;
		private readonly int _id;
		private readonly int _maxStackSize;
		private ThreadPriority _priority = ThreadPriority.Normal;
		private ApartmentState _apartmentState = ApartmentState.Unknown;
		private bool _threadPoolThread;

		// What a thread has of its own for async code; only read and written by the thread itself.
		// How many completions of awaited tasks are running inside each other on this thread (see AwaitContinuation).
		internal int ContinuationDepth;
		internal SynchronizationContext? SynchronizationContext;
		// ExecutionContext.SuppressFlow was called and not undone
		internal bool FlowSuppressed;

		// Read and written by the native runtime under its lock (il2x_thread.c).
		private bool _started;
		private bool _finished;
		private bool _background;

		public Thread(ThreadStart start) : this(start, 0)
		{
		}

		public Thread(ThreadStart start, int maxStackSize)
		{
			if (start == null) throw new ArgumentNullException("start");
			if (maxStackSize < 0) throw new ArgumentOutOfRangeException("maxStackSize");
			_start = start;
			_maxStackSize = maxStackSize;
			_id = Interlocked.Increment(ref s_lastId) + MainThreadId;
		}

		public Thread(ParameterizedThreadStart start) : this(start, 0)
		{
		}

		public Thread(ParameterizedThreadStart start, int maxStackSize)
		{
			if (start == null) throw new ArgumentNullException("start");
			if (maxStackSize < 0) throw new ArgumentOutOfRangeException("maxStackSize");
			_parameterizedStart = start;
			_maxStackSize = maxStackSize;
			_id = Interlocked.Increment(ref s_lastId) + MainThreadId;
		}

		/// <summary>
		/// The object of a thread that was not started through this class: the main thread, or a thread native
		/// code started. Such a thread is a background thread, like in .NET: the program does not wait for it.
		/// </summary>
		private Thread(bool main)
		{
			_id = main ? MainThreadId : Interlocked.Increment(ref s_lastId) + MainThreadId;
			_started = true;
			_background = !main;
		}

		public static Thread CurrentThread
		{
			get
			{
				object? current = RuntimeNative.ThreadGetObject();
				return current != null ? (Thread)current : CreateCurrentThread();
			}
		}

		private static Thread CreateCurrentThread()
		{
			// Only two kinds of threads get here, every other thread has its object from the moment it starts:
			// the main thread, and a thread native code started that runs managed code (a callback).
			Thread thread;
			if (RuntimeNative.ThreadIsMain())
			{
				thread = new Thread(true);
				s_mainThread = thread;
			}
			else
			{
				thread = new Thread(false);
				Thread? first;
				do
				{
					first = Volatile.Read(ref s_foreignThreads);
					thread._nextForeign = first;
				}
				while (Interlocked.CompareExchange(ref s_foreignThreads, thread, first) != first);
			}
			RuntimeNative.ThreadSetObject(thread);
			return thread;
		}

		/// <summary>
		/// Called by the native runtime on a thread that native code started, when native code says that the
		/// thread is about to end (il2x_thread_detach): what <see cref="Run"/> does for a thread of the
		/// program when its method has returned. Only in a program that native code can call.
		/// </summary>
		internal static void Detach()
		{
			Action? exiting = ThreadExiting;
			if (exiting != null) exiting();

			// a thread that never asked for its object has none
			object? current = RuntimeNative.ThreadGetObject();
			if (current == null) return;
			var thread = (Thread)current;

			// One thread at a time takes an object out of the list. Others may add theirs meanwhile, which
			// only changes the head: when the head is no longer this object, the object has one before it.
			while (Interlocked.CompareExchange(ref s_foreignLock, 1, 0) != 0) Yield();
			if (Interlocked.CompareExchange(ref s_foreignThreads, thread._nextForeign, thread) != thread)
			{
				Thread? previous = Volatile.Read(ref s_foreignThreads);
				while (previous != null && previous._nextForeign != thread) previous = previous._nextForeign;
				if (previous != null) previous._nextForeign = thread._nextForeign;
			}
			thread._nextForeign = null;
			Volatile.Write(ref s_foreignLock, 0);

			thread._slotValues = null;
			RuntimeNative.ThreadFinish(ref thread._finished, ref thread._background);
		}

		public int ManagedThreadId => _id;

		/// <summary>The number of the thread, like in .NET.</summary>
		public override int GetHashCode() => _id;

		/// <summary>Remembered and otherwise ignored; see the deviations of the class.</summary>
		public ThreadPriority Priority
		{
			get => _priority;
			set
			{
				if (value < ThreadPriority.Lowest || value > ThreadPriority.Highest) throw new ArgumentOutOfRangeException("value");
				_priority = value;
			}
		}

		/// <summary>The thread is one of the threads of <see cref="ThreadPool"/>.</summary>
		public bool IsThreadPoolThread
		{
			get => _threadPoolThread;
			internal set => _threadPoolThread = value;
		}

		public string? Name
		{
			get => _name;
			set => _name = value;
		}

		/// <summary>The thread has been started and has not finished yet.</summary>
		public bool IsAlive => _id == MainThreadId || RuntimeNative.ThreadIsAlive(ref _started, ref _finished);

		/// <summary>
		/// Background threads do not keep the program running: it ends when the main thread and all other
		/// threads have finished, whatever the background threads are doing then.
		/// </summary>
		public bool IsBackground
		{
			get => _background;
			set
			{
				// the main thread is not counted: the program waits for it anyway
				if (_id == MainThreadId) _background = value;
				else RuntimeNative.ThreadSetBackground(ref _background, ref _started, ref _finished, value);
			}
		}

		/// <summary>Starts the thread. A thread can only be started once.</summary>
		public void Start()
		{
			if (_id == MainThreadId) throw new ThreadStateException("Thread is running or terminated; it cannot restart.");

			int status = RuntimeNative.ThreadStart(this, &Run, _maxStackSize, ref _started, ref _background);
			if (status == ThreadStartStatus.Again) throw new ThreadStateException("Thread is running or terminated; it cannot restart.");
			if (status != ThreadStartStatus.Ok) throw new OutOfMemoryException("The system could not create the thread.");
		}

		/// <summary>
		/// Makes this the thread that runs finalizers: the native runtime starts it when the first one is due
		/// and raises the counter every time more are.
		/// </summary>
		internal void RunFinalizers(ref int wake)
		{
			FinalizerNative.OnThread(this, &Run, ref _started, ref _background, ref wake);
		}

		/// <summary>The same as <see cref="Start()"/>: there is no execution context that could flow or not.</summary>
		public void UnsafeStart()
		{
			Start();
		}

		/// <summary>The same as <see cref="Start(object)"/>: there is no execution context that could flow or not.</summary>
		public void UnsafeStart(object? parameter)
		{
			Start(parameter);
		}

		/// <summary>Starts the thread and passes the parameter to its ParameterizedThreadStart.</summary>
		public void Start(object? parameter)
		{
			if (_start != null) throw new InvalidOperationException("The thread was created with a ThreadStart delegate that does not accept a parameter.");
			_parameter = parameter;
			Start();
		}

		/// <summary>Called by a thread that is about to end, when something has to tidy up after it (ThreadLocal).</summary>
		internal static Action? ThreadExiting;

		/// <summary>What a new thread runs; called by the native runtime.</summary>
		private static void Run(object threadObject)
		{
			var thread = (Thread)threadObject;

			ThreadStart? start = thread._start;
			if (start != null) start();
			else thread._parameterizedStart!(thread._parameter);

			// the delegates and the parameter are not needed any more, and may keep a lot of memory alive
			thread._start = null;
			thread._parameterizedStart = null;
			thread._parameter = null;

			Action? exiting = ThreadExiting;
			if (exiting != null) exiting();
			RuntimeNative.ThreadFinish(ref thread._finished, ref thread._background);
		}

		/// <summary>Waits until the thread has finished.</summary>
		public void Join()
		{
			Join(Timeout.Infinite);
		}

		/// <summary>Waits until the thread has finished or the time is over. Returns whether the thread has finished.</summary>
		public bool Join(int millisecondsTimeout)
		{
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			if (_id == MainThreadId || !_started) throw new ThreadStateException("Thread has not been started.");

			if (millisecondsTimeout <= 0) return RuntimeNative.ThreadJoin(ref _finished, millisecondsTimeout);

			// the native function wakes up whenever any thread finishes: keep waiting for what is left of the time
			long frequency = RuntimeNative.TimeTicksPerSecond();
			long start = RuntimeNative.TimeTicks();
			int remaining = millisecondsTimeout;
			while (true)
			{
				if (RuntimeNative.ThreadJoin(ref _finished, remaining)) return true;

				long ticks = RuntimeNative.TimeTicks() - start;
				long elapsed = ticks / frequency * 1000 + ticks % frequency * 1000 / frequency;
				if (elapsed >= millisecondsTimeout) return RuntimeNative.ThreadJoin(ref _finished, 0);
				remaining = millisecondsTimeout - (int)elapsed;
			}
		}

		public bool Join(TimeSpan timeout)
		{
			long milliseconds = (long)timeout.TotalMilliseconds;
			if (milliseconds < Timeout.Infinite || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException("timeout");
			return Join((int)milliseconds);
		}

		/// <summary>Suspends the calling thread for the given number of milliseconds; Timeout.Infinite waits forever.</summary>
		public static void Sleep(int millisecondsTimeout)
		{
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout));

			while (millisecondsTimeout == Timeout.Infinite) RuntimeNative.TimeSleep(int.MaxValue);
			RuntimeNative.TimeSleep(millisecondsTimeout);
		}

		public static void Sleep(TimeSpan timeout)
		{
			long milliseconds = (long)timeout.TotalMilliseconds;
			if (milliseconds < Timeout.Infinite || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException("timeout");
			Sleep((int)milliseconds);
		}

		/// <summary>Lets another thread that is ready to run have the processor. Returns false when there was none.</summary>
		public static bool Yield() => RuntimeNative.TimeYield();

		/// <summary>
		/// Keeps the processor busy for a moment, for loops that wait for another thread without giving up the
		/// processor. An iteration is the instruction processors have for such loops (pause on x86, yield on
		/// ARM), and a memory barrier where the runtime knows of none.
		/// Deviation from .NET: iterations are not scaled to take the same time on every processor.
		/// </summary>
		public static void SpinWait(int iterations)
		{
			if (iterations > 0) SyncNative.Spin(iterations);
		}

		/// <summary>Makes the processor finish pending reads and writes of memory in program order.</summary>
		public static void MemoryBarrier() => Interlocked.MemoryBarrier();

		// ---- COM apartments ----

		/// <summary>
		/// The apartment the thread was declared for: what <see cref="SetApartmentState"/> was given, and for
		/// the main thread what [STAThread] or [MTAThread] on Main says. Unknown before a thread starts
		/// without one, and MTA once it runs, like in .NET on Windows.
		/// Deviation from .NET: the runtime does not initialize COM for a thread; a program that uses COM
		/// calls CoInitializeEx or OleInitialize itself and declares the apartment it initializes.
		/// </summary>
		public ApartmentState GetApartmentState()
		{
			if (_apartmentState != ApartmentState.Unknown) return _apartmentState;
			if (_id == MainThreadId)
			{
				_apartmentState = Startup.MainApartmentState;
				return _apartmentState;
			}
			return IsAlive ? ApartmentState.MTA : ApartmentState.Unknown;
		}

		/// <summary>Declares the apartment of the thread. Throws when the thread has a different one already.</summary>
		public void SetApartmentState(ApartmentState state)
		{
			if (!TrySetApartmentState(state)) throw new InvalidOperationException("Failed to set the specified COM apartment state.");
		}

		/// <summary>Declares the apartment of a thread that has none yet. Returns whether the thread has the apartment now.</summary>
		public bool TrySetApartmentState(ApartmentState state)
		{
			if (state < ApartmentState.STA || state > ApartmentState.Unknown) throw new ArgumentOutOfRangeException("state");

			ApartmentState current = _apartmentState;
			if (current == ApartmentState.Unknown && _id == MainThreadId) current = GetApartmentState();
			if (current == ApartmentState.Unknown)
			{
				// a thread that runs without a declared apartment is in the multithreaded one, and stays there
				if (_id != MainThreadId && Volatile.Read(ref _started) && Thread.CurrentThread != this)
					throw new ThreadStateException("Thread is running or terminated; it cannot change its apartment.");
				_apartmentState = state;
				return true;
			}
			return current == state;
		}

		// ---- cultures ----

		/// <summary>The same as <see cref="Globalization.CultureInfo.CurrentCulture"/>: all threads share one culture.</summary>
		public Globalization.CultureInfo CurrentCulture
		{
			get => Globalization.CultureInfo.CurrentCulture;
			set => Globalization.CultureInfo.CurrentCulture = value;
		}

		/// <summary>The same as <see cref="Globalization.CultureInfo.CurrentUICulture"/>: all threads share one culture.</summary>
		public Globalization.CultureInfo CurrentUICulture
		{
			get => Globalization.CultureInfo.CurrentUICulture;
			set => Globalization.CultureInfo.CurrentUICulture = value;
		}

		// ---- data slots ----

		// The values of the slots of this thread, by the number of the slot; only read and written by the thread itself.
		private object?[]? _slotValues;

		/// <summary>A place where every thread keeps a value of its own.</summary>
		public static LocalDataStoreSlot AllocateDataSlot() => new LocalDataStoreSlot();

		/// <summary>The slot of the name; made when there is none.</summary>
		public static LocalDataStoreSlot AllocateNamedDataSlot(string name)
		{
			lock (LocalDataStoreSlot.Named)
			{
				if (LocalDataStoreSlot.Named.ContainsKey(name)) throw new ArgumentException("Item has already been added.", "name");
				var slot = new LocalDataStoreSlot();
				LocalDataStoreSlot.Named.Add(name, slot);
				return slot;
			}
		}

		public static LocalDataStoreSlot GetNamedDataSlot(string name)
		{
			lock (LocalDataStoreSlot.Named)
			{
				if (!LocalDataStoreSlot.Named.TryGetValue(name, out LocalDataStoreSlot? slot))
				{
					slot = new LocalDataStoreSlot();
					LocalDataStoreSlot.Named.Add(name, slot);
				}
				return slot;
			}
		}

		public static void FreeNamedDataSlot(string name)
		{
			lock (LocalDataStoreSlot.Named) LocalDataStoreSlot.Named.Remove(name);
		}

		/// <summary>What the calling thread stored in the slot; null when it stored nothing.</summary>
		public static object? GetData(LocalDataStoreSlot slot)
		{
			if (slot == null) throw new ArgumentNullException("slot");
			object?[]? values = CurrentThread._slotValues;
			return values != null && slot.Index < values.Length ? values[slot.Index] : null;
		}

		public static void SetData(LocalDataStoreSlot slot, object? data)
		{
			if (slot == null) throw new ArgumentNullException("slot");
			Thread thread = CurrentThread;
			object?[]? values = thread._slotValues;
			if (values == null || slot.Index >= values.Length)
			{
				if (data == null) return;
				var larger = new object?[Math.Max(slot.Index + 1, values != null ? values.Length * 2 : 4)];
				if (values != null) Array.Copy(values, larger, values.Length);
				thread._slotValues = values = larger;
			}
			values[slot.Index] = data;
		}

		// ---- the volatile accesses of the .NET Framework, for code that predates the Volatile class ----

		public static byte VolatileRead(ref byte address) => Volatile.Read(ref address);
		public static sbyte VolatileRead(ref sbyte address) => Volatile.Read(ref address);
		public static short VolatileRead(ref short address) => Volatile.Read(ref address);
		public static ushort VolatileRead(ref ushort address) => Volatile.Read(ref address);
		public static int VolatileRead(ref int address) => Volatile.Read(ref address);
		public static uint VolatileRead(ref uint address) => Volatile.Read(ref address);
		public static long VolatileRead(ref long address) => Volatile.Read(ref address);
		public static ulong VolatileRead(ref ulong address) => Volatile.Read(ref address);
		public static nint VolatileRead(ref nint address) => Volatile.Read(ref address);
		public static nuint VolatileRead(ref nuint address) => Volatile.Read(ref address);
		public static float VolatileRead(ref float address) => Volatile.Read(ref address);
		public static double VolatileRead(ref double address) => Volatile.Read(ref address);
		public static object? VolatileRead(ref object? address) => Volatile.ReadObject(ref address);

		public static void VolatileWrite(ref byte address, byte value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref sbyte address, sbyte value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref short address, short value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref ushort address, ushort value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref int address, int value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref uint address, uint value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref long address, long value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref ulong address, ulong value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref nint address, nint value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref nuint address, nuint value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref float address, float value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref double address, double value) => Volatile.Write(ref address, value);
		public static void VolatileWrite(ref object? address, object? value) => Volatile.WriteObject(ref address, value);
	}

	/// <summary>The COM apartment of a thread, see <see cref="Thread.GetApartmentState"/>.</summary>
	public enum ApartmentState
	{
		STA = 0,
		MTA = 1,
		Unknown = 2
	}

	/// <summary>The priorities of .NET. They are accepted and have no effect, see <see cref="Thread.Priority"/>.</summary>
	public enum ThreadPriority
	{
		Lowest = 0,
		BelowNormal = 1,
		Normal = 2,
		AboveNormal = 3,
		Highest = 4
	}
}
