namespace System.Runtime.InteropServices
{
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

	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class OptionalAttribute : Attribute
	{
	}

	/// <summary>How the arguments of a native function are passed.</summary>
	public enum CallingConvention
	{
		Winapi = 1,
		Cdecl = 2,
		StdCall = 3,
		ThisCall = 4,
		FastCall = 5
	}

	// ---- P/Invoke: the attributes are declarations only. The compiler reads them from the metadata of the ----
	// ---- method, nothing of the core library looks at them at run time.                                    ----

	/// <summary>Marks a static extern method as a function of a native library.</summary>
	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class DllImportAttribute : Attribute
	{
		public DllImportAttribute(string dllName) { Value = dllName; }

		/// <summary>The name of the library.</summary>
		public string Value { get; }

		public string? EntryPoint;
		public CharSet CharSet;
		public bool SetLastError;
		public bool ExactSpelling;
		public CallingConvention CallingConvention;
		public bool BestFitMapping;
		public bool PreserveSig;
		public bool ThrowOnUnmappableChar;
	}

	[Flags]
	public enum DllImportSearchPath
	{
		LegacyBehavior = 0x0,
		AssemblyDirectory = 0x2,
		UseDllDirectoryForDependencies = 0x100,
		ApplicationDirectory = 0x200,
		UserDirectories = 0x400,
		System32 = 0x800,
		SafeDirectories = 0x1000
	}

	[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Method, AllowMultiple = false)]
	public sealed class DefaultDllImportSearchPathsAttribute : Attribute
	{
		public DefaultDllImportSearchPathsAttribute(DllImportSearchPath paths) { Paths = paths; }
		public DllImportSearchPath Paths { get; }
	}

	/// <summary>The calling convention native code uses to call a delegate type.</summary>
	[AttributeUsage(AttributeTargets.Delegate, AllowMultiple = false, Inherited = false)]
	public sealed class UnmanagedFunctionPointerAttribute : Attribute
	{
		public UnmanagedFunctionPointerAttribute() { CallingConvention = CallingConvention.Winapi; }
		public UnmanagedFunctionPointerAttribute(CallingConvention callingConvention) { CallingConvention = callingConvention; }

		public CallingConvention CallingConvention { get; }

		public bool BestFitMapping;
		public bool SetLastError;
		public bool ThrowOnUnmappableChar;
		public CharSet CharSet;
	}

	/// <summary>Marks a static method native code may call directly.</summary>
	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class UnmanagedCallersOnlyAttribute : Attribute
	{
		public UnmanagedCallersOnlyAttribute() { }

		/// <summary>The calling convention as types of System.Runtime.CompilerServices (CallConvCdecl, ...).</summary>
		public Type[]? CallConvs;

		/// <summary>The name the method is exported with.</summary>
		public string? EntryPoint;
	}

	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class UnmanagedCallConvAttribute : Attribute
	{
		public UnmanagedCallConvAttribute() { }
		public Type[]? CallConvs;
	}

	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class SuppressGCTransitionAttribute : Attribute
	{
		public SuppressGCTransitionAttribute() { }
	}

	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class PreserveSigAttribute : Attribute
	{
		public PreserveSigAttribute() { }
	}

	[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Interface | AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
	public sealed class BestFitMappingAttribute : Attribute
	{
		public BestFitMappingAttribute(bool BestFitMapping) { this.BestFitMapping = BestFitMapping; }
		public bool BestFitMapping { get; }
		public bool ThrowOnUnmappableChar;
	}

	// ---- marshalling ----

	/// <summary>The native type a parameter or field is converted to.</summary>
	public enum UnmanagedType
	{
		Bool = 0x2,
		I1 = 0x3,
		U1 = 0x4,
		I2 = 0x5,
		U2 = 0x6,
		I4 = 0x7,
		U4 = 0x8,
		I8 = 0x9,
		U8 = 0xA,
		R4 = 0xB,
		R8 = 0xC,
		Currency = 0xF,
		BStr = 0x13,
		LPStr = 0x14,
		LPWStr = 0x15,
		LPTStr = 0x16,
		ByValTStr = 0x17,
		IUnknown = 0x19,
		IDispatch = 0x1A,
		Struct = 0x1B,
		Interface = 0x1C,
		SafeArray = 0x1D,
		ByValArray = 0x1E,
		SysInt = 0x1F,
		SysUInt = 0x20,
		VBByRefStr = 0x22,
		AnsiBStr = 0x23,
		TBStr = 0x24,
		VariantBool = 0x25,
		FunctionPtr = 0x26,
		AsAny = 0x28,
		LPArray = 0x2A,
		LPStruct = 0x2B,
		CustomMarshaler = 0x2C,
		Error = 0x2D,
		IInspectable = 0x2E,
		HString = 0x2F,
		LPUTF8Str = 0x30
	}

	/// <summary>The type of the elements of a COM SAFEARRAY or of a VARIANT.</summary>
	public enum VarEnum
	{
		VT_EMPTY = 0,
		VT_NULL = 1,
		VT_I2 = 2,
		VT_I4 = 3,
		VT_R4 = 4,
		VT_R8 = 5,
		VT_CY = 6,
		VT_DATE = 7,
		VT_BSTR = 8,
		VT_DISPATCH = 9,
		VT_ERROR = 10,
		VT_BOOL = 11,
		VT_VARIANT = 12,
		VT_UNKNOWN = 13,
		VT_DECIMAL = 14,
		VT_I1 = 16,
		VT_UI1 = 17,
		VT_UI2 = 18,
		VT_UI4 = 19,
		VT_I8 = 20,
		VT_UI8 = 21,
		VT_INT = 22,
		VT_UINT = 23,
		VT_VOID = 24,
		VT_HRESULT = 25,
		VT_PTR = 26,
		VT_SAFEARRAY = 27,
		VT_CARRAY = 28,
		VT_USERDEFINED = 29,
		VT_LPSTR = 30,
		VT_LPWSTR = 31,
		VT_RECORD = 36,
		VT_FILETIME = 64,
		VT_BLOB = 65,
		VT_STREAM = 66,
		VT_STORAGE = 67,
		VT_STREAMED_OBJECT = 68,
		VT_STORED_OBJECT = 69,
		VT_BLOB_OBJECT = 70,
		VT_CF = 71,
		VT_CLSID = 72,
		VT_VECTOR = 0x1000,
		VT_ARRAY = 0x2000,
		VT_BYREF = 0x4000
	}

	/// <summary>How a parameter, field or return value is converted for native code.</summary>
	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, Inherited = false)]
	public sealed class MarshalAsAttribute : Attribute
	{
		public MarshalAsAttribute(UnmanagedType unmanagedType) { Value = unmanagedType; }
		public MarshalAsAttribute(short unmanagedType) { Value = (UnmanagedType)unmanagedType; }

		public UnmanagedType Value { get; }

		public VarEnum SafeArraySubType;
		public Type? SafeArrayUserDefinedSubType;
		public int IidParameterIndex;
		public UnmanagedType ArraySubType;
		public short SizeParamIndex;
		public int SizeConst;
		public string? MarshalType;
		public Type? MarshalTypeRef;
		public string? MarshalCookie;
	}

	// ---- COM ----

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, Inherited = false)]
	public sealed class ComImportAttribute : Attribute
	{
		public ComImportAttribute() { }
	}

	[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Interface | AttributeTargets.Class | AttributeTargets.Enum | AttributeTargets.Struct | AttributeTargets.Delegate, Inherited = false)]
	public sealed class GuidAttribute : Attribute
	{
		public GuidAttribute(string guid) { Value = guid; }
		public string Value { get; }
	}

	public enum ComInterfaceType
	{
		InterfaceIsDual = 0,
		InterfaceIsIUnknown = 1,
		InterfaceIsIDispatch = 2,
		InterfaceIsIInspectable = 3
	}

	[AttributeUsage(AttributeTargets.Interface, Inherited = false)]
	public sealed class InterfaceTypeAttribute : Attribute
	{
		public InterfaceTypeAttribute(ComInterfaceType interfaceType) { Value = interfaceType; }
		public InterfaceTypeAttribute(short interfaceType) { Value = (ComInterfaceType)interfaceType; }
		public ComInterfaceType Value { get; }
	}

	[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Interface | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Delegate | AttributeTargets.Enum | AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, Inherited = false)]
	public sealed class ComVisibleAttribute : Attribute
	{
		public ComVisibleAttribute(bool visibility) { Value = visibility; }
		public bool Value { get; }
	}
}

namespace System.Security
{
	/// <summary>A declaration of the .NET Framework that has no effect; it exists for code that still carries it.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method | AttributeTargets.Interface | AttributeTargets.Delegate, AllowMultiple = true, Inherited = false)]
	public sealed class SuppressUnmanagedCodeSecurityAttribute : Attribute
	{
		public SuppressUnmanagedCodeSecurityAttribute() { }
	}
}
