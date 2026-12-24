namespace System.Runtime.CompilerServices
{
	[AttributeUsage(AttributeTargets.All, Inherited = true)]
	public sealed class CompilerGeneratedAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Property, Inherited = true)]
	public sealed class IndexerNameAttribute : Attribute
	{
		public IndexerNameAttribute(string indexerName) { }
	}

	[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
	public sealed class ExtensionAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
	public sealed class InternalsVisibleToAttribute : Attribute
	{
		public InternalsVisibleToAttribute(string assemblyName) { AssemblyName = assemblyName; }
		public string AssemblyName { get; }
	}

	[Flags]
	public enum MethodImplOptions
	{
		Unmanaged = 0x0004,
		NoInlining = 0x0008,
		ForwardRef = 0x0010,
		Synchronized = 0x0020,
		NoOptimization = 0x0040,
		PreserveSig = 0x0080,
		AggressiveInlining = 0x0100,
		AggressiveOptimization = 0x0200,
		InternalCall = 0x1000
	}

	[AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Method, Inherited = false)]
	public sealed class MethodImplAttribute : Attribute
	{
		public MethodImplAttribute() { }
		public MethodImplAttribute(MethodImplOptions methodImplOptions) { Value = methodImplOptions; }
		public MethodImplAttribute(short value) { Value = (MethodImplOptions)value; }

		public MethodImplOptions Value { get; }
	}
}
