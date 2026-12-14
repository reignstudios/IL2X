using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

// The types of an assembly as a list (Assembly.GetTypes), which is how programs find the classes that
// register themselves: plug-ins, samples, commands. Nothing else in this program names the types of the
// namespace Shapes below, so they are only part of it because they are listed, and their static
// constructors only because the program runs them by reflection.
//
// Generic type definitions are left out of what is printed: .NET lists them, IL2X has no such types.

namespace Shapes
{
	internal static class Registry
	{
		public static readonly List<string> Entries = new List<string>();

		public static void Add(string name, Func<Shape> create)
		{
			Entries.Add(name + " -> " + create().Describe());
		}
	}

	internal abstract class Shape
	{
		public abstract string Describe();
	}

	internal class Circle : Shape
	{
		static Circle()
		{
			Registry.Add("circle", Create);
		}

		private static Shape Create() => new Circle();

		public override string Describe() => "a circle";
	}

	internal sealed class Square : Shape
	{
		private static readonly int s_sides = Sides();

		static Square()
		{
			Registry.Add("square", Create);
		}

		private static int Sides()
		{
			Console.WriteLine("  (counting the sides of a square)");
			return 4;
		}

		private static Shape Create() => new Square();

		public override string Describe() => "a square with " + s_sides + " sides";
	}

	// no static constructor: nothing to run
	internal class Blob : Shape
	{
		public override string Describe() => "a blob";
	}

	internal abstract class Polygon : Shape
	{
		static Polygon()
		{
			Registry.Add("polygon", () => new Triangle());
		}
	}

	internal class Triangle : Polygon
	{
		static Triangle()
		{
			Registry.Add("triangle", () => new Triangle());
		}

		public override string Describe() => "a triangle";

		internal struct Corner
		{
			public int X;
			public int Y;
		}

		internal enum Kind
		{
			Acute,
			Right,
			Obtuse
		}
	}

	internal interface IPainter
	{
		void Paint(Shape shape);
	}

	internal struct Point
	{
		public int X;
		public int Y;
	}

	internal enum Color
	{
		Red,
		Green
	}

	internal static class Helpers
	{
		public static int Twice(int value) => value * 2;
	}

	internal class Pair<TFirst, TSecond>
	{
		public TFirst? First;
		public TSecond? Second;
	}

}

namespace Tools
{
	internal class Counter
	{
		public static int Runs;

		static Counter()
		{
			++Runs;
		}

		public static int Touch() => Runs;
	}

	internal class Lazy
	{
		public static readonly string Text = Make();

		private static string Make()
		{
			Console.WriteLine("  (Lazy is initialized)");
			return "made";
		}
	}
}

internal static class Program
{
	private static bool Listed(Type type) => type.Namespace == "Shapes" && type.Name.IndexOf('`') < 0 && type.Name.IndexOf('<') < 0;

	private static string Kind(Type type)
	{
		if (type.IsEnum) return "enum";
		if (type.IsValueType) return "struct";
		if (type.IsInterface) return "interface";
		return type.IsAbstract ? "abstract class" : "class";
	}

	private static void Main()
	{
		ListTypes();
		RunStaticConstructors();
		TypeInitializers();
		RunClassConstructors();
		OtherWaysToTheAssembly();
	}

	private static void ListTypes()
	{
		Console.WriteLine("-- types --");
		Type[] types = Assembly.GetExecutingAssembly().GetTypes();
		int count = 0;
		foreach (Type type in types)
		{
			if (!Listed(type)) continue;
			++count;
			Console.WriteLine(type.FullName + ": " + Kind(type) + ", base " + (type.BaseType != null ? type.BaseType.Name : "none"));
		}
		Console.WriteLine(count + " types");

		bool program = false, registry = false;
		foreach (Type type in types)
		{
			if (type == typeof(Program)) program = true;
			if (type == typeof(Shapes.Registry)) registry = true;
		}
		Console.WriteLine("Program listed: " + program + ", Registry listed: " + registry);

		// every call gives an array of its own with the same type objects
		Type[] again = Assembly.GetExecutingAssembly().GetTypes();
		Console.WriteLine("same length: " + (again.Length == types.Length) + ", own array: " + !ReferenceEquals(again, types)
			+ ", same objects: " + ReferenceEquals(again[0], types[0]));
	}

	private static void RunStaticConstructors()
	{
		Console.WriteLine("-- static constructors --");
		Assembly assembly = Assembly.GetExecutingAssembly();
		var shapes = new List<Type>();
		foreach (Type type in assembly.GetTypes())
		{
			if (type.IsSubclassOf(typeof(Shapes.Shape)) && !type.IsAbstract) shapes.Add(type);
		}

		foreach (Type type in shapes)
		{
			ConstructorInfo[] constructors = type.GetConstructors(BindingFlags.Static | BindingFlags.NonPublic);
			if (constructors.Length == 0)
			{
				Console.WriteLine(type.Name + ": no static constructor");
				continue;
			}

			ConstructorInfo constructor = constructors[0];
			Console.WriteLine(type.Name + ": " + constructor.Name + ", static " + constructor.IsStatic + ", public " + constructor.IsPublic
				+ ", declared by " + constructor.DeclaringType!.Name + ", parameters " + constructor.GetParameters().Length);
			object? result = constructor.Invoke(null, null);
			Console.WriteLine("  returned " + (result ?? "null"));
		}

		foreach (string entry in Shapes.Registry.Entries) Console.WriteLine(entry);

		// a static constructor runs once, however often it is asked for
		int before = Shapes.Registry.Entries.Count;
		foreach (Type type in shapes)
		{
			foreach (ConstructorInfo constructor in type.GetConstructors(BindingFlags.Static | BindingFlags.NonPublic)) constructor.Invoke(null, null);
		}
		Console.WriteLine("entries added by the second round: " + (Shapes.Registry.Entries.Count - before));

		// the searches that do not find it
		Type circle = shapes[0];
		Console.WriteLine("Static | Public: " + circle.GetConstructors(BindingFlags.Static | BindingFlags.Public).Length);
		Console.WriteLine("Static: " + circle.GetConstructors(BindingFlags.Static).Length);
	}

	private static void TypeInitializers()
	{
		Console.WriteLine("-- type initializers --");
		Type? polygon = null, blob = null, point = null;
		foreach (Type type in typeof(Program).Assembly.GetTypes())
		{
			if (type.Namespace != "Shapes") continue;
			if (type.Name == "Polygon") polygon = type;
			if (type.Name == "Blob") blob = type;
			if (type.Name == "Point") point = type;
		}

		Console.WriteLine("Blob: " + (blob!.TypeInitializer == null ? "none" : "has one"));
		Console.WriteLine("Point: " + (point!.TypeInitializer == null ? "none" : "has one"));

		// the static constructor of a base class already ran with the one of the class derived from it
		ConstructorInfo initializer = polygon!.TypeInitializer!;
		int before = Shapes.Registry.Entries.Count;
		initializer.Invoke(null, null);
		Console.WriteLine("Polygon: " + initializer.Name + ", entries added: " + (Shapes.Registry.Entries.Count - before));

		try
		{
			initializer.Invoke(new object[0]);
			Console.WriteLine("created an object with a static constructor");
		}
		catch (MemberAccessException)
		{
			Console.WriteLine("a static constructor creates no object: MemberAccessException");
		}
	}

	private static void RunClassConstructors()
	{
		Console.WriteLine("-- RunClassConstructor --");
		Console.WriteLine("runs before: " + Tools.Counter.Runs);
		RuntimeHelpers.RunClassConstructor(typeof(Tools.Counter).TypeHandle);
		RuntimeHelpers.RunClassConstructor(typeof(Tools.Counter).TypeHandle);
		Console.WriteLine("runs after: " + Tools.Counter.Touch());

		Console.WriteLine("before Lazy");
		RuntimeHelpers.RunClassConstructor(typeof(Tools.Lazy).TypeHandle);
		Console.WriteLine("after Lazy");
		Console.WriteLine(Tools.Lazy.Text);

		// a handle that is only known when the program runs: one of the listed types
		Type? helpers = null;
		foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
		{
			if (type.FullName == "Shapes.Helpers") helpers = type;
		}
		RuntimeHelpers.RunClassConstructor(helpers!.TypeHandle);
		Console.WriteLine("Helpers: nothing to run, " + Shapes.Helpers.Twice(21));
	}

	private static void OtherWaysToTheAssembly()
	{
		Console.WriteLine("-- the same assembly --");
		int expected = Assembly.GetExecutingAssembly().GetTypes().Length;
		Assembly byType = typeof(Shapes.Point).Assembly;
		Console.WriteLine("typeof(X).Assembly: " + (byType.GetTypes().Length == expected));
		Console.WriteLine("same assembly object: " + ReferenceEquals(byType, Assembly.GetExecutingAssembly()));

		Assembly other = typeof(object).Assembly;
		Console.WriteLine("equal: " + (byType == Assembly.GetExecutingAssembly()) + " " + byType.Equals(Assembly.GetExecutingAssembly()) + " " + (byType.GetHashCode() == Assembly.GetExecutingAssembly().GetHashCode()));
		// by name: the assemblies of the program can be found, and nothing else
		Console.WriteLine("by name: " + (Assembly.Load("TypeListing") == byType) + " " + (Assembly.Load("typelisting") == byType)
			+ " " + (Assembly.Load(byType.FullName) == byType) + " " + (Assembly.Load(new AssemblyName(byType.FullName)) == byType));
		try
		{
			Assembly.Load("NoSuchAssembly, Version=1.0.0.0");
			Console.WriteLine("loaded an assembly that does not exist");
		}
		catch (System.IO.FileNotFoundException exception)
		{
			Console.WriteLine("no such assembly: FileNotFoundException, " + exception.FileName!.StartsWith("NoSuchAssembly"));
		}

		Console.WriteLine("different: " + (byType != other) + " " + (byType == other) + " " + byType.Equals(other) + " " + (other == null) + " " + (Assembly.GetEntryAssembly() == byType));
	}
}
