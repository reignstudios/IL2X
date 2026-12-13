using System;
using System.Reflection;
using Reflectable.Contracts;

// A program that is published with an assembly as reflectable (IL2XReflect in the project file, --reflect of
// 'publish'): the plug-in is found by name, although nothing here refers to its code.

internal static class Program
{
	private static void Main()
	{
		Assembly plugin = Assembly.Load("Reflectable.Plugin");
		Types(plugin);
		Activation(plugin);
	}

	private static void Activation(Assembly plugin)
	{
		Console.WriteLine("-- objects of types that are only known at run time");
		Type formal = Find(plugin, "FormalGreeter"), friendly = Find(plugin, "FriendlyGreeter"), volume = Find(plugin, "Volume");

		Console.WriteLine("no arguments: " + Try(() => Greet(Activator.CreateInstance(formal))));
		Console.WriteLine("a string: " + Try(() => Greet(Activator.CreateInstance(formal, "Dr."))));
		Console.WriteLine("a string and a number: " + Try(() => Greet(Activator.CreateInstance(formal, "very", 2))));
		Console.WriteLine("null for a string: " + Try(() => Greet(Activator.CreateInstance(formal, new object?[] { null }))));
		Console.WriteLine("two numbers: " + Try(() => Greet(Activator.CreateInstance(formal, 1, 2))));

		Console.WriteLine("private constructor: " + Try(() => Greet(Activator.CreateInstance(friendly))));
		Console.WriteLine("private constructor, public only: " + Try(() => Greet(Activator.CreateInstance(friendly, false))));
		Console.WriteLine("private constructor, any: " + Try(() => Greet(Activator.CreateInstance(friendly, true))));
		Console.WriteLine("public constructor, any: " + Try(() => Greet(Activator.CreateInstance(formal, true))));

		Console.WriteLine("struct: " + Try(() => Activator.CreateInstance(volume)!.ToString()!));
		Console.WriteLine("struct with a number: " + Try(() => Activator.CreateInstance(volume, 7)!.ToString()!));
		Console.WriteLine("enum: " + Try(() => Activator.CreateInstance(Find(plugin, "Mood"))!.ToString()!));
		Console.WriteLine("abstract class: " + Try(() => Activator.CreateInstance(Find(plugin, "Template"))!.ToString()!));
		Console.WriteLine("static class: " + Try(() => Activator.CreateInstance(Find(plugin, "Phrases"))!.ToString()!));
		Console.WriteLine("no constructor without parameters: " + Try(() => Activator.CreateInstance(Find(plugin, "Picky"))!.ToString()!));
		Console.WriteLine("with its parameter: " + Try(() => Activator.CreateInstance(Find(plugin, "Picky"), 3)!.ToString()!));

		// a type that is named where it is created needs nothing
		Console.WriteLine("typeof, private constructor: " + Try(() => Activator.CreateInstance(typeof(Hidden), true)!.ToString()!));
		Console.WriteLine("typeof, public only: " + Try(() => Activator.CreateInstance(typeof(Hidden), false)!.ToString()!));
	}

	private sealed class Hidden
	{
		private Hidden()
		{
		}

		public override string ToString() => "hidden";
	}

	private static Type Find(Assembly assembly, string name)
	{
		foreach (Type type in assembly.GetTypes())
		{
			if (type.Name == name) return type;
		}
		throw new InvalidOperationException(name);
	}

	private static string Greet(object? greeter) => ((IGreeter)greeter!).Name + " says: " + ((IGreeter)greeter).Greet("Ada");

	private static string Try(Func<string> action)
	{
		try
		{
			return action();
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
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