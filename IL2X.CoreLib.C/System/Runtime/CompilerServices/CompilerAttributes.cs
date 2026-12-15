namespace System.Runtime.CompilerServices
{
	// Attributes and marker types the C# compiler binds against.

	[AttributeUsage(AttributeTargets.All, Inherited = true)]
	public sealed class CompilerGeneratedAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
	public sealed class ExtensionAttribute : Attribute
	{
	}

	/// <summary>Lets another assembly use the internal members of this one. Only the C# compiler reads it.</summary>
	[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
	public sealed class InternalsVisibleToAttribute : Attribute
	{
		public InternalsVisibleToAttribute(string assemblyName)
		{
			AssemblyName = assemblyName;
		}

		public string AssemblyName { get; }
		public bool AllInternalsVisible { get; set; } = true;
	}

	[AttributeUsage(AttributeTargets.Property, Inherited = true)]
	public sealed class IndexerNameAttribute : Attribute
	{
		public IndexerNameAttribute(string indexerName) { }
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

	[AttributeUsage(AttributeTargets.All, Inherited = false)]
	public sealed class IsReadOnlyAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Struct)]
	public sealed class IsByRefLikeAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Module | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface | AttributeTargets.Constructor | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Event, Inherited = false)]
	public sealed class SkipLocalsInitAttribute : Attribute
	{
	}

	/// <summary>
	/// Marks a static method the C# compiler calls from the initializer of the module (the static constructor of
	/// its &lt;Module&gt; type), which runs before any other code of the assembly. IL2X runs the initializers of
	/// the assemblies with code in the program before Main, an assembly after the ones it refers to.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class ModuleInitializerAttribute : Attribute
	{
	}

	// ---- calling conventions of native code, as types: named with typeof in [UnmanagedCallConv] and ----
	// ---- [UnmanagedCallersOnly] and in the signatures of function pointers. Nothing creates them.    ----

	public class CallConvCdecl
	{
		public CallConvCdecl() { }
	}

	public class CallConvStdcall
	{
		public CallConvStdcall() { }
	}

	public class CallConvThiscall
	{
		public CallConvThiscall() { }
	}

	public class CallConvFastcall
	{
		public CallConvFastcall() { }
	}

	public class CallConvMemberFunction
	{
		public CallConvMemberFunction() { }
	}

	public class CallConvSuppressGCTransition
	{
		public CallConvSuppressGCTransition() { }
	}

	[AttributeUsage(AttributeTargets.Field)]
	public sealed class FixedBufferAttribute : Attribute
	{
		public FixedBufferAttribute(Type elementType, int length) { }
	}

	[AttributeUsage(AttributeTargets.Struct)]
	public sealed class UnsafeValueTypeAttribute : Attribute
	{
	}

	/// <summary>
	/// On a static field of a value type: the field stays at one address, so the address can be handed to
	/// native code. That holds for every static field in IL2X, where static fields are C variables and never
	/// move; the attribute is accepted and changes nothing.
	/// </summary>
	[AttributeUsage(AttributeTargets.Field)]
	public sealed class FixedAddressValueTypeAttribute : Attribute
	{
	}

	/// <summary>Carries the element names of tuples in signatures; only read by compilers.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field
		| AttributeTargets.Event | AttributeTargets.Parameter | AttributeTargets.ReturnValue)]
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

	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor, Inherited = false)]
	public sealed class MethodImplAttribute : Attribute
	{
		public MethodImplAttribute(MethodImplOptions methodImplOptions) { Value = methodImplOptions; }
		public MethodImplAttribute(short value) { Value = (MethodImplOptions)value; }
		public MethodImplAttribute() { }

		public MethodImplOptions Value { get; }
	}

	/// <summary>Runtime capabilities the C# compiler checks before enabling language features.</summary>
	public static class RuntimeFeature
	{
		/// <summary>nint/nuint are IntPtr/UIntPtr.</summary>
		public const string NumericIntPtr = nameof(NumericIntPtr);

		public const string ByRefFields = nameof(ByRefFields);

		/// <summary>Static abstract and static virtual members of interfaces; the compiler resolves them per type argument.</summary>
		public const string VirtualStaticsInInterfaces = nameof(VirtualStaticsInInterfaces);

		/// <summary>Interface methods with a body.</summary>
		public const string DefaultImplementationsOfInterfaces = nameof(DefaultImplementationsOfInterfaces);

		/// <summary>Structs that are arrays of their one field (<see cref="InlineArrayAttribute"/>).</summary>
		public const string InlineArrayTypes = nameof(InlineArrayTypes);

		/// <summary>Function pointers with the calling conventions of native code.</summary>
		public const string UnmanagedSignatureCallingConvention = nameof(UnmanagedSignatureCallingConvention);

		/// <summary>Code cannot be generated while the program runs: everything is compiled ahead of time.</summary>
		public static bool IsDynamicCodeSupported => false;

		public static bool IsDynamicCodeCompiled => false;

		public static bool IsSupported(string feature) => feature == NumericIntPtr || feature == ByRefFields || feature == VirtualStaticsInInterfaces
			|| feature == DefaultImplementationsOfInterfaces || feature == InlineArrayTypes || feature == UnmanagedSignatureCallingConvention;
	}
}
