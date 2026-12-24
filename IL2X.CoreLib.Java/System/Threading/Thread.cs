using IL2X.Java.Lang;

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
	/// A thread that runs code of the program: a thread of Java.
	///
	/// A thread that is no background thread is a thread the JVM waits for before it ends, and a background
	/// thread is a daemon thread of Java.
	///
	/// Deviations from .NET:
	/// - Threads cannot be interrupted or aborted. All threads share one culture, and the execution context
	///   carries nothing (see <see cref="ExecutionContext"/>).
	/// - The apartment state is what the program declared; there is no COM.
	/// - <see cref="Priority"/> is remembered and has no effect.
	/// - An exception that is not handled on a thread ends the program, like in .NET, but without running
	///   the finally blocks of other threads.
	/// - <see cref="IsBackground"/> cannot be changed while the thread runs: Java decides it when a thread
	///   starts.
	/// - There is no ThreadState property; <see cref="IsAlive"/> and <see cref="IsBackground"/> tell what a
	///   program usually asks it for.
	/// </summary>
	public sealed class Thread : Runnable
	{
		private const int MainThreadId = 1;

		// The main thread is 1; threads are numbered in the order their objects are created.
		private static int s_lastId;

		// The object of each thread, where Java keeps what a thread has of its own.
		private static readonly JavaThreadLocal s_current = JavaThreadLocal.Create();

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

		// The thread of Java; null until the thread is started. Written once, under the lock of this object.
		private volatile JavaThread? _thread;
		private volatile bool _finished;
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
		/// The object of a thread that was not started through this class: the main thread, or a thread of
		/// the JVM that runs code of the program (the thread that runs finalizers). Such a thread is a
		/// background thread, like in .NET.
		/// </summary>
		private Thread(bool main, JavaThread thread)
		{
			_id = main ? MainThreadId : Interlocked.Increment(ref s_lastId) + MainThreadId;
			_thread = thread;
			_background = !main;
		}

		public static Thread CurrentThread
		{
			get
			{
				object? current = s_current.Get();
				return current != null ? (Thread)current : CreateCurrentThread();
			}
		}

		private static Thread CreateCurrentThread()
		{
			// only the main thread and the threads of the JVM get here: every other thread has its object
			// from the moment it starts
			var thread = new Thread(IL2X.Runtime.Startup.OnMainThread, JavaThread.Current());
			s_current.Set(thread);
			return thread;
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
			set
			{
				_name = value;
				JavaThread? thread = _thread;
				if (thread != null && value != null) thread.SetName(value);
			}
		}

		/// <summary>The thread has been started and has not finished yet.</summary>
		public bool IsAlive => _id == MainThreadId || (_thread != null && !_finished);

		/// <summary>
		/// Background threads do not keep the program running: it ends when the main thread and all other
		/// threads have finished, whatever the background threads are doing then.
		/// </summary>
		public bool IsBackground
		{
			get => _background;
			set
			{
				lock (this)
				{
					if (_background == value) return;
					if (_id != MainThreadId && _thread != null && !_finished)
					{
						throw new PlatformNotSupportedException("Thread.IsBackground cannot be changed while the thread runs on the Java target: Java decides it when a thread starts.");
					}
					_background = value;
				}
			}
		}

		/// <summary>Starts the thread. A thread can only be started once.</summary>
		public void Start()
		{
			lock (this)
			{
				if (_id == MainThreadId || _thread != null) throw new ThreadStateException("Thread is running or terminated; it cannot restart.");

				JavaThread thread = JavaThread.Create(null, this, _name ?? ".NET Thread " + _id.ToString(), _maxStackSize);

				// Never true. The compiler keeps a method of an interface only where the program calls the
				// method, and this one is called by Java alone.
				if (thread == null) ((Runnable)this).Run();
				thread.SetDaemon(_background);
				if (!_background) IL2X.Runtime.Startup.CountThread(1);
				_thread = thread;
				thread.Start();
			}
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

		/// <summary>What the thread of Java runs.</summary>
		void Runnable.Run()
		{
			s_current.Set(this);
			try
			{
				ThreadStart? start = _start;
				if (start != null) start();
				else _parameterizedStart!(_parameter);

				// the delegates and the parameter are not needed any more, and may keep a lot of memory alive
				_start = null;
				_parameterizedStart = null;
				_parameter = null;

				Action? exiting = ThreadExiting;
				if (exiting != null) exiting();
			}
			catch (Exception unhandled)
			{
				// as in .NET: the program ends
				IL2X.Runtime.JavaExceptions.Unhandled(unhandled);
			}

			_slotValues = null;
			bool counted;
			lock (this)
			{
				_finished = true;
				counted = !_background;
			}
			if (counted) IL2X.Runtime.Startup.CountThread(-1);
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
			JavaThread? thread = _thread;
			if (_id == MainThreadId || thread == null) throw new ThreadStateException("Thread has not been started.");

			// 0 is "without a limit" to Java
			if (millisecondsTimeout == Timeout.Infinite) thread.Join(0);
			else if (millisecondsTimeout > 0) thread.Join(millisecondsTimeout);
			return _finished && (millisecondsTimeout == 0 || !thread.IsAlive());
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

			while (millisecondsTimeout == Timeout.Infinite) JavaThread.Sleep(int.MaxValue);
			if (millisecondsTimeout == 0) JavaThread.Yield();
			else JavaThread.Sleep(millisecondsTimeout);
		}

		public static void Sleep(TimeSpan timeout)
		{
			long milliseconds = (long)timeout.TotalMilliseconds;
			if (milliseconds < Timeout.Infinite || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException("timeout");
			Sleep((int)milliseconds);
		}

		/// <summary>
		/// Lets another thread that is ready to run have the processor.
		/// Deviation from .NET: the result is always true; Java does not say whether there was such a thread.
		/// </summary>
		public static bool Yield()
		{
			JavaThread.Yield();
			return true;
		}

		/// <summary>
		/// Keeps the processor busy for a moment, for loops that wait for another thread without giving up the
		/// processor.
		/// </summary>
		public static void SpinWait(int iterations)
		{
			if (iterations > 0) SyncNative.Spin(iterations);
		}

		/// <summary>Makes the reads and writes of this thread so far visible to the others in program order.</summary>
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
				_apartmentState = IL2X.Runtime.Startup.MainApartmentState;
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
				if (_id != MainThreadId && _thread != null && Thread.CurrentThread != this)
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
