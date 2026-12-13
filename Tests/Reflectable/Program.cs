using System;
using System.Reflection;

// A program that is published with an assembly as reflectable (IL2XReflect in the project file, --reflect of
// 'publish'): the plug-in is found by name, although nothing here refers to its code.

internal static class Program
{
	private static void Main()
	{
		Assembly plugin = Assembly.Load("Reflectable.Plugin");
		Types(plugin);
	}

	private static void Types(Assembly plugin)
	{
		Console.WriteLine("-- the assembly and its types");
		Console.WriteLine(plugin.GetName().Name + " " + (plugin == Assembly.GetExecutingAssembly()) + " " + (plugin == Assembly.Load(plugin.FullName)));

		foreach (Type type in plugin.GetTypes())
		{
			if (type.Namespace != "Reflectable.Plugin") continue;
			string kind = type.IsEnum ? "enum" : type.IsValueType ? "struct" : type.IsAbstract ? "abstract class" : "class";
			Console.WriteLine(type.FullName + ": " + kind + ", base " + type.BaseType!.Name);
		}
	}
}