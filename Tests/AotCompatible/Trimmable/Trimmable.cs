using System.Reflection;

// what <IsTrimmable>true</IsTrimmable> alone makes the .NET SDK write: less than AOT compatible
[assembly: AssemblyMetadata("IsTrimmable", "True")]

namespace Libraries
{
	public static class Trimmable
	{
		public static int Negate(int value) => -value;
	}
}