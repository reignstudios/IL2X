using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using LoadedByName.Contracts;

// Assemblies the program loads by names that are written in its code. Nothing references the three plug-ins
// and nothing is named as reflectable: the compiler reads the names where they are given to Assembly.Load.

internal static class Program
{
	private static void Main()
	{
		// the name is the argument of the call, here as a display name
		Assembly first = Assembly.Load("LoadedByName.First, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null");
		Describe(first);

		// the name goes through a method that passes it on, the way windowing libraries try their back ends
		Console.WriteLine("second: " + Platforms.TryAdd("LoadedByName.Second"));
		Console.WriteLine("missing: " + Platforms.TryAdd("LoadedByName.Missing"));

		// through two methods, one of them an instance method with more parameters
		var registry = new Registry();
		registry.Add("the third one", "LoadedByName.Third", 3);
		registry.Add("nothing", "LoadedByName.Nothing", 4);
		foreach (string label in registry.Labels) Console.WriteLine("registered: " + label);

		foreach (IPlatform platform in Platforms.All) Console.WriteLine("platform: " + platform.Name + " (" + platform.GetType().FullName + ")");

		// an assembly that is part of the program is also found by a name that is put together at run time
		string[] parts = { "LoadedByName", "First", "Second" };
		Console.WriteLine("put together: " + ReferenceEquals(Assembly.Load(parts[0] + "." + parts[1]), first) + " " + Try(() => Assembly.Load(parts[0] + "." + parts[2]).GetName().Name!));
		Console.WriteLine("without an assembly: " + Try(() => Assembly.Load(parts[0] + ".Fourth").GetName().Name!));
		Missing(parts[0] + ".Fourth", parts[0] + ".Fourth");
		Missing(parts[0] + ".Fifth, Version=2.0.0.0", parts[0] + ".Fifth");
	}

	// A name that is not in the program: the exception of .NET, with a message that says what to do about it
	// in a compiled program (nothing is loaded at run time there).
	private static void Missing(string name, string simpleName)
	{
		bool compiled = !RuntimeFeature.IsDynamicCodeSupported;
		try
		{
			Assembly.Load(name);
			Console.WriteLine(simpleName + ": loaded");
		}
		catch (FileNotFoundException e)
		{
			Console.WriteLine(simpleName + ": the message names the assembly: " + e.Message.StartsWith("Could not load file or assembly '" + simpleName, StringComparison.Ordinal)
				+ ", says that it is not in the program: " + (e.Message.Contains("was not compiled into the program") == compiled)
				+ ", and how to add it: " + (e.Message.Contains("--reflect " + simpleName + " ") == compiled) + ", an IOException: " + (e is IOException));
		}
	}

	private static void Describe(Assembly assembly)
	{
		Console.WriteLine(assembly.GetName().Name + ":");
		foreach (Type type in assembly.GetTypes())
		{
			if (type.Namespace == assembly.GetName().Name) Console.WriteLine("  " + type.FullName + (type.IsAbstract ? ", static" : ""));
		}

		PlatformAttribute attribute = assembly.GetCustomAttribute<PlatformAttribute>()!;
		var platform = (IPlatform)Activator.CreateInstance(attribute.Type, true)!;
		Console.WriteLine("  the platform is " + attribute.Type.Name + ", named " + platform.Name);
	}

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
}

internal static class Platforms
{
	public static readonly List<IPlatform> All = new List<IPlatform>();

	public static bool TryAdd(string assemblyName)
	{
		try
		{
			PlatformAttribute? attribute = Assembly.Load(assemblyName).GetCustomAttribute<PlatformAttribute>();
			if (attribute == null || !typeof(IPlatform).IsAssignableFrom(attribute.Type)) return false;

			All.Add((IPlatform)Activator.CreateInstance(attribute.Type, true)!);
			return true;
		}
		catch (FileNotFoundException)
		{
			return false;
		}
	}
}

internal sealed class Registry
{
	public List<string> Labels { get; } = new List<string>();

	public void Add(string label, string assemblyName, int order)
	{
		if (Platforms.TryAdd(assemblyName)) Labels.Add(order + " " + label);
		else Labels.Add(order + " " + label + ", not there");
	}
}