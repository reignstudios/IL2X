using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Threading;

// StrategyBasedComWrappers and ComObject: the ComWrappers of the COM code the .NET SDK writes for
// [GeneratedComInterface] and [GeneratedComClass]. What the SDK writes is written by hand here, in the shape
// the SDK gives it: for an interface a class with its id and its table of functions, and an interface with the
// code of both directions; for a class the list of its interfaces.
//
// The program names these to StrategyBasedComWrappers with a strategy of its own. The native code is the C
// library of the ComWrappersNative test (ComNative.c): a COM object written in C, and functions that use a COM
// object the way native code does.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET, with ComNative.c built as a DLL.

internal interface ICounter
{
	int Next();
	int Add(int amount);
}

internal interface INamed
{
	int Length();
	char Letter(int index);
}

internal interface ISink
{
	int Take(ICounter counter);
}

// a COM interface no object of the test has
internal interface IStranger
{
	void Nothing();
}

// an interface the program names nothing for
internal interface IPlain
{
}

// ---- what the SDK writes for ICounter ----

internal unsafe class CounterInformation : IIUnknownInterfaceType
{
	public static Guid Iid { get; } = new Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7001");
	public static void** ManagedVirtualMethodTable => (void**)Unsafe.AsPointer(in CounterImplementation.Vtable);
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct CounterVtable
{
	public delegate* unmanaged[MemberFunction]<void*, Guid*, void**, int> QueryInterface;
	public delegate* unmanaged[MemberFunction]<void*, uint> AddRef;
	public delegate* unmanaged[MemberFunction]<void*, uint> Release;
	public delegate* unmanaged[MemberFunction]<ComWrappers.ComInterfaceDispatch*, int*, int> Next;
	public delegate* unmanaged[MemberFunction]<ComWrappers.ComInterfaceDispatch*, int, int*, int> Add;
}

[DynamicInterfaceCastableImplementation]
internal unsafe interface CounterImplementation : ICounter
{
	// managed code calls a COM object

	int ICounter.Next()
	{
		var (self, table) = ((IUnmanagedVirtualMethodTableProvider)this).GetVirtualMethodTableInfoForKey(typeof(ICounter));
		int result;
		int hr = ((delegate* unmanaged[MemberFunction]<void*, int*, int>)table[3])(self, &result);
		Marshal.ThrowExceptionForHR(hr);
		GC.KeepAlive(this);
		return result;
	}

	int ICounter.Add(int amount)
	{
		var (self, table) = ((IUnmanagedVirtualMethodTableProvider)this).GetVirtualMethodTableInfoForKey(typeof(ICounter));
		int result;
		int hr = ((delegate* unmanaged[MemberFunction]<void*, int, int*, int>)table[4])(self, amount, &result);
		Marshal.ThrowExceptionForHR(hr);
		GC.KeepAlive(this);
		return result;
	}

	// native code calls a managed object

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	internal static int ABI_Next(ComWrappers.ComInterfaceDispatch* self, int* result)
	{
		try
		{
			*result = ComWrappers.ComInterfaceDispatch.GetInstance<ICounter>(self).Next();
			return 0;
		}
		catch (Exception exception)
		{
			return ExceptionAsHResultMarshaller<int>.ConvertToUnmanaged(exception);
		}
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	internal static int ABI_Add(ComWrappers.ComInterfaceDispatch* self, int amount, int* result)
	{
		try
		{
			*result = ComWrappers.ComInterfaceDispatch.GetInstance<ICounter>(self).Add(amount);
			return 0;
		}
		catch (Exception exception)
		{
			return ExceptionAsHResultMarshaller<int>.ConvertToUnmanaged(exception);
		}
	}

	[FixedAddressValueType]
	public static readonly CounterVtable Vtable;

	static CounterImplementation()
	{
		ComWrappers.GetIUnknownImpl(
			out *(nint*)&((CounterVtable*)Unsafe.AsPointer(ref Vtable))->QueryInterface,
			out *(nint*)&((CounterVtable*)Unsafe.AsPointer(ref Vtable))->AddRef,
			out *(nint*)&((CounterVtable*)Unsafe.AsPointer(ref Vtable))->Release);
		Vtable.Next = &ABI_Next;
		Vtable.Add = &ABI_Add;
	}
}

// ---- for INamed ----

internal unsafe class NamedInformation : IIUnknownInterfaceType
{
	public static Guid Iid { get; } = new Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7002");
	public static void** ManagedVirtualMethodTable => (void**)Unsafe.AsPointer(in NamedImplementation.Vtable);
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NamedVtable
{
	public delegate* unmanaged[MemberFunction]<void*, Guid*, void**, int> QueryInterface;
	public delegate* unmanaged[MemberFunction]<void*, uint> AddRef;
	public delegate* unmanaged[MemberFunction]<void*, uint> Release;
	public delegate* unmanaged[MemberFunction]<ComWrappers.ComInterfaceDispatch*, int*, int> Length;
	public delegate* unmanaged[MemberFunction]<ComWrappers.ComInterfaceDispatch*, int, ushort*, int> Letter;
}

[DynamicInterfaceCastableImplementation]
internal unsafe interface NamedImplementation : INamed
{
	int INamed.Length()
	{
		var (self, table) = ((IUnmanagedVirtualMethodTableProvider)this).GetVirtualMethodTableInfoForKey(typeof(INamed));
		int result;
		int hr = ((delegate* unmanaged[MemberFunction]<void*, int*, int>)table[3])(self, &result);
		Marshal.ThrowExceptionForHR(hr);
		GC.KeepAlive(this);
		return result;
	}

	char INamed.Letter(int index)
	{
		var (self, table) = ((IUnmanagedVirtualMethodTableProvider)this).GetVirtualMethodTableInfoForKey(typeof(INamed));
		ushort result;
		int hr = ((delegate* unmanaged[MemberFunction]<void*, int, ushort*, int>)table[4])(self, index, &result);
		Marshal.ThrowExceptionForHR(hr);
		GC.KeepAlive(this);
		return (char)result;
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	internal static int ABI_Length(ComWrappers.ComInterfaceDispatch* self, int* result)
	{
		try
		{
			*result = ComWrappers.ComInterfaceDispatch.GetInstance<INamed>(self).Length();
			return 0;
		}
		catch (Exception exception)
		{
			return ExceptionAsHResultMarshaller<int>.ConvertToUnmanaged(exception);
		}
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	internal static int ABI_Letter(ComWrappers.ComInterfaceDispatch* self, int index, ushort* result)
	{
		try
		{
			*result = ComWrappers.ComInterfaceDispatch.GetInstance<INamed>(self).Letter(index);
			return 0;
		}
		catch (Exception exception)
		{
			return ExceptionAsHResultMarshaller<int>.ConvertToUnmanaged(exception);
		}
	}

	[FixedAddressValueType]
	public static readonly NamedVtable Vtable;

	static NamedImplementation()
	{
		ComWrappers.GetIUnknownImpl(
			out *(nint*)&((NamedVtable*)Unsafe.AsPointer(ref Vtable))->QueryInterface,
			out *(nint*)&((NamedVtable*)Unsafe.AsPointer(ref Vtable))->AddRef,
			out *(nint*)&((NamedVtable*)Unsafe.AsPointer(ref Vtable))->Release);
		Vtable.Length = &ABI_Length;
		Vtable.Letter = &ABI_Letter;
	}
}

// ---- for ISink, which only managed objects have: the code for native callers alone ----

internal unsafe class SinkInformation : IIUnknownInterfaceType
{
	public static Guid Iid { get; } = new Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7003");
	public static void** ManagedVirtualMethodTable => (void**)Unsafe.AsPointer(in SinkImplementation.Vtable);
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct SinkVtable
{
	public delegate* unmanaged[MemberFunction]<void*, Guid*, void**, int> QueryInterface;
	public delegate* unmanaged[MemberFunction]<void*, uint> AddRef;
	public delegate* unmanaged[MemberFunction]<void*, uint> Release;
	public delegate* unmanaged[MemberFunction]<ComWrappers.ComInterfaceDispatch*, void*, int*, int> Take;
}

[DynamicInterfaceCastableImplementation]
internal unsafe interface SinkImplementation : ISink
{
	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	internal static int ABI_Take(ComWrappers.ComInterfaceDispatch* self, void* counter, int* result)
	{
		try
		{
			// the COM object of the caller becomes a managed object for the time of the call
			var managed = (ICounter)Program.Shared.GetOrCreateObjectForComInstance((IntPtr)counter, CreateObjectFlags.Unwrap | CreateObjectFlags.UniqueInstance);
			try
			{
				*result = ComWrappers.ComInterfaceDispatch.GetInstance<ISink>(self).Take(managed);
			}
			finally
			{
				if ((object)managed is ComObject comObject) comObject.FinalRelease();
			}
			return 0;
		}
		catch (Exception exception)
		{
			return ExceptionAsHResultMarshaller<int>.ConvertToUnmanaged(exception);
		}
	}

	[FixedAddressValueType]
	public static readonly SinkVtable Vtable;

	static SinkImplementation()
	{
		ComWrappers.GetIUnknownImpl(
			out *(nint*)&((SinkVtable*)Unsafe.AsPointer(ref Vtable))->QueryInterface,
			out *(nint*)&((SinkVtable*)Unsafe.AsPointer(ref Vtable))->AddRef,
			out *(nint*)&((SinkVtable*)Unsafe.AsPointer(ref Vtable))->Release);
		Vtable.Take = &ABI_Take;
	}
}

// ---- for IStranger: an id and nothing else that is ever used ----

internal unsafe class StrangerInformation : IIUnknownInterfaceType
{
	public static Guid Iid { get; } = new Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7004");
	public static void** ManagedVirtualMethodTable => null;
}

[DynamicInterfaceCastableImplementation]
internal interface StrangerImplementation : IStranger
{
	void IStranger.Nothing()
	{
	}
}

// ---- what the SDK writes for the classes ----

internal sealed unsafe class CounterClassInformation : IComExposedClass
{
	private static volatile ComWrappers.ComInterfaceEntry* s_vtables;

	public static ComWrappers.ComInterfaceEntry* GetComInterfaceEntries(out int count)
	{
		count = 2;
		if (s_vtables == null)
		{
			var vtables = (ComWrappers.ComInterfaceEntry*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(CounterClassInformation), sizeof(ComWrappers.ComInterfaceEntry) * 2);
			IIUnknownDerivedDetails details = Program.Details.GetIUnknownDerivedDetails(typeof(ICounter).TypeHandle)!;
			vtables[0] = new() { IID = details.Iid, Vtable = (nint)details.ManagedVirtualMethodTable };
			details = Program.Details.GetIUnknownDerivedDetails(typeof(INamed).TypeHandle)!;
			vtables[1] = new() { IID = details.Iid, Vtable = (nint)details.ManagedVirtualMethodTable };
			s_vtables = vtables;
		}
		return s_vtables;
	}
}

internal sealed unsafe class SinkClassInformation : IComExposedClass
{
	private static volatile ComWrappers.ComInterfaceEntry* s_vtables;

	public static ComWrappers.ComInterfaceEntry* GetComInterfaceEntries(out int count)
	{
		count = 1;
		if (s_vtables == null)
		{
			var vtables = (ComWrappers.ComInterfaceEntry*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(SinkClassInformation), sizeof(ComWrappers.ComInterfaceEntry));
			IIUnknownDerivedDetails details = Program.Details.GetIUnknownDerivedDetails(typeof(ISink).TypeHandle)!;
			vtables[0] = new() { IID = details.Iid, Vtable = (nint)details.ManagedVirtualMethodTable };
			s_vtables = vtables;
		}
		return s_vtables;
	}
}

// ---- the classes of the program ----

internal class Counter : ICounter, INamed
{
	private readonly string name;
	private int value;

	public Counter(string name, int start)
	{
		this.name = name;
		value = start;
	}

	public int Value => value;

	public int Next() => ++value;

	public int Add(int amount)
	{
		if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
		return value += amount;
	}

	public int Length() => name.Length;
	public char Letter(int index) => name[index];
}

internal sealed class Sink : ISink
{
	public bool Fails;
	public int Taken;
	public string? Got;

	public int Take(ICounter counter)
	{
		if (Fails) throw new InvalidOperationException("takes no more");

		Taken++;
		Got = counter.GetType().Name;
		int first = counter.Next();
		return first + counter.Add(((INamed)counter).Length());
	}
}

// a class the program names nothing for
internal sealed class Unlisted
{
}

// ---- the strategies of the program ----

// names what is written above; in .NET the default finds it through attributes the SDK puts on the types
internal sealed class Details : IIUnknownInterfaceDetailsStrategy
{
	private readonly IIUnknownDerivedDetails counter = new IUnknownDerivedAttribute<CounterInformation, CounterImplementation>();
	private readonly IIUnknownDerivedDetails named = new IUnknownDerivedAttribute<NamedInformation, NamedImplementation>();
	private readonly IIUnknownDerivedDetails sink = new IUnknownDerivedAttribute<SinkInformation, SinkImplementation>();
	private readonly IIUnknownDerivedDetails stranger = new IUnknownDerivedAttribute<StrangerInformation, StrangerImplementation>();
	private readonly IComExposedDetails counterClass = new ComExposedClassAttribute<CounterClassInformation>();
	private readonly IComExposedDetails sinkClass = new ComExposedClassAttribute<SinkClassInformation>();

	public IIUnknownDerivedDetails? GetIUnknownDerivedDetails(RuntimeTypeHandle type)
	{
		if (type.Equals(typeof(ICounter).TypeHandle)) return counter;
		if (type.Equals(typeof(INamed).TypeHandle)) return named;
		if (type.Equals(typeof(ISink).TypeHandle)) return sink;
		if (type.Equals(typeof(IStranger).TypeHandle)) return stranger;
		return null;
	}

	public IComExposedDetails? GetComExposedTypeDetails(RuntimeTypeHandle type)
	{
		if (type.Equals(typeof(Counter).TypeHandle)) return counterClass;
		if (type.Equals(typeof(Sink).TypeHandle)) return sinkClass;
		return null;
	}
}

// the default, counted. The collector's thread gives COM objects up, so the counts are changed with Interlocked
// and the program prints them only where no managed object of a COM object can have been freed.
internal sealed unsafe class CountedUnknown : IIUnknownStrategy
{
	private readonly IIUnknownStrategy inner = StrategyBasedComWrappers.DefaultIUnknownStrategy;
	public int Taken;
	public int Asked;
	public int Released;

	public void* CreateInstancePointer(void* unknown)
	{
		Interlocked.Increment(ref Taken);
		return inner.CreateInstancePointer(unknown);
	}

	public int QueryInterface(void* instancePtr, in Guid iid, out void* ppObj)
	{
		Interlocked.Increment(ref Asked);
		return inner.QueryInterface(instancePtr, in iid, out ppObj);
	}

	public int Release(void* instancePtr)
	{
		Interlocked.Increment(ref Released);
		return inner.Release(instancePtr);
	}

	public override string ToString() => "taken " + Taken + ", asked " + Asked + ", released " + Released;
}

internal sealed class Wrappers : StrategyBasedComWrappers
{
	public readonly CountedUnknown Unknown = new CountedUnknown();
	public int Caches;

	protected override IIUnknownInterfaceDetailsStrategy GetOrCreateInterfaceDetailsStrategy() => Program.Details;

	protected override IIUnknownStrategy GetOrCreateIUnknownStrategy() => Unknown;

	protected override IIUnknownCacheStrategy CreateCacheStrategy()
	{
		Interlocked.Increment(ref Caches);
		return CreateDefaultCacheStrategy();
	}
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
	private static extern int com_native_drive(IntPtr unknown, int rounds, int amount, int* result);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_spell(IntPtr unknown, ushort* buffer, int capacity);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern IntPtr com_native_echo(IntPtr unknown);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_feed(IntPtr unknown, int start, int* result);

	public static readonly Details Details = new Details();

	// the ComWrappers the code of the interfaces uses, as the code of the SDK uses one of .NET
	public static readonly Wrappers Shared = new Wrappers();

	private static string Most(int ran, int of) => ran <= of && ran * 10 >= of * 9 ? "most" : ran + " of " + of;

	private static string Hex(int hr) => "0x" + hr.ToString("X8");

	// Where a managed method fails under native code, the program asks for the exception of the number at once
	// (Marshal.GetExceptionForHR). On Windows .NET keeps the exception for the thread as the error information
	// of COM, and the next failure of the thread would be given that exception instead of its own; asking takes
	// it away. A compiled program has no such information, so its exceptions are always those of the numbers.

	private static int Query(IntPtr unknown, Guid id) => com_native_query(unknown, &id);

	private static string Spell(INamed named)
	{
		var letters = new char[named.Length()];
		for (int i = 0; i < letters.Length; i++) letters[i] = named.Letter(i);
		return new string(letters);
	}

	private static string Try(string what, Action action)
	{
		try
		{
			action();
			return what + ": no exception";
		}
		catch (Exception exception)
		{
			return what + ": " + exception.GetType().Name + " " + Hex(exception.HResult);
		}
	}

	private static void Collect()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
	}

	private static void Main()
	{
		NativeUsesManaged();
		ManagedUsesNative();
		Refused();
		Unique();
		ThereAndBack();
		NativeHandsOver();
		Defaults();
		Many();
		Collected();
		Console.WriteLine("-- the end");
	}

	private static void NativeUsesManaged()
	{
		Console.WriteLine("-- native code uses a managed object");
		var counter = new Counter("managed", 10);
		IntPtr unknown = Shared.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);

		int result = 0;
		Console.WriteLine("five times Next, then Add 10: " + Hex(com_native_drive(unknown, 5, 10, &result)) + ", " + result);
		Console.WriteLine("the object: " + counter.Value);

		ushort* buffer = stackalloc ushort[16];
		int length = com_native_spell(unknown, buffer, 16);
		Console.WriteLine("name: " + length + " letters, " + new string((char*)buffer, 0, length));

		Console.WriteLine("QueryInterface ICounter: " + Hex(Query(unknown, CounterInformation.Iid)) + ", INamed: " + Hex(Query(unknown, NamedInformation.Iid))
			+ ", ISink: " + Hex(Query(unknown, SinkInformation.Iid)) + ", IStranger: " + Hex(Query(unknown, StrangerInformation.Iid)));

		// the managed method throws: native code gets the number of the exception
		int refused = com_native_drive(unknown, 1, -1, &result);
		Console.WriteLine("Add of a negative number: " + Hex(refused) + ", the number of " + Marshal.GetExceptionForHR(refused)!.GetType().Name + ", the object: " + counter.Value);

		// a class nothing is named for has the interface every COM object has, and no other
		IntPtr unlisted = Shared.GetOrCreateComInterfaceForObject(new Unlisted(), CreateComInterfaceFlags.None);
		Console.WriteLine("a class without interfaces: ICounter " + Hex(Query(unlisted, CounterInformation.Iid)) + ", used as a counter: " + Hex(com_native_drive(unlisted, 1, 1, &result)));

		Console.WriteLine("references: " + Marshal.Release(unlisted) + ", " + Marshal.Release(unknown));
	}

	private static void ManagedUsesNative()
	{
		Console.WriteLine("-- managed code uses an object of native code");
		var wrappers = new Wrappers();
		IntPtr native = com_native_create(100);
		Console.WriteLine("references: " + com_native_references(native));

		object proxy = wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.None);
		Console.WriteLine(proxy.GetType().FullName + ", references: " + com_native_references(native) + ", " + wrappers.Unknown + ", caches: " + wrappers.Caches);

		// the first cast asks the COM object, the next ones do not
		var counter = (ICounter)proxy;
		Console.WriteLine("Next: " + counter.Next() + ", Add 5: " + counter.Add(5));
		Console.WriteLine("references: " + com_native_references(native) + ", " + wrappers.Unknown);
		Console.WriteLine("again: " + ((ICounter)proxy).Next() + ", is ICounter: " + (proxy is ICounter) + ", " + wrappers.Unknown);

		Console.WriteLine("is INamed: " + (proxy is INamed) + ", name: " + Spell((INamed)proxy));
		Console.WriteLine("references: " + com_native_references(native) + ", " + wrappers.Unknown);

		// the pointer and the table of an interface, as the code of the interface gets them
		var (self, table) = ((IUnmanagedVirtualMethodTableProvider)proxy).GetVirtualMethodTableInfoForKey(typeof(INamed));
		Marshal.QueryInterface(native, NamedInformation.Iid, out IntPtr named);
		Console.WriteLine("the pointer of INamed: " + ((IntPtr)self == named) + ", its table: " + (table == *(void***)named) + ", not the one of ICounter: " + ((IntPtr)self != native));
		Marshal.Release(named);

		// the same managed object for the same COM object, whichever pointer
		Console.WriteLine("the same object: " + ReferenceEquals(proxy, wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.None))
			+ ", " + ReferenceEquals(proxy, wrappers.GetOrCreateObjectForComInstance((IntPtr)self, CreateObjectFlags.None)) + ", " + wrappers.Unknown + ", caches: " + wrappers.Caches);

		// the C code uses its own object too
		int result = 0;
		Console.WriteLine("driven by the C code: " + Hex(com_native_drive(native, 2, 1, &result)) + ", " + result + ", managed code sees: " + counter.Next());

		Console.WriteLine("TryGetComInstance: " + ComWrappers.TryGetComInstance(proxy, out IntPtr instance) + ", the object: " + (instance == native));
		Marshal.Release(instance);

		Console.WriteLine("references: " + com_native_references(native));
		Marshal.Release(native);
		GC.KeepAlive(proxy);
	}

	private static void Refused()
	{
		Console.WriteLine("-- what a COM object does not have");
		var wrappers = new Wrappers();
		IntPtr native = com_native_create(0);
		object proxy = wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.None);

		// an interface with an id the COM object refuses, and one the program names nothing for
		Console.WriteLine("is ISink: " + (proxy is ISink) + ", is IStranger: " + (proxy is IStranger) + ", is IPlain: " + (proxy is IPlain) + ", is IDisposable: " + (proxy is IDisposable));
		Console.WriteLine(Try("cast to IStranger", () => ((IStranger)proxy).Nothing()));
		Console.WriteLine(Try("cast to IPlain", () => GC.KeepAlive((IPlain)proxy)));
		Console.WriteLine(Try("the table of IStranger", () => ((IUnmanagedVirtualMethodTableProvider)proxy).GetVirtualMethodTableInfoForKey(typeof(IStranger))));
		Console.WriteLine(Try("the table of IPlain", () => ((IUnmanagedVirtualMethodTableProvider)proxy).GetVirtualMethodTableInfoForKey(typeof(IPlain))));
		Console.WriteLine(wrappers.Unknown.ToString());

		// the COM object refuses a call: managed code gets the exception of the number
		Console.WriteLine(Try("Add of a negative number", () => ((ICounter)proxy).Add(-1)));
		Console.WriteLine(Try("a letter that is not there", () => ((INamed)proxy).Letter(99)));

		// what StrategyBasedComWrappers does not make
		Console.WriteLine(Try("a tracker object", () => wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.TrackerObject | CreateObjectFlags.UniqueInstance)));

		Marshal.Release(native);
		GC.KeepAlive(proxy);
	}

	private static void Unique()
	{
		Console.WriteLine("-- an object of its own, given up by hand");
		var wrappers = new Wrappers();
		IntPtr native = com_native_create(50);

		object shared = wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.None);
		object unique = wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.UniqueInstance);
		object second = wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.UniqueInstance);
		Console.WriteLine("three objects: " + (!ReferenceEquals(shared, unique) && !ReferenceEquals(unique, second)) + ", caches: " + wrappers.Caches);

		Console.WriteLine("Next: " + ((ICounter)unique).Next() + ", " + ((ICounter)second).Next() + ", " + ((ICounter)shared).Next() + ", name: " + Spell((INamed)unique));
		int before = com_native_references(native);

		((ComObject)unique).FinalRelease();
		Console.WriteLine("given up: references " + (com_native_references(native) - before) + ", " + wrappers.Unknown);
		Console.WriteLine(Try("used afterwards", () => ((ICounter)unique).Next()));
		Console.WriteLine(Try("asked afterwards", () => GC.KeepAlive(unique is INamed)));
		((ComObject)unique).FinalRelease();
		Console.WriteLine("given up twice: references " + (com_native_references(native) - before) + ", " + wrappers.Unknown);

		// an object that may be in use elsewhere is not given up
		((ComObject)shared).FinalRelease();
		Console.WriteLine("the shared one: references " + (com_native_references(native) - before) + ", Next: " + ((ICounter)shared).Next() + ", " + ((ICounter)second).Next());

		Marshal.Release(native);
		GC.KeepAlive(shared);
		GC.KeepAlive(unique);
		GC.KeepAlive(second);
	}

	private static void ThereAndBack()
	{
		Console.WriteLine("-- there and back");

		// a managed object comes back from native code as itself
		var counter = new Counter("round", 0);
		IntPtr unknown = Shared.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
		IntPtr echoed = com_native_echo(unknown);
		Console.WriteLine("unwrapped: " + ReferenceEquals(counter, Shared.GetOrCreateObjectForComInstance(echoed, CreateObjectFlags.Unwrap)));

		// to another ComWrappers it is a COM object like any other: the calls go through the tables, both ways
		var others = new Wrappers();
		object proxy = others.GetOrCreateObjectForComInstance(echoed, CreateObjectFlags.Unwrap | CreateObjectFlags.UniqueInstance);
		Console.WriteLine("another ComWrappers: " + proxy.GetType().Name + ", Next: " + ((ICounter)proxy).Next() + ", Add 4: " + ((ICounter)proxy).Add(4)
			+ ", name: " + Spell((INamed)proxy) + ", the object: " + counter.Value);
		Console.WriteLine(Try("Add of a negative number", () => ((ICounter)proxy).Add(-1)));
		Console.WriteLine("is ISink: " + (proxy is ISink));
		((ComObject)proxy).FinalRelease();
		Marshal.Release(echoed);
		Marshal.Release(unknown);

		// an object of native code comes back as the managed object that stands for it
		IntPtr native = com_native_create(7);
		object standsFor = Shared.GetOrCreateObjectForComInstance(native, CreateObjectFlags.None);
		IntPtr back = com_native_echo(native);
		Console.WriteLine("the same managed object: " + ReferenceEquals(standsFor, Shared.GetOrCreateObjectForComInstance(back, CreateObjectFlags.Unwrap))
			+ ", Next: " + ((ICounter)standsFor).Next());
		Marshal.Release(back);
		Marshal.Release(native);
		GC.KeepAlive(standsFor);
	}

	private static void NativeHandsOver()
	{
		Console.WriteLine("-- native code hands its object to a managed object");
		var sink = new Sink();
		IntPtr unknown = Shared.GetOrCreateComInterfaceForObject(sink, CreateComInterfaceFlags.None);

		int result = 0;
		Console.WriteLine("taken: " + Hex(com_native_feed(unknown, 40, &result)) + ", " + result + ", as " + sink.Got + ", " + sink.Taken + " time");

		sink.Fails = true;
		result = 0;
		int refused = com_native_feed(unknown, 40, &result);
		Console.WriteLine("refused: " + Hex(refused) + ", the number of " + Marshal.GetExceptionForHR(refused)!.GetType().Name + ", " + result + ", " + sink.Taken + " time");

		// an object that takes no counters
		var counter = new Counter("no sink", 0);
		IntPtr counterUnknown = Shared.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
		Console.WriteLine("not a sink: " + Hex(com_native_feed(counterUnknown, 40, &result)));
		Console.WriteLine("references: " + Marshal.Release(counterUnknown) + ", " + Marshal.Release(unknown));
	}

	private static void Defaults()
	{
		Console.WriteLine("-- without strategies of the program");
		Console.WriteLine("the defaults: " + (StrategyBasedComWrappers.DefaultIUnknownStrategy != null) + ", " + (StrategyBasedComWrappers.DefaultIUnknownInterfaceDetailsStrategy != null)
			+ ", the same ones: " + ReferenceEquals(StrategyBasedComWrappers.DefaultIUnknownStrategy, StrategyBasedComWrappers.DefaultIUnknownStrategy));

		// nothing is written by the SDK for these types, so the default knows nothing of them
		var details = StrategyBasedComWrappers.DefaultIUnknownInterfaceDetailsStrategy;
		Console.WriteLine("ICounter: " + (details.GetIUnknownDerivedDetails(typeof(ICounter).TypeHandle) == null) + ", Counter: " + (details.GetComExposedTypeDetails(typeof(Counter).TypeHandle) == null)
			+ ", string: " + (details.GetIUnknownDerivedDetails(typeof(string).TypeHandle) == null));

		var wrappers = new StrategyBasedComWrappers();
		IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(new Counter("plain", 0), CreateComInterfaceFlags.None);
		Console.WriteLine("a managed object: ICounter " + Hex(Query(unknown, CounterInformation.Iid)));
		Marshal.Release(unknown);

		IntPtr native = com_native_create(1);
		object proxy = wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.UniqueInstance);
		Console.WriteLine("a COM object: " + proxy.GetType().Name + ", is ICounter: " + (proxy is ICounter));

		// the default way to hold a COM object, by hand
		IIUnknownStrategy strategy = StrategyBasedComWrappers.DefaultIUnknownStrategy;
		int before = com_native_references(native);
		void* held = strategy.CreateInstancePointer((void*)native);
		Console.WriteLine("held: " + ((IntPtr)held == native) + ", references " + (com_native_references(native) - before));
		int hr = strategy.QueryInterface(held, NamedInformation.Iid, out void* named);
		Console.WriteLine("asked for INamed: " + Hex(hr) + ", " + (named != null) + ", references " + (com_native_references(native) - before));
		hr = strategy.QueryInterface(held, SinkInformation.Iid, out void* none);
		Console.WriteLine("asked for ISink: " + Hex(hr) + ", " + (none == null));
		strategy.Release(named);
		strategy.Release(held);
		Console.WriteLine("given up: references " + (com_native_references(native) - before));

		((ComObject)proxy).FinalRelease();
		Marshal.Release(native);
	}

	private static void Many()
	{
		Console.WriteLine("-- many objects");
		long total = 0;
		int failures = 0;
		for (int i = 0; i < 600; i++)
		{
			IntPtr native = com_native_create(i);
			object proxy = Shared.GetOrCreateObjectForComInstance(native, CreateObjectFlags.UniqueInstance);
			total += ((ICounter)proxy).Next() + ((INamed)proxy).Length();
			((ComObject)proxy).FinalRelease();
			Marshal.Release(native);

			var counter = new Counter("c" + i, i);
			IntPtr unknown = Shared.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
			int result = 0;
			if (com_native_drive(unknown, 2, 1, &result) != 0) failures++;
			total += result;
			if (Marshal.Release(unknown) != 0) failures++;

			if (i % 100 == 99) GC.Collect();
		}
		Console.WriteLine("total: " + total + ", failures: " + failures);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long Make(Wrappers wrappers)
	{
		long total = 0;
		for (int i = 0; i < Count; i++)
		{
			IntPtr native = com_native_create(i);
			object proxy = wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.None);
			total += ((ICounter)proxy).Next() + ((INamed)proxy).Length();
			Marshal.Release(native);
		}
		return total;
	}

	private static void Collected()
	{
		Console.WriteLine("-- the collector gives COM objects up");

		// what is left of the parts before goes first
		for (int i = 0; i < 3; i++) Collect();
		int before = com_native_live();

		var wrappers = new Wrappers();
		Console.WriteLine("total: " + Make(wrappers) + ", caches: " + wrappers.Caches);
		for (int i = 0; i < 3; i++) Collect();
		Console.WriteLine("freed: " + Most(before + Count - com_native_live(), Count));
		Console.WriteLine("left of the parts before: " + (before <= 3 ? "few" : before.ToString()));
	}
}
