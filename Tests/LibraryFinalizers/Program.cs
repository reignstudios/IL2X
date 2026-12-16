using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// The finalizers of the core library's own classes, in a program that starts no thread: a SafeHandle that
// is dropped releases its handle, and a ThreadLocal that is dropped lets go of the values stored in it.
//
// A collector may find a stale pointer to a dead object on the stack, so the tests use many objects and
// ask for most of them, not all. Objects that have to be dead are made in methods of their own, which
// leave nothing of them behind in the method that collects.
internal sealed class CountingHandle : SafeHandle
{
	public static readonly int[] Released = new int[8];

	private readonly int group;

	public CountingHandle(int group, int value, bool owns) : base(IntPtr.Zero, owns)
	{
		this.group = group;
		SetHandle((IntPtr)value);
	}

	public override bool IsInvalid => handle == IntPtr.Zero;

	protected override bool ReleaseHandle()
	{
		Released[group]++;
		return true;
	}
}

// has its handle when the constructor throws
internal sealed class ThrowingHandle : SafeHandle
{
	public static int Released;

	public ThrowingHandle(int value) : base(IntPtr.Zero, true)
	{
		SetHandle((IntPtr)value);
		throw new InvalidOperationException("the constructor failed");
	}

	public override bool IsInvalid => handle == IntPtr.Zero;

	protected override bool ReleaseHandle()
	{
		Released++;
		return true;
	}
}

// the field initializer runs before the constructor of SafeHandle: the object never became a handle
internal sealed class UnbuiltHandle : SafeHandle
{
	public static int Released;

	private readonly int[] numbers = Fail();

	public UnbuiltHandle() : base(IntPtr.Zero, true)
	{
		SetHandle((IntPtr)numbers.Length);
	}

	private static int[] Fail() => throw new InvalidOperationException("the field initializer failed");

	public override bool IsInvalid => false;

	protected override bool ReleaseHandle()
	{
		Released++;
		return true;
	}
}

internal static class Program
{
	private const int Count = 200;

	private static string Most(int ran, int of) => ran <= of && ran * 10 >= of * 9 ? "most" : ran + " of " + of;

	private static void Collect()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
	}

	// ---- SafeHandle ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeHandles(int group, int value, bool owns)
	{
		for (int i = 0; i < Count; i++) new CountingHandle(group, value == 0 ? 0 : value + i, owns);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeDisposed()
	{
		for (int i = 0; i < Count; i++)
		{
			var handle = new CountingHandle(1, i + 1, true);
			if (i % 2 == 0) handle.Dispose();
			else handle.Close();
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeSetAsInvalid()
	{
		for (int i = 0; i < Count; i++) new CountingHandle(4, i + 1, true).SetHandleAsInvalid();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeUsed(int group, bool release)
	{
		for (int i = 0; i < Count; i++)
		{
			var handle = new CountingHandle(group, i + 1, true);
			bool added = false;
			handle.DangerousAddRef(ref added);
			if (release) handle.DangerousRelease();
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int MakeThrowing()
	{
		int thrown = 0;
		for (int i = 0; i < Count; i++)
		{
			try
			{
				new ThrowingHandle(i + 1);
			}
			catch (InvalidOperationException)
			{
				thrown++;
			}
			try
			{
				new UnbuiltHandle();
			}
			catch (InvalidOperationException)
			{
				thrown++;
			}
		}
		return thrown;
	}

	private static void Handles()
	{
		MakeHandles(0, 1, true);
		Collect();
		Console.WriteLine("dropped: " + Most(CountingHandle.Released[0], Count));

		MakeDisposed();
		int disposed = CountingHandle.Released[1];
		Collect();
		Console.WriteLine("disposed: " + disposed + ", after a collection: " + CountingHandle.Released[1]);

		MakeHandles(2, 0, true);
		MakeHandles(3, 1, false);
		MakeSetAsInvalid();
		MakeUsed(5, false);
		Collect();
		Console.WriteLine("invalid: " + CountingHandle.Released[2] + ", not owned: " + CountingHandle.Released[3] + ", set as invalid: " + CountingHandle.Released[4] + ", still in use: " + CountingHandle.Released[5]);

		MakeUsed(6, true);
		Collect();
		Console.WriteLine("no longer in use: " + Most(CountingHandle.Released[6], Count));

		int thrown = MakeThrowing();
		Collect();
		Console.WriteLine("constructors threw: " + thrown + ", released: " + Most(ThrowingHandle.Released, Count) + ", never built: " + UnbuiltHandle.Released);
	}

	// ---- ThreadLocal ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeLocals(WeakReference<object>[] values)
	{
		for (int i = 0; i < Count; i++)
		{
			var local = new ThreadLocal<object>();
			var value = new object();
			local.Value = value;
			values[i] = new WeakReference<object>(value);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Alive(WeakReference<object>[] values)
	{
		int alive = 0;
		foreach (WeakReference<object> value in values)
		{
			if (value.TryGetTarget(out _)) alive++;
		}
		return alive;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int MakeHalfBuilt()
	{
		int thrown = 0;
		for (int i = 0; i < Count; i++)
		{
			try
			{
				new ThreadLocal<int>(null!);
			}
			catch (ArgumentNullException)
			{
				thrown++;
			}
		}
		return thrown;
	}

	private static void Locals(ThreadLocal<int>[] keepers)
	{
		// the values are held by the thread that stored them, until the finalizer of the ThreadLocal has run
		var values = new WeakReference<object>[Count];
		MakeLocals(values);
		bool gone = false;
		for (int i = 0; i < 20 && !gone; i++)
		{
			Collect();
			gone = Alive(values) * 10 <= Count;
		}
		Console.WriteLine("values of dropped thread locals gone: " + gone);

		// what comes after them finds nothing of them
		int stale = 0;
		for (int i = 0; i < Count; i++)
		{
			using var local = new ThreadLocal<object?>();
			if (local.IsValueCreated || local.Value != null) stale++;
		}
		Console.WriteLine("stale values: " + stale);

		// a ThreadLocal whose constructor threw is finalized too, and must not take anything from the others
		int thrown = MakeHalfBuilt();
		Collect();
		Collect();
		bool intact = true;
		for (int i = 0; i < keepers.Length; i++)
		{
			if (!keepers[i].IsValueCreated || keepers[i].Value != i + 1) intact = false;
		}
		Console.WriteLine("constructors threw: " + thrown + ", the others intact: " + intact);
	}

	private static void Main()
	{
		// the first ones the program makes
		var keepers = new ThreadLocal<int>[20];
		for (int i = 0; i < keepers.Length; i++)
		{
			keepers[i] = new ThreadLocal<int>();
			keepers[i].Value = i + 1;
		}

		Handles();
		Locals(keepers);
		foreach (ThreadLocal<int> keeper in keepers) keeper.Dispose();
		Console.WriteLine("done");
	}
}
