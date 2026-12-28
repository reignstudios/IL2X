using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

// A program that is built as a dynamic library and loaded by its host when the host already runs: Host.c of
// this directory is not linked with the library. It loads it (LoadLibrary on Windows, dlopen on Linux and
// macOS), asks for IL2X_Main, IL2X_Shutdown, il2x_thread_detach and the exported methods below by name, runs
// IL2X_Main on a thread of its own and calls the methods from five threads while Main runs.
//
// The program exports methods, so it is built as a program with threads. What each thread has of its own
// (thread static fields here, and what the runtime keeps for a thread) has to work in a library that came
// into the process after its threads were there: Mine counts in a thread static field, and every thread of
// the host has to see its own count.
//
// The methods are exported with the calling convention of C, so that their names in the library are the
// names given here on every platform.

internal static unsafe class Program
{
	private static readonly object gate = new();
	private static long counted;
	private static long calls;

	[ThreadStatic]
	private static int mine;

	[ThreadStatic]
	private static List<string>? kept;

	private static int Main(string[] arguments)
	{
		Console.WriteLine($"program: started with {arguments.Length} arguments, the second is '{arguments[1]}'");

		var ready = (delegate* unmanaged[Cdecl]<void>)(nint)ulong.Parse(arguments[0], CultureInfo.InvariantCulture);
		ready();

		while (!Environment.HasShutdownStarted) Thread.Sleep(1);

		Console.WriteLine($"program: counted {counted} in {calls} calls");
		return 37;
	}

	[UnmanagedCallersOnly(EntryPoint = "loaded_add", CallConvs = [typeof(CallConvCdecl)])]
	public static int Add(int left, int right) => left + right;

	// adds to a number all threads of the host share
	[UnmanagedCallersOnly(EntryPoint = "loaded_count", CallConvs = [typeof(CallConvCdecl)])]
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

	// counts for the calling thread alone, and keeps objects only that thread refers to
	[UnmanagedCallersOnly(EntryPoint = "loaded_mine", CallConvs = [typeof(CallConvCdecl)])]
	public static int Mine()
	{
		kept ??= new List<string>();
		if (kept.Count == 64) kept.Clear();
		kept.Add(mine.ToString(CultureInfo.InvariantCulture));
		return ++mine;
	}

	// creates objects: strings, a list, a builder
	[UnmanagedCallersOnly(EntryPoint = "loaded_build", CallConvs = [typeof(CallConvCdecl)])]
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
}
