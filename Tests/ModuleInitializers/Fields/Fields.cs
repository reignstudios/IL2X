using System.Runtime.CompilerServices;

namespace Libraries
{
	// no static constructor: the initializer of the module is all that sets the field
	public static class Values
	{
		public static int Answer;
	}

	internal static class Start
	{
		[ModuleInitializer]
		internal static void Initialize() => Values.Answer = 42;
	}
}