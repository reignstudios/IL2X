namespace System.Runtime.InteropServices
{
	// The target has no native code. These two are here because the C# compiler marks 'in' and 'out'
	// parameters with them.

	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class InAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class OutAttribute : Attribute
	{
	}
}
