using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Libraries
{
	public static class Journal
	{
		private static readonly List<string> s_entries = new List<string>();

		public static void Add(string entry) => s_entries.Add(entry);
		public static bool Has(string entry) => s_entries.Contains(entry);
		public static int IndexOf(string entry) => s_entries.IndexOf(entry);
	}

	internal static class Start
	{
		[ModuleInitializer]
		internal static void Initialize()
		{
			Journal.Add("journal");
			Console.WriteLine("journal library: initializer runs");
		}
	}
}