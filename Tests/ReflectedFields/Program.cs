using System;
using System.Collections.Generic;
using System.Reflection;

// Reading and writing fields of types the program only knows at run time. The program is published with the
// types of the namespace Model as reflectable (IL2XReflect in the project file, --reflect of 'publish').

namespace Model
{
	public enum Color : byte
	{
		Red = 1,
		Green = 2,
		Blue = 200
	}

	public struct Point
	{
		public int X;
		public int Y;
		private readonly string? label;

		public Point(int x, int y, string? label)
		{
			X = x;
			Y = y;
			this.label = label;
		}

		public override string ToString() => "(" + X + ", " + Y + (label != null ? ", " + label : "") + ")";
	}

	public class Shape
	{
		public const int Dimensions = 2;
		public const string Unit = "cm";
		public const Color Default = Color.Green;
		public static int Created;
		public static readonly DateTime Epoch = new DateTime(2020, 1, 2);

		public string Name = "shape";
		protected Point origin = new Point(1, 2, "origin");
		private long id = 42;
		internal Color color = Color.Blue;
		public readonly double Scale = 1.5;

		public long Id => id;
		public Point Origin => origin;
	}

	public sealed class Circle : Shape
	{
		public double Radius = 2.5;
		public int? Segments;
		public int[]? Samples = { 1, 2, 3 };
		public object? Tag;
		public List<string> Notes = new List<string> { "round" };
		public float Thickness;
		public char Symbol = 'o';
		public bool Filled = true;
		public Shape? Inner;
	}

	public static class Registry
	{
		public static string Last = Initial();
		public static int Reads;

		private static string Initial()
		{
			Console.WriteLine("  (the static constructor of Registry runs)");
			return "nothing";
		}
	}
}

internal static class Program
{
	private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;

	private static void Main()
	{
		Reading();
		Writing();
		Structs();
		Statics();
		Enums();
		Errors();
	}

	private static Type Find(object value) => value.GetType();

	private static void Reading()
	{
		Console.WriteLine("-- reading");
		object circle = new Model.Circle { Segments = 12, Tag = "tagged" };
		Type type = Find(circle);

		// .NET lists the fields of a type in an order of its own
		var lines = new List<string>();
		foreach (FieldInfo field in type.GetFields(All))
		{
			lines.Add(field.DeclaringType!.Name + "." + field.Name + " = " + Text(field.GetValue(field.IsStatic ? null : circle)));
		}
		lines.Sort(string.CompareOrdinal);
		foreach (string line in lines) Console.WriteLine(line);

		// private fields of base classes are found on the base class
		FieldInfo id = type.BaseType!.GetField("id", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Console.WriteLine("private of the base class: " + Text(id.GetValue(circle)));
		Console.WriteLine("the values are boxes of the field types: " + id.GetValue(circle)!.GetType().Name + " " + type.GetField("Radius")!.GetValue(circle)!.GetType().Name
			+ " " + type.GetField("color", All)!.GetValue(circle)!.GetType().Name + " " + type.GetField("Segments")!.GetValue(circle)!.GetType().Name);
		Console.WriteLine("constants: " + Text(type.GetField("Dimensions", All)!.GetRawConstantValue()) + " " + Text(type.GetField("Default", All)!.GetRawConstantValue())
			+ " " + type.GetField("Default", All)!.GetRawConstantValue()!.GetType().Name);
	}

	private static void Writing()
	{
		Console.WriteLine("-- writing");
		var circle = new Model.Circle();
		object target = circle;
		Type type = Find(target);

		type.GetField("Radius")!.SetValue(target, 7.25);
		type.GetField("Name")!.SetValue(target, "ring");
		type.GetField("Segments")!.SetValue(target, 5);
		type.GetField("Samples")!.SetValue(target, new[] { 9, 8 });
		type.GetField("Tag")!.SetValue(target, 3.5f);
		type.GetField("Inner")!.SetValue(target, new Model.Circle { Name = "inner" });
		type.GetField("color", All)!.SetValue(target, Model.Color.Red);
		type.BaseType!.GetField("id", All)!.SetValue(target, 77L);
		type.GetField("origin", All)!.SetValue(target, new Model.Point(5, 6, null));
		Console.WriteLine(circle.Radius + " " + circle.Name + " " + circle.Segments + " " + circle.Samples!.Length + " " + circle.Tag + " " + circle.Inner!.Name + " "
			+ circle.color + " " + circle.Id + " " + circle.Origin);

		// like .NET: numbers are widened, null is the default value, a readonly field of an object can be written
		type.GetField("Radius")!.SetValue(target, 3);
		type.GetField("Thickness")!.SetValue(target, (byte)4);
		type.BaseType!.GetField("id", All)!.SetValue(target, 'A');
		type.GetField("Scale")!.SetValue(target, 0.5f);
		type.GetField("Filled")!.SetValue(target, null);
		type.GetField("Segments")!.SetValue(target, null);
		type.GetField("Name")!.SetValue(target, null);
		type.GetField("color", All)!.SetValue(target, (byte)2);
		Console.WriteLine(circle.Radius + " " + circle.Thickness + " " + circle.Id + " " + circle.Scale + " " + circle.Filled + " " + (circle.Segments == null) + " "
			+ (circle.Name == null) + " " + circle.color);

		Console.WriteLine("a string for a number: " + Try(() => type.GetField("Radius")!.SetValue(target, "wide")));
		Console.WriteLine("a double for an int: " + Try(() => type.GetField("Symbol")!.SetValue(target, 1.5)));
		Console.WriteLine("a long for a float: " + Try(() => type.GetField("Thickness")!.SetValue(target, 5L)) + " " + circle.Thickness);
		Console.WriteLine("another class: " + Try(() => type.GetField("Inner")!.SetValue(target, "text")));
		Console.WriteLine("a constant: " + Try(() => type.GetField("Dimensions", All)!.SetValue(null, 3)));
		Console.WriteLine("a readonly static field: " + Try(() => type.GetField("Epoch", All)!.SetValue(null, DateTime.MinValue)));
	}

	private static void Structs()
	{
		Console.WriteLine("-- structs");
		object point = new Model.Point(3, 4, "here");
		Type type = Find(point);
		foreach (FieldInfo field in type.GetFields(All)) Console.WriteLine(field.Name + " = " + Text(field.GetValue(point)));

		// the value in the box is the one that is written
		type.GetField("X")!.SetValue(point, 30);
		type.GetField("label", All)!.SetValue(point, "there");
		Console.WriteLine(point + ", a copy stays as it was: " + Copy(point, type));
	}

	private static string Copy(object boxed, Type type)
	{
		var copy = (Model.Point)boxed;
		type.GetField("Y")!.SetValue(copy, 99);
		return copy.ToString();
	}

	private static void Statics()
	{
		Console.WriteLine("-- static fields");
		Type shape = Find(new Model.Shape());
		FieldInfo created = shape.GetField("Created")!;
		created.SetValue(null, 5);
		created.SetValue(new object(), (int)created.GetValue("ignored")! + 1);
		Console.WriteLine("Created = " + Model.Shape.Created + ", Epoch = " + ((DateTime)shape.GetField("Epoch")!.GetValue(null)!).Year);

		// a static class is found through one of its fields
		Type registry = Type.GetType("Model.Registry")!;
		Console.WriteLine("before the first read");
		FieldInfo last = registry.GetField("Last")!;
		Console.WriteLine("Last = " + last.GetValue(null));
		last.SetValue(null, "something");
		registry.GetField("Reads")!.SetValue(null, 2);
		Console.WriteLine("Last = " + Model.Registry.Last + ", Reads = " + Model.Registry.Reads);
	}

	private static void Enums()
	{
		Console.WriteLine("-- enums");
		Type color = Find(Model.Color.Red);
		foreach (FieldInfo field in color.GetFields(BindingFlags.Public | BindingFlags.Static))
		{
			object value = field.GetValue(null)!;
			Console.WriteLine(field.Name + " = " + value + " (" + value.GetType().Name + "), " + field.GetRawConstantValue() + " (" + field.GetRawConstantValue()!.GetType().Name + ")");
		}
		FieldInfo number = color.GetField("value__")!;
		Console.WriteLine("value__ of Blue = " + number.GetValue(Model.Color.Blue) + " (" + number.GetValue(Model.Color.Blue)!.GetType().Name + ")");

		// an enum that is not reflectable: its members are known anyway
		FieldInfo friday = typeof(DayOfWeek).GetField("Friday")!;
		Console.WriteLine("DayOfWeek.Friday = " + (DayOfWeek)friday.GetValue(null)! + ", " + friday.GetRawConstantValue());
	}

	private static void Errors()
	{
		Console.WriteLine("-- errors");
		Type circle = Find(new Model.Circle());
		FieldInfo radius = circle.GetField("Radius")!;
		Console.WriteLine("no object: " + Try(() => radius.GetValue(null)));
		Console.WriteLine("an object of another type: " + Try(() => radius.GetValue(new Model.Shape())));
		Console.WriteLine("a string: " + Try(() => radius.SetValue("text", 1.0)));
		Console.WriteLine("no object to write: " + Try(() => radius.SetValue(null, 1.0)));
		Console.WriteLine("the field of the base class in the derived class: " + Try(() => Console.Write(circle.BaseType!.GetField("Name")!.GetValue(new Model.Circle()) + " ")));
		Console.WriteLine("not a constant: " + Try(() => radius.GetRawConstantValue()));
	}

	private static string Text(object? value)
	{
		switch (value)
		{
			case null: return "null";
			case string text: return "\"" + text + "\"";
			case int[] numbers: return "[" + string.Join(",", numbers) + "]";
			case List<string> list: return "{" + string.Join(",", list) + "}";
			case DateTime time: return time.Year + "-" + time.Month + "-" + time.Day;
			case double number: return number.ToString(System.Globalization.CultureInfo.InvariantCulture);
			case Model.Shape shape: return "a " + shape.GetType().Name;
			default: return value.ToString()!;
		}
	}

	private static string Try(Action action)
	{
		try
		{
			action();
			return "ok";
		}
		catch (Exception exception)
		{
			return exception.GetType().Name;
		}
	}
}
