namespace IL2X.Runtime
{
	/// <summary>
	/// The tables of il2x_assembly.h: the assemblies the program was compiled from and their manifest resources.
	/// A program that calls one of these functions gets the tables; assemblies are numbered from 0, the core
	/// library first.
	/// </summary>
	internal static unsafe class AssemblyNative
	{
		[NativeExtern(NativeTarget.C, "il2x_assembly_get_count", Header = "il2x_assembly.h")]
		internal static extern int Count();

		/// <summary>The assembly with the entry point of the program.</summary>
		[NativeExtern(NativeTarget.C, "il2x_assembly_get_entry", Header = "il2x_assembly.h")]
		internal static extern int Entry();

		/// <summary>The assembly that defined a type, given its runtime description (il2x_type).</summary>
		[NativeExtern(NativeTarget.C, "il2x_assembly_of_type", Header = "il2x_assembly.h")]
		internal static extern int OfType(void* type);

		[NativeExtern(NativeTarget.C, "il2x_assembly_name", Header = "il2x_assembly.h")]
		internal static extern byte* Name(int assembly);

		[NativeExtern(NativeTarget.C, "il2x_assembly_full_name", Header = "il2x_assembly.h")]
		internal static extern byte* FullName(int assembly);

		[NativeExtern(NativeTarget.C, "il2x_assembly_module_name", Header = "il2x_assembly.h")]
		internal static extern byte* ModuleName(int assembly);

		// The types of an assembly. They are only in the tables of the assemblies whose types the program
		// lists (see Assembly.GetTypes); every other assembly has none.

		[NativeExtern(NativeTarget.C, "il2x_assembly_type_count", Header = "il2x_assembly.h")]
		internal static extern int TypeCount(int assembly);

		/// <summary>The runtime description (il2x_type) of a type of the assembly.</summary>
		[NativeExtern(NativeTarget.C, "il2x_assembly_type", Header = "il2x_assembly.h")]
		internal static extern void* TypeAt(int assembly, int index);

		// The functions below are the ones that make the compiler keep the manifest resources (see
		// ResourceFunctionPrefix of the C emitter): a program that calls none of them carries no resources.

		[NativeExtern(NativeTarget.C, "il2x_assembly_resource_count", Header = "il2x_assembly.h")]
		internal static extern int ResourceCount(int assembly);

		[NativeExtern(NativeTarget.C, "il2x_assembly_resource_name", Header = "il2x_assembly.h")]
		internal static extern byte* ResourceName(int assembly, int index);

		/// <summary>The bytes of a resource that is part of the executable; null for one that is a file.</summary>
		[NativeExtern(NativeTarget.C, "il2x_assembly_resource_data", Header = "il2x_assembly.h")]
		internal static extern byte* ResourceData(int assembly, int index);

		[NativeExtern(NativeTarget.C, "il2x_assembly_resource_size", Header = "il2x_assembly.h")]
		internal static extern long ResourceSize(int assembly, int index);

		/// <summary>The path of a resource that is a file, relative to the directory of the executable; null otherwise.</summary>
		[NativeExtern(NativeTarget.C, "il2x_assembly_resource_file", Header = "il2x_assembly.h")]
		internal static extern byte* ResourceFile(int assembly, int index);
	}
}
