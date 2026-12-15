using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// System.Runtime.InteropServices.ComWrappers, the class under the COM code the .NET SDK generates: it gives
// native code a COM object for a managed object (a pointer to tables of functions, with reference counting
// and QueryInterface), and gives managed code one object for a COM object of native code.
//
// The test plays both sides itself: it calls its own COM objects through their tables of functions, the
// way native code does.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal interface ICounter
{
	int Next();
	int Add(int amount);
}

internal interface INamed
{
	int NameLength();
}

internal class Counter : ICounter, INamed
{

	private readonly string name;
	private int value;

	public Counter(string name, int start)
	{
		this.name = name;
		value = start;
	}

	public int Next() => ++value;

	public int Add(int amount)
	{
		if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
		lock (this) return value += amount;
	}

	public int NameLength() => name.Length;
	public override string ToString() => "Counter " + name + " at " + value;
}

// counted apart from the other counters, which the collector frees whenever it likes
internal sealed class HeldCounter : Counter
{
	public static int Gone;

	public HeldCounter(int start) : base("held", start) { }

	~HeldCounter()
	{
		Interlocked.Increment(ref Gone);
	}
}

// answers QueryInterface itself for some interfaces
internal sealed class CustomCounter : Counter, ICustomQueryInterface
{
	public static IntPtr Other;
	public static int Asked;

	public CustomCounter() : base("custom", 0) { }

	public CustomQueryInterfaceResult GetInterface(ref Guid iid, out IntPtr ppv)
	{
		Asked++;
		ppv = IntPtr.Zero;
		if (iid == Wrappers.Handled)
		{
			ppv = Other;
			return CustomQueryInterfaceResult.Handled;
		}
		if (iid == Wrappers.Refused || iid == Wrappers.Named) return CustomQueryInterfaceResult.Failed;
		return CustomQueryInterfaceResult.NotHandled;
	}
}

// what managed code gets for a COM object: calls the object through its table of functions
internal sealed unsafe class CounterProxy : ICounter
{
	private readonly IntPtr counter;
	public readonly IntPtr Identity;
	public readonly string Label;

	public CounterProxy(IntPtr identity, string label)
	{
		Identity = identity;
		Label = label;
		Marshal.AddRef(identity);
		if (Marshal.QueryInterface(identity, in Wrappers.CounterId, out counter) != 0) counter = IntPtr.Zero;
	}

	public bool HasCounter => counter != IntPtr.Zero;

	public int Next()
	{
		int result;
		int hr = ((delegate* unmanaged[MemberFunction]<IntPtr, int*, int>)(*(void***)counter)[3])(counter, &result);
		Marshal.ThrowExceptionForHR(hr);
		return result;
	}

	public int Add(int amount)
	{
		int result;
		int hr = ((delegate* unmanaged[MemberFunction]<IntPtr, int, int*, int>)(*(void***)counter)[4])(counter, amount, &result);
		Marshal.ThrowExceptionForHR(hr);
		return result;
	}

	public void Close()
	{
		if (counter != IntPtr.Zero) Marshal.Release(counter);
		Marshal.Release(Identity);
	}
}

internal unsafe class Wrappers : ComWrappers
{
	public static readonly Guid Unknown = new Guid("00000000-0000-0000-C000-000000000046");
	public static readonly Guid CounterId = new Guid("7C1F0B0E-3F0B-4E8B-9D65-1D3A9E3C0A01");
	public static readonly Guid Named = new Guid("7C1F0B0E-3F0B-4E8B-9D65-1D3A9E3C0A02");
	public static readonly Guid Handled = new Guid("7C1F0B0E-3F0B-4E8B-9D65-1D3A9E3C0A03");
	public static readonly Guid Refused = new Guid("7C1F0B0E-3F0B-4E8B-9D65-1D3A9E3C0A04");
	public static readonly Guid Nobody = new Guid("7C1F0B0E-3F0B-4E8B-9D65-1D3A9E3C0A05");

	private static readonly ComInterfaceEntry* entries;
	private static readonly ComInterfaceEntry* entriesWithUnknown;

	public readonly string Name;
	public bool Loud;
	public bool CreateNothing;
	public int Computed;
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

		IntPtr* named = (IntPtr*)NativeMemory.Alloc(4, (nuint)sizeof(IntPtr));
		named[0] = queryInterface;
		named[1] = addRef;
		named[2] = release;
		named[3] = (IntPtr)(delegate* unmanaged[MemberFunction]<ComInterfaceDispatch*, int*, int>)&NamedLength;

		IntPtr* unknown = (IntPtr*)NativeMemory.Alloc(3, (nuint)sizeof(IntPtr));
		unknown[0] = queryInterface;
		unknown[1] = addRef;
		unknown[2] = release;

		entries = (ComInterfaceEntry*)NativeMemory.Alloc(2, (nuint)sizeof(ComInterfaceEntry));
		entries[0].IID = CounterId;
		entries[0].Vtable = (IntPtr)counter;
		entries[1].IID = Named;
		entries[1].Vtable = (IntPtr)named;

		entriesWithUnknown = (ComInterfaceEntry*)NativeMemory.Alloc(2, (nuint)sizeof(ComInterfaceEntry));
		entriesWithUnknown[0].IID = CounterId;
		entriesWithUnknown[0].Vtable = (IntPtr)counter;
		entriesWithUnknown[1].IID = Unknown;
		entriesWithUnknown[1].Vtable = (IntPtr)unknown;
	}

	public Wrappers(string name)
	{
		Name = name;
	}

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
		*result = ComInterfaceDispatch.GetInstance<INamed>(self).NameLength();
		return 0;
	}

	protected override ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags, out int count)
	{
		Computed++;
		if (Loud) Console.WriteLine("    [" + Name + " ComputeVtables for " + obj.GetType().Name + ", " + flags + "]");
		if (obj is Counter)
		{
			count = 2;
			return (flags & CreateComInterfaceFlags.CallerDefinedIUnknown) != 0 ? entriesWithUnknown : entries;
		}

		// an object without interfaces of its own still is a COM object
		count = 0;
		return null;
	}

	protected override object? CreateObject(IntPtr externalComObject, CreateObjectFlags flags)
	{
		Created++;
		if (Loud) Console.WriteLine("    [" + Name + " CreateObject, " + flags + "]");
		return CreateNothing ? null : new CounterProxy(externalComObject, Name + " #" + Created);
	}

	protected override void ReleaseObjects(IEnumerable objects) => throw new NotImplementedException();
}

// takes what the caller hands over, and can say that what it made is not to be remembered
internal sealed class StateWrappers : Wrappers
{
	public bool NonWrapping;

	public StateWrappers() : base("state") { }

	protected override object? CreateObject(IntPtr externalComObject, CreateObjectFlags flags, object? userState, out CreatedWrapperFlags wrapperFlags)
	{
		Console.WriteLine("    [state CreateObject with '" + userState + "']");
		wrapperFlags = NonWrapping ? CreatedWrapperFlags.NonWrapping : CreatedWrapperFlags.None;
		return CreateObject(externalComObject, flags);
	}
}

internal static unsafe class Program
{
	private const int Count = 200;

	private static string Most(int ran, int of) => ran <= of && ran * 10 >= of * 9 ? "most" : ran + " of " + of;

	private static string Hex(int hr) => "0x" + hr.ToString("X8");

	private static void Collect()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
	}

	private static void Report(string what, Action action)
	{
		try
		{
			action();
			Console.WriteLine(what + ": no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine(what + ": " + e.GetType().Name);
		}
	}

	private static void Main()
	{
		ManagedObjects();
		Queries();
		CallerUnknown();
		Lifetime();
		NativeObjects();
		Unwrapping();
		Registering();
		UserState();
		Errors();
		Threads();
	}

	private static void ManagedObjects()
	{
		Console.WriteLine("-- a managed object for native code");
		var wrappers = new Wrappers("first") { Loud = true };
		var counter = new Counter("abc", 10);

		IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
		Console.WriteLine("pointer: " + (unknown != IntPtr.Zero));
		Console.WriteLine("AddRef: " + Marshal.AddRef(unknown) + ", Release: " + Marshal.Release(unknown));

		// the same object again: the same COM object, one reference more
		IntPtr again = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
		Console.WriteLine("same pointer: " + (again == unknown) + ", Release: " + Marshal.Release(again));

		// another ComWrappers has COM objects of its own for the same object
		var second = new Wrappers("second") { Loud = true };
		IntPtr other = second.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
		Console.WriteLine("other ComWrappers, same pointer: " + (other == unknown) + ", Release: " + Marshal.Release(other));

		// an object the ComWrappers has no interfaces for
		IntPtr plain = wrappers.GetOrCreateComInterfaceForObject("text", CreateComInterfaceFlags.None);
		Console.WriteLine("string: " + (plain != IntPtr.Zero) + ", QueryInterface ICounter: " + Hex(Marshal.QueryInterface(plain, in Wrappers.CounterId, out IntPtr none))
			+ ", " + (none == IntPtr.Zero));
		Console.WriteLine("TryGetObject: " + (ComWrappers.TryGetObject(plain, out object? text) ? text : "no") + ", Release: " + Marshal.Release(plain));

		// calls through the tables
		Console.WriteLine("QueryInterface ICounter: " + Hex(Marshal.QueryInterface(unknown, in Wrappers.CounterId, out IntPtr counterPointer)));
		Console.WriteLine("QueryInterface INamed: " + Hex(Marshal.QueryInterface(unknown, in Wrappers.Named, out IntPtr namedPointer)));
		Console.WriteLine("three pointers: " + (counterPointer != unknown && namedPointer != unknown && counterPointer != namedPointer));

		int result;
		int hr = ((delegate* unmanaged[MemberFunction]<IntPtr, int*, int>)(*(void***)counterPointer)[3])(counterPointer, &result);
		Console.WriteLine("Next: " + Hex(hr) + ", " + result);
		hr = ((delegate* unmanaged[MemberFunction]<IntPtr, int, int*, int>)(*(void***)counterPointer)[4])(counterPointer, 30, &result);
		Console.WriteLine("Add: " + Hex(hr) + ", " + result);
		hr = ((delegate* unmanaged[MemberFunction]<IntPtr, int, int*, int>)(*(void***)counterPointer)[4])(counterPointer, -1, &result);
		Console.WriteLine("Add of a negative number: " + Hex(hr));
		hr = ((delegate* unmanaged[MemberFunction]<IntPtr, int*, int>)(*(void***)namedPointer)[3])(namedPointer, &result);
		Console.WriteLine("NameLength: " + Hex(hr) + ", " + result);
		Console.WriteLine(counter);

		// every interface pointer leads back to the object and to the same IUnknown
		Console.WriteLine("TryGetObject: " + (ComWrappers.TryGetObject(unknown, out object? found) && ReferenceEquals(found, counter))
			+ ", " + (ComWrappers.TryGetObject(namedPointer, out found) && ReferenceEquals(found, counter)));
		Console.WriteLine("QueryInterface IUnknown from INamed: " + Hex(Marshal.QueryInterface(namedPointer, in Wrappers.Unknown, out IntPtr identity))
			+ ", same: " + (identity == unknown));
		Console.WriteLine("references: " + Marshal.Release(identity) + ", " + Marshal.Release(namedPointer) + ", " + Marshal.Release(counterPointer)
			+ ", " + Marshal.Release(unknown));
		Console.WriteLine("ComputeVtables ran: " + wrappers.Computed + ", " + second.Computed);
	}

	private static void Queries()
	{
		Console.WriteLine("-- QueryInterface");
		var wrappers = new Wrappers("queries");
		var counter = new Counter("q", 0);
		IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);

		Console.WriteLine("an interface nobody has: " + Hex(Marshal.QueryInterface(unknown, in Wrappers.Nobody, out IntPtr nobody)) + ", " + (nobody == IntPtr.Zero));
		Console.WriteLine("references: " + Marshal.AddRef(unknown) + ", " + Marshal.Release(unknown));

		// an object that answers for itself
		var other = new Counter("other", 100);
		CustomCounter.Other = wrappers.GetOrCreateComInterfaceForObject(other, CreateComInterfaceFlags.None);
		var custom = new CustomCounter();
		IntPtr customUnknown = wrappers.GetOrCreateComInterfaceForObject(custom, CreateComInterfaceFlags.None);

		Console.WriteLine("handled: " + Hex(Marshal.QueryInterface(customUnknown, in Wrappers.Handled, out IntPtr handled)) + ", the other object: "
			+ (handled == CustomCounter.Other));
		Console.WriteLine("references of the other object: " + Marshal.AddRef(CustomCounter.Other) + ", " + Marshal.Release(CustomCounter.Other));
		Console.WriteLine("references of the object: " + Marshal.AddRef(customUnknown) + ", " + Marshal.Release(customUnknown));
		Console.WriteLine("refused: " + Hex(Marshal.QueryInterface(customUnknown, in Wrappers.Refused, out IntPtr refused)) + ", " + (refused == IntPtr.Zero));
		Console.WriteLine("refused though it is in the table: " + Hex(Marshal.QueryInterface(customUnknown, in Wrappers.Named, out IntPtr named)) + ", " + (named == IntPtr.Zero));
		Console.WriteLine("not handled, in the table: " + Hex(Marshal.QueryInterface(customUnknown, in Wrappers.CounterId, out IntPtr counterPointer)));
		Console.WriteLine("not handled, nobody has it: " + Hex(Marshal.QueryInterface(customUnknown, in Wrappers.Nobody, out nobody)));
		Console.WriteLine("IUnknown: " + Hex(Marshal.QueryInterface(customUnknown, in Wrappers.Unknown, out IntPtr identity)) + ", same: " + (identity == customUnknown));
		Console.WriteLine("asked: " + CustomCounter.Asked);
		Console.WriteLine("references: " + Marshal.Release(identity) + ", " + Marshal.Release(counterPointer) + ", " + Marshal.Release(customUnknown));

		Marshal.Release(CustomCounter.Other);
		Marshal.Release(unknown);
	}

	private static void CallerUnknown()
	{
		Console.WriteLine("-- IUnknown of the caller");
		var wrappers = new Wrappers("caller") { Loud = true };
		var counter = new Counter("c", 5);
		IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.CallerDefinedIUnknown);
		Console.WriteLine("pointer: " + (unknown != IntPtr.Zero));
		Console.WriteLine("QueryInterface IUnknown: " + Hex(Marshal.QueryInterface(unknown, in Wrappers.Unknown, out IntPtr identity)) + ", same: " + (identity == unknown));
		Console.WriteLine("QueryInterface ICounter: " + Hex(Marshal.QueryInterface(unknown, in Wrappers.CounterId, out IntPtr counterPointer)));
		Console.WriteLine("QueryInterface INamed: " + Hex(Marshal.QueryInterface(unknown, in Wrappers.Named, out IntPtr named)) + ", " + (named == IntPtr.Zero));
		int result;
		int hr = ((delegate* unmanaged[MemberFunction]<IntPtr, int*, int>)(*(void***)counterPointer)[3])(counterPointer, &result);
		Console.WriteLine("Next: " + Hex(hr) + ", " + result);
		Console.WriteLine("TryGetObject: " + (ComWrappers.TryGetObject(counterPointer, out object? found) && ReferenceEquals(found, counter)));
		Console.WriteLine("references: " + Marshal.Release(counterPointer) + ", " + Marshal.Release(identity) + ", " + Marshal.Release(unknown));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeHeld(Wrappers wrappers, IntPtr[] pointers, WeakReference[] weak)
	{
		for (int i = 0; i < Count; i++)
		{
			var counter = new HeldCounter(i);
			pointers[i] = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
			weak[i] = new WeakReference(counter);
		}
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

	private static void Lifetime()
	{
		Console.WriteLine("-- how long the objects live");
		var wrappers = new Wrappers("lifetime");
		var pointers = new IntPtr[Count];
		var weak = new WeakReference[Count];

		// native code holds a reference: the object stays, though nothing managed refers to it
		MakeHeld(wrappers, pointers, weak);
		Collect();
		Collect();
		Console.WriteLine("held by native code: " + Alive(weak) + " alive, " + HeldCounter.Gone + " finalized");

		long sum = 0;
		foreach (IntPtr pointer in pointers)
		{
			Marshal.QueryInterface(pointer, in Wrappers.CounterId, out IntPtr counterPointer);
			int result;
			((delegate* unmanaged[MemberFunction]<IntPtr, int*, int>)(*(void***)counterPointer)[3])(counterPointer, &result);
			sum += result;
			Marshal.Release(counterPointer);
		}
		Console.WriteLine("sum: " + sum);

		// the last reference is given back: the objects can go
		int last = 0;
		foreach (IntPtr pointer in pointers) last += Marshal.Release(pointer);
		Array.Clear(pointers, 0, pointers.Length);
		Collect();
		Collect();
		Console.WriteLine("released: references " + last + ", finalized " + Most(HeldCounter.Gone, Count));
		GC.KeepAlive(wrappers);
	}

	private static void NativeObjects()
	{
		Console.WriteLine("-- a COM object for managed code");

		// the COM object is one of another ComWrappers, so that this one knows nothing about it
		var makers = new Wrappers("makers");
		var counter = new Counter("native", 1000);
		IntPtr unknown = makers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
		Marshal.QueryInterface(unknown, in Wrappers.CounterId, out IntPtr counterPointer);

		var wrappers = new Wrappers("users") { Loud = true };
		object first = wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None);
		var proxy = (CounterProxy)first;
		Console.WriteLine("proxy: " + proxy.Label + ", is given IUnknown: " + (proxy.Identity == unknown));
		Console.WriteLine("Next: " + proxy.Next() + ", Add: " + proxy.Add(5));
		Report("Add of a negative number", () => proxy.Add(-5));
		Console.WriteLine(counter);

		// the same COM object again, also by another of its interface pointers: the same managed object
		object again = wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None);
		object byInterface = wrappers.GetOrCreateObjectForComInstance(counterPointer, CreateObjectFlags.None);
		Console.WriteLine("same object: " + ReferenceEquals(first, again) + ", " + ReferenceEquals(first, byInterface) + ", created: " + wrappers.Created);

		// asked for an object of its own
		var unique = (CounterProxy)wrappers.GetOrCreateObjectForComInstance(counterPointer, CreateObjectFlags.UniqueInstance);
		Console.WriteLine("unique: " + unique.Label + ", another object: " + !ReferenceEquals(unique, first) + ", is given IUnknown: " + (unique.Identity == unknown));
		object afterUnique = wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None);
		Console.WriteLine("still the first: " + ReferenceEquals(first, afterUnique));

		// back from the managed object to the COM object
		Console.WriteLine("TryGetComInstance: " + ComWrappers.TryGetComInstance(first, out IntPtr back) + ", same: " + (back == unknown));
		Marshal.Release(back);
		Console.WriteLine("TryGetComInstance of the unique one: " + ComWrappers.TryGetComInstance(unique, out back) + ", same: " + (back == unknown));
		if (back != IntPtr.Zero) Marshal.Release(back);
		Console.WriteLine("TryGetComInstance of another object: " + ComWrappers.TryGetComInstance(counter, out back) + ", " + (back == IntPtr.Zero));
		Console.WriteLine("TryGetObject of a proxy's pointer: " + (ComWrappers.TryGetObject(unknown, out object? managed) && ReferenceEquals(managed, counter)));

		// another ComWrappers has objects of its own for the same COM object
		var others = new Wrappers("others") { Loud = true };
		var otherProxy = (CounterProxy)others.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None);
		Console.WriteLine("other ComWrappers: " + otherProxy.Label + ", another object: " + !ReferenceEquals(otherProxy, first));

		proxy.Close();
		unique.Close();
		otherProxy.Close();
		Console.WriteLine("references: " + Marshal.Release(counterPointer) + ", " + Marshal.Release(unknown));
		GC.KeepAlive(wrappers);
		GC.KeepAlive(others);
	}

	private static void Unwrapping()
	{
		Console.WriteLine("-- a COM object that is a managed object");
		var wrappers = new Wrappers("unwrap") { Loud = true };
		var counter = new Counter("u", 1);
		IntPtr unknown = wrappers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);
		Marshal.QueryInterface(unknown, in Wrappers.CounterId, out IntPtr counterPointer);

		object unwrapped = wrappers.GetOrCreateObjectForComInstance(counterPointer, CreateObjectFlags.Unwrap);
		Console.WriteLine("unwrapped: " + ReferenceEquals(unwrapped, counter));
		Console.WriteLine("references: " + Marshal.AddRef(unknown) + ", " + Marshal.Release(unknown));

		// only the ComWrappers that made the COM object unwraps it
		var others = new Wrappers("unwrap others") { Loud = true };
		object proxy = others.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.Unwrap);
		Console.WriteLine("by another ComWrappers: " + proxy.GetType().Name);

		// and only when asked
		object wrapped = wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None);
		Console.WriteLine("without the flag: " + wrapped.GetType().Name);

		((CounterProxy)proxy).Close();
		((CounterProxy)wrapped).Close();
		Console.WriteLine("references: " + Marshal.Release(counterPointer) + ", " + Marshal.Release(unknown));
		GC.KeepAlive(others);
	}

	private static void Registering()
	{
		Console.WriteLine("-- a managed object the caller made");
		var makers = new Wrappers("makers");
		var counter = new Counter("r", 1);
		IntPtr unknown = makers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);

		var wrappers = new Wrappers("register") { Loud = true };
		var mine = new object();
		object registered = wrappers.GetOrRegisterObjectForComInstance(unknown, CreateObjectFlags.None, mine);
		Console.WriteLine("registered: " + ReferenceEquals(registered, mine));
		Console.WriteLine("found again: " + ReferenceEquals(wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None), mine));
		Console.WriteLine("the first one stays: " + ReferenceEquals(wrappers.GetOrRegisterObjectForComInstance(unknown, CreateObjectFlags.None, new object()), mine));
		Console.WriteLine("TryGetComInstance: " + ComWrappers.TryGetComInstance(mine, out IntPtr back) + ", same: " + (back == unknown));
		Marshal.Release(back);
		Console.WriteLine("created: " + wrappers.Created + ", references: " + Marshal.Release(unknown));
		GC.KeepAlive(mine);
	}

	private static void UserState()
	{
		Console.WriteLine("-- something of the caller for CreateObject");
		var makers = new Wrappers("makers");
		var counter = new Counter("s", 1);
		IntPtr unknown = makers.GetOrCreateComInterfaceForObject(counter, CreateComInterfaceFlags.None);

		// a ComWrappers that has nothing for it
		var plain = new Wrappers("plain") { Loud = true };
		Report("a ComWrappers without it", () => plain.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None, "ignored"));
		Report("a ComWrappers without it, with nothing", () => plain.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None, null));
		Console.WriteLine("created: " + plain.Created);

		var wrappers = new StateWrappers { Loud = true };
		var first = (CounterProxy)wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None, "one");
		var second = (CounterProxy)wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None, "two");
		Console.WriteLine("same object: " + ReferenceEquals(first, second));
		var third = (CounterProxy)wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None);
		Console.WriteLine("without it, same object: " + ReferenceEquals(first, third));
		first.Close();

		// an object that is not remembered
		var forgetful = new StateWrappers { NonWrapping = true };
		var fourth = (CounterProxy)forgetful.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None, "four");
		var fifth = (CounterProxy)forgetful.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None, null);
		Console.WriteLine("not remembered: " + !ReferenceEquals(fourth, fifth) + ", TryGetComInstance: " + ComWrappers.TryGetComInstance(fourth, out IntPtr back));
		if (back != IntPtr.Zero) Marshal.Release(back);
		fourth.Close();
		fifth.Close();
		Console.WriteLine("references: " + Marshal.Release(unknown));
		GC.KeepAlive(plain);
		GC.KeepAlive(wrappers);
	}

	private static void Errors()
	{
		Console.WriteLine("-- errors");
		var makers = new Wrappers("makers");
		IntPtr unknown = makers.GetOrCreateComInterfaceForObject(new Counter("e", 1), CreateComInterfaceFlags.None);
		var wrappers = new Wrappers("errors");

		Report("no object", () => wrappers.GetOrCreateComInterfaceForObject(null!, CreateComInterfaceFlags.None));
		Report("no pointer", () => wrappers.GetOrCreateObjectForComInstance(IntPtr.Zero, CreateObjectFlags.None));
		Report("no wrapper", () => wrappers.GetOrRegisterObjectForComInstance(unknown, CreateObjectFlags.None, null!));
		wrappers.CreateNothing = true;
		Report("CreateObject makes nothing", () => wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None));
		wrappers.CreateNothing = false;

		// kept: an object nothing refers to may be gone, and its COM object forgotten, at any time
		object? made = null;
		Report("CreateObject makes something", () => made = wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None));
		Console.WriteLine("TryGetObject: " + ComWrappers.TryGetObject(IntPtr.Zero, out object? nothing) + ", " + (nothing == null));
		Console.WriteLine("TryGetComInstance: " + ComWrappers.TryGetComInstance(null!, out IntPtr none) + ", " + (none == IntPtr.Zero));

		// a COM object that is not made by a ComWrappers: its functions are not the ones of GetIUnknownImpl
		IntPtr* table = stackalloc IntPtr[3];
		table[0] = (IntPtr)(delegate* unmanaged[MemberFunction]<IntPtr, Guid*, IntPtr*, int>)&ForeignQueryInterface;
		table[1] = (IntPtr)(delegate* unmanaged[MemberFunction]<IntPtr, uint>)&ForeignCount;
		table[2] = (IntPtr)(delegate* unmanaged[MemberFunction]<IntPtr, uint>)&ForeignCount;
		IntPtr* foreign = stackalloc IntPtr[1];
		foreign[0] = (IntPtr)table;
		Console.WriteLine("TryGetObject of a foreign object: " + ComWrappers.TryGetObject((IntPtr)foreign, out nothing));
		var foreignProxy = (CounterProxy)wrappers.GetOrCreateObjectForComInstance((IntPtr)foreign, CreateObjectFlags.Unwrap);
		Console.WriteLine("foreign object: has ICounter " + foreignProxy.HasCounter + ", was asked " + (foreignQueries > 0));
		GC.KeepAlive(foreignProxy);

		Console.WriteLine("found again: " + ReferenceEquals(wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None), made));
		((CounterProxy)made!).Close();
		Console.WriteLine("references: " + Marshal.Release(unknown));
	}

	private static int foreignQueries;

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	private static int ForeignQueryInterface(IntPtr self, Guid* iid, IntPtr* result)
	{
		foreignQueries++;
		if (*iid == Wrappers.Unknown)
		{
			*result = self;
			return 0;
		}
		*result = IntPtr.Zero;
		return unchecked((int)0x80004002);
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
	private static uint ForeignCount(IntPtr self) => 1;

	private static void Threads()
	{
		Console.WriteLine("-- several threads");
		const int ThreadCount = 4;
		const int Rounds = 2000;
		var makers = new Wrappers("makers");
		var users = new Wrappers("users");
		var shared = new Counter("shared", 0);
		IntPtr unknown = makers.GetOrCreateComInterfaceForObject(shared, CreateComInterfaceFlags.None);
		object sharedProxy = users.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None);

		int failures = 0;
		var threads = new Thread[ThreadCount];
		for (int t = 0; t < ThreadCount; t++)
		{
			threads[t] = new Thread(() =>
			{
				for (int i = 0; i < Rounds; i++)
				{
					// the shared object: one COM object and one proxy for everybody
					IntPtr mine = makers.GetOrCreateComInterfaceForObject(shared, CreateComInterfaceFlags.None);
					if (mine != unknown) Interlocked.Increment(ref failures);
					if (Marshal.QueryInterface(mine, in Wrappers.CounterId, out IntPtr counterPointer) != 0) Interlocked.Increment(ref failures);
					int result;
					((delegate* unmanaged[MemberFunction]<IntPtr, int, int*, int>)(*(void***)counterPointer)[4])(counterPointer, 1, &result);
					if (!ReferenceEquals(users.GetOrCreateObjectForComInstance(counterPointer, CreateObjectFlags.None), sharedProxy)) Interlocked.Increment(ref failures);
					Marshal.Release(counterPointer);
					Marshal.Release(mine);

					// an object of its own, given to native code and taken back
					if ((i & 15) == 0)
					{
						var own = new Counter("own", i);
						IntPtr ownPointer = makers.GetOrCreateComInterfaceForObject(own, CreateComInterfaceFlags.None);
						var proxy = (CounterProxy)users.GetOrCreateObjectForComInstance(ownPointer, CreateObjectFlags.UniqueInstance);
						if (proxy.Next() != i + 1) Interlocked.Increment(ref failures);
						proxy.Close();
						if (Marshal.Release(ownPointer) != 0) Interlocked.Increment(ref failures);
					}
				}
			});
		}
		foreach (var thread in threads) thread.Start();
		foreach (var thread in threads) thread.Join();

		Console.WriteLine("failures: " + failures);
		Console.WriteLine(shared);
		((CounterProxy)sharedProxy).Close();
		Console.WriteLine("references: " + Marshal.Release(unknown));
		GC.KeepAlive(users);
	}
}
