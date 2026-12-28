using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

// A program that is built as a library and whose host calls methods of it by name: the methods marked
// [UnmanagedCallersOnly(EntryPoint = "...")] are functions of those names in the library. No file declares
// them for the host: Host.c of this directory declares each one itself, from the signature of its method. It
// starts the program on a thread of its own, waits until Main says that it runs, calls the functions from its
// first thread and from four more at once, and then asks the program to end. The methods that take and return
// structs by value are in Structs.cs.
//
// The program starts no thread itself. The host's threads are what makes it a program with threads: the
// counter below is only right because 'lock' works, and the methods that create objects run while other
// threads of the host do the same.
//
// How a host knows that Main runs: it passes the address of a function of its own as an argument of the
// program, and Main calls that function. Before that call, and after Main has returned, the host calls
// nothing.

internal static unsafe partial class Program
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

	public struct Pair
	{
		public int First;
		public int Second;
	}

	private static readonly object gate = new();
	private static long counted;
	private static long calls;

	private static int Main(string[] arguments)
	{
		Console.WriteLine("program: started");

		var ready = (delegate* unmanaged[Cdecl]<void>)(nint)ulong.Parse(arguments[0], CultureInfo.InvariantCulture);
		ready();

		while (!Environment.HasShutdownStarted) Thread.Sleep(1);

		Console.WriteLine($"program: counted {counted} in {calls} calls");
		return 31;
	}

	// whole numbers
	[UnmanagedCallersOnly(EntryPoint = "exports_add")]
	public static int Add(int left, int right) => left + right;

	// floating point numbers, and a calling convention that is named
	[UnmanagedCallersOnly(EntryPoint = "exports_scale", CallConvs = [typeof(CallConvCdecl)])]
	public static double Scale(double value, float factor) => value * factor;

	// writes through a pointer into memory of the host; returns the bytes the text has
	[UnmanagedCallersOnly(EntryPoint = "exports_describe")]
	public static int Describe(byte* buffer, int size, long number)
	{
		byte[] text = Encoding.UTF8.GetBytes("number " + number.ToString(CultureInfo.InvariantCulture));
		for (int index = 0; index < text.Length && index < size - 1; ++index) buffer[index] = text[index];
		if (size > 0) buffer[Math.Min(text.Length, size - 1)] = 0;
		return text.Length;
	}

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

	// an enum, and a function of the host the method calls
	[UnmanagedCallersOnly(EntryPoint = "exports_apply")]
	public static int Apply(Operation operation, int left, int right, delegate* unmanaged[Cdecl]<int, int> change)
	{
		int result = operation switch
		{
			Operation.Add => left + right,
			Operation.Multiply => left * right,
			_ => Math.Max(left, right)
		};
		return change != null ? change(result) : result;
	}

	// every other type an exported method can take and return, by value: each returns what it got, changed in
	// a way the host knows, so a value that did not arrive whole or did not come back whole shows there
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

	[UnmanagedCallersOnly(EntryPoint = "exports_long")]
	public static long OfInt64(long value) => value + 1;

	[UnmanagedCallersOnly(EntryPoint = "exports_ulong")]
	public static ulong OfUInt64(ulong value) => value + 1;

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

	// a pointer to a number: adds one to the number and returns the pointer to the number behind it
	[UnmanagedCallersOnly(EntryPoint = "exports_next")]
	public static int* OfPointer(int* value)
	{
		*value += 1;
		return value + 1;
	}

	// a pointer to a struct
	[UnmanagedCallersOnly(EntryPoint = "exports_pair")]
	public static Pair* OfStructPointer(Pair* value)
	{
		value->First += value->Second;
		return value;
	}

	[UnmanagedCallersOnly(EntryPoint = "exports_skip")]
	public static void* OfVoidPointer(void* value) => (byte*)value + 4;

	// has the attribute and no entry point: no function of the library, as in an executable
	[UnmanagedCallersOnly]
	public static int NotExported(int value) => value;
}
