using System.Runtime.CompilerServices;

namespace Libraries
{
	public static class Small
	{
		public static int Twice(int value) => value * 2;
	}

	internal static class Start
	{
		[ModuleInitializer]
		internal static void Initialize() => Journal.Add("small");
	}
}