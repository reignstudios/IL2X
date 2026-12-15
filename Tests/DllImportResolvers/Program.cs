using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;

// NativeLibrary.SetDllImportResolver: a callback that finds the library of a P/Invoke method before the
// usual search does. The library names of the P/Invoke methods below are no files; the resolver hands out
// the C library for them, which every system has.
internal static class Program
{
	[DllImport("resolved-by-callback", CallingConvention = CallingConvention.Cdecl)]
	private static extern int abs(int value);

	[DllImport("resolved-by-callback", CallingConvention = CallingConvention.Cdecl)]
	private static extern int toupper(int character);

	[DllImport("left-to-the-search", CallingConvention = CallingConvention.Cdecl, EntryPoint = "abs")]
	private static extern int Missing(int value);

	private static readonly List<string> s_asked = new List<string>();

	private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
	{
		// .NET asks for every P/Invoke method, IL2X once for a library: each question is listed once
		string asked = libraryName + " for " + assembly.GetName().Name + (searchPath == null ? "" : " with a search path");
		if (!s_asked.Contains(asked)) s_asked.Add(asked);
		if (libraryName != "resolved-by-callback") return IntPtr.Zero;
		return NativeLibrary.Load(OperatingSystem.IsWindows() ? "ucrtbase" : "libc");
	}

	private static int Main()
	{
		Assembly assembly = typeof(Program).Assembly;
		NativeLibrary.SetDllImportResolver(assembly, Resolve);

		Console.WriteLine("abs: " + abs(-42));
		Console.WriteLine("toupper: " + (char)toupper('q'));
		Console.WriteLine("abs again: " + abs(-7));

		try
		{
			Console.WriteLine(Missing(-1));
		}
		catch (DllNotFoundException)
		{
			Console.WriteLine("DllNotFoundException");
		}

		foreach (string asked in s_asked) Console.WriteLine("asked: " + asked);

		try
		{
			NativeLibrary.SetDllImportResolver(assembly, Resolve);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}

		try
		{
			NativeLibrary.SetDllImportResolver(assembly, null!);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("ArgumentNullException");
		}
		return 0;
	}
}
