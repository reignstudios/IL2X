using IL2X.Runtime;

namespace System.Threading
{
	public static class Timeout
	{
		public const int Infinite = -1;
	}

	public delegate void ThreadStart();
	public delegate void ParameterizedThreadStart(object? obj);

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
	/// Deviations from .NET:
	/// - Threads cannot be interrupted or aborted, and there are no priorities, apartment states or cultures.
	/// - An exception that is not handled on a thread ends the program, like in .NET, but without running
	///   the finally blocks of other threads.
	/// - There is no thread pool; see System.Threading.Tasks.Parallel.
	/// - Interlocked is what threads have to coordinate: there is no Monitor (the C# lock statement), no
	///   Volatile class and there are no wait handles yet, and fields declared volatile are read and written
	///   like any other field.
	/// </summary>
	public sealed unsafe class Thread
	{
		private const int MainThreadId = 1;

		// The main thread is 1; threads are numbered in the order their objects are created.
		private static int s_lastId;

		// Keeps the object of the main thread alive: the native runtime remembers it where the garbage collector does not look.
		private static Thread? s_mainThread;

		private ThreadStart? _start;
		private ParameterizedThreadStart? _parameterizedStart;
		private object? _parameter;
		private string? _name;
		private readonly int _id;
		private readonly int _maxStackSize;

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

		/// <summary>The object of the main thread, which was not started through this class.</summary>
		private Thread()
		{
			_id = MainThreadId;
			_started = true;
		}

		public static Thread CurrentThread
		{
			get
			{
				object? current = RuntimeNative.ThreadGetObject();
				return current != null ? (Thread)current : CreateMainThread();
			}
		}

		private static Thread CreateMainThread()
		{
			// only the main thread gets here: every other thread has its object from the moment it starts
			var thread = new Thread();
			s_mainThread = thread;
			RuntimeNative.ThreadSetObject(thread);
			return thread;
		}

		public int ManagedThreadId => _id;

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

		/// <summary>Starts the thread and passes the parameter to its ParameterizedThreadStart.</summary>
		public void Start(object? parameter)
		{
			if (_start != null) throw new InvalidOperationException("The thread was created with a ThreadStart delegate that does not accept a parameter.");
			_parameter = parameter;
			Start();
		}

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

		/// <summary>Keeps the processor busy for a moment, for loops that wait for another thread without giving up the processor.</summary>
		public static void SpinWait(int iterations)
		{
			// a barrier per iteration takes about as long as the pause instruction .NET uses, and cannot be optimized away
			for (int i = 0; i < iterations; ++i) Interlocked.MemoryBarrier();
		}
	}
}
