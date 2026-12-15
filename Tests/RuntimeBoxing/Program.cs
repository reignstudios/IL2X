using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// Objects of value types that only the runtime makes: no code of this program boxes a value of the types
// below. A box of them comes from Array.GetValue, Marshal.PtrToStructure with a Type that is not known
// when the program is compiled, Enum.ToObject / Enum.Parse, and the arguments of MethodInfo.Invoke.

namespace Model
{
	public struct Measure
	{
		public int Value;
		public short Unit;

		public override string ToString() => Value + " of unit " + Unit;
	}

	public enum Grade : byte
	{
		Low = 1,
		High = 200,
	}

	public static class Tools
	{
		public static string Describe(Measure measure, long number, Grade grade) => measure.Value + "/" + measure.Unit + " " + number + " " + (int)grade;
		public static int Sum(Measure measure) => measure.Value + measure.Unit;
	}
}

internal struct Point : IComparable<Point>
{
	public int X;
	public int Y;

	public Point(int x, int y)
	{
		X = x;
		Y = y;
	}

	public int CompareTo(Point other) => X != other.X ? X.CompareTo(other.X) : Y.CompareTo(other.Y);
	public override string ToString() => "(" + X + ", " + Y + ")";
	public override bool Equals(object? obj) => obj is Point other && other.X == X && other.Y == Y;
	public override int GetHashCode() => X * 31 + Y;
}

internal struct Plain
{
	public long Number;
	public byte Small;
}

internal struct Size
{
	public short Width;
	public short Height;

	public override string ToString() => Width + "x" + Height;
}

internal struct Cell
{
	public byte Row;
	public byte Column;

	public override string ToString() => "cell " + Row + ":" + Column;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Reading : IFormattable
{
	public int Channel;
	public double Level;

	public override string ToString() => "channel " + Channel + " at " + Level;
	public string ToString(string? format, IFormatProvider? provider) => "[" + format + "] " + ToString();
}

[StructLayout(LayoutKind.Sequential)]
internal struct Sample
{
	public short Left;
	public short Right;

	public override string ToString() => Left + "|" + Right;
}

internal enum Shade : short
{
	Light = 1,
	Dark = 2,
	Black = -3,
}

[Flags]
internal enum Access : byte
{
	None = 0,
	Read = 1,
	Write = 2,
	Run = 4,
}

internal enum Level : long
{
	Ground = 0,
	Top = 5000000000,
}

internal enum Mode
{
	Off,
	On,
	Auto,
}

internal enum Kind : ushort
{
	First,
	Second,
}

internal static unsafe class Program
{
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Array Hide(Array array) => array;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Type Hide(Type type) => type;

	private static void Show(object? value)
	{
		if (value == null) Console.WriteLine("null");
		else Console.WriteLine(value.GetType().Name + ": " + value.ToString() + " " + value.Equals(value) + " " + (value.GetHashCode() == value.GetHashCode()));
	}

	private static void Elements()
	{
		Console.WriteLine("-- elements of arrays");

		Array points = Hide(new Point[] { new Point(3, 4), new Point(1, 2), new Point(3, 4) });
		object first = points.GetValue(0)!;
		Show(first);
		Console.WriteLine(first.Equals(points.GetValue(2)) + " " + first.Equals(points.GetValue(1)) + " " + (first.GetHashCode() == points.GetValue(2)!.GetHashCode()) + " " + first.GetHashCode());
		Console.WriteLine(((IComparable<Point>)first).CompareTo(new Point(3, 5)) + " " + ((IComparable<Point>)points.GetValue(1)!).CompareTo(new Point(0, 9)));
		Point unboxed = (Point)points.GetValue(1)!;
		Console.WriteLine(unboxed.X + " " + unboxed.Y + " " + (first is Point) + " " + (first is ValueType) + " " + (first is IComparable<Point>) + " " + (first is IComparable));

		Array plain = Hide(new Plain[] { new Plain { Number = 7, Small = 1 }, new Plain { Number = 7, Small = 1 }, new Plain { Number = 8, Small = 1 } });
		object plainValue = plain.GetValue(0)!;
		Show(plainValue);
		Console.WriteLine(plainValue.Equals(plain.GetValue(1)) + " " + plainValue.Equals(plain.GetValue(2)) + " " + ReferenceEquals(plainValue, plain.GetValue(0)) + " " + ((Plain)plain.GetValue(2)!).Number);

		Array shades = Hide(new Shade[] { Shade.Light, Shade.Dark, Shade.Black, (Shade)9 });
		for (int i = 0; i != shades.Length; ++i) Show(shades.GetValue(i));
		object dark = shades.GetValue(1)!;
		Console.WriteLine(((IComparable)dark).CompareTo(shades.GetValue(0)) + " " + ((IComparable)dark).CompareTo(shades.GetValue(1)) + " " + (short)(Shade)shades.GetValue(2)! + " " + (dark is Enum) + " " + dark.Equals(shades.GetValue(0)));

		Array access = Hide(new Access[] { Access.Read | Access.Run, Access.None, Access.Write });
		Show(access.GetValue(0));
		Show(access.GetValue(1));
		Console.WriteLine(((Enum)access.GetValue(0)!).HasFlag((Enum)access.GetValue(0)!) + " " + ((Enum)access.GetValue(0)!).HasFlag((Enum)access.GetValue(2)!));

		Array optional = Hide(new Size?[] { new Size { Width = 5, Height = 6 }, null, new Size { Width = -1, Height = 2 } });
		Show(optional.GetValue(0));
		Show(optional.GetValue(1));
		Show(optional.GetValue(2));
		Console.WriteLine(((Size)optional.GetValue(2)!).Height);

		Array grid = Hide(new Cell[2, 3]);
		((Cell[,])grid)[1, 2] = new Cell { Row = 1, Column = 2 };
		Show(grid.GetValue(1, 2));
		Show(grid.GetValue(0, 0));
		Show(grid.GetValue(new int[] { 1, 2 }));

		Array numbers = Hide(new ushort[] { 1, 65535 });
		Show(numbers.GetValue(1));
		Array signed = Hide(new sbyte[] { -5 });
		Show(signed.GetValue(0));
	}

	private static void Structures()
	{
		Console.WriteLine("-- structures at addresses");

		byte* memory = (byte*)Marshal.AllocHGlobal(64);
		for (int i = 0; i != 64; ++i) memory[i] = 0;

		Reading reading;
		reading.Channel = 12;
		reading.Level = 0.75;
		*(Reading*)memory = reading;
		object boxed = Marshal.PtrToStructure((IntPtr)memory, Hide(typeof(Reading)))!;
		Show(boxed);
		Console.WriteLine(((IFormattable)boxed).ToString("x", null) + " " + ((Reading)boxed).Channel + " " + (boxed is Reading));

		Sample sample;
		sample.Left = -2;
		sample.Right = 300;
		*(Sample*)(memory + 32) = sample;
		Type type = Hide(typeof(Sample));
		object first = Marshal.PtrToStructure((IntPtr)(memory + 32), type)!;
		Show(first);
		((Sample*)(memory + 32))->Left = 40;
		object second = Marshal.PtrToStructure((IntPtr)(memory + 32), type)!;
		Console.WriteLine(first.ToString() + " " + second.ToString() + " " + first.Equals(second) + " " + ((Sample)second).Right);

		*(uint*)(memory + 48) = 4000000000;
		Show(Marshal.PtrToStructure((IntPtr)(memory + 48), Hide(typeof(uint))));
		Console.WriteLine(Marshal.PtrToStructure(IntPtr.Zero, type) == null);

		// an enum is not a structure: its type as the type argument or as typeof(E) is refused
		*(int*)(memory + 56) = 2;
		try
		{
			Console.WriteLine(Marshal.PtrToStructure<Mode>((IntPtr)(memory + 56)) == Mode.Auto);
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("ArgumentException " + e.ParamName);
		}
		try
		{
			Console.WriteLine(Marshal.PtrToStructure((IntPtr)(memory + 56), typeof(Mode)) != null);
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("ArgumentException " + e.ParamName);
		}
		try
		{
			Console.WriteLine(Marshal.PtrToStructure<Shade>(IntPtr.Zero) == Shade.Dark);
		}
		catch (NullReferenceException)
		{
			Console.WriteLine("NullReferenceException");
		}
		Console.WriteLine(Marshal.PtrToStructure(IntPtr.Zero, typeof(Shade)) == null);
		Console.WriteLine(Read<Sample>((IntPtr)(memory + 32)) + ", " + Read<Kind>((IntPtr)(memory + 56)) + ", " + Read<int>((IntPtr)(memory + 56)));

		Marshal.FreeHGlobal((IntPtr)memory);
	}

	// decided for each type the method is used with
	private static string Read<T>(IntPtr at) where T : struct
	{
		try
		{
			return Marshal.PtrToStructure<T>(at).ToString()!;
		}
		catch (ArgumentException e)
		{
			return "ArgumentException " + e.ParamName;
		}
	}

	private static void Enums()
	{
		Console.WriteLine("-- enums of a type given as an object");

		Type level = Hide(typeof(Level));
		Show(Enum.ToObject(level, 5000000000));
		Show(Enum.ToObject(level, 0));
		Show(Enum.ToObject(level, 3));
		object top = Enum.ToObject(level, 5000000000L);
		Console.WriteLine((long)(Level)top + " " + ((IComparable)top).CompareTo(Enum.ToObject(level, 1)) + " " + top.Equals(Enum.ToObject(level, 5000000000UL)));

		Type mode = Hide(typeof(Mode));
		Show(Enum.Parse(mode, "Auto"));
		Show(Enum.Parse(mode, "on", true));
		Show(Enum.Parse(mode, "1"));
		Console.WriteLine((int)(Mode)Enum.Parse(mode, "Auto") + " " + Enum.TryParse(mode, "Off", out object? off) + " " + off + " " + Enum.TryParse(mode, "Missing", out object? missing) + " " + (missing == null));
		try
		{
			Enum.Parse(mode, "Missing");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}
	}

	private static void Arguments()
	{
		Console.WriteLine("-- arguments of invoked methods");

		MethodInfo describe = typeof(Model.Tools).GetMethod("Describe")!;
		Console.WriteLine(describe.Invoke(null, new object?[] { null, 5, null }));
		Console.WriteLine(describe.Invoke(null, new object?[] { null, (byte)9, null }));

		Array measures = Hide(new Model.Measure[] { new Model.Measure { Value = 40, Unit = 2 } });
		Array grades = Hide(new Model.Grade[] { Model.Grade.High });
		Show(measures.GetValue(0));
		Show(grades.GetValue(0));
		Console.WriteLine(describe.Invoke(null, new object?[] { measures.GetValue(0), -1, grades.GetValue(0) }));
		Console.WriteLine(typeof(Model.Tools).GetMethod("Sum")!.Invoke(null, new object?[] { measures.GetValue(0) }));
		Console.WriteLine(typeof(Model.Tools).GetMethod("Sum")!.Invoke(null, new object?[] { null }));
	}

	private static int Main()
	{
		Elements();
		Structures();
		Enums();
		Arguments();
		return 0;
	}
}
