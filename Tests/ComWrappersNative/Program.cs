using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// System.Runtime.InteropServices.ComWrappers between managed code and native code. The C library of the test
// (ComNative.c) has a COM object written in C, and functions that use a COM object the way native code does:
// through its tables of functions, with QueryInterface and reference counts.
//
// Both directions: the C code calls managed objects, and managed code calls the object of the C code.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET, with ComNative.c built as a DLL.

internal interface ICounter
{
	int Next();
	int Add(int amount);
}

internal interface INamed
{
	string Name { get; }
}

internal class Counter : ICounter, INamed
{
	private int value;

	public Counter(string name, int start)
	{
		Name = name;
		value = start;
	}

	public string Name { get; }
	public int Value => value;

	public int Next() => ++value;

	public int Add(int amount)
	{
		if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
		return value += amount;
	}
}

// counted when the collector frees them
internal sealed class KeptCounter : Counter
{
	public static int Gone;

	public KeptCounter(int start) : base("kept", start) { }

	~KeptCounter()
	{
		Interlocked.Increment(ref Gone);
	}
}

// a managed object native code hands its counters to
internal sealed class Sink
{
	private readonly Wrappers wrappers;
	public bool Fails;
	public int Taken;

	public Sink(Wrappers wrappers)
	{
		this.wrappers = wrappers;
	}

	public int Take(IntPtr counter)
	{
		if (Fails) throw new InvalidOperationException("takes no more");

		Taken++;
		var proxy = (NativeCounter)wrappers.GetOrCreateObjectForComInstance(counter, CreateObjectFlags.UniqueInstance);
		try
		{
			int first = proxy.Next();
			return first + proxy.Add(proxy.Name.Length);
		}
		finally
		{
			proxy.Close();
		}
	}
}

// what managed code gets for a COM object: calls the object through its tables of functions
internal sealed unsafe class NativeCounter : ICounter, INamed
{
	private IntPtr counter;
	private IntPtr named;

	public NativeCounter(IntPtr unknown)
	{
		Marshal.ThrowExceptionForHR(Marshal.QueryInterface(unknown, in Wrappers.CounterId, out counter));
		Marshal.ThrowExceptionForHR(Marshal.QueryInterface(unknown, in Wrappers.NamedId, out named));
	}

	public int Next()
	{
		int result;
		Marshal.ThrowExceptionForHR(((delegate* unmanaged[MemberFunction]<IntPtr, int*, int>)(*(void***)counter)[3])(counter, &result));
		return result;
	}

	public int Add(int amount)
	{
		int result;
		Marshal.ThrowExceptionForHR(((delegate* unmanaged[MemberFunction]<IntPtr, int, int*, int>)(*(void***)counter)[4])(counter, amount, &result));
		return result;
	}

	public string Name
	{
		get
		{
			int length;
			Marshal.ThrowExceptionForHR(((delegate* unmanaged[MemberFunction]<IntPtr, int*, int>)(*(void***)named)[3])(named, &length));
			var letters = new char[length];
			for (int i = 0; i < length; i++)
			{
				ushort letter;
				Marshal.ThrowExceptionForHR(((delegate* unmanaged[MemberFunction]<IntPtr, int, ushort*, int>)(*(void***)named)[4])(named, i, &letter));
				letters[i] = (char)letter;
			}
			return new string(letters);
		}
	}

	// gives the references back; the test does it itself, at a place it knows
	public void Close()
	{
		Marshal.Release(named);
		Marshal.Release(counter);
		named = IntPtr.Zero;
		counter = IntPtr.Zero;
	}
}

internal sealed unsafe class Wrappers : ComWrappers
{
	public static readonly Guid Unknown = new Guid("00000000-0000-0000-C000-000000000046");
	public static readonly Guid CounterId = new Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7001");
	public static readonly Guid NamedId = new Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7002");
	public static readonly Guid SinkId = new Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7003");
	public static readonly Guid Nobody = new Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7004");

	private static readonly ComInterfaceEntry* counterEntries;
	private static readonly ComInterfaceEntry* sinkEntries;

	public int Created;

	static Wrappers()
	{
		GetIUnknownImpl(out IntPtr queryInterface, out IntPtr addRef, out IntPtr release);

		IntPtr* counter = (IntPtr*)NativeMemory.Alloc(5, (nuint)sizeof(IntPtr));
		counter[0] = queryInterface;
		counter[1] = addRef;
		counter[2] = release;
		counter[3] = (IntPtr)(delegate* unmanaged[MemberFunction]<ComInterfaceDispatch*, int*, int>)&CounterNext;
		counter[4] = (IntPtr)(delegate* unmanaged[MemberFunction]<ComInterfaceDispatch*, int, int*, int>)&CounterAdd;

		IntPtr* named = (IntPtr*)NativeMemory.Alloc(5, (nuint)sizeof(IntPtr));
		named[0] = queryInterface;
		named[1] = addRef;
		named[2] = release;
		named[3] = (IntPtr)(delegate* unmanaged[MemberFunction]<ComInterfaceDispatch*, int*, int>)&NamedLength;
		named[4] = (IntPtr)(delegate* unmanaged[MemberFunction]<ComInterfaceDispatch*, int, ushort*, int>)&NamedLetter;

		IntPtr* sink = (IntPtr*)NativeMemory.Alloc(4, (nuint)sizeof(IntPtr));
		sink[0] = queryInterface;
		sink[1] = addRef;
		sink[2] = release;
		sink[3] = (IntPtr)(delegate* unmanaged[MemberFunction]<ComInterfaceDispatch*, IntPtr, int*, int>)&SinkTake;

		counterEntries = (ComInterfaceEntry*)NativeMemory.Alloc(2, (nuint)sizeof(ComInterfaceEntry));
		counterEntries[0].IID = CounterId;
		counterEntries[0].Vtable = (IntPtr)counter;
		counterEntries[1].IID = NamedId;
		counterEntries[1].Vtable = (IntPtr)named;

		sinkEntries = (ComInterfaceEntry*)NativeMemory.Alloc(1, (nuint)sizeof(ComInterfaceEntry));
		sinkEntries[0].IID = SinkId;
		sinkEntries[0].Vtable = (IntPtr)sink;
	}

	// native code gets the failure as a number, the way the code the .NET SDK writes for COM does it

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	private static int CounterNext(ComInterfaceDispatch* self, int* result)
	{
		try
		{
			*result = ComInterfaceDispatch.GetInstance<ICounter>(self).Next();
			return 0;
		}
		catch (Exception e)
		{
			return e.HResult;
		}
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	private static int CounterAdd(ComInterfaceDispatch* self, int amount, int* result)
	{
		try
		{
			*result = ComInterfaceDispatch.GetInstance<ICounter>(self).Add(amount);
			return 0;
		}
		catch (Exception e)
		{
			return e.HResult;
		}
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	private static int NamedLength(ComInterfaceDispatch* self, int* result)
	{
		try
		{
			*result = ComInterfaceDispatch.GetInstance<INamed>(self).Name.Length;
			return 0;
		}
		catch (Exception e)
		{
			return e.HResult;
		}
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	private static int NamedLetter(ComInterfaceDispatch* self, int index, ushort* result)
	{
		try
		{
			*result = ComInterfaceDispatch.GetInstance<INamed>(self).Name[index];
			return 0;
		}
		catch (Exception e)
		{
			return e.HResult;
		}
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	private static int SinkTake(ComInterfaceDispatch* self, IntPtr counter, int* result)
	{
		try
		{
			*result = ComInterfaceDispatch.GetInstance<Sink>(self).Take(counter);
			return 0;
		}
		catch (Exception e)
		{
			return e.HResult;
		}
	}

	protected override ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags, out int count)
	{
		if (obj is Sink)
		{
			count = 1;
			return sinkEntries;
		}

		count = 2;
		return counterEntries;
	}

	protected override object? CreateObject(IntPtr externalComObject, CreateObjectFlags flags)
	{
		Created++;
		return new NativeCounter(externalComObject);
	}

	protected override void ReleaseObjects(IEnumerable objects) { }
}

internal static unsafe class Program
{
	private const string Library = "ComNative";
	private const int Count = 200;

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern IntPtr com_native_create(int start);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_live();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_references(IntPtr pointer);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_query(IntPtr unknown, Guid* id);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_same(IntPtr left, IntPtr right);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_drive(IntPtr unknown, int rounds, int amount, int* result);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_spell(IntPtr unknown, ushort* buffer, int capacity);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern IntPtr com_native_echo(IntPtr unknown);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_keep(IntPtr unknown);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_drive_kept(int amount);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_drop();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_feed(IntPtr unknown, int start, int* result);

	// the counters of C that stay to the end, so that no later one gets the address of one managed code knows
	private static IntPtr firstNative;
	private static IntPtr secondNative;

	private static string Most(int ran, int of) => ran <= of && ran * 10 >= of * 9 ? "most" : ran + " of " + of;

	private static string Hex(int hr) => "0x" + hr.ToString("X8");

	private static int Query(IntPtr unknown, Guid id) => com_native_query(unknown, &id);

	private static void Collect()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
	}

	private static void Main()
	{
		var wrappers = new Wrappers();
		NativeUsesManaged(wrappers);
		NativeKeepsManaged(wrappers);
		ManagedUsesNative(wrappers);
		ThereAndBack(wrappers);
		NativeHandsOver(wrappers);
		Many(wrappers);

		Console.WriteLine("-- the end");
		Console.WriteLine("references: " + Marshal.Release(firstNative) + ", " + Marshal.Release(secondNative));
		Console.WriteLine("counters of C: " + com_native_live());
	}

	private static void NativeUsesManaged(Wrappers wrappers)
	{
		Console.WriteLine("-- native code uses a managed object");
		var counter = new Counter("managed", 10);
		IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);

		int result = 0;
		Console.WriteLine("five times Next, then Add 10: " + Hex(com_native_drive(unknown, 5, 10, &result)) + ", " + result);
		Console.WriteLine("the object: " + counter.Value);

		ushort* buffer = stackalloc ushort[16];
		int length = com_native_spell(unknown, buffer, 16);
		Console.WriteLine("name: " + length + " letters, " + new string((char*)buffer, 0, length));

		Console.WriteLine("QueryInterface IUnknown: " + Hex(Query(unknown, Wrappers.Unknown)) + ", ICounter: " + Hex(Query(unknown, Wrappers.CounterId))
			+ ", INamed: " + Hex(Query(unknown, Wrappers.NamedId)));
		Console.WriteLine("an interface it does not have: " + Hex(Query(unknown, Wrappers.SinkId)) + ", " + Hex(Query(unknown, Wrappers.Nobody)));

		Marshal.QueryInterface(unknown, in Wrappers.NamedId, out IntPtr named);
		var other = new Counter("other", 0);
		IntPtr otherUnknown = wrappers.GetOrCreateComInterfaceForObject(other, CreateComInterfaceFlags.None);
		Console.WriteLine("one object behind two pointers: " + com_native_same(unknown, named) + ", behind two objects: " + com_native_same(unknown, otherUnknown));

		// the managed method throws: native code gets the number of the exception
		Console.WriteLine("Add of a negative number: " + Hex(com_native_drive(unknown, 1, -1, &result)) + ", the object: " + counter.Value);

		Console.WriteLine("references: " + Marshal.Release(otherUnknown) + ", " + Marshal.Release(named) + ", " + Marshal.Release(unknown));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Keep(Wrappers wrappers, WeakReference[] weak)
	{
		int references = 0;
		for (int i = 0; i < Count; i++)
		{
			var counter = new KeptCounter(i);
			IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
			references += com_native_keep(unknown);
			references += Marshal.Release(unknown);
			weak[i] = new WeakReference(counter);
		}
		return references;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Alive(WeakReference[] weak)
	{
		int alive = 0;
		foreach (var reference in weak)
		{
			if (reference.IsAlive) alive++;
		}
		return alive;
	}

	private static void NativeKeepsManaged(Wrappers wrappers)
	{
		Console.WriteLine("-- native code keeps managed objects");
		var weak = new WeakReference[Count];

		// the only reference is the one of the C code: the objects stay
		Console.WriteLine("references: " + Keep(wrappers, weak));
		Collect();
		Collect();
		Console.WriteLine("kept: " + Alive(weak) + " alive, " + KeptCounter.Gone + " finalized");
		Console.WriteLine("used: " + com_native_drive_kept(2));

		// the C code gives its references back: the objects can go
		Console.WriteLine("dropped: references " + com_native_drop());
		Collect();
		Collect();
		Console.WriteLine("finalized: " + Most(KeptCounter.Gone, Count));
	}

	private static void ManagedUsesNative(Wrappers wrappers)
	{
		Console.WriteLine("-- managed code uses an object of native code");
		firstNative = com_native_create(100);
		Console.WriteLine("counters of C: " + com_native_live() + ", references: " + com_native_references(firstNative));

		var proxy = (NativeCounter)wrappers.GetOrCreateObjectForComInstance(firstNative, CreateObjectFlags.None);
		Console.WriteLine("references with a managed object: " + com_native_references(firstNative) + ", made: " + wrappers.Created);
		Console.WriteLine("Next: " + proxy.Next() + ", Add 5: " + proxy.Add(5) + ", name: " + proxy.Name);

		ICounter counter = proxy;
		INamed named = proxy;
		Console.WriteLine("as interfaces: " + counter.Next() + ", " + named.Name.Length);

		// the C code refuses: managed code gets the exception of the number
		try
		{
			proxy.Add(-1);
			Console.WriteLine("Add of a negative number: no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine("Add of a negative number: " + e.GetType().Name + ", " + Hex(e.HResult));
		}

		// another interface pointer of the same object: the same managed object
		Marshal.QueryInterface(firstNative, in Wrappers.NamedId, out IntPtr namedPointer);
		Console.WriteLine("another pointer: " + (namedPointer != firstNative) + ", the same managed object: "
			+ ReferenceEquals(proxy, wrappers.GetOrCreateObjectForComInstance(namedPointer, CreateObjectFlags.None)) + ", made: " + wrappers.Created);
		Marshal.Release(namedPointer);

		Console.WriteLine("TryGetComInstance: " + ComWrappers.TryGetComInstance(proxy, out IntPtr instance) + ", the object: " + (instance == firstNative)
			+ ", references: " + com_native_references(firstNative));
		Marshal.Release(instance);
		Console.WriteLine("TryGetObject: " + ComWrappers.TryGetObject(firstNative, out object? none) + ", " + (none == null));

		// the C code uses its own object the same way it uses a managed one
		int result = 0;
		Console.WriteLine("driven by the C code: " + Hex(com_native_drive(firstNative, 2, 1, &result)) + ", " + result + ", managed code sees: " + proxy.Next());

		proxy.Close();
		Console.WriteLine("references without it: " + com_native_references(firstNative));
		GC.KeepAlive(proxy);
	}

	private static void ThereAndBack(Wrappers wrappers)
	{
		Console.WriteLine("-- there and back");

		// a managed object comes back from native code as itself
		var counter = new Counter("round", 0);
		IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
		IntPtr echoed = com_native_echo(unknown);
		Console.WriteLine("same pointer: " + (echoed == unknown));
		Console.WriteLine("unwrapped: " + ReferenceEquals(counter, wrappers.GetOrCreateObjectForComInstance(echoed, CreateObjectFlags.Unwrap))
			+ ", TryGetObject: " + (ComWrappers.TryGetObject(echoed, out object? found) && ReferenceEquals(found, counter)));

		// to another ComWrappers it is a COM object like any other: the calls go through the tables and arrive
		var others = new Wrappers();
		var wrapped = (NativeCounter)others.GetOrCreateObjectForComInstance(echoed, CreateObjectFlags.Unwrap | CreateObjectFlags.UniqueInstance);
		Console.WriteLine("another ComWrappers: " + wrapped.GetType().Name + ", Next: " + wrapped.Next() + ", name: " + wrapped.Name + ", the object: " + counter.Value);
		wrapped.Close();
		Console.WriteLine("references: " + Marshal.Release(echoed) + ", " + Marshal.Release(unknown));

		// an object of native code comes back as the managed object that stands for it
		secondNative = com_native_create(7);
		var proxy = (NativeCounter)wrappers.GetOrCreateObjectForComInstance(secondNative, CreateObjectFlags.None);
		IntPtr back = com_native_echo(secondNative);
		Console.WriteLine("the same managed object: " + ReferenceEquals(proxy, wrappers.GetOrCreateObjectForComInstance(back, CreateObjectFlags.Unwrap))
			+ ", Next: " + proxy.Next());
		Marshal.Release(back);
		proxy.Close();
		Console.WriteLine("counters of C: " + com_native_live() + ", references: " + com_native_references(secondNative));
		GC.KeepAlive(proxy);
	}

	private static void NativeHandsOver(Wrappers wrappers)
	{
		Console.WriteLine("-- native code hands its object to a managed object");
		var sink = new Sink(wrappers);
		IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(sink, CreateComInterfaceFlags.None);

		int result = 0;
		Console.WriteLine("taken: " + Hex(com_native_feed(unknown, 40, &result)) + ", " + result + ", " + sink.Taken + " time");
		Console.WriteLine("counters of C: " + com_native_live());

		sink.Fails = true;
		result = 0;
		Console.WriteLine("refused: " + Hex(com_native_feed(unknown, 40, &result)) + ", " + result + ", " + sink.Taken + " time");
		Console.WriteLine("counters of C: " + com_native_live());

		// an object that takes no counters
		var counter = new Counter("no sink", 0);
		IntPtr counterUnknown = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
		Console.WriteLine("not a sink: " + Hex(com_native_feed(counterUnknown, 40, &result)));
		Console.WriteLine("references: " + Marshal.Release(counterUnknown) + ", " + Marshal.Release(unknown));
	}

	private static void Many(Wrappers wrappers)
	{
		Console.WriteLine("-- many objects");
		long total = 0;
		int failures = 0;
		for (int i = 0; i < 600; i++)
		{
			IntPtr native = com_native_create(i);
			var proxy = (NativeCounter)wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.UniqueInstance);
			total += proxy.Next() + proxy.Name.Length;
			proxy.Close();
			if (Marshal.Release(native) != 0) failures++;

			var counter = new Counter("c" + i, i);
			IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
			int result = 0;
			if (com_native_drive(unknown, 2, 1, &result) != 0) failures++;
			total += result;
			if (Marshal.Release(unknown) != 0) failures++;

			if (i % 100 == 99) GC.Collect();
		}
		Console.WriteLine("total: " + total + ", failures: " + failures);
		Console.WriteLine("counters of C: " + com_native_live());
	}
}
