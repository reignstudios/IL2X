namespace System
{
	/// <summary>The days of the week, starting with Sunday like in .NET.</summary>
	public enum DayOfWeek
	{
		Sunday = 0,
		Monday = 1,
		Tuesday = 2,
		Wednesday = 3,
		Thursday = 4,
		Friday = 5,
		Saturday = 6
	}

	/// <summary>Whether a DateTime is a local time, a time in UTC, or was not told which one it is.</summary>
	public enum DateTimeKind
	{
		Unspecified = 0,
		Utc = 1,
		Local = 2
	}
}
