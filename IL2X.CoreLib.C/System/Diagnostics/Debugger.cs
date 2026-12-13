namespace System.Diagnostics
{
	/// <summary>
	/// Communication with a managed debugger. There is none: the generated C is debugged with the debugger of
	/// the C compiler, which this class knows nothing about.
	/// </summary>
	public static class Debugger
	{
		/// <summary>The category of messages without one.</summary>
		public static readonly string? DefaultCategory;

		/// <summary>Whether a managed debugger is attached: never.</summary>
		public static bool IsAttached => false;

		/// <summary>
		/// Does nothing. Deviation from .NET: there the call stops in an attached debugger, or asks the system
		/// to start one.
		/// </summary>
		public static void Break() { }

		/// <summary>Starts a debugger and attaches it: not possible, so the result is always false.</summary>
		public static bool Launch() => false;

		/// <summary>Whether a debugger logs messages: never.</summary>
		public static bool IsLogging() => false;

		/// <summary>Sends a message to the debugger: does nothing.</summary>
		public static void Log(int level, string? category, string? message) { }

		public static void NotifyOfCrossThreadDependency() { }
	}

	// ---- attributes for debuggers: declarations only, nothing reads them ----

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method | AttributeTargets.Constructor, Inherited = false)]
	public sealed class DebuggerStepThroughAttribute : Attribute
	{
		public DebuggerStepThroughAttribute() { }
	}

	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method | AttributeTargets.Constructor, Inherited = false)]
	public sealed class DebuggerHiddenAttribute : Attribute
	{
		public DebuggerHiddenAttribute() { }
	}

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Constructor, Inherited = false)]
	public sealed class DebuggerNonUserCodeAttribute : Attribute
	{
		public DebuggerNonUserCodeAttribute() { }
	}

	[AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Method, Inherited = false)]
	public sealed class DebuggerStepperBoundaryAttribute : Attribute
	{
		public DebuggerStepperBoundaryAttribute() { }
	}

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Struct, Inherited = false)]
	public sealed class StackTraceHiddenAttribute : Attribute
	{
		public StackTraceHiddenAttribute() { }
	}

	public enum DebuggerBrowsableState
	{
		Never = 0,
		Collapsed = 2,
		RootHidden = 3
	}

	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
	public sealed class DebuggerBrowsableAttribute : Attribute
	{
		public DebuggerBrowsableAttribute(DebuggerBrowsableState state) { State = state; }
		public DebuggerBrowsableState State { get; }
	}

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Delegate | AttributeTargets.Enum | AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Assembly, AllowMultiple = true)]
	public sealed class DebuggerDisplayAttribute : Attribute
	{
		public DebuggerDisplayAttribute(string? value) { Value = value ?? ""; }

		public string Value { get; }
		public string? Name { get; set; }
		public string? Type { get; set; }
		public Type? Target { get; set; }
		public string? TargetTypeName { get; set; }
	}

	[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class | AttributeTargets.Assembly, AllowMultiple = true)]
	public sealed class DebuggerTypeProxyAttribute : Attribute
	{
		public DebuggerTypeProxyAttribute(Type type) { ProxyTypeName = ""; }
		public DebuggerTypeProxyAttribute(string typeName) { ProxyTypeName = typeName; }

		/// <summary>Deviation from .NET: empty when the attribute was given a type, whose name is not known at run time.</summary>
		public string ProxyTypeName { get; }
		public Type? Target { get; set; }
		public string? TargetTypeName { get; set; }
	}
}

namespace System.Diagnostics.CodeAnalysis
{
	/// <summary>The method does not return when the parameter has the given value.</summary>
	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class DoesNotReturnIfAttribute : Attribute
	{
		public DoesNotReturnIfAttribute(bool parameterValue) { ParameterValue = parameterValue; }
		public bool ParameterValue { get; }
	}
}
