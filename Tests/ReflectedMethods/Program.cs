// The methods and constructors of the types a program is published with as reflectable (--reflect): a type
// can be asked for them by flags, by name and by parameter types, and they can be called.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Model
{
	[AttributeUsage(AttributeTargets.All)]
	public sealed class NoteAttribute : Attribute
	{
		public NoteAttribute(string text) { Text = text; }
		public string Text { get; }
	}

	public interface IShape
	{
		double Area();
		string Describe(string prefix);
	}

	public abstract class Shape : IShape
	{
		protected Shape(string name) { Name = name; }

		public string Name { get; }
		public abstract double Area();
		public virtual string Describe(string prefix) => prefix + Name;
		public static int Count(int[] values) => values.Length;
		protected internal string Rename(string name) => Name + " -> " + name;
		private int Secret() => 42;
		public override string ToString() => "Shape " + Name;
	}

	public sealed class Circle : Shape
	{
		private readonly double radius;

		public Circle() : this(1.0) { }
		public Circle(double radius) : base("circle") { this.radius = radius; }
		internal Circle(double radius, string name) : base(name) { this.radius = radius; }

		public override double Area() => 3 * radius * radius;
		public override string Describe(string prefix) => base.Describe(prefix) + "!";

		[Note("scales the radius")]
		public double Scale(double factor, [Note("how often")] int times = 2)
		{
			double result = radius;
			for (int i = 0; i != times; ++i) result *= factor;
			return result;
		}

		public void Fail() => throw new InvalidOperationException("failed on purpose");
		public static Circle Unit() => new Circle();
		public new string Rename(string name) => "renamed to " + name;

		// not described: a generic method and a method with a by-ref parameter
		public T Same<T>(T value) => value;
		public void Twice(ref int value) { value *= 2; }
	}

	public struct Point
	{
		public int X;
		public int Y;

		public Point(int x, int y) { X = x; Y = y; }

		public int Sum() => X + Y;
		public void Move(int dx, int dy) { X += dx; Y += dy; }
		public static Point Origin() => default;
		public override string ToString() => "(" + X + ", " + Y + ")";
	}

	public static class Tools
	{
		public static string Join(string left, string right) => left + right;
		public static string Join(string left, int right) => left + "#" + right;
		public static long Add(int left, long right) => left + right;
		public static void Nothing() { }
		internal static string Hidden() => "hidden";
	}
}

internal static class Program
{
	private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

	private static void Main()
	{
		Listing();
		Searching();
		Calling();
		Constructors();
		Errors();
	}

	private static bool IsDescribed(MethodBase method) => !method.IsGenericMethod && method.Name != "Twice";

	// .NET lists the members of a type in an order of its own
	private static void Print(string title, IEnumerable<MethodBase> methods)
	{
		var lines = new List<string>();
		foreach (MethodBase method in methods)
		{
			if (!IsDescribed(method)) continue;
			string flags = (method.IsPublic ? "public" : method.IsPrivate ? "private" : method.IsFamily ? "protected" : method.IsAssembly ? "internal" : "other")
				+ (method.IsStatic ? " static" : "") + (method.IsAbstract ? " abstract" : method.IsVirtual ? " virtual" : "") + (method.IsFinal ? " final" : "")
				+ (method.IsSpecialName ? " special" : "");
			lines.Add("  " + method.DeclaringType!.Name + ": " + method + " [" + flags + "]");
		}
		lines.Sort(string.CompareOrdinal);
		Console.WriteLine(title + " (" + lines.Count + ")");
		foreach (string line in lines) Console.WriteLine(line);
	}

	private static IEnumerable<MethodBase> NotOfObject(MethodInfo[] methods)
	{
		foreach (MethodInfo method in methods)
		{
			if (method.DeclaringType != typeof(object) && method.DeclaringType != typeof(ValueType)) yield return method;
		}
	}

	private static void Listing()
	{
		Console.WriteLine("-- listing");
		Print("IShape", typeof(Model.IShape).GetMethods(Declared));
		Print("Shape", typeof(Model.Shape).GetMethods(Declared));
		Print("Circle", typeof(Model.Circle).GetMethods(Declared));
		Print("Point", typeof(Model.Point).GetMethods(Declared));
		Print("Tools", typeof(Model.Tools).GetMethods(Declared));

		// with the methods of the base classes: an overridden method is listed once, private ones of a base class are not
		Print("Circle, public", NotOfObject(typeof(Model.Circle).GetMethods()));
		Print("Circle, not public", NotOfObject(typeof(Model.Circle).GetMethods(BindingFlags.NonPublic | BindingFlags.Instance)));
		Print("Circle, static", NotOfObject(typeof(Model.Circle).GetMethods(BindingFlags.Public | BindingFlags.Static)));
		Print("Circle, static of base classes too", NotOfObject(typeof(Model.Circle).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)));
		Print("Tools, no flags", typeof(Model.Tools).GetMethods(BindingFlags.Default));

		MethodInfo scale = typeof(Model.Circle).GetMethod("Scale")!;
		Console.WriteLine(scale.Name + " returns " + scale.ReturnType.Name + ", " + scale.MemberType + " of " + scale.DeclaringType!.Name);
		foreach (ParameterInfo parameter in scale.GetParameters())
		{
			Console.WriteLine("  " + parameter.Position + " " + parameter.ParameterType.Name + " " + parameter.Name
				+ (parameter.HasDefaultValue ? " = " + parameter.DefaultValue : "") + Notes(parameter.GetCustomAttributes(false)));
		}
		Console.WriteLine("  attributes:" + Notes(scale.GetCustomAttributes(false)));
	}

	private static string Notes(object[] attributes)
	{
		string text = "";
		foreach (object attribute in attributes)
		{
			if (attribute is Model.NoteAttribute note) text += " [Note(\"" + note.Text + "\")]";
		}
		return text;
	}

	private static void Searching()
	{
		Console.WriteLine("-- searching");
		Type circle = typeof(Model.Circle);
		Type tools = typeof(Model.Tools);

		Console.WriteLine("Area: " + circle.GetMethod("Area"));
		Console.WriteLine("area: " + (circle.GetMethod("area") == null ? "none" : "found"));
		Console.WriteLine("Secret, public: " + (typeof(Model.Shape).GetMethod("Secret") == null ? "none" : "found"));
		Console.WriteLine("Secret, not public: " + typeof(Model.Shape).GetMethod("Secret", BindingFlags.NonPublic | BindingFlags.Instance));
		Console.WriteLine("Secret, through Circle: " + (circle.GetMethod("Secret", BindingFlags.NonPublic | BindingFlags.Instance) == null ? "none" : "found"));
		Console.WriteLine("Count, through Circle: " + (circle.GetMethod("Count") == null ? "none" : "found"));
		Console.WriteLine("Count, flattened: " + circle.GetMethod("Count", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy));
		Console.WriteLine("Describe is of " + circle.GetMethod("Describe")!.DeclaringType!.Name);
		Console.WriteLine("ToString is of " + circle.GetMethod("ToString")!.DeclaringType!.Name);
		Console.WriteLine("Rename is of " + circle.GetMethod("Rename")!.DeclaringType!.Name);
		Console.WriteLine("get_Name: " + circle.GetMethod("get_Name"));

		try
		{
			tools.GetMethod("Join");
			Console.WriteLine("Join: found");
		}
		catch (AmbiguousMatchException)
		{
			Console.WriteLine("Join: ambiguous");
		}
		Console.WriteLine("Join(string, int): " + tools.GetMethod("Join", new[] { typeof(string), typeof(int) }));
		Console.WriteLine("Join(string, string): " + tools.GetMethod("Join", new[] { typeof(string), typeof(string) }));
		Console.WriteLine("Join(int, int): " + (tools.GetMethod("Join", new[] { typeof(int), typeof(int) }) == null ? "none" : "found"));
		Console.WriteLine("Nothing(): " + tools.GetMethod("Nothing", Type.EmptyTypes));
		Console.WriteLine("Hidden: " + tools.GetMethod("Hidden", BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null));

		// one object per method, also for the method of a delegate
		Func<double> area = new Model.Circle(2).Area;
		Console.WriteLine("same object: " + ReferenceEquals(circle.GetMethod("Area"), circle.GetMethod("Area", Type.EmptyTypes)) + " " + (area.Method == circle.GetMethod("Area")));
	}

	private static void Calling()
	{
		Console.WriteLine("-- calling");
		var circle = new Model.Circle(2);
		Type type = typeof(Model.Circle);

		Console.WriteLine(type.GetMethod("Area")!.Invoke(circle, null));
		Console.WriteLine(type.GetMethod("Scale")!.Invoke(circle, new object[] { 1.5, 3 }));
		Console.WriteLine(type.GetMethod("Scale")!.Invoke(circle, new object[] { 2, (byte)1 }));
		Console.WriteLine(type.GetMethod("Describe")!.Invoke(circle, new object[] { "a " }));
		Console.WriteLine(type.GetMethod("get_Name")!.Invoke(circle, null));
		Console.WriteLine(type.GetMethod("Rename")!.Invoke(circle, new object[] { "ring" }));

		// the method of the base class and of the interface run the one of the object
		Console.WriteLine(typeof(Model.Shape).GetMethod("Area")!.Invoke(circle, null));
		Console.WriteLine(typeof(Model.Shape).GetMethod("Describe")!.Invoke(circle, new object[] { "the " }));
		Console.WriteLine(typeof(Model.IShape).GetMethod("Describe")!.Invoke(circle, new object[] { "an " }));
		Console.WriteLine(typeof(Model.Shape).GetMethod("ToString")!.Invoke(circle, null));
		Console.WriteLine(typeof(Model.Shape).GetMethod("Secret", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(circle, null));
		Console.WriteLine(typeof(Model.Shape).GetMethod("Rename", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(circle, new object[] { "ring" }));

		// static methods
		Console.WriteLine(typeof(Model.Tools).GetMethod("Add")!.Invoke(null, new object[] { 1, 2 }));
		Console.WriteLine(typeof(Model.Tools).GetMethod("Join", new[] { typeof(string), typeof(int) })!.Invoke(null, new object?[] { null, 7 }));
		Console.WriteLine(typeof(Model.Shape).GetMethod("Count")!.Invoke(null, new object[] { new[] { 1, 2, 3 } }));
		Console.WriteLine(((Model.Circle)type.GetMethod("Unit")!.Invoke(null, null)!).Area());
		Console.WriteLine(typeof(Model.Tools).GetMethod("Nothing")!.Invoke(null, null) == null ? "void returns null" : "?");

		// a value is called in its box
		object point = new Model.Point(3, 4);
		Type pointType = typeof(Model.Point);
		Console.WriteLine(pointType.GetMethod("Sum")!.Invoke(point, null));
		pointType.GetMethod("Move")!.Invoke(point, new object[] { 10, 20 });
		Console.WriteLine(point + " " + pointType.GetMethod("ToString")!.Invoke(point, null) + " " + pointType.GetMethod("Origin")!.Invoke(null, null));
	}

	private static void Constructors()
	{
		Console.WriteLine("-- constructors");
		Type circle = typeof(Model.Circle);
		Print("Circle", circle.GetConstructors());
		Print("Circle, all", circle.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance));
		Print("Shape", typeof(Model.Shape).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance));
		Print("Point", typeof(Model.Point).GetConstructors());
		Print("Tools", typeof(Model.Tools).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance));

		ConstructorInfo plain = circle.GetConstructor(Type.EmptyTypes)!;
		Console.WriteLine(plain.Name + " " + plain.MemberType + " " + plain.IsConstructor + " " + plain.GetParameters().Length);
		Console.WriteLine(((Model.Circle)plain.Invoke(null)).Area());
		Console.WriteLine(((Model.Circle)circle.GetConstructor(new[] { typeof(double) })!.Invoke(new object[] { 2.0 })).Area());
		Console.WriteLine(((Model.Circle)circle.GetConstructor(new[] { typeof(double) })!.Invoke(new object[] { 3 })).Area());
		Console.WriteLine("internal one, public search: " + (circle.GetConstructor(new[] { typeof(double), typeof(string) }) == null ? "none" : "found"));

		ConstructorInfo named = circle.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(double), typeof(string) }, null)!;
		Console.WriteLine(named.Invoke(new object[] { 1.0, "ring" }));
		Console.WriteLine("parameters: " + named.GetParameters()[0].Name + ", " + named.GetParameters()[1].Name);

		object point = typeof(Model.Point).GetConstructor(new[] { typeof(int), typeof(int) })!.Invoke(new object[] { 5, 6 });
		Console.WriteLine(point.GetType().Name + " " + point);

		ConstructorInfo ofShape = typeof(Model.Shape).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(string) }, null)!;
		try
		{
			ofShape.Invoke(new object[] { "shape" });
			Console.WriteLine("an abstract class: created");
		}
		catch (MemberAccessException)
		{
			Console.WriteLine("an abstract class: MemberAccessException");
		}
	}

	private static void Errors()
	{
		Console.WriteLine("-- errors");
		var circle = new Model.Circle(2);
		Type type = typeof(Model.Circle);

		try
		{
			type.GetMethod("Fail")!.Invoke(circle, null);
		}
		catch (TargetInvocationException exception)
		{
			Console.WriteLine("an exception of the method: " + exception.InnerException!.GetType().Name + ", " + exception.InnerException.Message);
		}
		Try("no target", () => type.GetMethod("Area")!.Invoke(null, null));
		Try("another target", () => type.GetMethod("Area")!.Invoke("text", null));
		Try("too few arguments", () => type.GetMethod("Scale")!.Invoke(circle, new object[] { 1.0 }));
		Try("no arguments", () => type.GetMethod("Scale")!.Invoke(circle, null));
		Try("a string for a number", () => type.GetMethod("Scale")!.Invoke(circle, new object[] { "1", 2 }));
		Try("a double for an int", () => type.GetMethod("Scale")!.Invoke(circle, new object[] { 1.0, 2.0 }));
		Try("constructor arguments", () => type.GetConstructor(new[] { typeof(double) })!.Invoke(new object[] { "wide" }));
		Try("constructor count", () => type.GetConstructor(Type.EmptyTypes)!.Invoke(new object[] { 1 }));
	}

	private static void Try(string what, Func<object?> action)
	{
		try
		{
			action();
			Console.WriteLine(what + ": ok");
		}
		catch (Exception exception)
		{
			Console.WriteLine(what + ": " + exception.GetType().Name);
		}
	}
}
