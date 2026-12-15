using System;
using System.Globalization;
using System.Threading;

// What a thread carries besides its code: the apartment it was declared for, data slots, the culture, the
// execution context, and the pieces user interface libraries build their dispatchers from (LazyInitializer,
// the wait handle of a cancellation token, wait notification of a synchronization context).
internal static class Program
{
	private sealed class NotifiedContext : SynchronizationContext
	{
		public NotifiedContext(bool notify)
		{
			if (notify) SetWaitNotificationRequired();
		}
	}

	private static int s_made;
	private static string? s_text;
	private static IntPtr s_handle;
	private static bool s_handleMade;
	private static object? s_handleLock;
	private static object? s_boxLock;
	private static string? s_locked;

	[STAThread]
	private static int Main()
	{
		Apartments();
		DataSlots();
		Cultures();
		ExecutionContexts();
		LazyInitializers();
		TokenWaitHandles();
		WaitNotification();
		return 0;
	}

	private static void Apartments()
	{
		Console.WriteLine("-- apartments");
		Thread main = Thread.CurrentThread;
		Console.WriteLine("main: " + main.GetApartmentState());
		Console.WriteLine("main again STA: " + main.TrySetApartmentState(ApartmentState.STA));
		Console.WriteLine("main to MTA: " + main.TrySetApartmentState(ApartmentState.MTA));

		ApartmentState inside = ApartmentState.Unknown;
		var declared = new Thread(() => inside = Thread.CurrentThread.GetApartmentState());
		Console.WriteLine("new: " + declared.GetApartmentState());
		declared.SetApartmentState(ApartmentState.STA);
		Console.WriteLine("declared: " + declared.GetApartmentState());
		Console.WriteLine("to MTA: " + declared.TrySetApartmentState(ApartmentState.MTA));
		try
		{
			declared.SetApartmentState(ApartmentState.MTA);
			Console.WriteLine("no exception");
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
		declared.Start();
		declared.Join();
		Console.WriteLine("inside declared: " + inside);

		var plain = new Thread(() => inside = Thread.CurrentThread.GetApartmentState());
		plain.Start();
		plain.Join();
		Console.WriteLine("inside plain: " + inside);

		var multi = new Thread(() => inside = Thread.CurrentThread.GetApartmentState());
		multi.SetApartmentState(ApartmentState.MTA);
		multi.Start();
		multi.Join();
		Console.WriteLine("inside MTA: " + inside);
	}

	private static void DataSlots()
	{
		Console.WriteLine("-- data slots");
		LocalDataStoreSlot first = Thread.AllocateDataSlot();
		LocalDataStoreSlot second = Thread.AllocateDataSlot();
		Console.WriteLine("empty: " + (Thread.GetData(first) == null));

		Thread.SetData(first, "main first");
		Thread.SetData(second, 2);

		string? seen = null;
		var thread = new Thread(() =>
		{
			seen = (Thread.GetData(first) ?? "nothing") + ", ";
			Thread.SetData(first, "thread first");
			seen += Thread.GetData(first) + ", " + (Thread.GetData(second) ?? "nothing");
		});
		thread.Start();
		thread.Join();

		Console.WriteLine("thread: " + seen);
		Console.WriteLine("main: " + Thread.GetData(first) + ", " + Thread.GetData(second));

		Thread.SetData(first, null);
		Console.WriteLine("cleared: " + (Thread.GetData(first) == null));

		LocalDataStoreSlot named = Thread.GetNamedDataSlot("name");
		Thread.SetData(named, "named");
		Console.WriteLine("named: " + Thread.GetData(Thread.GetNamedDataSlot("name")) + ", same slot: " + ReferenceEquals(named, Thread.GetNamedDataSlot("name")));
		Thread.FreeNamedDataSlot("name");
		Console.WriteLine("freed: " + !ReferenceEquals(named, Thread.GetNamedDataSlot("name")));
	}

	private static void Cultures()
	{
		Console.WriteLine("-- cultures");
		Thread thread = Thread.CurrentThread;
		thread.CurrentCulture = CultureInfo.InvariantCulture;
		thread.CurrentUICulture = CultureInfo.InvariantCulture;
		Console.WriteLine("culture: '" + thread.CurrentCulture.Name + "', same: " + ReferenceEquals(thread.CurrentCulture, CultureInfo.CurrentCulture));
		Console.WriteLine("ui culture: '" + thread.CurrentUICulture.Name + "', same: " + ReferenceEquals(thread.CurrentUICulture, CultureInfo.CurrentUICulture));
	}

	private static void ExecutionContexts()
	{
		Console.WriteLine("-- execution contexts");
		ExecutionContext? context = ExecutionContext.Capture();
		Console.WriteLine("captured: " + (context != null) + ", suppressed: " + ExecutionContext.IsFlowSuppressed());

		ExecutionContext.Run(context!, state => Console.WriteLine("run: " + state), "state");

		try
		{
			ExecutionContext.Run(null!, state => Console.WriteLine("run without a context"), null);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}

		using (ExecutionContext.SuppressFlow())
		{
			Console.WriteLine("suppressed: " + ExecutionContext.IsFlowSuppressed() + ", captured: " + (ExecutionContext.Capture() != null));
			try
			{
				ExecutionContext.SuppressFlow();
			}
			catch (InvalidOperationException)
			{
				Console.WriteLine("InvalidOperationException");
			}
		}
		Console.WriteLine("suppressed: " + ExecutionContext.IsFlowSuppressed() + ", captured: " + (ExecutionContext.Capture() != null));

		AsyncFlowControl control = ExecutionContext.SuppressFlow();
		control.Undo();
		try
		{
			control.Undo();
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
		Console.WriteLine("suppressed: " + ExecutionContext.IsFlowSuppressed());
	}

	private static void LazyInitializers()
	{
		Console.WriteLine("-- lazy initializers");
		for (int i = 0; i != 3; ++i)
		{
			string text = LazyInitializer.EnsureInitialized(ref s_text, () => "text " + ++s_made);
			IntPtr handle = LazyInitializer.EnsureInitialized(ref s_handle, ref s_handleMade, ref s_handleLock, () => new IntPtr(100 + ++s_made));
			string locked = LazyInitializer.EnsureInitialized(ref s_locked, ref s_boxLock, () => "locked " + ++s_made);
			Console.WriteLine(text + ", " + handle + ", " + locked + ", made " + s_made);
		}
		Console.WriteLine("flag: " + s_handleMade + ", locks: " + (s_handleLock != null) + " " + (s_boxLock != null));

		string? none = null;
		try
		{
			LazyInitializer.EnsureInitialized(ref none, () => null!);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
	}

	private static void TokenWaitHandles()
	{
		Console.WriteLine("-- wait handles of tokens");
		var source = new CancellationTokenSource();
		WaitHandle handle = source.Token.WaitHandle;
		Console.WriteLine("same handle: " + ReferenceEquals(handle, source.Token.WaitHandle));
		Console.WriteLine("before: " + handle.WaitOne(0));

		var canceller = new Thread(() =>
		{
			Thread.Sleep(50);
			source.Cancel();
		});
		canceller.Start();
		Console.WriteLine("waited: " + handle.WaitOne(10000));
		canceller.Join();
		Console.WriteLine("after: " + handle.WaitOne(0));

		var late = new CancellationTokenSource();
		late.Cancel();
		Console.WriteLine("asked after cancel: " + late.Token.WaitHandle.WaitOne(0));
		Console.WriteLine("cancelled token: " + new CancellationToken(true).WaitHandle.WaitOne(0));
		Console.WriteLine("none: " + CancellationToken.None.WaitHandle.WaitOne(0));

		var other = new ManualResetEvent(false);
		var pair = new CancellationTokenSource();
		var setter = new Thread(() =>
		{
			Thread.Sleep(50);
			pair.Cancel();
		});
		setter.Start();
		Console.WriteLine("any: " + WaitHandle.WaitAny(new[] { other, pair.Token.WaitHandle }, 10000));
		setter.Join();
	}

	private static void WaitNotification()
	{
		Console.WriteLine("-- wait notification");
		Console.WriteLine("plain: " + new SynchronizationContext().IsWaitNotificationRequired());
		Console.WriteLine("not asked: " + new NotifiedContext(false).IsWaitNotificationRequired());
		Console.WriteLine("asked: " + new NotifiedContext(true).IsWaitNotificationRequired());
	}
}
