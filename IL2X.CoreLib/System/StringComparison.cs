namespace System
{
	/// <summary>
	/// How strings are compared.
	///
	/// Deviation from .NET: there is no culture data, so the culture sensitive comparisons compare like their
	/// ordinal counterparts (<see cref="CurrentCulture"/> and <see cref="InvariantCulture"/> like
	/// <see cref="Ordinal"/>, the IgnoreCase members like <see cref="OrdinalIgnoreCase"/>). That is also what
	/// .NET does when it runs with InvariantGlobalization. Ignoring case only covers ASCII and Latin-1 letters.
	/// </summary>
	public enum StringComparison
	{
		CurrentCulture = 0,
		CurrentCultureIgnoreCase = 1,
		InvariantCulture = 2,
		InvariantCultureIgnoreCase = 3,
		Ordinal = 4,
		OrdinalIgnoreCase = 5
	}

	[Flags]
	public enum StringSplitOptions
	{
		None = 0,
		RemoveEmptyEntries = 1,
		TrimEntries = 2
	}
}
