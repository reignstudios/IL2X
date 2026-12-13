using System.Reflection;

// what <IsAotCompatible>true</IsAotCompatible> in a project makes the .NET SDK write
[assembly: AssemblyMetadata("IsTrimmable", "True")]
[assembly: AssemblyMetadata("IsAotCompatible", "True")]

namespace Libraries
{
	public static class Marked
	{
		public static int Double(int value) => value * 2;
	}
}