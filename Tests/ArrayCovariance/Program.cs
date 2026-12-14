using System;
using System.Collections.Generic;
using System.Linq;

// Arrays of references are covariant: an array of a type is also a collection of everything that type is,
// its base classes and its interfaces. Nothing in IL says so where it happens: an array is just used as
// the collection.

internal interface IShape
{
	string Name { get; }

	double Area { get; }
}

internal class Circle : IShape, IComparable<Circle>
{
	private readonly double radius;

	public Circle(double radius)
	{
		this.radius = radius;
	}

	public virtual string Name => "circle";

	public double Area => 3 * radius * radius;

	public int CompareTo(Circle? other) => Area.CompareTo(other!.Area);

	public override string ToString() => Name + " " + Area;
}

internal sealed class Wheel : Circle
{
	public Wheel(double radius) : base(radius)
	{
	}

	public override string Name => "wheel";
}

internal sealed class Devices
{
	private readonly Wheel[] wheels = { new Wheel(1), new Wheel(2) };

	// what libraries do: an array of the implementation behind a list of the interface
	public IReadOnlyList<IShape> Shapes => wheels;

	public IEnumerable<Circle> Circles => wheels;
}

internal static class Program
{
	private static void Main()
	{
		Interfaces();
		Objects();
		Checks();
		Nested();
		Copies();
		Casts();
	}

	private static void Casts()
	{
		Console.WriteLine("-- casts between array types");
		object wheels = new Wheel[] { new Wheel(1) }, numbers = new int[1], grid = new Wheel[1, 1], rows = new string[1][];

		Console.WriteLine("wheels: " + (wheels is Circle[]) + " " + (wheels is IShape[]) + " " + (wheels is object[]) + " " + (wheels is Wheel[]) + " " + (wheels is string[])
			+ " " + (wheels is IComparable<Circle>[]) + " " + (wheels is Circle[,]));
		Console.WriteLine("numbers: " + (numbers is object[]) + " " + (numbers is int[]) + " " + (numbers is long[]) + " " + (numbers is Array));
		Console.WriteLine("grid: " + (grid is Circle[,]) + " " + (grid is object[,]) + " " + (grid is Circle[]) + " " + (grid is Wheel[,,]) + " " + (grid is string[,]));
		Console.WriteLine("rows: " + (rows is object[][]) + " " + (rows is IEnumerable<char>[][]) + " " + (rows is object[]) + " " + (rows is Array[]) + " " + (rows is Wheel[][]));

		var shapes = (IShape[])wheels;
		var circles = wheels as Circle[];
		Console.WriteLine(shapes[0].Name + " " + circles!.Length + " " + ((object[])wheels)[0] + " " + (wheels as string[] == null));
		try
		{
			Console.WriteLine(((string[])wheels).Length);
		}
		catch (InvalidCastException)
		{
			Console.WriteLine("wheels are no strings");
		}

		Console.WriteLine("types: " + typeof(object[]).IsAssignableFrom(typeof(string[])) + " " + typeof(Circle[]).IsAssignableFrom(typeof(Wheel[])) + " " + typeof(Wheel[]).IsAssignableFrom(typeof(Circle[]))
			+ " " + typeof(object[]).IsAssignableFrom(typeof(int[])) + " " + typeof(IShape[]).IsInstanceOfType(wheels) + " " + typeof(Array).IsAssignableFrom(typeof(Wheel[])));
		Console.WriteLine("generic code: " + Is<object[]>(wheels) + " " + Is<IShape[]>(numbers) + " " + Count<Circle>(wheels) + " " + Count<string>(wheels) + " " + Count<int>(numbers));
	}

	private static bool Is<T>(object value) => value is T;

	private static int Count<T>(object value) => value is T[] array ? array.Length : -1;

	private static void Copies()
	{
		Console.WriteLine("-- copies between arrays of related types");
		Wheel[] wheels = { new Wheel(1), new Wheel(2) };
		var shapes = new IShape[3];
		Array.Copy(wheels, 0, shapes, 1, 2);
		Console.WriteLine((shapes[0] == null) + " " + shapes[1].Name + " " + shapes[2].Area);
		wheels.CopyTo(shapes, 0);
		Console.WriteLine(shapes[0].Area + " " + shapes[1].Area + " " + shapes[2].Area);

		Circle[] circles = { new Wheel(4), new Wheel(5) };
		var back = new Wheel[2];
		Array.Copy(circles, back, 2);
		Console.WriteLine("more derived: " + back[1]);

		circles[1] = new Circle(1);
		try
		{
			Array.Copy(circles, back, 2);
			Console.WriteLine("copied");
		}
		catch (InvalidCastException)
		{
			Console.WriteLine("a circle is no wheel");
		}

		try
		{
			Array.Copy(new string[1], new Wheel[1], 1);
			Console.WriteLine("copied");
		}
		catch (ArrayTypeMismatchException)
		{
			Console.WriteLine("a string is no wheel");
		}

		var list = new List<IShape>(wheels);
		list.AddRange(wheels);
		list.InsertRange(1, new Circle[] { new Circle(3) });
		Console.WriteLine("list: " + list.Count + " " + list[1].Name + " " + list[4].Area);
		IShape[] array = wheels.ToArray<IShape>();
		Console.WriteLine("array: " + array.GetType().Name + " " + array.Length + " " + new HashSet<IShape>(wheels).Count + " " + new Queue<object>(wheels).Count);
	}

	private static void Interfaces()
	{
		Console.WriteLine("-- an array as a collection of what its elements implement");
		var devices = new Devices();
		IReadOnlyList<IShape> shapes = devices.Shapes;
		Console.WriteLine(shapes.Count + " shapes, the first is a " + shapes[0].Name + ", the last has area " + shapes[shapes.Count - 1].Area);

		double total = 0;
		foreach (IShape shape in shapes) total += shape.Area;
		Console.WriteLine("total area " + total);
		Console.WriteLine("largest: " + shapes.OrderByDescending(shape => shape.Area).First().Name + " " + shapes.Max(shape => shape.Area));

		foreach (Circle circle in devices.Circles) Console.Write(circle + "; ");
		Console.WriteLine();

		IList<Circle> list = new Wheel[] { new Wheel(3), new Wheel(1) };
		Console.WriteLine("as a list: " + list.Count + " " + list[1] + " " + list.IsReadOnly + " " + list.IndexOf(list[1]) + " " + list.Contains(new Wheel(1)));
		list[0] = new Wheel(5);
		Console.WriteLine("replaced: " + list[0]);

		var copy = new Circle[3];
		list.CopyTo(copy, 1);
		Console.WriteLine("copied: " + (copy[0] == null) + " " + copy[1] + " " + copy[2]);

		IReadOnlyCollection<IComparable<Circle>> comparable = new Wheel[] { new Wheel(2) };
		Console.WriteLine("comparable: " + comparable.Count + " " + comparable.First().CompareTo(new Circle(1)));
	}

	private static void Objects()
	{
		Console.WriteLine("-- every array of references is a collection of objects");
		string[] words = { "pear", "apple", "fig" };
		IEnumerable<object> objects = words;
		Console.WriteLine(string.Join(", ", objects) + " / " + objects.Count() + " / " + objects.OfType<string>().Min());

		IList<object> list = words;
		Console.WriteLine(list.IndexOf("apple") + " " + list.Contains("plum") + " " + list[2]);

		IEnumerable<IEquatable<string>> equatable = words;
		Console.WriteLine(equatable.Count(word => word.Equals("fig")));

		IEnumerable<IEnumerable<char>> texts = words;
		Console.WriteLine(texts.Sum(text => text.Count()));

		Console.WriteLine(Describe(new[] { new Circle(1), new Wheel(1) }) + " | " + Describe(new Version[] { new Version(1, 2) }) + " | " + Describe(new IShape[0]));
	}

	private static string Describe(IEnumerable<object> items)
	{
		string text = "";
		foreach (object item in items) text += "[" + item + "]";
		return text.Length == 0 ? "nothing" : text;
	}

	private static void Checks()
	{
		Console.WriteLine("-- what an array is, asked at run time");
		object wheels = new Wheel[1], numbers = new int[1], words = new string[1], shapes = new IShape[1];

		Console.WriteLine("wheels: " + (wheels is IReadOnlyList<IShape>) + " " + (wheels is IEnumerable<Circle>) + " " + (wheels is IList<Wheel>) + " " + (wheels is IEnumerable<object>)
			+ " " + (wheels is IEnumerable<string>) + " " + (wheels is IList<IComparable<Circle>>));
		Console.WriteLine("numbers: " + (numbers is IEnumerable<int>) + " " + (numbers is IEnumerable<object>) + " " + (numbers is IEnumerable<IEquatable<int>>) + " " + (numbers is System.Collections.IList));
		Console.WriteLine("words: " + (words is IEnumerable<object>) + " " + (words is IList<IEquatable<string>>) + " " + (words is IEnumerable<IShape>));
		Console.WriteLine("shapes: " + (shapes is IEnumerable<object>) + " " + (shapes is IList<IShape>) + " " + (shapes is IEnumerable<Circle>));

		Console.WriteLine("assignable: " + typeof(IEnumerable<IShape>).IsAssignableFrom(typeof(Wheel[])) + " " + typeof(IEnumerable<Wheel>).IsAssignableFrom(typeof(Circle[]))
			+ " " + typeof(IEnumerable<object>).IsAssignableFrom(typeof(int[])));

		var circles = wheels as IEnumerable<Circle>;
		Console.WriteLine("cast: " + (circles != null) + " " + ((IReadOnlyCollection<object>)words).Count);
		try
		{
			Console.WriteLine(((IEnumerable<object>)numbers).Count());
		}
		catch (InvalidCastException)
		{
			Console.WriteLine("numbers are no objects");
		}
	}

	private static void Nested()
	{
		Console.WriteLine("-- arrays of arrays");
		string[][] rows = { new[] { "a", "b" }, new[] { "c" } };
		IEnumerable<IEnumerable<string>> lines = rows;
		Console.WriteLine(string.Join(" / ", lines.Select(line => string.Join("+", line))));

		IEnumerable<Array> arrays = rows;
		Console.WriteLine(arrays.Sum(array => array.Length));

		IEnumerable<IReadOnlyList<string>> lists = rows;
		Console.WriteLine(lists.Last()[0]);
	}
}
