using System;
using System.Threading;

// Locks, events, semaphores and the other synchronization types in a program that never starts a thread:
// the runtime is then built without its locks, and everything must behave as it does for the only thread
// of a program with threads. Nothing here may wait for something only another thread could do.
internal static class Program
{
	private static volatile int s_volatileNumber;
	private static volatile string? s_volatileText;
	private static volatile bool s_volatileFlag;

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

	private static void Print(string label, string? value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value ?? "null");
	}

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
		catch (ApplicationException)
		{
			Console.WriteLine("ApplicationException");
		}
		catch (OperationCanceledException)
		{
			Console.WriteLine("OperationCanceledException");
		}
		catch (ObjectDisposedException)
		{
			Console.WriteLine("ObjectDisposedException");
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("ArgumentNullException");
		}
	}

	private static void Monitors()
	{
		Console.WriteLine("-- Monitor --");
		object gate = new object();
		int depth = 0;
		lock (gate)
		{
			depth++;
			lock (gate)
			{
				depth++;
				Print("entered inside two locks", Monitor.IsEntered(gate));
			}
			Print("entered inside one lock", Monitor.IsEntered(gate));
		}
		Print("depth", depth);
		Print("entered outside", Monitor.IsEntered(gate));

		Print("TryEnter", Monitor.TryEnter(gate));
		Print("TryEnter again", Monitor.TryEnter(gate, 0));
		bool taken = false;
		Monitor.TryEnter(gate, TimeSpan.FromMilliseconds(5), ref taken);
		Print("TryEnter with lockTaken", taken);
		Print("Wait(10) without a pulse", Monitor.Wait(gate, 10));
		Print("still entered after Wait", Monitor.IsEntered(gate));
		Monitor.Pulse(gate);
		Monitor.PulseAll(gate);
		Monitor.Exit(gate);
		Monitor.Exit(gate);
		Print("entered after two of three exits", Monitor.IsEntered(gate));
		Monitor.Exit(gate);
		Print("entered after the last exit", Monitor.IsEntered(gate));

		Report("Exit without Enter", () => Monitor.Exit(gate));
		Report("Wait without Enter", () => Monitor.Wait(gate, 0));
		Report("Pulse without Enter", () => Monitor.Pulse(gate));
		Report("PulseAll without Enter", () => Monitor.PulseAll(gate));
		Report("Enter(null)", () => Monitor.Enter(null!));

		// many monitors at once
		var gates = new object[300];
		for (int i = 0; i < gates.Length; i++)
		{
			gates[i] = new object();
			Monitor.Enter(gates[i]);
		}
		int entered = 0;
		for (int i = 0; i < gates.Length; i++)
		{
			if (Monitor.IsEntered(gates[i])) entered++;
		}
		Print("monitors entered", entered);
		for (int i = gates.Length - 1; i >= 0; i--) Monitor.Exit(gates[i]);
		entered = 0;
		for (int i = 0; i < gates.Length; i++)
		{
			if (Monitor.IsEntered(gates[i])) entered++;
		}
		Print("monitors entered after the exits", entered);

		Console.WriteLine("-- Lock --");
		var padlock = new Lock();
		Print("held at first", padlock.IsHeldByCurrentThread);
		using (padlock.EnterScope())
		{
			Print("held in a scope", padlock.IsHeldByCurrentThread);
			lock (padlock)
			{
				Print("held in a lock statement", padlock.IsHeldByCurrentThread);
			}
		}
		Print("held after the scope", padlock.IsHeldByCurrentThread);
		Print("TryEnter", padlock.TryEnter());
		Print("TryEnter(0)", padlock.TryEnter(0));
		padlock.Exit();
		padlock.Exit();
		Print("held after the exits", padlock.IsHeldByCurrentThread);
		Report("Exit without Enter", () => padlock.Exit());
	}

	private static void Handles()
	{
		Console.WriteLine("-- events --");
		var auto = new AutoResetEvent(false);
		Print("WaitOne(0) when not set", auto.WaitOne(0));
		Print("WaitOne(10) when not set", auto.WaitOne(10));
		Print("Set", auto.Set());
		Print("Set again", auto.Set());
		Print("WaitOne(0) when set", auto.WaitOne(0));
		Print("WaitOne(0) once it was taken", auto.WaitOne(0));
		auto.Set();
		Print("WaitOne() when set", auto.WaitOne());
		Print("Reset", auto.Reset());

		var manual = new ManualResetEvent(true);
		Print("manual: WaitOne() when set", manual.WaitOne());
		Print("manual: WaitOne(0) stays set", manual.WaitOne(0));
		manual.Reset();
		Print("manual: WaitOne(TimeSpan) after Reset", manual.WaitOne(TimeSpan.FromMilliseconds(5)));

		var other = new EventWaitHandle(false, EventResetMode.ManualReset);
		Print("WaitAny of nothing set", WaitHandle.WaitAny(new WaitHandle[] { auto, manual, other }, 10) == WaitHandle.WaitTimeout);
		other.Set();
		Print("WaitAny", WaitHandle.WaitAny(new WaitHandle[] { auto, manual, other }));
		Print("WaitAll when one is not set", WaitHandle.WaitAll(new WaitHandle[] { other, manual }, 10));
		manual.Set();
		auto.Set();
		Print("WaitAll", WaitHandle.WaitAll(new WaitHandle[] { other, manual, auto }));
		Print("WaitAll took the auto reset event", !auto.WaitOne(0));

		auto.Dispose();
		Report("Set when disposed", () => auto.Set());
		manual.Close();
		other.Dispose();

		Console.WriteLine("-- Semaphore and Mutex --");
		var semaphore = new Semaphore(1, 3);
		Print("WaitOne(0)", semaphore.WaitOne(0));
		Print("WaitOne(0) when empty", semaphore.WaitOne(0));
		Print("WaitOne(10) when empty", semaphore.WaitOne(10));
		Print("Release()", semaphore.Release());
		Print("Release(2)", semaphore.Release(2));
		Report("Release() when full", () => semaphore.Release());
		Print("WaitOne() three times", semaphore.WaitOne() && semaphore.WaitOne() && semaphore.WaitOne());
		Print("WaitOne(0) after that", semaphore.WaitOne(0));
		semaphore.Dispose();

		var mutex = new Mutex();
		Print("WaitOne()", mutex.WaitOne());
		Print("WaitOne(0) again", mutex.WaitOne(0));
		mutex.ReleaseMutex();
		mutex.ReleaseMutex();
		Report("ReleaseMutex when not owned", () => mutex.ReleaseMutex());
		var owned = new Mutex(true);
		owned.ReleaseMutex();
		Report("ReleaseMutex of one owned from the start, twice", () => owned.ReleaseMutex());
		mutex.Dispose();
		owned.Dispose();
	}

	private static void Slim()
	{
		Console.WriteLine("-- slim --");
		var signal = new ManualResetEventSlim(false);
		Print("IsSet", signal.IsSet);
		Print("Wait(0)", signal.Wait(0));
		Print("Wait(10)", signal.Wait(10));
		signal.Set();
		Print("IsSet after Set", signal.IsSet);
		signal.Wait();
		Print("Wait(TimeSpan) when set", signal.Wait(TimeSpan.FromMilliseconds(1)));
		signal.Reset();
		Print("IsSet after Reset", signal.IsSet);

		var semaphore = new SemaphoreSlim(2, 4);
		Print("CurrentCount", semaphore.CurrentCount);
		semaphore.Wait();
		Print("Wait(0)", semaphore.Wait(0));
		Print("Wait(0) when empty", semaphore.Wait(0));
		Print("Wait(10) when empty", semaphore.Wait(10));
		Print("Release()", semaphore.Release());
		Print("Release(3)", semaphore.Release(3));
		Print("CurrentCount after the releases", semaphore.CurrentCount);
		Report("Release() when full", () => semaphore.Release());

		var countdown = new CountdownEvent(3);
		Print("Signal()", countdown.Signal());
		Print("Wait(5)", countdown.Wait(5));
		Print("Signal(2)", countdown.Signal(2));
		Print("IsSet", countdown.IsSet);
		countdown.Wait();
		Print("CurrentCount", countdown.CurrentCount);
		Report("Signal() when set", () => countdown.Signal());
		countdown.Reset(1);
		Print("TryAddCount", countdown.TryAddCount());
		Print("CurrentCount after Reset(1) and TryAddCount", countdown.CurrentCount);

		var spinLock = new SpinLock(true);
		bool taken = false;
		spinLock.Enter(ref taken);
		Print("SpinLock taken", taken && spinLock.IsHeld && spinLock.IsHeldByCurrentThread);
		spinLock.Exit();
		Print("SpinLock held after Exit", spinLock.IsHeld);
		Report("SpinLock.Exit when not held", () => spinLock.Exit());

		var anonymous = new SpinLock(false);
		taken = false;
		anonymous.TryEnter(ref taken);
		bool second = false;
		anonymous.TryEnter(0, ref second);
		Print("anonymous SpinLock", taken && !second && anonymous.IsHeld);
		anonymous.Exit(true);
		Print("anonymous SpinLock held after Exit", anonymous.IsHeld);

		var spinner = new SpinWait();
		for (int i = 0; i < 25; i++) spinner.SpinOnce();
		Print("SpinWait.Count", spinner.Count);
		Print("NextSpinWillYield", spinner.NextSpinWillYield);
		spinner.Reset();
		Print("Count after Reset", spinner.Count);
		Print("SpinUntil that is true", SpinWait.SpinUntil(() => true, 100));
		Print("SpinUntil that never is", SpinWait.SpinUntil(() => false, 10));
	}

	private static void Atomics()
	{
		Console.WriteLine("-- Volatile and Interlocked --");
		int number = 5;
		Volatile.Write(ref number, Volatile.Read(ref number) + 1);
		Print("int", number);
		long big = long.MinValue;
		Volatile.Write(ref big, Volatile.Read(ref big) + 1);
		Print("long is MinValue + 1", big == long.MinValue + 1);
		double real = 1.5;
		Volatile.Write(ref real, Volatile.Read(ref real) * 2);
		Print("double is 3", real == 3.0);
		string? text = "a";
		Volatile.Write(ref text, Volatile.Read(ref text) + "b");
		Print("string", text);

		s_volatileNumber = 40;
		s_volatileNumber += 2;
		s_volatileText = "volatile";
		s_volatileFlag = !s_volatileFlag;
		Print("volatile int", s_volatileNumber);
		Print("volatile string", s_volatileText);
		Print("volatile bool", s_volatileFlag);

		int counter = 0;
		for (int i = 0; i < 1000; i++) Interlocked.Increment(ref counter);
		Print("Increment", counter);
		Print("Add", Interlocked.Add(ref counter, -400));
		Print("Exchange", Interlocked.Exchange(ref counter, 7));
		Print("CompareExchange", Interlocked.CompareExchange(ref counter, 8, 7));
		Print("after CompareExchange", counter);
		Print("Or", Interlocked.Or(ref counter, 0x30));
		Print("And", Interlocked.And(ref counter, 0x18));
		Print("after And", counter);
		long wide = 1L << 40;
		Print("Read", Interlocked.Read(ref wide) == 1L << 40);
		object? first = null;
		object marker = new object();
		Print("CompareExchange of a reference", Interlocked.CompareExchange(ref first, marker, null) == null && ReferenceEquals(first, marker));
		Interlocked.MemoryBarrier();
	}

	private static void Cancellation()
	{
		Console.WriteLine("-- cancellation --");
		var source = new CancellationTokenSource();
		string calls = "";
		source.Token.Register(() => calls += "a");
		CancellationTokenRegistration registration = source.Token.Register(() => calls += "b");
		source.Token.Register(() => calls += "c");
		registration.Dispose();
		Print("canceled at first", source.IsCancellationRequested);
		source.Cancel();
		Print("canceled", source.Token.IsCancellationRequested);
		Print("callbacks", calls);
		Report("ThrowIfCancellationRequested", () => source.Token.ThrowIfCancellationRequested());

		var signal = new ManualResetEventSlim(false);
		Report("ManualResetEventSlim.Wait(token)", () => signal.Wait(source.Token));
		var semaphore = new SemaphoreSlim(0);
		Report("SemaphoreSlim.Wait(100, token)", () => semaphore.Wait(100, source.Token));
		var fresh = new CancellationTokenSource();
		Print("SemaphoreSlim.Wait(10, token) times out", !semaphore.Wait(10, fresh.Token));
		semaphore.Release();
		Print("SemaphoreSlim.Wait(token) when available", semaphore.Wait(100, fresh.Token));
		source.Dispose();
		fresh.Dispose();
	}

	private static int Main()
	{
		Monitors();
		Handles();
		Slim();
		Atomics();
		Cancellation();
		Console.WriteLine("done");
		return 0;
	}
}
