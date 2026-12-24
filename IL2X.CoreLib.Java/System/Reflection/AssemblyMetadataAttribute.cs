namespace System.Reflection
{
	/// <summary>
	/// A named piece of information about an assembly. The .NET SDK writes what a project says about itself
	/// this way: "IsTrimmable" and "IsAotCompatible" with the value "True" (the IL2X compiler reads the latter).
	/// </summary>
	[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
	public sealed class AssemblyMetadataAttribute : Attribute
	{
		public AssemblyMetadataAttribute(string key, string? value)
		{
			Key = key;
			Value = value;
		}

		public string Key { get; }

		public string? Value { get; }
	}
}