using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// An enum is not a structure for System.Runtime.InteropServices.Marshal: SizeOf, PtrToStructure, StructureToPtr
// and DestroyStructure refuse an enum type with ArgumentException, whether the type is known where the method
// is called (a type argument, typeof(E), a value that is boxed for the call) or only when the program runs
// (a Type or an object from somewhere else). A structure with a field of an enum type is one like any other.

namespace Model
{
	public enum Level
	{
		Low = 1,
		High = 77,
	}

	public class Outer
	{
		public enum Inner : short
		{
			One = 1,
		}
	}
}

internal enum Small : byte
{
	A = 1,
}

internal enum Wide : long
{
	A = 1,
}

[Flags]
internal enum Bits : uint
{
	None = 0,
	One = 1,
	Two = 2,
}

[StructLayout(LayoutKind.Sequential)]
internal struct Tagged
{
	public Model.Level Level;
	public Bits Bits;
	public int Number;
}

internal static unsafe class Program
{
	// room for the largest structure that is written here
	private static long* s_memory;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Type Hide(Type type) => type;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static object Hide(object value) => value;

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
		Console.WriteLine(name + ": " + result + (s_memory[0] != 0 ? " (memory " + s_memory[0] + ")" : ""));
	}

	private static string SizeOfAny<T>() where T : struct => Marshal.SizeOf<T>().ToString();

	private static string WriteAny<T>(T value) where T : struct
	{
		Marshal.StructureToPtr(value, Memory(), false);
		return "written";
	}

	private static string DestroyAny<T>() where T : struct
	{
		Marshal.DestroyStructure<T>(Memory());
		return "destroyed";
	}

	private static void Sizes()
	{
		Console.WriteLine("-- SizeOf");
		Try("SizeOf<Level>()", () => Marshal.SizeOf<Model.Level>());
		Try("SizeOf<Small>()", () => Marshal.SizeOf<Small>());
		Try("SizeOf<Wide>()", () => Marshal.SizeOf<Wide>());
		Try("SizeOf<Bits>()", () => Marshal.SizeOf<Bits>());
		Try("SizeOf<Inner>()", () => Marshal.SizeOf<Model.Outer.Inner>());
		Try("SizeOf<T>() of Level", () => SizeOfAny<Model.Level>());
		Try("SizeOf<T>() of Tagged", () => SizeOfAny<Tagged>());
		Try("SizeOf<T>() of int", () => SizeOfAny<int>());
		Try("SizeOf(typeof(Level))", () => Marshal.SizeOf(typeof(Model.Level)));
		Try("SizeOf(typeof(Inner))", () => Marshal.SizeOf(typeof(Model.Outer.Inner)));
		Try("SizeOf(typeof(Tagged))", () => Marshal.SizeOf(typeof(Tagged)));
		Try("SizeOf(a type: Level)", () => Marshal.SizeOf(Hide(typeof(Model.Level))));
		Try("SizeOf(a type: Wide)", () => Marshal.SizeOf(Hide(typeof(Wide))));
		Try("SizeOf(a type: Inner)", () => Marshal.SizeOf(Hide(typeof(Model.Outer.Inner))));
		Try("SizeOf(a type: Tagged)", () => Marshal.SizeOf(Hide(typeof(Tagged))));
		Try("SizeOf(a type: int)", () => Marshal.SizeOf(Hide(typeof(int))));
		Try("SizeOf(Level.High)", () => Marshal.SizeOf(Model.Level.High));
		Try("SizeOf(Bits.Two)", () => Marshal.SizeOf(Bits.Two));
		Try("SizeOf((object)Level.High)", () => Marshal.SizeOf((object)Model.Level.High));
		Try("SizeOf((object)Small.A)", () => Marshal.SizeOf((object)Small.A));
		Try("SizeOf(an object: Level)", () => Marshal.SizeOf(Hide(Model.Level.High)));
		Try("SizeOf(an object: Small)", () => Marshal.SizeOf(Hide(Small.A)));
		Try("SizeOf(an object: Tagged)", () => Marshal.SizeOf(Hide(new Tagged())));
		Try("SizeOf(an object: long)", () => Marshal.SizeOf(Hide(5L)));
	}

	private static void Reads()
	{
		Console.WriteLine("-- PtrToStructure");
		Try("PtrToStructure<Level>(memory)", () => Marshal.PtrToStructure<Model.Level>(Memory()));
		Try("PtrToStructure<Level>(0)", () => Marshal.PtrToStructure<Model.Level>(IntPtr.Zero));
		Try("PtrToStructure(memory, typeof(Level))", () => Marshal.PtrToStructure(Memory(), typeof(Model.Level)));
		Try("PtrToStructure(0, typeof(Level))", () => Marshal.PtrToStructure(IntPtr.Zero, typeof(Model.Level)));
		Try("PtrToStructure(memory, a type: Level)", () => Marshal.PtrToStructure(Memory(), Hide(typeof(Model.Level))));
		Try("PtrToStructure(memory, a type: Small)", () => Marshal.PtrToStructure(Memory(), Hide(typeof(Small))));
		Try("PtrToStructure(0, a type: Level)", () => Marshal.PtrToStructure(IntPtr.Zero, Hide(typeof(Model.Level))));
		Try("PtrToStructure(memory, a type: Tagged)", () => ((Tagged)Marshal.PtrToStructure(Memory(), Hide(typeof(Tagged)))!).Number);
		Try("PtrToStructure(memory, a type: int)", () => Marshal.PtrToStructure(Memory(), Hide(typeof(int))));
	}

	private static void Writes()
	{
		Console.WriteLine("-- StructureToPtr");
		Try("StructureToPtr<Level>(memory)", () => { Marshal.StructureToPtr(Model.Level.High, Memory(), false); return "written"; });
		Try("StructureToPtr<Small>(memory)", () => { Marshal.StructureToPtr(Small.A, Memory(), false); return "written"; });
		Try("StructureToPtr<Level>(0)", () => { Marshal.StructureToPtr(Model.Level.High, IntPtr.Zero, false); return "written"; });
		Try("StructureToPtr<T>(memory) of Level", () => WriteAny(Model.Level.High));
		Try("StructureToPtr<T>(memory) of Tagged", () => WriteAny(new Tagged { Level = Model.Level.High }));
		Try("StructureToPtr<T>(memory) of int", () => WriteAny(9));
		Try("StructureToPtr((object)Level, memory)", () => { Marshal.StructureToPtr((object)Model.Level.High, Memory(), false); return "written"; });
		Try("StructureToPtr((object)Level, 0)", () => { Marshal.StructureToPtr((object)Model.Level.High, IntPtr.Zero, false); return "written"; });
		Try("StructureToPtr(an object: Level, memory)", () => { Marshal.StructureToPtr(Hide(Model.Level.High), Memory(), false); return "written"; });
		Try("StructureToPtr(an object: Wide, memory)", () => { Marshal.StructureToPtr(Hide(Wide.A), Memory(), false); return "written"; });
		Try("StructureToPtr(an object: Level, 0)", () => { Marshal.StructureToPtr(Hide(Model.Level.High), IntPtr.Zero, false); return "written"; });
		Try("StructureToPtr(an object: Tagged, memory)", () => { Marshal.StructureToPtr(Hide(new Tagged { Level = Model.Level.Low, Bits = Bits.One }), Memory(), false); return "written"; });
		Try("StructureToPtr(an object: int, memory)", () => { Marshal.StructureToPtr(Hide(12), Memory(), false); return "written"; });
	}

	private static void Releases()
	{
		Console.WriteLine("-- DestroyStructure");
		Try("DestroyStructure<Level>(memory)", () => { Marshal.DestroyStructure<Model.Level>(Memory()); return "destroyed"; });
		Try("DestroyStructure<Level>(0)", () => { Marshal.DestroyStructure<Model.Level>(IntPtr.Zero); return "destroyed"; });
		Try("DestroyStructure<T>(memory) of Small", () => DestroyAny<Small>());
		Try("DestroyStructure<T>(memory) of Tagged", () => DestroyAny<Tagged>());
		Try("DestroyStructure(memory, typeof(Level))", () => { Marshal.DestroyStructure(Memory(), typeof(Model.Level)); return "destroyed"; });
		Try("DestroyStructure(0, typeof(Level))", () => { Marshal.DestroyStructure(IntPtr.Zero, typeof(Model.Level)); return "destroyed"; });
		Try("DestroyStructure(memory, typeof(Tagged))", () => { Marshal.DestroyStructure(Memory(), typeof(Tagged)); return "destroyed"; });
		Try("DestroyStructure(memory, a type: Level)", () => { Marshal.DestroyStructure(Memory(), Hide(typeof(Model.Level))); return "destroyed"; });
		Try("DestroyStructure(0, a type: Level)", () => { Marshal.DestroyStructure(IntPtr.Zero, Hide(typeof(Model.Level))); return "destroyed"; });
		Try("DestroyStructure(memory, a type: Tagged)", () => { Marshal.DestroyStructure(Memory(), Hide(typeof(Tagged))); return "destroyed"; });
	}

	private static int Main()
	{
		s_memory = (long*)Marshal.AllocHGlobal(16);
		Sizes();
		Reads();
		Writes();
		Releases();
		Marshal.FreeHGlobal((IntPtr)s_memory);
		return 0;
	}
}
