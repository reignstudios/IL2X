namespace System.Runtime.InteropServices
{
	// The target has no native code. InAttribute and OutAttribute are here because the C# compiler marks
	// 'in' and 'out' parameters with them. The layout of a struct is nothing to the JVM, where a struct is
	// an object with fields: the attributes of it are declared so that a program that names them is
	// compiled, and they change nothing (fields that share memory, [FieldOffset], each have their own).

	public enum LayoutKind
	{
		Sequential = 0,
		Explicit = 2,
		Auto = 3
	}

	public enum CharSet
	{
		None = 1,
		Ansi = 2,
		Unicode = 3,
		Auto = 4
	}

	/// <summary>
	/// Marks a static method the host of a library calls by name (--output-type library): with an EntryPoint
	/// it is a public static method of that name of the class IL2X.Main of the jar. There is no native code,
	/// so the calling convention means nothing here, and in a program that starts itself the attribute changes nothing.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class UnmanagedCallersOnlyAttribute : Attribute
	{
		public UnmanagedCallersOnlyAttribute() { }

		/// <summary>The calling convention as types of System.Runtime.CompilerServices (CallConvCdecl, ...); not looked at.</summary>
		public Type[]? CallConvs;

		/// <summary>The name the method is exported with.</summary>
		public string? EntryPoint;
	}

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
	public sealed class StructLayoutAttribute : Attribute
	{
		public StructLayoutAttribute(LayoutKind layoutKind) { Value = layoutKind; }
		public StructLayoutAttribute(short layoutKind) { Value = (LayoutKind)layoutKind; }

		public LayoutKind Value { get; }
		public int Pack;
		public int Size;
		public CharSet CharSet;
	}

	[AttributeUsage(AttributeTargets.Field, Inherited = false)]
	public sealed class FieldOffsetAttribute : Attribute
	{
		public FieldOffsetAttribute(int offset) { Value = offset; }
		public int Value { get; }
	}

	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class InAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class OutAttribute : Attribute
	{
	}
}
