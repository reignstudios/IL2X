using System;
using System.Threading;

// Monitor (the lock statement) and Lock. What threads print would come in any order, so they only compute
// and the main thread prints what came out of it.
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

	private static void Print(string label, string value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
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

	private sealed class Account
	{
		public long Balance;
		public int Operations;
	}

	// ---- many threads, one lock ----

	private static void Contention()
	{
		Console.WriteLine("-- contention --");

		var gate = new object();
		long counter = 0;
		RunThreads(ThreadCount, _ =>
		{
			for (int i = 0; i < 20000; i++)
			{
				lock (gate)
				{
					// not atomic: only right when the lock works
					long seen = counter;
					counter = seen + 1;
				}
			}
		});
		Print("counter", counter);

		// each account has its own lock; transfers lock two of them, always in the same order
		var accounts = new Account[16];
		for (int i = 0; i < accounts.Length; i++) accounts[i] = new Account { Balance = 1000 };
		RunThreads(ThreadCount, thread =>
		{
			uint random = (uint)(thread * 7919 + 17);
			for (int i = 0; i < 5000; i++)
			{
				random = random * 1664525 + 1013904223;
				int from = (int)(random >> 8) % accounts.Length;
				random = random * 1664525 + 1013904223;
				int to = (int)(random >> 8) % accounts.Length;
				if (from == to) continue;

				Account first = accounts[from < to ? from : to];
				Account second = accounts[from < to ? to : from];
				lock (first)
				{
					lock (second)
					{
						accounts[from].Balance -= 3;
						accounts[to].Balance += 3;
						accounts[from].Operations++;
					}
				}
			}
		});

		long total = 0;
		for (int i = 0; i < accounts.Length; i++) total += accounts[i].Balance;
		Print("total balance", total);
		Print("no monitor left behind", !Monitor.IsEntered(accounts[0]) && !Monitor.IsEntered(gate));
	}

	// ---- the thread that holds a monitor may take it again ----

	private static int Depth(object gate, int depth)
	{
		if (depth == 0) return Monitor.IsEntered(gate) ? 1 : 0;
		lock (gate) return Depth(gate, depth - 1) + 1;
	}

	private static void Recursion()
	{
		Console.WriteLine("-- recursion --");

		var gate = new object();
		Print("entered before", Monitor.IsEntered(gate));
		Print("depth", Depth(gate, 5));
		Print("entered after", Monitor.IsEntered(gate));

		Monitor.Enter(gate);
		Monitor.Enter(gate);
		Monitor.Exit(gate);
		Print("entered after one exit of two", Monitor.IsEntered(gate));

		// another thread cannot get in until the second exit
		bool otherGotIn = true;
		var other = new Thread(() => otherGotIn = Monitor.TryEnter(gate));
		other.Start();
		other.Join();
		Print("other thread got in", otherGotIn);

		Monitor.Exit(gate);
		Print("entered after both exits", Monitor.IsEntered(gate));

		other = new Thread(() =>
		{
			otherGotIn = Monitor.TryEnter(gate);
			if (otherGotIn) Monitor.Exit(gate);
		});
		other.Start();
		other.Join();
		Print("other thread got in then", otherGotIn);
	}

	// ---- TryEnter ----

	private static void TryEnter()
	{
		Console.WriteLine("-- TryEnter --");

		var gate = new object();
		var held = new ManualResetEvent(false);
		var release = new ManualResetEvent(false);
		var holder = new Thread(() =>
		{
			lock (gate)
			{
				held.Set();
				release.WaitOne();
			}
		});
		holder.Start();
		held.WaitOne();

		Print("TryEnter while held", Monitor.TryEnter(gate));
		Print("TryEnter(30) while held", Monitor.TryEnter(gate, 30));
		Print("TryEnter(TimeSpan) while held", Monitor.TryEnter(gate, TimeSpan.FromMilliseconds(30)));

		bool taken = false;
		Monitor.TryEnter(gate, ref taken);
		Print("lockTaken while held", taken);
		Monitor.TryEnter(gate, 20, ref taken);
		Print("lockTaken with timeout while held", taken);
		Print("IsEntered while held by another thread", Monitor.IsEntered(gate));

		// a thread that waits with a timeout gets the monitor when it is released in time
		bool waited = false;
		var waiter = new Thread(() =>
		{
			waited = Monitor.TryEnter(gate, 10000);
			if (waited) Monitor.Exit(gate);
		});
		waiter.Start();
		Thread.Sleep(20);
		release.Set();
		holder.Join();
		waiter.Join();
		Print("TryEnter(10000) got the released monitor", waited);

		Print("TryEnter when free", Monitor.TryEnter(gate));
		Monitor.Exit(gate);

		taken = false;
		Monitor.TryEnter(gate, ref taken);
		Print("lockTaken when free", taken);
		if (taken) Monitor.Exit(gate);

		taken = false;
		Monitor.Enter(gate, ref taken);
		Print("Enter sets lockTaken", taken);
		try
		{
			Monitor.Enter(gate, ref taken);
			Console.WriteLine("lockTaken that is true was accepted");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException for a lockTaken that is true");
		}
		Monitor.Exit(gate);
		Print("free at the end", !Monitor.IsEntered(gate));
	}

	// ---- Wait and Pulse ----

	/// <summary>A queue of limited size for several producers and consumers.</summary>
	private sealed class BoundedQueue
	{
		private readonly int[] _items;
		private int _first;
		private int _count;
		private bool _closed;

		public int MostItems;

		public BoundedQueue(int capacity)
		{
			_items = new int[capacity];
		}

		public void Add(int item)
		{
			lock (this)
			{
				while (_count == _items.Length) Monitor.Wait(this);

				_items[(_first + _count) % _items.Length] = item;
				_count++;
				if (_count > MostItems) MostItems = _count;
				Monitor.PulseAll(this);
			}
		}

		public bool TryTake(out int item)
		{
			lock (this)
			{
				while (_count == 0)
				{
					if (_closed)
					{
						item = 0;
						return false;
					}
					Monitor.Wait(this);
				}

				item = _items[_first];
				_first = (_first + 1) % _items.Length;
				_count--;
				Monitor.PulseAll(this);
				return true;
			}
		}

		public void Close()
		{
			lock (this)
			{
				_closed = true;
				Monitor.PulseAll(this);
			}
		}
	}

	private static void ProducerConsumer()
	{
		Console.WriteLine("-- Wait and Pulse --");

		const int Producers = 3;
		const int Consumers = 4;
		const int ItemsPerProducer = 2000;

		var queue = new BoundedQueue(8);
		long consumedSum = 0;
		int consumedCount = 0;

		var consumers = new Thread[Consumers];
		for (int i = 0; i < Consumers; i++)
		{
			consumers[i] = new Thread(() =>
			{
				long sum = 0;
				int count = 0;
				while (queue.TryTake(out int item))
				{
					sum += item;
					count++;
				}
				Interlocked.Add(ref consumedSum, sum);
				Interlocked.Add(ref consumedCount, count);
			});
			consumers[i].Start();
		}

		RunThreads(Producers, producer =>
		{
			for (int i = 1; i <= ItemsPerProducer; i++) queue.Add(producer * 10000 + i);
		});
		queue.Close();
		for (int i = 0; i < Consumers; i++) consumers[i].Join();

		long expectedSum = 0;
		for (int producer = 0; producer < Producers; producer++)
		{
			for (int i = 1; i <= ItemsPerProducer; i++) expectedSum += producer * 10000 + i;
		}
		Print("items consumed", consumedCount);
		Print("sum is right", consumedSum == expectedSum);
		Print("queue never held more than its capacity", queue.MostItems <= 8);

		// two threads take turns: each waits until it is its turn, does its part and pulses the other
		var turnGate = new object();
		int turn = 0;
		var order = new char[20];
		int written = 0;
		RunThreads(2, thread =>
		{
			for (int round = 0; round < 10; round++)
			{
				lock (turnGate)
				{
					while (turn != thread) Monitor.Wait(turnGate);
					order[written++] = thread == 0 ? 'A' : 'B';
					turn = 1 - thread;
					Monitor.Pulse(turnGate);
				}
			}
		});
		Print("turns", new string(order));

		// Wait with a timeout gives up, and the thread holds the monitor again
		var quiet = new object();
		lock (quiet)
		{
			Print("Wait(20) without a pulse", Monitor.Wait(quiet, 20));
			Print("monitor held after the timeout", Monitor.IsEntered(quiet));
			Print("Wait(TimeSpan) without a pulse", Monitor.Wait(quiet, TimeSpan.FromMilliseconds(5)));
			Print("Wait(0) without a pulse", Monitor.Wait(quiet, 0));
		}

		// Wait gives the monitor up however often it was taken, and takes it as often again
		var nested = new object();
		bool pulsed = false;
		bool othersGotIn = false;
		lock (nested)
		{
			lock (nested)
			{
				var pulser = new Thread(() =>
				{
					lock (nested)
					{
						othersGotIn = true;
						Monitor.Pulse(nested);
					}
				});
				pulser.Start();
				pulsed = Monitor.Wait(nested, 10000);
				pulser.Join();
			}
			Print("still entered after the inner lock", Monitor.IsEntered(nested));
		}
		Print("pulsed while waiting in a nested lock", pulsed);
		Print("the pulsing thread got the monitor", othersGotIn);
		Print("free after the outer lock", !Monitor.IsEntered(nested));

		// a pulse nobody waits for is lost
		var lost = new object();
		lock (lost)
		{
			Monitor.Pulse(lost);
			Monitor.PulseAll(lost);
			Print("Wait after a lost pulse", Monitor.Wait(lost, 10));
		}

		// PulseAll wakes every waiting thread, Pulse one
		var start = new object();
		bool go = false;
		int waiting = 0;
		int awake = 0;
		var threads = new Thread[ThreadCount];
		for (int i = 0; i < ThreadCount; i++)
		{
			threads[i] = new Thread(() =>
			{
				lock (start)
				{
					waiting++;
					Monitor.PulseAll(start);
					while (!go) Monitor.Wait(start);
					awake++;
				}
			});
			threads[i].Start();
		}
		lock (start)
		{
			// the threads are counted once they hold the monitor, which they give up when they wait
			while (waiting != ThreadCount) Monitor.Wait(start);
			Print("threads waiting", waiting);
			go = true;
			Monitor.PulseAll(start);
		}
		for (int i = 0; i < ThreadCount; i++) threads[i].Join();
		Print("threads woken by PulseAll", awake);

		// one Pulse for one waiting thread
		var single = new object();
		int tokens = 0;
		int taken = 0;
		int ready = 0;
		for (int i = 0; i < 3; i++)
		{
			threads[i] = new Thread(() =>
			{
				lock (single)
				{
					ready++;
					Monitor.PulseAll(single);
					while (tokens == 0) Monitor.Wait(single);
					tokens--;
					taken++;
				}
			});
			threads[i].Start();
		}
		lock (single)
		{
			while (ready != 3) Monitor.Wait(single);
		}
		for (int i = 0; i < 3; i++)
		{
			lock (single)
			{
				tokens++;
				Monitor.Pulse(single);
			}
		}
		for (int i = 0; i < 3; i++) threads[i].Join();
		Print("tokens taken after three pulses", taken);
	}

	// ---- misuse ----

	private static void Report(string what, Action action)
	{
		Console.Write(what);
		Console.Write(": ");
		try
		{
			action();
			Console.WriteLine("no exception");
		}
		catch (SynchronizationLockException exception)
		{
			Console.Write("SynchronizationLockException: ");
			Console.WriteLine(exception.Message);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("ArgumentNullException");
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}
	}

	private static void Misuse()
	{
		Console.WriteLine("-- misuse --");

		var gate = new object();
		Report("Exit without Enter", () => Monitor.Exit(gate));
		Report("Wait without Enter", () => Monitor.Wait(gate));
		Report("Wait(10) without Enter", () => Monitor.Wait(gate, 10));
		Report("Pulse without Enter", () => Monitor.Pulse(gate));
		Report("PulseAll without Enter", () => Monitor.PulseAll(gate));

		lock (gate)
		{
			Report("Pulse with Enter", () => Monitor.Pulse(gate));

			// the monitor belongs to the thread, not to whoever has the object
			var other = new Thread(() =>
			{
				Report("Exit on another thread", () => Monitor.Exit(gate));
				Report("Pulse on another thread", () => Monitor.Pulse(gate));
				Report("Wait on another thread", () => Monitor.Wait(gate, 0));
			});
			other.Start();
			other.Join();
			Print("still entered", Monitor.IsEntered(gate));
		}
		Report("Exit after the lock", () => Monitor.Exit(gate));

		Report("Enter(null)", () => Monitor.Enter(null!));
		Report("Exit(null)", () => Monitor.Exit(null!));
		Report("TryEnter(null)", () => Monitor.TryEnter(null!));
		Report("Wait(null)", () => Monitor.Wait(null!));
		Report("Pulse(null)", () => Monitor.Pulse(null!));
		Report("IsEntered(null)", () => Monitor.IsEntered(null!));
		Report("TryEnter(-2)", () => Monitor.TryEnter(gate, -2));
		Report("Wait(-2)", () =>
		{
			lock (gate) Monitor.Wait(gate, -2);
		});

		// an exception leaves the lock statement through its finally
		try
		{
			lock (gate) throw new InvalidOperationException("thrown inside the lock");
		}
		catch (InvalidOperationException exception)
		{
			Print("caught", exception.Message);
		}
		Print("free after the exception", !Monitor.IsEntered(gate));
	}

	// ---- many objects, and the garbage collector ----

	private sealed class Cell
	{
		public int Value;
		public Cell? Next;
	}

	private static void ManyObjects()
	{
		Console.WriteLine("-- many objects --");

		// more objects than the runtime has stripes for, all locked at the same time
		var cells = new Cell[1000];
		for (int i = 0; i < cells.Length; i++) cells[i] = new Cell();
		for (int i = 0; i < cells.Length; i++) Monitor.Enter(cells[i]);

		int entered = 0;
		for (int i = 0; i < cells.Length; i++)
		{
			if (Monitor.IsEntered(cells[i])) entered++;
		}
		Print("entered at once", entered);

		bool othersBlocked = true;
		RunThreads(4, thread =>
		{
			for (int i = thread; i < cells.Length; i += 4)
			{
				if (Monitor.TryEnter(cells[i]))
				{
					othersBlocked = false;
					Monitor.Exit(cells[i]);
				}
			}
		});
		Print("other threads kept out of all of them", othersBlocked);

		for (int i = cells.Length - 1; i >= 0; i--) Monitor.Exit(cells[i]);
		entered = 0;
		for (int i = 0; i < cells.Length; i++)
		{
			if (Monitor.IsEntered(cells[i])) entered++;
		}
		Print("entered after the exits", entered);

		// threads lock objects of their own and shared ones while garbage is made and collected
		long sum = 0;
		RunThreads(ThreadCount, thread =>
		{
			long local = 0;
			for (int round = 0; round < 300; round++)
			{
				Cell? list = null;
				for (int i = 0; i < 50; i++)
				{
					var cell = new Cell { Next = list };
					lock (cell)
					{
						cell.Value = i;
					}
					list = cell;
				}
				for (Cell? cell = list; cell != null; cell = cell.Next)
				{
					lock (cell) local += cell.Value;
				}

				Cell shared = cells[(thread * 31 + round) % cells.Length];
				lock (shared) shared.Value++;

				if (round % 100 == 99) GC.Collect();
			}
			Interlocked.Add(ref sum, local);
		});
		Print("sum of the private objects", sum);

		long sharedSum = 0;
		for (int i = 0; i < cells.Length; i++) sharedSum += cells[i].Value;
		Print("sum of the shared objects", sharedSum);

		// a monitor that is held survives collections, also when the thread only waits
		var survivor = new object();
		bool wokenUp = false;
		var sleeper = new Thread(() =>
		{
			lock (survivor)
			{
				Monitor.Pulse(survivor);
				wokenUp = Monitor.Wait(survivor, 10000);
			}
		});
		lock (survivor)
		{
			sleeper.Start();
			Monitor.Wait(survivor);
		}
		for (int i = 0; i < 3; i++)
		{
			var garbage = new Cell[2000];
			for (int j = 0; j < garbage.Length; j++) garbage[j] = new Cell();
			GC.Collect();
		}
		lock (survivor) Monitor.Pulse(survivor);
		sleeper.Join();
		Print("waiting thread woken after collections", wokenUp);
	}

	// ---- System.Threading.Lock ----

	private static void Locks()
	{
		Console.WriteLine("-- Lock --");

		var gate = new Lock();
		Print("held before", gate.IsHeldByCurrentThread);

		gate.Enter();
		Print("held after Enter", gate.IsHeldByCurrentThread);
		Print("TryEnter by the owner", gate.TryEnter());
		gate.Exit();
		Print("held after one exit of two", gate.IsHeldByCurrentThread);

		bool otherGotIn = true;
		bool otherHeld = true;
		var other = new Thread(() =>
		{
			otherGotIn = gate.TryEnter();
			otherHeld = gate.IsHeldByCurrentThread;
			if (otherGotIn) gate.Exit();
		});
		other.Start();
		other.Join();
		Print("TryEnter by another thread", otherGotIn);
		Print("held by the other thread", otherHeld);

		bool timedOut = false;
		other = new Thread(() =>
		{
			timedOut = !gate.TryEnter(20);
			if (!timedOut) gate.Exit();
		});
		other.Start();
		other.Join();
		Print("TryEnter(20) by another thread timed out", timedOut);

		gate.Exit();
		Print("held after both exits", gate.IsHeldByCurrentThread);

		using (gate.EnterScope())
		{
			Print("held in the scope", gate.IsHeldByCurrentThread);
		}
		Print("held after the scope", gate.IsHeldByCurrentThread);

		// the lock statement on a Lock
		lock (gate)
		{
			Print("held in the lock statement", gate.IsHeldByCurrentThread);
		}
		Print("held after the lock statement", gate.IsHeldByCurrentThread);

		try
		{
			gate.Exit();
			Console.WriteLine("Exit without Enter was accepted");
		}
		catch (SynchronizationLockException)
		{
			Console.WriteLine("SynchronizationLockException for Exit without Enter");
		}

		long counter = 0;
		RunThreads(ThreadCount, _ =>
		{
			for (int i = 0; i < 10000; i++)
			{
				lock (gate)
				{
					long seen = counter;
					counter = seen + 1;
				}
			}
		});
		Print("counter", counter);
	}

	private static int Main()
	{
		Contention();
		Recursion();
		TryEnter();
		ProducerConsumer();
		Misuse();
		ManyObjects();
		Locks();
		Console.WriteLine("done");
		return 0;
	}
}
