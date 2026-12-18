// Attributes that tell compilers and analyzers about code. None of them changes what a program does; they
// exist so that code that is annotated with them (and code that source generators write) compiles.

namespace System.Diagnostics.CodeAnalysis
{
	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, Inherited = false, AllowMultiple = true)]
	public sealed class MemberNotNullAttribute : Attribute
	{
		public MemberNotNullAttribute(string member) { Members = new[] { member }; }
		public MemberNotNullAttribute(params string[] members) { Members = members; }
		public string[] Members { get; }
	}

	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, Inherited = false, AllowMultiple = true)]
	public sealed class MemberNotNullWhenAttribute : Attribute
	{
		public MemberNotNullWhenAttribute(bool returnValue, string member) { ReturnValue = returnValue; Members = new[] { member }; }
		public MemberNotNullWhenAttribute(bool returnValue, params string[] members) { ReturnValue = returnValue; Members = members; }
		public bool ReturnValue { get; }
		public string[] Members { get; }
	}

	[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue, AllowMultiple = true, Inherited = false)]
	public sealed class NotNullIfNotNullAttribute : Attribute
	{
		public NotNullIfNotNullAttribute(string parameterName) { ParameterName = parameterName; }
		public string ParameterName { get; }
	}

	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property, Inherited = false)]
	public sealed class AllowNullAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property, Inherited = false)]
	public sealed class DisallowNullAttribute : Attribute
	{
	}

	/// <summary>The constructor sets every required member of its type.</summary>
	[AttributeUsage(AttributeTargets.Constructor, AllowMultiple = false, Inherited = false)]
	public sealed class SetsRequiredMembersAttribute : Attribute
	{
	}

	/// <summary>What kind of text a string is ("Regex", "Route", "Json", ...), for editors.</summary>
	[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
	public sealed class StringSyntaxAttribute : Attribute
	{
		public const string CompositeFormat = "CompositeFormat";
		public const string DateOnlyFormat = "DateOnlyFormat";
		public const string DateTimeFormat = "DateTimeFormat";
		public const string EnumFormat = "EnumFormat";
		public const string GuidFormat = "GuidFormat";
		public const string Json = "Json";
		public const string NumericFormat = "NumericFormat";
		public const string Regex = "Regex";
		public const string TimeOnlyFormat = "TimeOnlyFormat";
		public const string TimeSpanFormat = "TimeSpanFormat";
		public const string Uri = "Uri";
		public const string Xml = "Xml";

		public StringSyntaxAttribute(string syntax)
		{
			Syntax = syntax;
			Arguments = new object?[0];
		}

		public StringSyntaxAttribute(string syntax, params object?[] arguments)
		{
			Syntax = syntax;
			Arguments = arguments;
		}

		public string Syntax { get; }
		public object?[] Arguments { get; }
	}

	/// <summary>The members of a type code reaches through reflection. IL2X keeps no such members; the attribute has no effect.</summary>
	[Flags]
	public enum DynamicallyAccessedMemberTypes
	{
		None = 0,
		PublicParameterlessConstructor = 0x0001,
		PublicConstructors = 0x0002 | PublicParameterlessConstructor,
		NonPublicConstructors = 0x0004,
		PublicMethods = 0x0008,
		NonPublicMethods = 0x0010,
		PublicFields = 0x0020,
		NonPublicFields = 0x0040,
		PublicNestedTypes = 0x0080,
		NonPublicNestedTypes = 0x0100,
		PublicProperties = 0x0200,
		NonPublicProperties = 0x0400,
		PublicEvents = 0x0800,
		NonPublicEvents = 0x1000,
		Interfaces = 0x2000,
		All = ~None
	}

	[AttributeUsage(AttributeTargets.Field | AttributeTargets.ReturnValue | AttributeTargets.GenericParameter | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.Method
		| AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct, Inherited = false)]
	public sealed class DynamicallyAccessedMembersAttribute : Attribute
	{
		public DynamicallyAccessedMembersAttribute(DynamicallyAccessedMemberTypes memberTypes) { MemberTypes = memberTypes; }
		public DynamicallyAccessedMemberTypes MemberTypes { get; }
	}

	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Class, Inherited = false)]
	public sealed class RequiresUnreferencedCodeAttribute : Attribute
	{
		public RequiresUnreferencedCodeAttribute(string message) { Message = message; }
		public string Message { get; }
		public string? Url { get; set; }
	}

	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Class, Inherited = false)]
	public sealed class RequiresDynamicCodeAttribute : Attribute
	{
		public RequiresDynamicCodeAttribute(string message) { Message = message; }
		public string Message { get; }
		public string? Url { get; set; }
	}

	[AttributeUsage(AttributeTargets.All, Inherited = false, AllowMultiple = true)]
	public sealed class UnconditionalSuppressMessageAttribute : Attribute
	{
		public UnconditionalSuppressMessageAttribute(string category, string checkId)
		{
			Category = category;
			CheckId = checkId;
		}

		public string Category { get; }
		public string CheckId { get; }
		public string? Scope { get; set; }
		public string? Target { get; set; }
		public string? MessageId { get; set; }
		public string? Justification { get; set; }
	}

	[AttributeUsage(AttributeTargets.All, Inherited = false, AllowMultiple = true)]
	[Conditional("CODE_ANALYSIS")]
	public sealed class SuppressMessageAttribute : Attribute
	{
		public SuppressMessageAttribute(string category, string checkId)
		{
			Category = category;
			CheckId = checkId;
		}

		public string Category { get; }
		public string CheckId { get; }
		public string? Scope { get; set; }
		public string? Target { get; set; }
		public string? MessageId { get; set; }
		public string? Justification { get; set; }
	}

	[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Constructor | AttributeTargets.Event | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Struct,
		Inherited = false, AllowMultiple = false)]
	public sealed class ExcludeFromCodeCoverageAttribute : Attribute
	{
		public string? Justification { get; set; }
	}

	[AttributeUsage(AttributeTargets.All, Inherited = false)]
	public sealed class ExperimentalAttribute : Attribute
	{
		public ExperimentalAttribute(string diagnosticId) { DiagnosticId = diagnosticId; }
		public string DiagnosticId { get; }
		public string? UrlFormat { get; set; }
		public string? Message { get; set; }
	}

	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
	public sealed class UnscopedRefAttribute : Attribute
	{
	}
}

namespace System.Runtime.CompilerServices
{
	/// <summary>The type has members an object initializer has to set (C# 'required').</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
	public sealed class RequiredMemberAttribute : Attribute
	{
	}

	/// <summary>A compiler has to know the feature to use the member.</summary>
	[AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)]
	public sealed class CompilerFeatureRequiredAttribute : Attribute
	{
		public const string RefStructs = "RefStructs";
		public const string RequiredMembers = "RequiredMembers";

		public CompilerFeatureRequiredAttribute(string featureName) { FeatureName = featureName; }
		public string FeatureName { get; }
		public bool IsOptional { get; init; }
	}

	/// <summary>The compiler passes the name of the calling member for the parameter.</summary>
	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class CallerMemberNameAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class CallerFilePathAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class CallerLineNumberAttribute : Attribute
	{
	}

	/// <summary>The compiler passes the text of the argument of another parameter.</summary>
	[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
	public sealed class CallerArgumentExpressionAttribute : Attribute
	{
		public CallerArgumentExpressionAttribute(string parameterName) { ParameterName = parameterName; }
		public string ParameterName { get; }
	}

	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
	public sealed class OverloadResolutionPriorityAttribute : Attribute
	{
		public OverloadResolutionPriorityAttribute(int priority) { Priority = priority; }
		public int Priority { get; }
	}
}

namespace System.CodeDom.Compiler
{
	/// <summary>The code was written by a tool.</summary>
	[AttributeUsage(AttributeTargets.All, Inherited = false, AllowMultiple = false)]
	public sealed class GeneratedCodeAttribute : Attribute
	{
		public GeneratedCodeAttribute(string? tool, string? version)
		{
			Tool = tool;
			Version = version;
		}

		public string? Tool { get; }
		public string? Version { get; }
	}
}

namespace System.ComponentModel
{
	public enum EditorBrowsableState
	{
		Always = 0,
		Never = 1,
		Advanced = 2
	}

	/// <summary>Whether editors offer the member.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Constructor | AttributeTargets.Delegate | AttributeTargets.Enum | AttributeTargets.Event | AttributeTargets.Field
		| AttributeTargets.Interface | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Struct)]
	public sealed class EditorBrowsableAttribute : Attribute
	{
		public EditorBrowsableAttribute() : this(EditorBrowsableState.Always) { }
		public EditorBrowsableAttribute(EditorBrowsableState state) { State = state; }
		public EditorBrowsableState State { get; }
	}
}
