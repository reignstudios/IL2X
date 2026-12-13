using System;
using System.Reflection;

// Assembly.GetTypes on an assembly object the compiler cannot tell the assembly of: the types of every
// assembly of the program are kept for it, the ones of the core library included. (The test TypeListing
// is the case where the assembly is known and only its types are kept.)

internal class Plugin
{
	public static int Registered;

	static Plugin()
	{
		++Registered;
	}
}

internal class Unused
{
	public int Value;
}

internal static class Program
{
	private static Assembly AssemblyOf(object value) => value.GetType().Assembly;

	private static void Main()
	{
		Assembly mine = AssemblyOf(new Plugin());
		Assembly core = AssemblyOf("text");
		Console.WriteLine("different assemblies: " + !ReferenceEquals(mine, core));

		bool plugin = false, unused = false, program = false;
		foreach (Type type in mine.GetTypes())
		{
			if (type == typeof(Plugin)) plugin = true;
			if (type.Name == "Unused") unused = true;
			if (type == typeof(Program)) program = true;
			if (type.Name != "Plugin") continue;

			foreach (ConstructorInfo constructor in type.GetConstructors(BindingFlags.Static | BindingFlags.NonPublic)) constructor.Invoke(null, null);
		}
		Console.WriteLine("Plugin " + plugin + ", Unused " + unused + ", Program " + program + ", registered " + Plugin.Registered);

		Type[] coreTypes = core.GetTypes();
		bool text = false, builder = false, mineInCore = false;
		foreach (Type type in coreTypes)
		{
			if (type == typeof(string)) text = true;
			if (type.FullName == "System.Text.StringBuilder") builder = true;
			if (type == typeof(Plugin)) mineInCore = true;
		}
		Console.WriteLine("core library: more than 500 types " + (coreTypes.Length > 500) + ", String " + text + ", StringBuilder " + builder + ", Plugin " + mineInCore);
	}
}
