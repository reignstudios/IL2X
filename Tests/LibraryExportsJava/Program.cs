using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using IL2X;

// A program that is built as a library of the Java target and whose host, a program of Java, calls methods of
// it by name: the methods marked [UnmanagedCallersOnly(EntryPoint = "...")] are public static methods of
// those names of the class IL2X.Main of the jar. Host.java of this directory starts the program on a thread
// of its own (IL2X.Main.IL2X_Main), waits until Main says that it runs, calls the methods from its first
// thread and from four more at once, and then asks the program to end (IL2X.Main.IL2X_Shutdown).
//
// The program starts no thread itself. The counter below is only right because 'lock' works for the threads
// of the host, and the methods that create objects run while other threads of the host do the same.
//
// How a host knows that Main runs: the program declares a static method of the host as a method of Java
// ([NativeExtern(NativeTarget.Java, "Host.ready")]) and Main calls it. Before that call, and after Main has
// returned, the host calls nothing but IL2X_Shutdown.

namespace Shapes
{
	// a struct of a namespace is the class Shapes.Vec2 to a host, with its fields as public fields
	public struct Vec2
	{
		public float X;
		public float Y;
	}

	// a struct of structs
	public struct Segment
	{
		public Vec2 From;
		public Vec2 To;
	}

	// a field of every kind of whole number; a byte of .NET is a byte of Java in a field
	public struct Packed
	{
		public int A;
		public short B;
		public byte C;
		public sbyte D;
		public long E;
		public bool F;
		public char G;
		public uint H;
	}
}

internal static class Program
{
	public enum Operation
	{
		Add,
		Multiply,
		Largest
	}

	public enum Switch : byte
	{
		Off,
		On = 200
	}

	// a nested struct is the class Program$Pair to a host
	public struct Pair
	{
		public int First;
		public int Second;
	}

	private static readonly object gate = new();
	private static long counted;
	private static long calls;
	private static int noted;
	private static Shapes.Vec2 origin;

	// the method of the host that Main calls when it runs
	[NativeExtern(NativeTarget.Java, "Host.ready")]
	private static extern void Ready();

	private static int Main(string[] arguments)
	{
		Console.WriteLine("program: started with " + arguments.Length + " arguments: " + string.Join(", ", arguments));
		origin.X = 1;
		origin.Y = 2;

		Ready();

		while (!Environment.HasShutdownStarted) Thread.Sleep(1);

		Console.WriteLine($"program: counted {counted} in {calls} calls, noted {noted}, and its origin is {origin.X}, {origin.Y}");
		return 31;
	}

	// whole numbers
	[UnmanagedCallersOnly(EntryPoint = "exports_add")]
	public static int Add(int left, int right) => left + right;

	// floating point numbers, and a calling convention that is named: it means nothing to a host of Java
	[UnmanagedCallersOnly(EntryPoint = "exports_scale", CallConvs = [typeof(CallConvCdecl)])]
	public static double Scale(double value, float factor) => value * factor;

	// returns nothing
	[UnmanagedCallersOnly(EntryPoint = "exports_note")]
	public static void Note(int value) => Interlocked.Add(ref noted, value);

	// creates objects: strings, a list, a builder
	[UnmanagedCallersOnly(EntryPoint = "exports_build")]
	public static int Build(int count)
	{
		var parts = new List<string>();
		for (int index = 0; index < count; ++index) parts.Add((index * 7).ToString(CultureInfo.InvariantCulture));

		var builder = new StringBuilder();
		foreach (string part in parts) builder.Append(part).Append(',');
		string text = builder.ToString();

		int sum = text.Length;
		foreach (char c in text) sum = sum * 31 + c;
		return sum & 0xFFFFF;
	}

	// adds to a number all threads of the host share
	[UnmanagedCallersOnly(EntryPoint = "exports_count")]
	public static long Count(int amount)
	{
		lock (gate)
		{
			long before = counted;
			++calls;
			counted = before + amount;
			return counted;
		}
	}

	// an enum is the whole number it is to a host
	[UnmanagedCallersOnly(EntryPoint = "exports_apply")]
	public static int Apply(Operation operation, int left, int right)
	{
		return operation switch
		{
			Operation.Add => left + right,
			Operation.Multiply => left * right,
			_ => Math.Max(left, right)
		};
	}

	// every other type an exported method can take and return: each returns what it got, changed in a way
	// the host knows
	[UnmanagedCallersOnly(EntryPoint = "exports_sbyte")]
	public static sbyte OfSByte(sbyte value) => (sbyte)(value + 1);

	[UnmanagedCallersOnly(EntryPoint = "exports_byte")]
	public static byte OfByte(byte value) => (byte)(value + 1);

	[UnmanagedCallersOnly(EntryPoint = "exports_short")]
	public static short OfInt16(short value) => (short)(value + 1);

	[UnmanagedCallersOnly(EntryPoint = "exports_ushort")]
	public static ushort OfUInt16(ushort value) => (ushort)(value + 1);

	[UnmanagedCallersOnly(EntryPoint = "exports_uint")]
	public static uint OfUInt32(uint value) => value + 1;

	// unsigned numbers arrive as their bits: half of 4294967294 is 2147483647
	[UnmanagedCallersOnly(EntryPoint = "exports_half")]
	public static uint Half(uint value) => value / 2;

	[UnmanagedCallersOnly(EntryPoint = "exports_long")]
	public static long OfInt64(long value) => value + 1;

	[UnmanagedCallersOnly(EntryPoint = "exports_ulong")]
	public static ulong OfUInt64(ulong value) => value / 2;

	[UnmanagedCallersOnly(EntryPoint = "exports_float")]
	public static float OfSingle(float value) => value * 2;

	[UnmanagedCallersOnly(EntryPoint = "exports_nint")]
	public static nint OfIntPtr(nint value) => value + 1;

	[UnmanagedCallersOnly(EntryPoint = "exports_nuint")]
	public static nuint OfUIntPtr(nuint value) => value + 1;

	[UnmanagedCallersOnly(EntryPoint = "exports_bool")]
	public static bool OfBoolean(bool value) => !value;

	[UnmanagedCallersOnly(EntryPoint = "exports_char")]
	public static char OfChar(char value) => (char)(value + 1);

	[UnmanagedCallersOnly(EntryPoint = "exports_operation")]
	public static Operation OfEnum(Operation value) => value == Operation.Largest ? Operation.Add : value + 1;

	[UnmanagedCallersOnly(EntryPoint = "exports_switch")]
	public static Switch OfSmallEnum(Switch value) => value == Switch.On ? Switch.Off : Switch.On;

	// structs by value: an object of the class of the struct, which the host makes with 'new'
	[UnmanagedCallersOnly(EntryPoint = "exports_flip")]
	public static Shapes.Vec2 Flip(Shapes.Vec2 value) => new Shapes.Vec2 { X = value.Y, Y = value.X };

	// changes its parameter: the value of the host stays what it was
	[UnmanagedCallersOnly(EntryPoint = "exports_grow")]
	public static Shapes.Vec2 Grow(Shapes.Vec2 value, float by)
	{
		value.X += by;
		value.Y += by;
		return value;
	}

	// returns the value of a field of the program: the host gets a value of its own
	[UnmanagedCallersOnly(EntryPoint = "exports_origin")]
	public static Shapes.Vec2 Origin() => origin;

	[UnmanagedCallersOnly(EntryPoint = "exports_length")]
	public static float Length(Shapes.Segment segment)
	{
		float x = segment.To.X - segment.From.X;
		float y = segment.To.Y - segment.From.Y;
		return x * x + y * y;
	}

	[UnmanagedCallersOnly(EntryPoint = "exports_packed")]
	public static Shapes.Packed OfPacked(Shapes.Packed value)
	{
		return new Shapes.Packed
		{
			A = value.A + 1,
			B = (short)(value.B + 2),
			C = (byte)(value.C + 3),
			D = (sbyte)(value.D + 4),
			E = value.E + 5,
			F = !value.F,
			G = (char)(value.G + 6),
			H = value.H / 2
		};
	}

	[UnmanagedCallersOnly(EntryPoint = "exports_swap")]
	public static Pair Swap(Pair value) => new Pair { First = value.Second, Second = value.First };

	// has the attribute and no entry point: no method of IL2X.Main, as in a program that starts itself
	[UnmanagedCallersOnly]
	public static int NotExported(int value) => value;
}
