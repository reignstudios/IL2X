using System;
using System.Threading;

// Wait handles (events, semaphores, mutexes), their slim variants, SpinLock, SpinWait, Volatile, volatile
// fields and what Interlocked and Thread have beyond the basics. What threads print would come in any
// order, so they only compute and the main thread prints what came out of it.
internal static class Program
{
	private const int ThreadCount = 8;

	private static void Print(string label, bool value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, long value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, ulong value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, double value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, string? value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value ?? "null");
	}

	/// <summary>Runs the body on several threads at once and waits for all of them.</summary>
	private static void RunThreads(int count, Action<int> body)
	{
		var threads = new Thread[count];
		for (int i = 0; i < count; i++)
		{
			int index = i;
			threads[i] = new Thread(() => body(index));
			threads[i].Start();
		}
		for (int i = 0; i < count; i++) threads[i].Join();
	}

	/// <summary>Says which exception the action ends with.</summary>
	private static void Report(string what, Action action)
	{
		Console.Write(what);
		Console.Write(": ");
		try
		{
			action();
			Console.WriteLine("no exception");
		}
		catch (SynchronizationLockException)
		{
			Console.WriteLine("SynchronizationLockException");
		}
		catch (SemaphoreFullException)
		{
			Console.WriteLine("SemaphoreFullException");
		}
		catch (LockRecursionException)
		{
			Console.WriteLine("LockRecursionException");
		}
		catch (ObjectDisposedException)
		{
			Console.WriteLine("ObjectDisposedException");
		}
		catch (OperationCanceledException)
		{
			Console.WriteLine("OperationCanceledException");
		}
		catch (ApplicationException)
		{
			Console.WriteLine("ApplicationException");
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("ArgumentNullException");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
	}

	// ---- events ----

	private static void Events()
	{
		Console.WriteLine("-- events --");

		var auto = new AutoResetEvent(true);
		Print("auto: set at first", auto.WaitOne(0));
		Print("auto: reset by the wait", auto.WaitOne(0));
		auto.Set();
		auto.Set();
		Print("auto: set twice, first wait", auto.WaitOne());
		Print("auto: set twice, second wait", auto.WaitOne(10));
		auto.Set();
		auto.Reset();
		Print("auto: after Reset", auto.WaitOne(0));
		Print("auto: WaitOne(TimeSpan) times out", !auto.WaitOne(TimeSpan.FromMilliseconds(20)));

		var manual = new ManualResetEvent(false);
		Print("manual: not set at first", manual.WaitOne(0));
		manual.Set();
		Print("manual: set, first wait", manual.WaitOne());
		Print("manual: set, second wait", manual.WaitOne(0));
		manual.Reset();
		Print("manual: after Reset", manual.WaitOne(20));

		var either = new EventWaitHandle(true, EventResetMode.ManualReset);
		Print("EventWaitHandle manual", either.WaitOne(0) && either.WaitOne(0));
		either = new EventWaitHandle(true, EventResetMode.AutoReset);
		Print("EventWaitHandle auto", either.WaitOne(0) && !either.WaitOne(0));

		// a manual event lets every waiting thread through
		int through = 0;
		int arrived = 0;
		var allArrived = new ManualResetEvent(false);
		var threads = new Thread[ThreadCount];
		for (int i = 0; i < ThreadCount; i++)
		{
			threads[i] = new Thread(() =>
			{
				if (Interlocked.Increment(ref arrived) == ThreadCount) allArrived.Set();
				manual.WaitOne();
				Interlocked.Increment(ref through);
			});
			threads[i].Start();
		}
		allArrived.WaitOne();
		Thread.Sleep(20);
		Print("manual: threads through before Set", through);
		manual.Set();
		for (int i = 0; i < ThreadCount; i++) threads[i].Join();
		Print("manual: threads through after Set", through);

		// an event that resets itself lets one thread through per Set
		var gate = new AutoResetEvent(false);
		var passed = new AutoResetEvent(false);
		through = 0;
		for (int i = 0; i < 4; i++)
		{
			threads[i] = new Thread(() =>
			{
				gate.WaitOne();
				Interlocked.Increment(ref through);
				passed.Set();
			});
			threads[i].Start();
		}
		bool onePerSet = true;
		for (int i = 1; i <= 4; i++)
		{
			gate.Set();
			passed.WaitOne();
			Thread.Sleep(5);
			if (Volatile.Read(ref through) != i) onePerSet = false;
		}
		for (int i = 0; i < 4; i++) threads[i].Join();
		Print("auto: one thread per Set", onePerSet);
		Print("auto: nothing left over", !gate.WaitOne(0) && !passed.WaitOne(0));

		// two threads hand a ball back and forth
		var ping = new AutoResetEvent(false);
		var pong = new AutoResetEvent(false);
		int ball = 0;
		var partner = new Thread(() =>
		{
			for (int i = 0; i < 1000; i++)
			{
				ping.WaitOne();
				ball++;
				pong.Set();
			}
		});
		partner.Start();
		for (int i = 0; i < 1000; i++)
		{
			ball++;
			ping.Set();
			pong.WaitOne();
		}
		partner.Join();
		Print("ping pong", ball);

		// closed handles
		auto.Dispose();
		Report("WaitOne after Dispose", () => auto.WaitOne(0));
		Report("Set after Dispose", () => auto.Set());
		manual.Close();
		Report("WaitOne after Close", () => manual.WaitOne());
		Report("WaitOne(-2)", () => gate.WaitOne(-2));
	}

	// ---- a pool of workers in the style of the thread dispatcher of BepuPhysics ----

	private sealed class Dispatcher : IDisposable
	{
		private struct Worker
		{
			public Thread Thread;
			public AutoResetEvent Signal;
		}

		private readonly int _threadCount;
		private readonly Worker[] _workers;
		private readonly AutoResetEvent _finished;

		private volatile bool _disposed;
		private volatile Action<int>? _workerBody;
		private int _workerIndex;
		private int _completedWorkerCounter;

		public Dispatcher(int threadCount)
		{
			_threadCount = threadCount;
			_workers = new Worker[threadCount - 1];
			for (int i = 0; i < _workers.Length; i++)
			{
				_workers[i] = new Worker { Thread = new Thread(WorkerLoop), Signal = new AutoResetEvent(false) };
				_workers[i].Thread.IsBackground = true;
				_workers[i].Thread.Start(_workers[i].Signal);
			}
			_finished = new AutoResetEvent(false);
		}

		public int ThreadCount => _threadCount;

		private void DispatchThread(int workerIndex)
		{
			_workerBody!(workerIndex);

			if (Interlocked.Increment(ref _completedWorkerCounter) == _threadCount) _finished.Set();
		}

		private void WorkerLoop(object? untypedSignal)
		{
			var signal = (AutoResetEvent)untypedSignal!;
			while (true)
			{
				signal.WaitOne();
				if (_disposed) return;
				DispatchThread(Interlocked.Increment(ref _workerIndex) - 1);
			}
		}

		private void SignalThreads()
		{
			for (int i = 0; i < _workers.Length; i++) _workers[i].Signal.Set();
		}

		public void DispatchWorkers(Action<int> workerBody)
		{
			_workerIndex = 1;
			_completedWorkerCounter = 0;
			_workerBody = workerBody;
			SignalThreads();

			// the calling thread is worker 0
			DispatchThread(0);
			_finished.WaitOne();
			_workerBody = null;
		}

		public void Dispose()
		{
			if (_disposed) return;

			_disposed = true;
			SignalThreads();
			for (int i = 0; i < _workers.Length; i++)
			{
				_workers[i].Thread.Join();
				_workers[i].Signal.Dispose();
			}
			_finished.Dispose();
		}
	}

	private static void WorkerPool()
	{
		Console.WriteLine("-- worker pool --");

		const int Rounds = 300;
		const int JobCount = 64;

		var dispatcher = new Dispatcher(4);
		var jobs = new int[JobCount];
		var results = new long[JobCount];
		var jobsPerWorker = new int[dispatcher.ThreadCount];
		var dispatchesPerWorker = new int[dispatcher.ThreadCount];
		for (int i = 0; i < JobCount; i++) jobs[i] = i + 1;

		long total = 0;
		bool everyWorkerEveryRound = true;
		for (int round = 0; round < Rounds; round++)
		{
			int next = -1;
			int currentRound = round;
			dispatcher.DispatchWorkers(workerIndex =>
			{
				dispatchesPerWorker[workerIndex]++;

				int job;
				while ((job = Interlocked.Increment(ref next)) < JobCount)
				{
					long value = jobs[job];
					results[job] = value * value + currentRound;
					jobsPerWorker[workerIndex]++;
				}
			});

			for (int i = 0; i < JobCount; i++) total += results[i];
			for (int i = 0; i < dispatchesPerWorker.Length; i++)
			{
				if (dispatchesPerWorker[i] != round + 1) everyWorkerEveryRound = false;
			}
		}

		int jobsDone = 0;
		for (int i = 0; i < jobsPerWorker.Length; i++) jobsDone += jobsPerWorker[i];

		Print("total", total);
		Print("jobs done", jobsDone);
		Print("every worker took part in every round", everyWorkerEveryRound);

		dispatcher.Dispose();
		dispatcher.Dispose();
		Console.WriteLine("dispatcher disposed");
	}

	// ---- several handles ----

	private static void SeveralHandles()
	{
		Console.WriteLine("-- WaitAny and WaitAll --");

		var a = new AutoResetEvent(false);
		var b = new AutoResetEvent(false);
		var c = new ManualResetEvent(false);
		var handles = new WaitHandle[] { a, b, c };

		Print("WaitAny: nothing set", WaitHandle.WaitAny(handles, 20));
		Print("WaitAny: nothing set is WaitTimeout", WaitHandle.WaitAny(handles, 0) == WaitHandle.WaitTimeout);

		b.Set();
		Print("WaitAny: b set", WaitHandle.WaitAny(handles));
		Print("WaitAny: b was reset", WaitHandle.WaitAny(handles, 0));

		a.Set();
		c.Set();
		Print("WaitAny: a and c set", WaitHandle.WaitAny(handles));
		Print("WaitAny: c still set", WaitHandle.WaitAny(handles, TimeSpan.FromMilliseconds(50)));
		c.Reset();

		// set by another thread while this one waits
		var setter = new Thread(() =>
		{
			Thread.Sleep(30);
			c.Set();
		});
		setter.Start();
		Print("WaitAny: c set later", WaitHandle.WaitAny(handles, 10000));
		setter.Join();
		c.Reset();

		setter = new Thread(() =>
		{
			Thread.Sleep(30);
			a.Set();
		});
		setter.Start();
		Print("WaitAny: a set later, no timeout", WaitHandle.WaitAny(handles));
		setter.Join();

		// a semaphore and a mutex among the handles
		var semaphore = new Semaphore(0, 2);
		var mutex = new Mutex();
		var mixed = new WaitHandle[] { semaphore, a, mutex };
		Print("WaitAny: free mutex", WaitHandle.WaitAny(mixed));
		mutex.ReleaseMutex();
		semaphore.Release();
		Print("WaitAny: semaphore released", WaitHandle.WaitAny(mixed));
		Print("WaitAny: semaphore taken", semaphore.WaitOne(0));
		Print("WaitAny: mutex free again", WaitHandle.WaitAny(mixed, 0));
		mutex.ReleaseMutex();

		// WaitAll
		a.Set();
		b.Set();
		c.Set();
		Print("WaitAll: all set", WaitHandle.WaitAll(handles));
		Print("WaitAll: the events that reset themselves were reset", !a.WaitOne(0) && !b.WaitOne(0) && c.WaitOne(0));

		c.Reset();
		a.Set();
		Print("WaitAll: one missing", WaitHandle.WaitAll(handles, 30));
		Print("WaitAll: a is still set after the timeout", a.WaitOne(0));

		setter = new Thread(() =>
		{
			Thread.Sleep(10);
			c.Set();
			Thread.Sleep(10);
			a.Set();
			Thread.Sleep(10);
			b.Set();
		});
		setter.Start();
		Print("WaitAll: set one by one", WaitHandle.WaitAll(handles, 10000));
		setter.Join();

		Report("WaitAny(null)", () => WaitHandle.WaitAny(null!));
		Report("WaitAll(empty)", () => WaitHandle.WaitAll(new WaitHandle[0]));
	}

	// ---- semaphores and mutexes ----

	private static void Semaphores()
	{
		Console.WriteLine("-- Semaphore --");

		var semaphore = new Semaphore(2, 3);
		Print("first", semaphore.WaitOne(0));
		Print("second", semaphore.WaitOne(0));
		Print("third", semaphore.WaitOne(0));
		Print("third with a timeout", semaphore.WaitOne(20));
		Print("Release returns the count before", semaphore.Release());
		Print("Release(2) returns the count before", semaphore.Release(2));
		Report("Release beyond the maximum", () => semaphore.Release());
		Report("Release(0)", () => semaphore.Release(0));
		Report("new Semaphore(3, 2)", () => new Semaphore(3, 2));
		Report("new Semaphore(-1, 2)", () => new Semaphore(-1, 2));
		Print("count is unchanged after the failed Release", semaphore.WaitOne(0) && semaphore.WaitOne(0) && semaphore.WaitOne(0) && !semaphore.WaitOne(0));

		// never more than three threads inside
		var limit = new Semaphore(3, 3);
		int inside = 0;
		int mostInside = 0;
		int visits = 0;
		RunThreads(ThreadCount, _ =>
		{
			for (int i = 0; i < 200; i++)
			{
				limit.WaitOne();
				int now = Interlocked.Increment(ref inside);
				int seen;
				do
				{
					seen = Volatile.Read(ref mostInside);
				}
				while (now > seen && Interlocked.CompareExchange(ref mostInside, now, seen) != seen);

				if ((i & 15) == 0) Thread.Yield();
				Interlocked.Increment(ref visits);
				Interlocked.Decrement(ref inside);
				limit.Release();
			}
		});
		Print("visits", visits);
		Print("never more than three inside", mostInside <= 3);
		Print("all permits back", limit.WaitOne(0) && limit.Release() == 2);

		// a thread that waits is woken by a release from another thread
		var handOver = new Semaphore(0, 1);
		bool got = false;
		var waiter = new Thread(() => got = handOver.WaitOne(10000));
		waiter.Start();
		Thread.Sleep(20);
		handOver.Release();
		waiter.Join();
		Print("woken by Release", got);

		Console.WriteLine("-- Mutex --");

		var mutex = new Mutex();
		Print("WaitOne", mutex.WaitOne());
		Print("WaitOne again by the owner", mutex.WaitOne(0));

		bool otherGotIn = true;
		var other = new Thread(() =>
		{
			otherGotIn = mutex.WaitOne(20);
			Report("ReleaseMutex by a thread that does not own it", () => mutex.ReleaseMutex());
		});
		other.Start();
		other.Join();
		Print("other thread got in", otherGotIn);

		mutex.ReleaseMutex();
		other = new Thread(() => otherGotIn = mutex.WaitOne(0));
		other.Start();
		other.Join();
		Print("other thread got in after one release of two", otherGotIn);

		mutex.ReleaseMutex();
		Report("ReleaseMutex once too often", () => mutex.ReleaseMutex());

		other = new Thread(() =>
		{
			otherGotIn = mutex.WaitOne(0);
			if (otherGotIn) mutex.ReleaseMutex();
		});
		other.Start();
		other.Join();
		Print("other thread got in after both", otherGotIn);

		var owned = new Mutex(true);
		other = new Thread(() => otherGotIn = owned.WaitOne(0));
		other.Start();
		other.Join();
		Print("initially owned mutex is taken", !otherGotIn);
		owned.ReleaseMutex();

		long counter = 0;
		RunThreads(ThreadCount, _ =>
		{
			for (int i = 0; i < 2000; i++)
			{
				mutex.WaitOne();
				long seen = counter;
				counter = seen + 1;
				mutex.ReleaseMutex();
			}
		});
		Print("counter", counter);
	}

	// ---- the slim variants ----

	private static void Slim()
	{
		Console.WriteLine("-- ManualResetEventSlim --");

		var slim = new ManualResetEventSlim();
		Print("IsSet at first", slim.IsSet);
		Print("Wait(0)", slim.Wait(0));
		Print("Wait(20)", slim.Wait(20));
		Print("Wait(TimeSpan)", slim.Wait(TimeSpan.FromMilliseconds(5)));
		slim.Set();
		Print("IsSet after Set", slim.IsSet);
		Print("Wait(0) after Set", slim.Wait(0));
		slim.Wait();
		slim.Reset();
		Print("IsSet after Reset", slim.IsSet);
		Print("initially set", new ManualResetEventSlim(true).IsSet);
		Print("spin count", new ManualResetEventSlim(false, 123).SpinCount);

		int through = 0;
		var threads = new Thread[ThreadCount];
		for (int i = 0; i < ThreadCount; i++)
		{
			threads[i] = new Thread(() =>
			{
				slim.Wait();
				Interlocked.Increment(ref through);
			});
			threads[i].Start();
		}
		Thread.Sleep(20);
		Print("threads through before Set", through);
		slim.Set();
		for (int i = 0; i < ThreadCount; i++) threads[i].Join();
		Print("threads through after Set", through);

		// set and waited for many times, by two threads that take turns
		var request = new ManualResetEventSlim(false);
		var response = new ManualResetEventSlim(false);
		int served = 0;
		var server = new Thread(() =>
		{
			for (int i = 0; i < 2000; i++)
			{
				request.Wait();
				request.Reset();
				served++;
				response.Set();
			}
		});
		server.Start();
		for (int i = 0; i < 2000; i++)
		{
			request.Set();
			response.Wait();
			response.Reset();
		}
		server.Join();
		Print("requests served", served);

		slim.Dispose();
		Report("Wait after Dispose", () => slim.Wait(0));

		Console.WriteLine("-- SemaphoreSlim --");

		var semaphore = new SemaphoreSlim(2, 3);
		Print("CurrentCount", semaphore.CurrentCount);
		Print("first", semaphore.Wait(0));
		Print("second", semaphore.Wait(0));
		Print("third", semaphore.Wait(0));
		Print("third with a timeout", semaphore.Wait(20));
		Print("CurrentCount when empty", semaphore.CurrentCount);
		Print("Release returns the count before", semaphore.Release());
		Print("Release(2) returns the count before", semaphore.Release(2));
		Print("CurrentCount when full", semaphore.CurrentCount);
		Report("Release beyond the maximum", () => semaphore.Release());
		Report("Release(0)", () => semaphore.Release(0));
		Report("new SemaphoreSlim(3, 2)", () => new SemaphoreSlim(3, 2));
		Print("without a maximum", new SemaphoreSlim(0).Release(1000) == 0);

		var limit = new SemaphoreSlim(2);
		int inside = 0;
		int mostInside = 0;
		int visits = 0;
		RunThreads(ThreadCount, _ =>
		{
			for (int i = 0; i < 300; i++)
			{
				limit.Wait();
				int now = Interlocked.Increment(ref inside);
				int seen;
				do
				{
					seen = Volatile.Read(ref mostInside);
				}
				while (now > seen && Interlocked.CompareExchange(ref mostInside, now, seen) != seen);

				Interlocked.Increment(ref visits);
				Interlocked.Decrement(ref inside);
				limit.Release();
			}
		});
		Print("visits", visits);
		Print("never more than two inside", mostInside <= 2);
		Print("CurrentCount at the end", limit.CurrentCount);

		Console.WriteLine("-- CountdownEvent --");

		var countdown = new CountdownEvent(3);
		Print("InitialCount", countdown.InitialCount);
		Print("IsSet at first", countdown.IsSet);
		Print("Signal", countdown.Signal());
		Print("CurrentCount", countdown.CurrentCount);
		Print("Wait(10)", countdown.Wait(10));
		countdown.AddCount();
		Print("CurrentCount after AddCount", countdown.CurrentCount);
		Print("Signal(2)", countdown.Signal(2));
		Print("last Signal", countdown.Signal());
		Print("IsSet", countdown.IsSet);
		Print("Wait(0)", countdown.Wait(0));
		Print("TryAddCount when set", countdown.TryAddCount());
		Report("AddCount when set", () => countdown.AddCount());
		Report("Signal when set", () => countdown.Signal());
		countdown.Reset();
		Print("CurrentCount after Reset", countdown.CurrentCount);
		Report("Signal(4) of three", () => countdown.Signal(4));
		countdown.Reset(ThreadCount);

		long sum = 0;
		for (int i = 0; i < ThreadCount; i++)
		{
			int index = i;
			threads[i] = new Thread(() =>
			{
				Interlocked.Add(ref sum, index + 1);
				countdown.Signal();
			});
			threads[i].Start();
		}
		countdown.Wait();
		Print("sum when the countdown is over", Interlocked.Read(ref sum));
		for (int i = 0; i < ThreadCount; i++) threads[i].Join();

		Console.WriteLine("-- Barrier --");

		const int Phases = 5;
		int postPhases = 0;
		var phaseSums = new int[Phases];
		bool sumsCompleteInPostPhase = true;
		var barrier = new Barrier(4, finished =>
		{
			// runs once per phase, when every thread has added its part
			if (phaseSums[(int)finished.CurrentPhaseNumber] != 1 + 2 + 3 + 4) sumsCompleteInPostPhase = false;
			postPhases++;
		});
		RunThreads(4, thread =>
		{
			for (int phase = 0; phase < Phases; phase++)
			{
				Interlocked.Add(ref phaseSums[phase], thread + 1);
				barrier.SignalAndWait();
			}
		});
		Print("phases", barrier.CurrentPhaseNumber);
		Print("post-phase actions", postPhases);
		Print("every thread arrived before each post-phase action", sumsCompleteInPostPhase);
		Print("participants", barrier.ParticipantCount);
		Print("participants remaining", barrier.ParticipantsRemaining);

		var lonely = new Barrier(2);
		Print("SignalAndWait(20) without the other thread", lonely.SignalAndWait(20));
		lonely.RemoveParticipant();
		Print("SignalAndWait as the only participant", lonely.SignalAndWait(0));
		Print("phase of the lonely barrier", lonely.CurrentPhaseNumber);
	}

	// ---- SpinLock and SpinWait ----

	private static SpinLock s_spinLock = new SpinLock(false);
	private static long s_spinCounter;

	private static void Spinning()
	{
		Console.WriteLine("-- SpinLock --");

		var tracked = new SpinLock();
		Print("tracking by default", tracked.IsThreadOwnerTrackingEnabled);
		Print("IsHeld at first", tracked.IsHeld);

		bool taken = false;
		tracked.Enter(ref taken);
		Print("lockTaken", taken);
		Print("IsHeld", tracked.IsHeld);
		Print("IsHeldByCurrentThread", tracked.IsHeldByCurrentThread);

		bool again = false;
		try
		{
			tracked.Enter(ref again);
			Console.WriteLine("entered twice");
		}
		catch (LockRecursionException)
		{
			Console.WriteLine("LockRecursionException for entering twice");
		}
		Print("lockTaken of the second Enter", again);

		try
		{
			tracked.Enter(ref taken);
			Console.WriteLine("a lockTaken that is true was accepted");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException for a lockTaken that is true");
		}
		taken = true;

		tracked.Exit();
		Print("IsHeld after Exit", tracked.IsHeld);
		try
		{
			tracked.Exit();
			Console.WriteLine("Exit without Enter was accepted");
		}
		catch (SynchronizationLockException)
		{
			Console.WriteLine("SynchronizationLockException for Exit without Enter");
		}

		taken = false;
		tracked.TryEnter(ref taken);
		Print("TryEnter when free", taken);
		tracked.Exit(false);

		var anonymous = new SpinLock(false);
		Print("tracking disabled", !anonymous.IsThreadOwnerTrackingEnabled);
		taken = false;
		anonymous.Enter(ref taken);
		Print("IsHeld without tracking", anonymous.IsHeld);
		bool second = false;
		anonymous.TryEnter(ref second);
		Print("TryEnter when held", second);
		anonymous.TryEnter(20, ref second);
		Print("TryEnter(20) when held", second);
		anonymous.TryEnter(TimeSpan.FromMilliseconds(5), ref second);
		Print("TryEnter(TimeSpan) when held", second);
		try
		{
			Print("IsHeldByCurrentThread without tracking", anonymous.IsHeldByCurrentThread);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException for IsHeldByCurrentThread without tracking");
		}
		anonymous.Exit();
		Print("IsHeld after Exit without tracking", anonymous.IsHeld);

		// many threads, one spin lock in a static field
		RunThreads(ThreadCount, _ =>
		{
			for (int i = 0; i < 20000; i++)
			{
				bool lockTaken = false;
				try
				{
					s_spinLock.Enter(ref lockTaken);
					long seen = s_spinCounter;
					s_spinCounter = seen + 1;
				}
				finally
				{
					if (lockTaken) s_spinLock.Exit(false);
				}
			}
		});
		Print("counter", s_spinCounter);

		// a spin lock with owner tracking in an object
		var shared = new SpinLockHolder();
		RunThreads(ThreadCount, _ =>
		{
			for (int i = 0; i < 10000; i++)
			{
				bool lockTaken = false;
				shared.Lock.Enter(ref lockTaken);
				shared.Counter++;
				shared.Lock.Exit();
			}
		});
		Print("counter with tracking", shared.Counter);

		Console.WriteLine("-- SpinWait --");

		var spinner = new SpinWait();
		Print("Count at first", spinner.Count);
		for (int i = 0; i < 10; i++) spinner.SpinOnce();
		Print("Count after ten spins", spinner.Count);
		Print("NextSpinWillYield after ten spins", spinner.NextSpinWillYield);
		for (int i = 0; i < 25; i++) spinner.SpinOnce(-1);
		spinner.SpinOnce(30);
		Print("Count after more", spinner.Count);
		spinner.Reset();
		Print("Count after Reset", spinner.Count);
		Report("SpinOnce(-2)", () => new SpinWait().SpinOnce(-2));

		int flag = 0;
		var setter = new Thread(() =>
		{
			Thread.Sleep(20);
			Volatile.Write(ref flag, 1);
		});
		setter.Start();
		SpinWait.SpinUntil(() => Volatile.Read(ref flag) == 1);
		setter.Join();
		Print("SpinUntil saw the flag", flag);
		Print("SpinUntil with a timeout", SpinWait.SpinUntil(() => false, 30));
		Print("SpinUntil(0)", SpinWait.SpinUntil(() => false, 0));
		Print("SpinUntil that holds", SpinWait.SpinUntil(() => true, TimeSpan.FromMilliseconds(1)));

		Thread.SpinWait(1000);
		Thread.SpinWait(0);
		Thread.SpinWait(-5);
		Console.WriteLine("Thread.SpinWait returned");
	}

	private sealed class SpinLockHolder
	{
		public SpinLock Lock = new SpinLock(true);
		public long Counter;
	}

	// ---- Volatile and volatile fields ----

	private enum Phase : byte
	{
		Idle,
		Working,
		Done
	}

	private sealed class Shared
	{
		public volatile bool Stop;
		public volatile byte Byte;
		public volatile sbyte SByte;
		public volatile short Short;
		public volatile ushort UShort;
		public volatile char Char;
		public volatile int Int;
		public volatile uint UInt;
		public volatile float Float;
		public volatile nint NInt;
		public volatile nuint NUInt;
		public volatile Phase Phase;
		public volatile string? Text;
		public volatile int[]? Numbers;
		public volatile Shared? Next;

		public static volatile int StaticInt;
		public static volatile bool StaticStop;
		public static volatile string? StaticText;

		// not volatile: accessed with Volatile.Read and Volatile.Write
		public bool PlainStop;
		public long Long;
		public double Double;
	}

	private struct Counters
	{
		public volatile int Value;
		public volatile bool Flag;
	}

	private sealed class CountersHolder
	{
		public Counters Counters;
	}

	private static void VolatileAccess()
	{
		Console.WriteLine("-- Volatile --");

		bool flag = false;
		Volatile.Write(ref flag, true);
		Print("bool", Volatile.Read(ref flag));

		sbyte int8 = 0;
		Volatile.Write(ref int8, -8);
		Print("sbyte", Volatile.Read(ref int8));

		byte uint8 = 0;
		Volatile.Write(ref uint8, 200);
		Print("byte", Volatile.Read(ref uint8));

		short int16 = 0;
		Volatile.Write(ref int16, -16000);
		Print("short", Volatile.Read(ref int16));

		ushort uint16 = 0;
		Volatile.Write(ref uint16, 60000);
		Print("ushort", Volatile.Read(ref uint16));

		int int32 = 0;
		Volatile.Write(ref int32, -2000000000);
		Print("int", Volatile.Read(ref int32));

		uint uint32 = 0;
		Volatile.Write(ref uint32, 4000000000);
		Print("uint", Volatile.Read(ref uint32));

		long int64 = 0;
		Volatile.Write(ref int64, -9000000000000000000);
		Print("long", Volatile.Read(ref int64));

		ulong uint64 = 0;
		Volatile.Write(ref uint64, 18000000000000000000);
		Print("ulong", Volatile.Read(ref uint64));

		nint native = 0;
		Volatile.Write(ref native, -123456);
		Print("nint", (long)Volatile.Read(ref native));

		nuint unsignedNative = 0;
		Volatile.Write(ref unsignedNative, 123456);
		Print("nuint", (ulong)Volatile.Read(ref unsignedNative));

		float single = 0;
		Volatile.Write(ref single, 1.5f);
		Print("float", Volatile.Read(ref single));

		double real = 0;
		Volatile.Write(ref real, -2.25);
		Print("double", Volatile.Read(ref real));

		string? text = null;
		Print("string at first", Volatile.Read(ref text));
		Volatile.Write(ref text, "written");
		Print("string", Volatile.Read(ref text));

		int[]? numbers = null;
		Volatile.Write(ref numbers, new[] { 1, 2, 3 });
		Print("array", Volatile.Read(ref numbers)!.Length);

		var array = new long[4];
		Volatile.Write(ref array[2], 77);
		Print("array element", Volatile.Read(ref array[2]) + array[2]);

		Volatile.WriteBarrier();
		Volatile.ReadBarrier();
		Interlocked.MemoryBarrier();
		Interlocked.MemoryBarrierProcessWide();
		Thread.MemoryBarrier();
		Console.WriteLine("barriers passed");

		Console.WriteLine("-- volatile fields --");

		var shared = new Shared();
		shared.Byte = 200;
		shared.SByte = -8;
		shared.Short = -16000;
		shared.UShort = 60000;
		shared.Char = 'x';
		shared.Int = -2000000000;
		shared.UInt = 4000000000;
		shared.Float = 1.5f;
		shared.NInt = -123456;
		shared.NUInt = 123456;
		shared.Phase = Phase.Working;
		shared.Text = "text";
		shared.Numbers = new[] { 4, 5 };
		shared.Next = new Shared();
		shared.Next.Int = 11;
		Shared.StaticInt = 42;
		Shared.StaticText = "static";

		Print("byte", shared.Byte);
		Print("sbyte", shared.SByte);
		Print("short", shared.Short);
		Print("ushort", shared.UShort);
		Print("char", shared.Char.ToString());
		Print("int", shared.Int);
		Print("uint", shared.UInt);
		Print("float", shared.Float);
		Print("nint", (long)shared.NInt);
		Print("nuint", (ulong)shared.NUInt);
		Print("enum is Working", shared.Phase == Phase.Working);
		Print("enum as a number", (int)shared.Phase);
		Print("string", shared.Text);
		Print("array", shared.Numbers[0] + shared.Numbers[1]);
		Print("object", shared.Next.Int);
		Print("static int", Shared.StaticInt);
		Print("static string", Shared.StaticText);

		// operators read and write
		shared.Int++;
		shared.Int += 10;
		shared.Byte++;
		shared.Short -= 1;
		shared.Float *= 2;
		shared.Phase = shared.Phase == Phase.Working ? Phase.Done : Phase.Idle;
		Shared.StaticInt *= 2;
		shared.Text += "!";
		shared.Next = null;
		Print("int after ++ and += 10", shared.Int);
		Print("byte after ++", shared.Byte);
		Print("short after -= 1", shared.Short);
		Print("float after *= 2", shared.Float);
		Print("enum is Done", shared.Phase == Phase.Done);
		Print("static int after *= 2", Shared.StaticInt);
		Print("string after +=", shared.Text);
		Print("object is null", shared.Next == null);

		// volatile fields of a struct, in an object and in a local
		var holder = new CountersHolder();
		holder.Counters.Value = 5;
		holder.Counters.Flag = true;
		holder.Counters.Value += 2;
		var local = holder.Counters;
		local.Value *= 3;
		Print("struct field in an object", holder.Counters.Value);
		Print("struct flag in an object", holder.Counters.Flag);
		Print("struct field in a local", local.Value);

		// A loop that waits for another thread to set a flag. Without volatile the C compiler may read the flag once.
		long spins = 0;
		var spinner = new Thread(() =>
		{
			long count = 0;
			while (!shared.Stop) count++;
			shared.Phase = Phase.Idle;
			spins = count;
		});
		spinner.Start();
		Thread.Sleep(30);
		shared.Stop = true;
		spinner.Join();
		Print("loop on a volatile field ended", spins >= 0 && shared.Phase == Phase.Idle);

		spinner = new Thread(() =>
		{
			long count = 0;
			while (!Shared.StaticStop) count++;
			spins = count;
		});
		spins = 0;
		spinner.Start();
		Thread.Sleep(30);
		Shared.StaticStop = true;
		spinner.Join();
		Print("loop on a static volatile field ended", spins >= 0);

		spinner = new Thread(() =>
		{
			long count = 0;
			while (!Volatile.Read(ref shared.PlainStop)) count++;
			Volatile.Write(ref shared.Long, count);
			Volatile.Write(ref shared.Double, 0.5);
		});
		spinner.Start();
		Thread.Sleep(30);
		Volatile.Write(ref shared.PlainStop, true);
		spinner.Join();
		Print("loop on Volatile.Read ended", Volatile.Read(ref shared.Long) >= 0 && Volatile.Read(ref shared.Double) == 0.5);

		// a value is published by one thread and picked up by others
		var published = new Shared();
		long seenSum = 0;
		var readers = new Thread[4];
		for (int i = 0; i < readers.Length; i++)
		{
			readers[i] = new Thread(() =>
			{
				int[]? seen;
				while ((seen = published.Numbers) == null) Thread.Yield();
				Interlocked.Add(ref seenSum, seen[0] + seen[1] + seen[2]);
			});
			readers[i].Start();
		}
		Thread.Sleep(10);
		published.Numbers = new[] { 100, 20, 3 };
		for (int i = 0; i < readers.Length; i++) readers[i].Join();
		Print("published array seen by the readers", seenSum);
	}

	// ---- Interlocked ----

	private enum Color
	{
		Red = 1,
		Green = 2,
		Blue = 3
	}

	private enum Wide : long
	{
		Small = 1,
		Large = 0x100000000
	}

	private static void InterlockedAdditions()
	{
		Console.WriteLine("-- Interlocked --");

		int int32 = 0b1100;
		Print("And returns the value before", Interlocked.And(ref int32, 0b1010));
		Print("after And", int32);
		Print("Or returns the value before", Interlocked.Or(ref int32, 0b0011));
		Print("after Or", int32);

		uint uint32 = 0xF0F0F0F0;
		Print("And uint", Interlocked.And(ref uint32, 0xFF00FF00));
		Print("after And uint", uint32);
		Print("Or uint", Interlocked.Or(ref uint32, 0x0000000F));
		Print("after Or uint", uint32);

		long int64 = 0x0FFF_0000_FFFF;
		Print("And long", Interlocked.And(ref int64, 0x00FF_0000_00FF));
		Print("after And long", int64);
		Print("Or long", Interlocked.Or(ref int64, 0x1000_0000_0000));
		Print("after Or long", int64);

		ulong uint64 = 0xFFFF_FFFF_FFFF_FFFF;
		Print("And ulong", Interlocked.And(ref uint64, 0xFF00_0000_0000_00FF));
		Print("after And ulong", uint64);
		Print("Or ulong", Interlocked.Or(ref uint64, 0x0000_0000_0000_FF00));
		Print("after Or ulong", uint64);

		uint32 = uint.MaxValue;
		Print("Increment uint wraps", Interlocked.Increment(ref uint32));
		Print("Decrement uint wraps", Interlocked.Decrement(ref uint32));
		Print("Add uint", Interlocked.Add(ref uint32, 5));
		uint64 = ulong.MaxValue;
		Print("Increment ulong wraps", Interlocked.Increment(ref uint64));
		Print("Decrement ulong wraps", Interlocked.Decrement(ref uint64));
		Print("Add ulong", Interlocked.Add(ref uint64, 6));
		Print("Read ulong", Interlocked.Read(ref uint64));
		Print("Exchange uint", Interlocked.Exchange(ref uint32, 7));
		Print("CompareExchange uint", Interlocked.CompareExchange(ref uint32, 8, 7) + uint32);
		Print("Exchange ulong", Interlocked.Exchange(ref uint64, 9));
		Print("CompareExchange ulong that fails", Interlocked.CompareExchange(ref uint64, 10, 1) + uint64);

		nint native = 5;
		Print("Exchange nint", (long)Interlocked.Exchange(ref native, -6));
		Print("CompareExchange nint", (long)Interlocked.CompareExchange(ref native, 7, -6));
		Print("after CompareExchange nint", (long)native);

		nuint unsignedNative = 5;
		Print("Exchange nuint", (ulong)Interlocked.Exchange(ref unsignedNative, 6));
		Print("CompareExchange nuint", (ulong)Interlocked.CompareExchange(ref unsignedNative, 7, 6));
		Print("CompareExchange nuint that fails", (ulong)Interlocked.CompareExchange(ref unsignedNative, 8, 6));
		Print("after CompareExchange nuint", (ulong)unsignedNative);

		float single = 1.5f;
		Print("Exchange float", Interlocked.Exchange(ref single, 2.5f));
		Print("CompareExchange float", Interlocked.CompareExchange(ref single, 3.5f, 2.5f));
		Print("CompareExchange float that fails", Interlocked.CompareExchange(ref single, 9.5f, 2.5f));
		Print("after CompareExchange float", single);

		double real = -1.25;
		Print("Exchange double", Interlocked.Exchange(ref real, 2.75));
		Print("CompareExchange double", Interlocked.CompareExchange(ref real, 1e100, 2.75));
		Print("CompareExchange double that fails", Interlocked.CompareExchange(ref real, 0.0, 2.75));
		Print("after CompareExchange double", real);

		// the generic forms: references, and values of four and eight bytes
		string text = "first";
		Print("Exchange<string>", Interlocked.Exchange(ref text, "second"));
		Print("CompareExchange<string>", Interlocked.CompareExchange(ref text, "third", "second"));
		Print("after CompareExchange<string>", text);

		Color color = Color.Red;
		Print("Exchange<enum>", (int)Interlocked.Exchange(ref color, Color.Green));
		Print("CompareExchange<enum>", (int)Interlocked.CompareExchange(ref color, Color.Blue, Color.Green));
		Print("CompareExchange<enum> that fails", (int)Interlocked.CompareExchange(ref color, Color.Red, Color.Green));
		Print("after CompareExchange<enum>", (int)color);

		Wide wide = Wide.Small;
		Print("Exchange<long enum>", (long)Interlocked.Exchange(ref wide, Wide.Large));
		Print("CompareExchange<long enum>", (long)Interlocked.CompareExchange(ref wide, Wide.Small, Wide.Large));
		Print("after CompareExchange<long enum>", (long)wide);

		Print("Exchange<int>", Interlocked.Exchange<int>(ref int32, 100));
		Print("CompareExchange<long>", Interlocked.CompareExchange<long>(ref int64, 200, int64) > 0);
		Print("after the generic exchanges", int32 + int64);

		// each thread sets and clears its own bit of a shared word
		int bits = 0;
		long changes = 0;
		RunThreads(ThreadCount, thread =>
		{
			int bit = 1 << thread;
			long own = 0;
			for (int i = 0; i < 5000; i++)
			{
				if ((Interlocked.Or(ref bits, bit) & bit) == 0) own++;
				if ((Interlocked.And(ref bits, ~bit) & bit) != 0) own++;
			}
			Interlocked.Or(ref bits, bit);
			Interlocked.Add(ref changes, own);
		});
		Print("bits", bits);
		Print("changes seen", changes);
	}

	// ---- Thread ----

	private static void Threads()
	{
		Console.WriteLine("-- Thread --");

		Thread main = Thread.CurrentThread;
		Print("main is alive", main.IsAlive);
		Print("main is a background thread", main.IsBackground);
		Print("main is a pool thread", main.IsThreadPoolThread);
		Print("main is the current thread", ReferenceEquals(main, Thread.CurrentThread));
		Print("main id is the environment's", main.ManagedThreadId == Environment.CurrentManagedThreadId);
		Print("default priority", (int)main.Priority);

		var release = new ManualResetEventSlim(false);
		int idInside = 0;
		bool currentInside = false;
		Thread? created = null;
		created = new Thread(() =>
		{
			idInside = Environment.CurrentManagedThreadId;
			currentInside = ReferenceEquals(Thread.CurrentThread, created);
			release.Wait();
		});
		created.Name = "worker";
		created.Priority = ThreadPriority.AboveNormal;
		Print("priority before Start", (int)created.Priority);
		Print("alive before Start", created.IsAlive);
		created.Start();
		Print("alive after Start", created.IsAlive);
		Print("priority while it runs", (int)created.Priority);
		Print("a pool thread", created.IsThreadPoolThread);
		Print("Join(20) while it runs", created.Join(20));
		Print("Join(TimeSpan) while it runs", created.Join(TimeSpan.FromMilliseconds(5)));
		release.Set();
		created.Join();
		Print("Join(0) when it has finished", created.Join(0));
		Print("alive after Join", created.IsAlive);
		Print("name", created.Name);
		Print("id inside is the id outside", idInside == created.ManagedThreadId);
		Print("id differs from main", created.ManagedThreadId != main.ManagedThreadId);
		Print("CurrentThread inside", currentInside);

		var background = new Thread(() => { });
		background.Priority = ThreadPriority.Lowest;
		Print("lowest priority", (int)background.Priority);
		background.Priority = ThreadPriority.Highest;
		Print("highest priority", (int)background.Priority);
		background.IsBackground = true;
		Print("background", background.IsBackground);
		background.Start();
		background.Join();

		Thread.Sleep(0);
		Thread.Sleep(1);
		Thread.Sleep(TimeSpan.FromMilliseconds(2));
		Thread.Yield();
		Print("infinite time span in milliseconds", Timeout.InfiniteTimeSpan.TotalMilliseconds);
		Print("Timeout.Infinite", Timeout.Infinite);
	}

	// ---- cancellation ----

	private static void Cancellation()
	{
		Console.WriteLine("-- cancellation --");

		Print("None can be canceled", CancellationToken.None.CanBeCanceled);
		Print("None is canceled", CancellationToken.None.IsCancellationRequested);
		Print("default equals None", default(CancellationToken) == CancellationToken.None);
		Print("canceled from the start", new CancellationToken(true).IsCancellationRequested);
		Report("ThrowIfCancellationRequested on None", () => CancellationToken.None.ThrowIfCancellationRequested());
		Report("ThrowIfCancellationRequested when canceled", () => new CancellationToken(true).ThrowIfCancellationRequested());

		var source = new CancellationTokenSource();
		CancellationToken token = source.Token;
		Print("can be canceled", token.CanBeCanceled);
		Print("canceled at first", token.IsCancellationRequested);
		Print("tokens of one source are equal", token == source.Token && token.Equals(source.Token));
		Print("tokens of two sources differ", token != new CancellationTokenSource().Token);

		string calls = "";
		token.Register(() => calls += "a");
		CancellationTokenRegistration second = token.Register(() => calls += "b");
		token.Register(state => calls += (string)state!, "c");
		Print("unregister", second.Unregister());
		Print("unregister again", second.Unregister());

		source.Cancel();
		Print("canceled", token.IsCancellationRequested && source.IsCancellationRequested);
		Print("callbacks, newest first", calls);
		token.Register(() => calls += "d");
		Print("registered when canceled", calls);
		source.Cancel();
		Print("canceled twice", calls);

		try
		{
			token.ThrowIfCancellationRequested();
		}
		catch (OperationCanceledException exception)
		{
			Print("exception carries the token", exception.CancellationToken == token);
		}

		// exceptions of callbacks
		var failing = new CancellationTokenSource();
		failing.Token.Register(() => throw new InvalidOperationException("first registered"));
		failing.Token.Register(() => throw new ArgumentException("second registered"));
		try
		{
			failing.Cancel();
			Console.WriteLine("no exception");
		}
		catch (AggregateException exception)
		{
			Print("exceptions of the callbacks", exception.InnerExceptions.Count);
			Print("first is the newest callback's", exception.InnerExceptions[0] is ArgumentException);
		}

		// linked sources
		var parent = new CancellationTokenSource();
		var linked = CancellationTokenSource.CreateLinkedTokenSource(parent.Token, CancellationToken.None);
		Print("linked canceled at first", linked.IsCancellationRequested);
		parent.Cancel();
		Print("linked canceled with its parent", linked.IsCancellationRequested);
		Print("linked to a canceled token", CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken(true)).IsCancellationRequested);

		// waits that end when the token is canceled
		var never = new ManualResetEventSlim(false);
		var canceler = new CancellationTokenSource();
		var worker = new Thread(() =>
		{
			Thread.Sleep(30);
			canceler.Cancel();
		});
		worker.Start();
		Report("ManualResetEventSlim.Wait(token)", () => never.Wait(canceler.Token));
		worker.Join();
		Report("ManualResetEventSlim.Wait with a canceled token", () => never.Wait(10, canceler.Token));

		var empty = new SemaphoreSlim(0);
		canceler = new CancellationTokenSource();
		worker = new Thread(() =>
		{
			Thread.Sleep(30);
			canceler.Cancel();
		});
		worker.Start();
		Report("SemaphoreSlim.Wait(10000, token)", () => empty.Wait(10000, canceler.Token));
		worker.Join();

		canceler = new CancellationTokenSource();
		Print("SemaphoreSlim.Wait(20, token) times out", !empty.Wait(20, canceler.Token));
		empty.Release();
		Print("SemaphoreSlim.Wait(token) when available", empty.Wait(1000, canceler.Token));

		var countdown = new CountdownEvent(1);
		worker = new Thread(() =>
		{
			Thread.Sleep(30);
			canceler.Cancel();
		});
		worker.Start();
		Report("CountdownEvent.Wait(token)", () => countdown.Wait(canceler.Token));
		worker.Join();

		source.Dispose();
		Console.WriteLine("disposed");
	}

	private static int Main()
	{
		Events();
		WorkerPool();
		SeveralHandles();
		Semaphores();
		Slim();
		Spinning();
		VolatileAccess();
		InterlockedAdditions();
		Threads();
		Cancellation();
		Console.WriteLine("done");
		return 0;
	}
}
