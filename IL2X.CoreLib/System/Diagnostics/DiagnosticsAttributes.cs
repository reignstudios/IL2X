namespace System.Diagnostics
{
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
	public sealed class ConditionalAttribute : Attribute
	{
		public ConditionalAttribute(string conditionString) { ConditionString = conditionString; }
		public string ConditionString { get; }
	}
}

namespace System.Diagnostics.CodeAnalysis
{
	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class NotNullWhenAttribute : Attribute
	{
		public NotNullWhenAttribute(bool returnValue) { ReturnValue = returnValue; }
		public bool ReturnValue { get; }
	}

	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class MaybeNullWhenAttribute : Attribute
	{
		public MaybeNullWhenAttribute(bool returnValue)
		{
			ReturnValue = returnValue;
		}

		public bool ReturnValue { get; }
	}

	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue, Inherited = false)]
	public sealed class NotNullAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue, Inherited = false)]
	public sealed class MaybeNullAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class DoesNotReturnAttribute : Attribute
	{
	}

	/// <summary>
	/// The argument of the parameter should be a constant.
	///
	/// Deviation from .NET: for hardware intrinsics that map to a native function ([NativeExtern]) this is a
	/// requirement, not a hint. The immediate operand of the instruction is part of the generated C code, so an
	/// argument that is not a constant when the IL is compiled is reported as an error (.NET falls back to a
	/// jump table over all possible values).
	/// </summary>
	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class ConstantExpectedAttribute : Attribute
	{
		public object? Min { get; set; }
		public object? Max { get; set; }
	}
}
