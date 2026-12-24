namespace System.Reflection
{
	/// <summary>
	/// What a type and its members have in common: a name. Deviation from .NET: a program of this target
	/// knows its types (System.Type) and none of their members.
	/// </summary>
	public abstract class MemberInfo
	{
		internal MemberInfo() { }

		public abstract string Name { get; }
	}
}
