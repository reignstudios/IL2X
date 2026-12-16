using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

// What the .NET SDK writes for [GeneratedComInterface] and [GeneratedComClass] is found by itself: the SDK puts
// an attribute on the interface ([IUnknownDerived]) and on the class ([ComExposedClass]) that names what it
// wrote, and StrategyBasedComWrappers without strategies of the program looks for these attributes. The
// marshallers the SDK uses for parameters that are COM interfaces (ComInterfaceMarshaller<T>,
// UniqueComInterfaceMarshaller<T>) work with such a StrategyBasedComWrappers.
//
// What the SDK writes is written by hand here, in the shape the SDK gives it, attributes included. The native
// code is the C library of the ComWrappersNative test (ComNative.c).
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET, with ComNative.c built as a DLL.

[IUnknownDerived<CounterInformation, CounterImplementation>]
internal interface ICounter
{
	int Next();
	int Add(int amount);
}

[IUnknownDerived<NamedInformation, NamedImplementation>]
internal interface INamed
{
	int Length();
	char Letter(int index);
}

[IUnknownDerived<SinkInformation, SinkImplementation>]
internal interface ISink
{
	int Take(ICounter counter);
}

// an interface without the attribute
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

// ---- for ISink: its parameter is a COM interface, which goes through the marshaller ----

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
	int ISink.Take(ICounter counter)
	{
		var (self, table) = ((IUnmanagedVirtualMethodTableProvider)this).GetVirtualMethodTableInfoForKey(typeof(ISink));
		void* native = null;
		int result;
		try
		{
			native = ComInterfaceMarshaller<ICounter>.ConvertToUnmanaged(counter);
			int hr = ((delegate* unmanaged[MemberFunction]<void*, void*, int*, int>)table[3])(self, native, &result);
			Marshal.ThrowExceptionForHR(hr);
			GC.KeepAlive(this);
		}
		finally
		{
			ComInterfaceMarshaller<ICounter>.Free(native);
		}
		return result;
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	internal static int ABI_Take(ComWrappers.ComInterfaceDispatch* self, void* counter, int* result)
	{
		try
		{
			ICounter managed = ComInterfaceMarshaller<ICounter>.ConvertToManaged(counter)!;
			*result = ComWrappers.ComInterfaceDispatch.GetInstance<ISink>(self).Take(managed);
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
			IIUnknownDerivedDetails details = StrategyBasedComWrappers.DefaultIUnknownInterfaceDetailsStrategy.GetIUnknownDerivedDetails(typeof(ICounter).TypeHandle)!;
			vtables[0] = new() { IID = details.Iid, Vtable = (nint)details.ManagedVirtualMethodTable };
			details = StrategyBasedComWrappers.DefaultIUnknownInterfaceDetailsStrategy.GetIUnknownDerivedDetails(typeof(INamed).TypeHandle)!;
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
			IIUnknownDerivedDetails details = StrategyBasedComWrappers.DefaultIUnknownInterfaceDetailsStrategy.GetIUnknownDerivedDetails(typeof(ISink).TypeHandle)!;
			vtables[0] = new() { IID = details.Iid, Vtable = (nint)details.ManagedVirtualMethodTable };
			s_vtables = vtables;
		}
		return s_vtables;
	}
}

// ---- the classes of the program ----

[ComExposedClass<CounterClassInformation>]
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

// the attribute of a class is not the attribute of the classes that derive from it
internal sealed class DerivedCounter : Counter
{
	public DerivedCounter() : base("derived", 0)
	{
	}
}

[ComExposedClass<SinkClassInformation>]
internal sealed class Sink : ISink
{
	public bool Fails;
	public int Taken;
	public string? Got;
	public ICounter? Last;

	public int Take(ICounter counter)
	{
		if (Fails) throw new InvalidOperationException("takes no more");

		Taken++;
		Got = counter.GetType().Name;
		Last = counter;
		int first = counter.Next();
		return first + counter.Add(((INamed)counter).Length());
	}
}

// a class without the attribute
internal sealed class Unlisted
{
}

internal static unsafe class Program
{
	private const string Library = "ComNative";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern IntPtr com_native_create(int start);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_references(IntPtr pointer);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_query(IntPtr unknown, Guid* id);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_drive(IntPtr unknown, int rounds, int amount, int* result);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_spell(IntPtr unknown, ushort* buffer, int capacity);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int com_native_feed(IntPtr unknown, int start, int* result);

	private static readonly StrategyBasedComWrappers Wrappers = new StrategyBasedComWrappers();

	private static string Hex(int hr) => "0x" + hr.ToString("X8");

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

	private static void Main()
	{
		Found();
		NativeUsesManaged();
		ManagedUsesNative();
		Marshallers();
		NativeHandsOver();
		Console.WriteLine("-- the end");
	}

	private static void Found()
	{
		Console.WriteLine("-- what the default strategy finds");
		IIUnknownInterfaceDetailsStrategy strategy = StrategyBasedComWrappers.DefaultIUnknownInterfaceDetailsStrategy;

		IIUnknownDerivedDetails counter = strategy.GetIUnknownDerivedDetails(typeof(ICounter).TypeHandle)!;
		Console.WriteLine("ICounter: " + counter.Iid + ", " + counter.Implementation.Name + ", the table: " + (counter.ManagedVirtualMethodTable == CounterInformation.ManagedVirtualMethodTable));
		IIUnknownDerivedDetails named = strategy.GetIUnknownDerivedDetails(typeof(INamed).TypeHandle)!;
		Console.WriteLine("INamed: " + named.Iid + ", " + named.Implementation.Name + ", the table: " + (named.ManagedVirtualMethodTable == NamedInformation.ManagedVirtualMethodTable));
		IIUnknownDerivedDetails sink = strategy.GetIUnknownDerivedDetails(typeof(ISink).TypeHandle)!;
		Console.WriteLine("ISink: " + sink.Iid + ", " + sink.Implementation.Name + ", " + sink.GetType().Name);

		Console.WriteLine("without the attribute: IPlain " + (strategy.GetIUnknownDerivedDetails(typeof(IPlain).TypeHandle) == null)
			+ ", IDisposable " + (strategy.GetIUnknownDerivedDetails(typeof(IDisposable).TypeHandle) == null)
			+ ", a class " + (strategy.GetIUnknownDerivedDetails(typeof(Counter).TypeHandle) == null)
			+ ", int " + (strategy.GetIUnknownDerivedDetails(typeof(int).TypeHandle) == null));

		IComExposedDetails counterClass = strategy.GetComExposedTypeDetails(typeof(Counter).TypeHandle)!;
		ComWrappers.ComInterfaceEntry* entries = counterClass.GetComInterfaceEntries(out int count);
		Console.WriteLine("Counter: " + count + " interfaces, " + entries[0].IID + ", " + entries[1].IID + ", " + counterClass.GetType().Name);
		entries = strategy.GetComExposedTypeDetails(typeof(Sink).TypeHandle)!.GetComInterfaceEntries(out count);
		Console.WriteLine("Sink: " + count + " interface, " + entries[0].IID);

		Console.WriteLine("without the attribute: Unlisted " + (strategy.GetComExposedTypeDetails(typeof(Unlisted).TypeHandle) == null)
			+ ", a derived class " + (strategy.GetComExposedTypeDetails(typeof(DerivedCounter).TypeHandle) == null)
			+ ", an interface " + (strategy.GetComExposedTypeDetails(typeof(ICounter).TypeHandle) == null)
			+ ", string " + (strategy.GetComExposedTypeDetails(typeof(string).TypeHandle) == null));
	}

	private static void NativeUsesManaged()
	{
		Console.WriteLine("-- native code uses a managed object");
		var counter = new Counter("managed", 10);
		IntPtr unknown = Wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);

		int result = 0;
		Console.WriteLine("five times Next, then Add 10: " + Hex(com_native_drive(unknown, 5, 10, &result)) + ", " + result + ", the object: " + counter.Value);

		ushort* buffer = stackalloc ushort[16];
		int length = com_native_spell(unknown, buffer, 16);
		Console.WriteLine("name: " + length + " letters, " + new string((char*)buffer, 0, length));
		Console.WriteLine("QueryInterface ICounter: " + Hex(Query(unknown, CounterInformation.Iid)) + ", INamed: " + Hex(Query(unknown, NamedInformation.Iid))
			+ ", ISink: " + Hex(Query(unknown, SinkInformation.Iid)));

		int refused = com_native_drive(unknown, 1, -1, &result);
		Console.WriteLine("Add of a negative number: " + Hex(refused) + ", the number of " + Marshal.GetExceptionForHR(refused)!.GetType().Name);

		// classes without the attribute have the interface every COM object has, and no other
		IntPtr unlisted = Wrappers.GetOrCreateComInterfaceForObject(new Unlisted(), CreateComInterfaceFlags.None);
		IntPtr derived = Wrappers.GetOrCreateComInterfaceForObject(new DerivedCounter(), CreateComInterfaceFlags.None);
		Console.WriteLine("without the attribute: ICounter " + Hex(Query(unlisted, CounterInformation.Iid)) + ", of the derived class " + Hex(Query(derived, CounterInformation.Iid)));

		Console.WriteLine("references: " + Marshal.Release(derived) + ", " + Marshal.Release(unlisted) + ", " + Marshal.Release(unknown));
	}

	private static void ManagedUsesNative()
	{
		Console.WriteLine("-- managed code uses an object of native code");
		IntPtr native = com_native_create(100);
		object proxy = Wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.None);
		Console.WriteLine(proxy.GetType().FullName + ", is ICounter: " + (proxy is ICounter) + ", is INamed: " + (proxy is INamed) + ", is ISink: " + (proxy is ISink) + ", is IPlain: " + (proxy is IPlain));

		var counter = (ICounter)proxy;
		Console.WriteLine("Next: " + counter.Next() + ", Add 5: " + counter.Add(5) + ", name: " + Spell((INamed)proxy));
		Console.WriteLine(Try("Add of a negative number", () => counter.Add(-1)));
		Console.WriteLine(Try("cast to ISink", () => GC.KeepAlive((ISink)proxy)));
		Console.WriteLine(Try("cast to IPlain", () => GC.KeepAlive((IPlain)proxy)));

		Marshal.Release(native);
		GC.KeepAlive(proxy);
	}

	private static void Marshallers()
	{
		Console.WriteLine("-- the marshallers");
		Console.WriteLine("null: " + (ComInterfaceMarshaller<ICounter>.ConvertToUnmanaged(null) == null) + ", " + (ComInterfaceMarshaller<ICounter>.ConvertToManaged(null) == null)
			+ ", " + (UniqueComInterfaceMarshaller<ICounter>.ConvertToUnmanaged(null) == null) + ", " + (UniqueComInterfaceMarshaller<ICounter>.ConvertToManaged(null) == null));
		ComInterfaceMarshaller<ICounter>.Free(null);
		UniqueComInterfaceMarshaller<ICounter>.Free(null);

		// a managed object: the pointer is the one of the interface of the marshaller
		var counter = new Counter("marshalled", 20);
		void* asCounter = ComInterfaceMarshaller<ICounter>.ConvertToUnmanaged(counter);
		void* asNamed = ComInterfaceMarshaller<INamed>.ConvertToUnmanaged(counter);
		Marshal.QueryInterface((IntPtr)asCounter, NamedInformation.Iid, out IntPtr named);
		Console.WriteLine("two interfaces: " + (asCounter != asNamed) + ", the one of INamed: " + ((IntPtr)asNamed == named));
		Marshal.Release(named);

		int result = 0;
		Console.WriteLine("driven through it: " + Hex(com_native_drive((IntPtr)asCounter, 2, 3, &result)) + ", " + result);
		ushort* buffer = stackalloc ushort[16];
		int length = com_native_spell((IntPtr)asNamed, buffer, 16);
		Console.WriteLine("name: " + new string((char*)buffer, 0, length));

		// ... and comes back as itself
		Console.WriteLine("back: " + ReferenceEquals(counter, ComInterfaceMarshaller<ICounter>.ConvertToManaged(asCounter))
			+ ", " + ReferenceEquals(counter, ComInterfaceMarshaller<INamed>.ConvertToManaged(asNamed)));
		object unique = UniqueComInterfaceMarshaller<ICounter>.ConvertToManaged(asCounter)!;
		Console.WriteLine("unique: " + unique.GetType().Name + ", Next: " + ((ICounter)unique).Next() + ", the object: " + counter.Value);
		((ComObject)unique).FinalRelease();
		ComInterfaceMarshaller<INamed>.Free(asNamed);
		ComInterfaceMarshaller<ICounter>.Free(asCounter);

		// an interface the class does not have for native code
		Console.WriteLine(Try("not a sink for native code", () => ComInterfaceMarshaller<ISink>.ConvertToUnmanaged(new Odd())));

		// an interface without the attribute: the pointer every COM object has
		void* plain = ComInterfaceMarshaller<IPlain>.ConvertToUnmanaged(new Odd());
		Console.WriteLine("IPlain: ICounter " + Hex(Query((IntPtr)plain, CounterInformation.Iid)));
		ComInterfaceMarshaller<IPlain>.Free(plain);

		// an object of native code
		IntPtr native = com_native_create(300);
		int before = com_native_references(native);
		ICounter proxy = ComInterfaceMarshaller<ICounter>.ConvertToManaged((void*)native)!;
		Console.WriteLine(proxy.GetType().Name + ", Next: " + proxy.Next() + ", the same again: " + ReferenceEquals(proxy, ComInterfaceMarshaller<ICounter>.ConvertToManaged((void*)native)));

		// ... goes out as itself
		void* outside = ComInterfaceMarshaller<ICounter>.ConvertToUnmanaged(proxy);
		Console.WriteLine("out: " + ((IntPtr)outside == native) + ", references " + (com_native_references(native) - before));
		ComInterfaceMarshaller<ICounter>.Free(outside);
		void* outsideNamed = UniqueComInterfaceMarshaller<INamed>.ConvertToUnmanaged((INamed)proxy);
		Console.WriteLine("as INamed: " + ((IntPtr)outsideNamed != native) + ", length " + com_native_spell((IntPtr)outsideNamed, buffer, 16));
		UniqueComInterfaceMarshaller<INamed>.Free(outsideNamed);

		ICounter own = UniqueComInterfaceMarshaller<ICounter>.ConvertToManaged((void*)native)!;
		Console.WriteLine("unique: " + !ReferenceEquals(own, proxy) + ", Next: " + own.Next());
		((ComObject)(object)own).FinalRelease();

		Marshal.Release(native);
		GC.KeepAlive(proxy);
	}

	private static void NativeHandsOver()
	{
		Console.WriteLine("-- a COM interface as a parameter");
		var sink = new Sink();
		IntPtr unknown = Wrappers.GetOrCreateComInterfaceForObject(sink, CreateComInterfaceFlags.None);

		// native code gives the managed object a counter of its own
		int result = 0;
		Console.WriteLine("taken: " + Hex(com_native_feed(unknown, 40, &result)) + ", " + result + ", as " + sink.Got + ", " + sink.Taken + " time");
		sink.Last = null;

		sink.Fails = true;
		result = 0;
		int refused = com_native_feed(unknown, 40, &result);
		Console.WriteLine("refused: " + Hex(refused) + ", the number of " + Marshal.GetExceptionForHR(refused)!.GetType().Name + ", " + result);
		sink.Fails = false;

		// managed code calls the same object as a COM object: its own counter goes there and comes back as itself
		var others = new StrategyBasedComWrappers();
		object proxy = others.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.UniqueInstance);
		var counter = new Counter("mine", 1);
		Console.WriteLine("through the table: " + proxy.GetType().Name + ", " + ((ISink)proxy).Take(counter) + ", as " + sink.Got + ", itself: " + ReferenceEquals(sink.Last, counter) + ", the object: " + counter.Value);
		sink.Last = null;

		// ... and a counter of native code as the object that stands for it
		IntPtr native = com_native_create(1000);
		ICounter standsFor = ComInterfaceMarshaller<ICounter>.ConvertToManaged((void*)native)!;
		Console.WriteLine("a counter of native code: " + ((ISink)proxy).Take(standsFor) + ", as " + sink.Got + ", itself: " + ReferenceEquals(sink.Last, standsFor));
		sink.Last = null;
		Marshal.Release(native);

		((ComObject)proxy).FinalRelease();
		Console.WriteLine("references: " + Marshal.Release(unknown));
		GC.KeepAlive(standsFor);
	}
}

// a class that names the interfaces of Counter only: managed code can use it as a sink, native code cannot
[ComExposedClass<CounterClassInformation>]
internal sealed class Odd : ICounter, INamed, ISink, IPlain
{
	public int Next() => 1;
	public int Add(int amount) => amount;
	public int Length() => 3;
	public char Letter(int index) => "odd"[index];
	public int Take(ICounter counter) => 0;
}
