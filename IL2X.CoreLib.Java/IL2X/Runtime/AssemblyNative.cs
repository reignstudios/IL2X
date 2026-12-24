using System;
using System.Runtime.CompilerServices;

namespace IL2X.Runtime
{
	/// <summary>
	/// The assemblies the program was compiled from (<see cref="ReflectionTable"/>). A program that calls one
	/// of these methods has the table; assemblies are numbered from 0, the core library first.
	/// Deviation from the other targets: no assembly has manifest resources.
	/// </summary>
	internal static class AssemblyNative
	{
		/// <summary>
		/// The number of assemblies. Every object of an assembly is made behind a call of this, and the
		/// compiler looks for the method: only a program that has it has its assemblies in the jar, and the
		/// assembly of each type in the type table.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Count() => ReflectionTable.Assemblies.Length;

		/// <summary>The assembly with the entry point of the program.</summary>
		internal static int Entry() => ReflectionTable.Entry;

		/// <summary>The assembly that defined a type; the core library for a type the program has no description of.</summary>
		internal static int OfType(int type) => type < 0 ? 0 : TableText.Int(RuntimeType.FromHandle(type).Cell(RuntimeType.AssemblyField));

		internal static string Name(int assembly) => ReflectionTable.Assemblies[assembly][ReflectionTable.AssemblyName];
		internal static string FullName(int assembly) => ReflectionTable.Assemblies[assembly][ReflectionTable.AssemblyFullName];
		internal static string ModuleName(int assembly) => ReflectionTable.Assemblies[assembly][ReflectionTable.AssemblyModule];

		// The types of an assembly. They are only in the tables of the assemblies whose types the program
		// lists (see Assembly.GetTypes); every other assembly has none.
		internal static int TypeCount(int assembly) => ReflectionTable.TypesOf(assembly).Length;

		internal static int TypeAt(int assembly, int index) => ReflectionTable.TypesOf(assembly)[index];
	}
}
