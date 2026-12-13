namespace IL2X.Runtime
{
	/// <summary>
	/// Stands in for every type a program refers to that does not exist in the assemblies it is compiled from
	/// (a type of a .NET library IL2X.CoreLib.C does not have, or of an assembly that was not found).
	/// The compiler only uses it when unsupported code is tolerated: fields, parameters and locals of such a
	/// type become references to this class, which nothing can create, so they are always null. Code that
	/// needs a member of the missing type throws NotSupportedException when it is reached.
	/// </summary>
	internal sealed class MissingType
	{
		private MissingType() { }
	}
}
