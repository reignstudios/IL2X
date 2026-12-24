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

	/// <summary>Marks a readonly struct, a readonly member of a struct and an 'in' parameter; the compiler reads it.</summary>
	[AttributeUsage(AttributeTargets.All, Inherited = false)]
	public sealed class IsReadOnlyAttribute : Attribute
	{
	}

	/// <summary>Marks a ref struct.</summary>
	[AttributeUsage(AttributeTargets.Struct)]
	public sealed class IsByRefLikeAttribute : Attribute
	{
	}

	/// <summary>Marks a 'ref readonly' parameter.</summary>
	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class RequiresLocationAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Event | AttributeTargets.Interface | AttributeTargets.Module, Inherited = false)]
	public sealed class SkipLocalsInitAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class ModuleInitializerAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue | AttributeTargets.Struct | AttributeTargets.Event)]
	public sealed class TupleElementNamesAttribute : Attribute
	{
		public TupleElementNamesAttribute(string?[] transformNames) { }
	}

	public static class IsVolatile
	{
	}

	public static class IsExternalInit
	{
	}

	/// <summary>What the C# compiler asks before it uses a feature of the language that needs the runtime.</summary>
	public static class RuntimeFeature
	{
		/// <summary>nint/nuint are IntPtr/UIntPtr.</summary>
		public const string NumericIntPtr = nameof(NumericIntPtr);

		public const string ByRefFields = nameof(ByRefFields);

		/// <summary>Static abstract and static virtual members of interfaces; the compiler resolves them per type argument.</summary>
		public const string VirtualStaticsInInterfaces = nameof(VirtualStaticsInInterfaces);

		/// <summary>Interface methods with a body.</summary>
		public const string DefaultImplementationsOfInterfaces = nameof(DefaultImplementationsOfInterfaces);

		public static bool IsDynamicCodeSupported => false;
		public static bool IsDynamicCodeCompiled => false;

		public static bool IsSupported(string feature) => feature == NumericIntPtr || feature == ByRefFields || feature == VirtualStaticsInInterfaces
			|| feature == DefaultImplementationsOfInterfaces;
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

	/// <summary>The value of a decimal constant, which metadata has no form for; only compilers read it.</summary>
	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter, Inherited = false)]
	public sealed class DecimalConstantAttribute : Attribute
	{
		private readonly decimal _value;

		public DecimalConstantAttribute(byte scale, byte sign, uint hi, uint mid, uint low)
		{
			_value = new decimal((int)low, (int)mid, (int)hi, sign != 0, scale);
		}

		public DecimalConstantAttribute(byte scale, byte sign, int hi, int mid, int low)
		{
			_value = new decimal(low, mid, hi, sign != 0, scale);
		}

		public decimal Value => _value;
	}
}
