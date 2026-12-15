using System;
using System.Runtime.CompilerServices;

namespace Libraries
{
	public static class Idle
	{
		public static int Unused() => 1;
	}

	internal static class Start
	{
		[ModuleInitializer]
		internal static void Initialize() => Console.WriteLine("idle library: initializer runs, which it must not");
	}
}