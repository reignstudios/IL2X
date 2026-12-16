using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

// [GeneratedComInterface] and [GeneratedComClass]: the COM code the .NET SDK writes when the program is built.
// Nothing of it is written by hand here. The SDK writes, for each interface, the code that calls a COM object
// and the functions native code calls a managed object through, and for each class the list of its interfaces.
//
// The first parts use the C library of the ComWrappersNative test (ComNative.c): a COM object written in C, and
// functions that use a COM object the way native code does. The last part has interfaces with strings, arrays,
// out parameters and a derived interface; there a managed object is handed out as a COM object and used through
// its pointer, so every call crosses the code of the SDK twice.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET, with ComNative.c built as a DLL.

[GeneratedComInterface]
[Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7001")]
internal partial interface ICounter
{
	int Next();
	int Add(int amount);
}

[GeneratedComInterface]
[Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7002")]
internal partial interface INamed
{
	int Length();
	ushort Letter(int index);
}

[GeneratedComInterface]
[Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7003")]
internal partial interface ISink
{
	int Take(ICounter counter);
}

[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7010")]
internal partial interface IShape
{
	string Name();
	void Rename(string name);

	// returned as it is, not as a failure code
	[PreserveSig]
	int Sides();

	void Size(out int width, out int height);
	void Scale(ref int factor);

	[return: MarshalAs(UnmanagedType.Bool)]
	bool Contains(int x, int y);

	int Sum([MarshalUsing(CountElementName = nameof(count))] int[] values, int count);
	void Fill([Out, MarshalUsing(CountElementName = nameof(count))] int[] values, int count);

	ICounter? Counter(int start);
	int Count(ICounter? counter);
	void Fail(int kind);
}

[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("5D2A4C10-91B7-4E0D-A356-0B1E6F2C7011")]
internal partial interface ISolid : IShape
{
	int Volume();
	string Describe(string prefix);
}

[GeneratedComClass]
internal partial class Counter : ICounter, INamed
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
	public ushort Letter(int index) => name[index];
}

[GeneratedComClass]
internal sealed partial class Sink : ISink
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

[GeneratedComClass]
internal sealed partial class Box : ISolid
{
	private string name = "box";
	private int width = 2, height = 3, depth = 4;

	public string Name() => name;
	public void Rename(string name) => this.name = name;
	public int Sides() => 6;

	public void Size(out int width, out int height)
	{
		width = this.width;
		height = this.height;
	}

	public void Scale(ref int factor)
	{
		width *= factor;
		height *= factor;
		depth *= factor;
		factor = width * height * depth;
	}

	public bool Contains(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;

	public int Sum(int[] values, int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++) sum += values[i];
		return sum + values.Length * 1000;
	}

	public void Fill(int[] values, int count)
	{
		for (int i = 0; i < count; i++) values[i] = (i + 1) * width;
	}

	public ICounter? Counter(int start) => start < 0 ? null : new Counter(name, start);

	public int Count(ICounter? counter) => counter == null ? -1 : counter.Next() + counter.Next();

	public void Fail(int kind)
	{
		switch (kind)
		{
			case 0: return;
			case 1: throw new InvalidOperationException("no");
			case 2: throw new ArgumentNullException("kind");
			case 3: throw new NotImplementedException();
			default: throw new FormatException("kind " + kind);
		}
	}

	public int Volume() => width * height * depth;
	public string Describe(string prefix) => prefix + name + " " + width + "x" + height + "x" + depth;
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

	// asks a COM object for an interface, by the id the SDK wrote for it
	private static int Query(IntPtr unknown, Type type)
	{
		Guid id = StrategyBasedComWrappers.DefaultIUnknownInterfaceDetailsStrategy.GetIUnknownDerivedDetails(type.TypeHandle)!.Iid;
		return com_native_query(unknown, &id);
	}

	private static string Spell(INamed named)
	{
		var letters = new char[named.Length()];
		for (int i = 0; i < letters.Length; i++) letters[i] = (char)named.Letter(i);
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
		NativeHandsOver();
		ManagedToManaged();
		Many();
		Console.WriteLine("-- the end");
	}

	private static void Found()
	{
		Console.WriteLine("-- what the SDK wrote is found");
		IIUnknownInterfaceDetailsStrategy strategy = StrategyBasedComWrappers.DefaultIUnknownInterfaceDetailsStrategy;
		foreach (Type type in new[] { typeof(ICounter), typeof(INamed), typeof(ISink), typeof(IShape), typeof(ISolid) })
		{
			IIUnknownDerivedDetails details = strategy.GetIUnknownDerivedDetails(type.TypeHandle)!;
			Console.WriteLine(type.Name + ": " + details.Iid + ", a table: " + (details.ManagedVirtualMethodTable != null) + ", an interface with the code: " + (details.Implementation != type));
		}

		foreach (Type type in new[] { typeof(Counter), typeof(Sink), typeof(Box) })
		{
			ComWrappers.ComInterfaceEntry* entries = strategy.GetComExposedTypeDetails(type.TypeHandle)!.GetComInterfaceEntries(out int count);
			string ids = "";
			for (int i = 0; i < count; i++) ids += " " + entries[i].IID.ToString().Substring(32);
			Console.WriteLine(type.Name + ": " + count + " interfaces," + ids);
		}

		Console.WriteLine("nothing for: IDisposable " + (strategy.GetIUnknownDerivedDetails(typeof(IDisposable).TypeHandle) == null)
			+ ", string " + (strategy.GetComExposedTypeDetails(typeof(string).TypeHandle) == null)
			+ ", a class as an interface " + (strategy.GetIUnknownDerivedDetails(typeof(Counter).TypeHandle) == null));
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
		Console.WriteLine("QueryInterface ICounter: " + Hex(Query(unknown, typeof(ICounter))) + ", INamed: " + Hex(Query(unknown, typeof(INamed)))
			+ ", ISink: " + Hex(Query(unknown, typeof(ISink))));

		int refused = com_native_drive(unknown, 1, -1, &result);
		Console.WriteLine("Add of a negative number: " + Hex(refused) + ", the number of " + Marshal.GetExceptionForHR(refused)!.GetType().Name);
		Console.WriteLine("references: " + Marshal.Release(unknown));
	}

	private static void ManagedUsesNative()
	{
		Console.WriteLine("-- managed code uses an object of native code");
		IntPtr native = com_native_create(100);
		object proxy = Wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.None);
		Console.WriteLine(proxy.GetType().FullName + ", is ICounter: " + (proxy is ICounter) + ", is INamed: " + (proxy is INamed) + ", is ISink: " + (proxy is ISink) + ", is IShape: " + (proxy is IShape));

		var counter = (ICounter)proxy;
		Console.WriteLine("Next: " + counter.Next() + ", Add 5: " + counter.Add(5) + ", name: " + Spell((INamed)proxy));
		Console.WriteLine(Try("Add of a negative number", () => counter.Add(-1)));
		Console.WriteLine(Try("a letter that is not there", () => ((INamed)proxy).Letter(99)));
		Console.WriteLine(Try("cast to ISink", () => GC.KeepAlive((ISink)proxy)));

		// the marshaller the SDK uses for parameters
		ICounter same = ComInterfaceMarshaller<ICounter>.ConvertToManaged((void*)native)!;
		void* outside = ComInterfaceMarshaller<INamed>.ConvertToUnmanaged((INamed)proxy);
		Console.WriteLine("the same object: " + ReferenceEquals(same, proxy) + ", the pointer of INamed: " + ((IntPtr)outside != native) + ", length " + com_native_spell((IntPtr)outside, null, 0));
		ComInterfaceMarshaller<INamed>.Free(outside);

		Marshal.Release(native);
		GC.KeepAlive(proxy);
	}

	private static void NativeHandsOver()
	{
		Console.WriteLine("-- native code hands its object to a managed object");
		var sink = new Sink();
		IntPtr unknown = Wrappers.GetOrCreateComInterfaceForObject(sink, CreateComInterfaceFlags.None);

		int result = 0;
		Console.WriteLine("taken: " + Hex(com_native_feed(unknown, 40, &result)) + ", " + result + ", as " + sink.Got + ", " + sink.Taken + " time");

		sink.Fails = true;
		result = 0;
		int refused = com_native_feed(unknown, 40, &result);
		Console.WriteLine("refused: " + Hex(refused) + ", the number of " + Marshal.GetExceptionForHR(refused)!.GetType().Name + ", " + result);
		sink.Fails = false;

		// the same object as a COM object: a managed counter goes through the table and comes back as itself
		object proxy = new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.UniqueInstance);
		Console.WriteLine("through the table: " + proxy.GetType().Name + ", " + ((ISink)proxy).Take(new Counter("mine", 1)) + ", as " + sink.Got);
		((ComObject)proxy).FinalRelease();
		Console.WriteLine("references: " + Marshal.Release(unknown));
	}

	private static void ManagedToManaged()
	{
		Console.WriteLine("-- strings, arrays, out parameters and a derived interface");
		var box = new Box();
		IntPtr unknown = Wrappers.GetOrCreateComInterfaceForObject(box, CreateComInterfaceFlags.None);
		Console.WriteLine("QueryInterface IShape: " + Hex(Query(unknown, typeof(IShape))) + ", ISolid: " + Hex(Query(unknown, typeof(ISolid))) + ", ICounter: " + Hex(Query(unknown, typeof(ICounter))));

		// another ComWrappers sees a COM object like any other
		object proxy = new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.UniqueInstance);
		Console.WriteLine(proxy.GetType().Name + ", is IShape: " + (proxy is IShape) + ", is ISolid: " + (proxy is ISolid) + ", is ICounter: " + (proxy is ICounter));

		var shape = (IShape)proxy;
		Console.WriteLine("Name: " + shape.Name() + ", Sides: " + shape.Sides());
		shape.Rename("crate \u00e4\u4e2d");
		string renamed = shape.Name();
		Console.WriteLine("renamed: " + renamed.Substring(0, 5) + ", " + renamed.Length + " letters, the last two: " + (int)renamed[6] + " " + (int)renamed[7]);
		shape.Rename("");
		Console.WriteLine("empty: '" + shape.Name() + "'");
		shape.Rename("crate");

		shape.Size(out int width, out int height);
		Console.WriteLine("Size: " + width + " x " + height + ", Contains (1, 2): " + shape.Contains(1, 2) + ", (2, 2): " + shape.Contains(2, 2));
		int factor = 2;
		shape.Scale(ref factor);
		shape.Size(out width, out height);
		Console.WriteLine("scaled: " + width + " x " + height + ", factor became " + factor);

		Console.WriteLine("Sum: " + shape.Sum(new[] { 1, 2, 3, 4, 5 }, 5) + ", of the first two: " + shape.Sum(new[] { 1, 2, 3, 4, 5 }, 2) + ", of none: " + shape.Sum(new int[0], 0));
		var filled = new int[4];
		shape.Fill(filled, 3);
		Console.WriteLine("Fill: " + string.Join(" ", filled));

		// a COM interface as a result and as a parameter
		ICounter? made = shape.Counter(10);
		Console.WriteLine("Counter: " + made!.GetType().Name + ", Next: " + made.Next() + ", name: " + Spell((INamed)made) + ", none: " + (shape.Counter(-1) == null));
		Console.WriteLine("Count: " + shape.Count(made) + ", of a new one: " + shape.Count(new Counter("c", 5)) + ", of none: " + shape.Count(null) + ", the object: " + ((Counter)made).Value);

		// exceptions become failure codes and exceptions again
		for (int kind = 0; kind < 5; kind++) Console.WriteLine(Try("Fail " + kind, () => shape.Fail(kind)));

		// the derived interface has the methods of its base
		var solid = (ISolid)proxy;
		Console.WriteLine("Volume: " + solid.Volume() + ", Describe: " + solid.Describe("a ") + ", Name through it: " + solid.Name() + ", Sides: " + solid.Sides());
		solid.Rename("chest");
		Console.WriteLine("renamed through it: " + shape.Name() + ", the object: " + box.Name());

		((ComObject)proxy).FinalRelease();
		Console.WriteLine(Try("used afterwards", () => shape.Name()));
		Console.WriteLine("references: " + Marshal.Release(unknown));
	}

	private static void Many()
	{
		Console.WriteLine("-- many objects");
		long total = 0;
		int failures = 0;
		for (int i = 0; i < 400; i++)
		{
			IntPtr native = com_native_create(i);
			object proxy = Wrappers.GetOrCreateObjectForComInstance(native, CreateObjectFlags.UniqueInstance);
			total += ((ICounter)proxy).Next() + ((INamed)proxy).Length();
			((ComObject)proxy).FinalRelease();
			Marshal.Release(native);

			var box = new Box();
			IntPtr unknown = Wrappers.GetOrCreateComInterfaceForObject(box, CreateComInterfaceFlags.None);
			object boxProxy = Wrappers.GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.UniqueInstance);
			var solid = (ISolid)boxProxy;
			solid.Rename("b" + i);
			total += solid.Describe("x").Length + solid.Sum(new[] { i, i }, 2);
			((ComObject)boxProxy).FinalRelease();
			if (Marshal.Release(unknown) != 0) failures++;

			if (i % 100 == 99) GC.Collect();
		}
		Console.WriteLine("total: " + total + ", failures: " + failures);
	}
}
