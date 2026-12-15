using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// The generic members of System.Runtime.InteropServices.Marshal that take a value, SizeOf<T>(T) and
// StructureToPtr<T>(T, IntPtr, bool), work on the type of the object and not on T: with T = System.Enum,
// System.ValueType, an interface or object, the value is a boxed structure of some other type. That type
// is seen where the value is boxed for the call, and looked up when the program runs everywhere else.
// A type that is no structure (a class without a layout) has no size.

internal enum Level
{
	Low = 1,
	High = 77,
}

internal interface IShape
{
	int Sides { get; }
}

[StructLayout(LayoutKind.Sequential)]
internal struct Square : IShape
{
	public long Area;
	public int Side;
	public int Corners;

	public int Sides => 4;
}

// another layout in native memory than in managed memory: the bool is four bytes there
[StructLayout(LayoutKind.Sequential)]
internal struct Flagged : IShape
{
	public byte Tag;
	public bool On;

	public int Sides => 0;
}

internal static unsafe class Program
{
	// room for the largest structure that is written here
	private static long* s_memory;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Type Hide(Type type) => type;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static object Hide(object value) => value;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Enum AsEnum(Enum value) => value;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static ValueType AsValue(ValueType value) => value;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static IShape AsShape(IShape value) => value;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static IComparable AsComparable(IComparable value) => value;

	private static IntPtr Memory() => (IntPtr)s_memory;

	private static void Try(string name, Func<object?> action)
	{
		s_memory[0] = 0;
		s_memory[1] = 0;
		string result;
		try
		{
			object? value = action();
			result = value == null ? "null" : value.ToString()!;
		}
		catch (ArgumentException e)
		{
			result = e.GetType().Name + " [" + e.ParamName + "] " + e.Message;
		}
		catch (Exception e)
		{
			result = e.GetType().Name;
		}
		Console.WriteLine(name + ": " + result + (s_memory[0] != 0 ? " (memory " + s_memory[0] + ", " + s_memory[1] + ")" : ""));
	}

	private static int SizeOfAny<T>(T value) => Marshal.SizeOf<T>(value);

	private static string WriteAny<T>(T value)
	{
		Marshal.StructureToPtr<T>(value, Memory(), false);
		return "written";
	}

	private static void Sizes()
	{
		Console.WriteLine("-- SizeOf<T>(T): the value is boxed for the call");
		Try("SizeOf<Enum>(Level.High)", () => Marshal.SizeOf<Enum>(Level.High));
		Try("SizeOf<ValueType>(Level.High)", () => Marshal.SizeOf<ValueType>(Level.High));
		Try("SizeOf<object>(Level.High)", () => Marshal.SizeOf<object>(Level.High));
		Try("SizeOf<ValueType>(5)", () => Marshal.SizeOf<ValueType>(5));
		Try("SizeOf<ValueType>(5L)", () => Marshal.SizeOf<ValueType>(5L));
		Try("SizeOf<IComparable>(5)", () => Marshal.SizeOf<IComparable>(5));
		Try("SizeOf<object>((short)5)", () => Marshal.SizeOf<object>((short)5));
		Try("SizeOf<ValueType>(Square)", () => Marshal.SizeOf<ValueType>(new Square()));
		Try("SizeOf<IShape>(Square)", () => Marshal.SizeOf<IShape>(new Square()));
		Try("SizeOf<object>(Square)", () => Marshal.SizeOf<object>(new Square()));
		Try("SizeOf<IShape>(Flagged)", () => Marshal.SizeOf<IShape>(new Flagged()));
		Try("SizeOf<object>(Flagged)", () => Marshal.SizeOf<object>(new Flagged()));

		Console.WriteLine("-- SizeOf<T>(T): a value from somewhere else");
		Try("SizeOf<Enum>(an Enum: Level)", () => Marshal.SizeOf<Enum>(AsEnum(Level.High)));
		Try("SizeOf<ValueType>(a ValueType: Level)", () => Marshal.SizeOf<ValueType>(AsValue(Level.Low)));
		Try("SizeOf<ValueType>(a ValueType: int)", () => Marshal.SizeOf<ValueType>(AsValue(5)));
		Try("SizeOf<ValueType>(a ValueType: Square)", () => Marshal.SizeOf<ValueType>(AsValue(new Square())));
		Try("SizeOf<IShape>(an IShape: Square)", () => Marshal.SizeOf<IShape>(AsShape(new Square())));
		Try("SizeOf<IComparable>(an IComparable: long)", () => Marshal.SizeOf<IComparable>(AsComparable(5L)));
		Try("SizeOf<IComparable>(an IComparable: Level)", () => Marshal.SizeOf<IComparable>(AsComparable(Level.High)));
		Try("SizeOf<object>(an object: byte)", () => Marshal.SizeOf<object>(Hide((byte)5)));
		Try("SizeOf<object>(an object: Square)", () => Marshal.SizeOf<object>(Hide(new Square())));
		Try("SizeOf<object>(an object: Level)", () => Marshal.SizeOf<object>(Hide(Level.High)));
		Try("SizeOf<object>(an object: object)", () => Marshal.SizeOf<object>(new object()));
		Try("SizeOf<object>(an object: string)", () => Marshal.SizeOf<object>(Hide("text")));
		Try("SizeOf<Enum>(null)", () => Marshal.SizeOf<Enum>(null!));
		Try("SizeOf<object>(null)", () => Marshal.SizeOf<object>(null!));

		Console.WriteLine("-- SizeOf<T>(T) in generic code");
		Try("SizeOf<T>(T) of Enum: Level", () => SizeOfAny<Enum>(Level.High));
		Try("SizeOf<T>(T) of ValueType: int", () => SizeOfAny<ValueType>(5));
		Try("SizeOf<T>(T) of IShape: Square", () => SizeOfAny<IShape>(new Square()));
		Try("SizeOf<T>(T) of object: Square", () => SizeOfAny<object>(new Square()));
		Try("SizeOf<T>(T) of Square", () => SizeOfAny(new Square()));
		Try("SizeOf<T>(T) of Flagged", () => SizeOfAny(new Flagged()));
		Try("SizeOf<T>(T) of int", () => SizeOfAny(5));
		Try("SizeOf<T>(T) of Level", () => SizeOfAny(Level.High));

		Console.WriteLine("-- SizeOf of a type that is no structure");
		Try("SizeOf(typeof(Enum))", () => Marshal.SizeOf(typeof(Enum)));
		Try("SizeOf(typeof(ValueType))", () => Marshal.SizeOf(typeof(ValueType)));
		Try("SizeOf(typeof(object))", () => Marshal.SizeOf(typeof(object)));
		Try("SizeOf(typeof(IShape))", () => Marshal.SizeOf(typeof(IShape)));
		Try("SizeOf(a type: Enum)", () => Marshal.SizeOf(Hide(typeof(Enum))));
		Try("SizeOf(a type: object)", () => Marshal.SizeOf(Hide(typeof(object))));
		Try("SizeOf(an object: object)", () => Marshal.SizeOf(Hide(new object())));
		Try("SizeOf(an object: string)", () => Marshal.SizeOf(Hide("text")));
	}

	private static void Writes()
	{
		Console.WriteLine("-- StructureToPtr<T>: the value is boxed for the call");
		Try("StructureToPtr<Enum>(Level.High, memory)", () => { Marshal.StructureToPtr<Enum>(Level.High, Memory(), false); return "written"; });
		Try("StructureToPtr<ValueType>(Level.High, memory)", () => { Marshal.StructureToPtr<ValueType>(Level.High, Memory(), false); return "written"; });
		Try("StructureToPtr<object>(Level.High, memory)", () => { Marshal.StructureToPtr<object>(Level.High, Memory(), false); return "written"; });
		Try("StructureToPtr<Enum>(Level.High, 0)", () => { Marshal.StructureToPtr<Enum>(Level.High, IntPtr.Zero, false); return "written"; });
		Try("StructureToPtr<ValueType>(7, memory)", () => { Marshal.StructureToPtr<ValueType>(7, Memory(), false); return "written"; });
		Try("StructureToPtr<IComparable>(123456789012L, memory)", () => { Marshal.StructureToPtr<IComparable>(123456789012L, Memory(), false); return "written"; });
		Try("StructureToPtr<IShape>(Square, memory)", () => { Marshal.StructureToPtr<IShape>(new Square { Side = 3, Area = 9 }, Memory(), false); return "written"; });
		Try("StructureToPtr<object>(Flagged, memory)", () => { Marshal.StructureToPtr<object>(new Flagged { Tag = 2, On = true }, Memory(), false); return "written"; });

		Console.WriteLine("-- StructureToPtr<T>: a value from somewhere else");
		Try("StructureToPtr<Enum>(an Enum: Level, memory)", () => { Marshal.StructureToPtr<Enum>(AsEnum(Level.High), Memory(), false); return "written"; });
		Try("StructureToPtr<Enum>(an Enum: Level, 0)", () => { Marshal.StructureToPtr<Enum>(AsEnum(Level.High), IntPtr.Zero, false); return "written"; });
		Try("StructureToPtr<ValueType>(a ValueType: Level, memory)", () => { Marshal.StructureToPtr<ValueType>(AsValue(Level.High), Memory(), false); return "written"; });
		Try("StructureToPtr<ValueType>(a ValueType: int, memory)", () => { Marshal.StructureToPtr<ValueType>(AsValue(8), Memory(), false); return "written"; });
		Try("StructureToPtr<IShape>(an IShape: Square, memory)", () => { Marshal.StructureToPtr<IShape>(AsShape(new Square { Side = 5, Area = 25 }), Memory(), false); return "written"; });
		Try("StructureToPtr<object>(an object: long, memory)", () => { Marshal.StructureToPtr<object>(Hide(11L), Memory(), false); return "written"; });
		Try("StructureToPtr<ValueType>(null, memory)", () => { Marshal.StructureToPtr<ValueType>(null!, Memory(), false); return "written"; });
		Try("StructureToPtr<object>(null, 0)", () => { Marshal.StructureToPtr<object>(null!, IntPtr.Zero, false); return "written"; });

		Console.WriteLine("-- StructureToPtr<T> in generic code");
		Try("StructureToPtr<T> of Enum: Level", () => WriteAny<Enum>(Level.High));
		Try("StructureToPtr<T> of ValueType: int", () => WriteAny<ValueType>(13));
		Try("StructureToPtr<T> of IShape: Square", () => WriteAny<IShape>(new Square { Side = 6, Area = 36 }));
		Try("StructureToPtr<T> of Square", () => WriteAny(new Square { Side = 7, Area = 49 }));
		Try("StructureToPtr<T> of int", () => WriteAny(14));
	}

	private static int Main()
	{
		s_memory = (long*)Marshal.AllocHGlobal(16);
		Sizes();
		Writes();
		Marshal.FreeHGlobal((IntPtr)s_memory);
		return 0;
	}
}
