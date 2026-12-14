using System;

// Classes: inheritance, virtual dispatch, constructors, properties, static members and type checks.
internal abstract class Shape
{
	private static int s_count;

	protected readonly string name;

	protected Shape(string name)
	{
		this.name = name;
		Id = ++s_count;
		Console.WriteLine("Shape ctor " + name);
	}

	public int Id { get; }
	public static int Count => s_count;

	public abstract int Area { get; }
	public virtual int Corners => 0;
	public virtual string Describe() => name + " with area " + Area.ToString();
	public string Name => name;

	public override string ToString() => "Shape " + Describe();
}

internal class Box : Shape
{
	private readonly int width;
	private readonly int height = 1;

	public Box(int width, int height) : this("box", width, height)
	{
	}

	protected Box(string name, int width, int height) : base(name)
	{
		this.width = width;
		this.height *= height;
		Console.WriteLine("Box ctor");
	}

	public override int Area => width * height;
	public override int Corners => 4;
	public int Width => width;
}

internal sealed class Square : Box
{
	public Square(int size) : base("square", size, size)
	{
		Console.WriteLine("Square ctor");
	}

	public override string Describe() => "perfect " + base.Describe();
	public new int Width => base.Width * 100;
}

internal class Circle : Shape
{
	public int Radius { get; set; }

	public Circle(int radius) : base("circle")
	{
		Radius = radius;
	}

	public override int Area => Radius * Radius * 3;
}

internal class Counter
{
	// field initializers run before the constructor body
	private int value = 10;
	private readonly int step;
	public static int Created;
	public const int Limit = 100;

	public Counter(int step)
	{
		this.step = step;
		++Created;
	}

	public Counter() : this(1)
	{
	}

	public int Value
	{
		get => value;
		set => this.value = value > Limit ? Limit : value;
	}

	public Counter Increment()
	{
		Value += step;
		return this;
	}

	public override bool Equals(object? obj) => obj is Counter other && other.value == value;
	public override int GetHashCode() => value;
}

internal class Node
{
	public int Value;
	public Node? Next;

	public Node(int value, Node? next)
	{
		Value = value;
		Next = next;
	}
}

internal class Outer
{
	private int secret = 7;

	public class Inner
	{
		public int Reveal(Outer outer) => outer.secret * 6;
	}
}

internal class Base
{
	public virtual string Who() => "Base";
	public string Call() => Who();
	public virtual int Number => 1;
}

internal class Derived : Base
{
	public override string Who() => "Derived";
	public override int Number => base.Number + 1;
}

internal class MoreDerived : Derived
{
	public new virtual string Who() => "MoreDerived";
	public sealed override int Number => base.Number + 1;
}

internal static class Program
{
	private static int Sum(Node? node)
	{
		int sum = 0;
		for (; node != null; node = node.Next) sum += node.Value;
		return sum;
	}

	private static string Kind(object? value)
	{
		if (value is Square) return "square";
		if (value is Box box) return "box " + box.Width.ToString();
		if (value is Shape) return "shape";
		if (value is string text) return "string " + text;
		if (value == null) return "null";
		return "object";
	}

	private static int Main()
	{
		Shape[] shapes = { new Box(2, 3), new Square(4), new Circle(5) };
		int totalArea = 0;
		foreach (Shape shape in shapes)
		{
			Console.WriteLine(shape.Describe());
			Console.WriteLine(shape.ToString());
			Console.WriteLine(shape.Corners);
			Console.WriteLine(shape.Id);
			totalArea += shape.Area;
		}
		Console.WriteLine(totalArea);
		Console.WriteLine(Shape.Count);

		Square square = (Square)shapes[1];
		Box box = square;
		Console.WriteLine(square.Width);
		Console.WriteLine(box.Width);
		Console.WriteLine(square.Name);

		((Circle)shapes[2]).Radius += 5;
		Console.WriteLine(shapes[2].Area);

		// type checks
		Console.WriteLine(Kind(shapes[0]));
		Console.WriteLine(Kind(shapes[1]));
		Console.WriteLine(Kind(shapes[2]));
		Console.WriteLine(Kind("text"));
		Console.WriteLine(Kind(null));
		Console.WriteLine(Kind(new object()));
		Console.WriteLine(shapes[0] as Square == null);
		Console.WriteLine(shapes[1] as Box != null);

		// properties, constants, statics and chained calls
		Counter counter = new Counter(45);
		Console.WriteLine(counter.Increment().Increment().Increment().Value);
		Counter other = new Counter();
		other.Value = 100;
		Console.WriteLine(counter.Equals(other));
		object? nothing = null;
		Console.WriteLine(counter.Equals(nothing));
		Console.WriteLine(object.Equals(counter, other));
		Console.WriteLine(object.ReferenceEquals(counter, other));
		Console.WriteLine(counter.GetHashCode());
		Console.WriteLine(Counter.Created);

		// default Equals is reference equality
		object first = new object();
		object second = new object();
		Console.WriteLine(first.Equals(first));
		Console.WriteLine(first.Equals(second));
		Console.WriteLine(first.GetHashCode() == first.GetHashCode());

		// the hash code of the object itself, whatever its class overrides
		Console.WriteLine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(first) == first.GetHashCode());
		Console.WriteLine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(counter) == System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(counter));
		Console.WriteLine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(null));
		Console.WriteLine(first.ToString());
		Console.WriteLine(new Outer.Inner().ToString());

		// object graphs
		Node? list = null;
		for (int i = 1; i <= 10; ++i) list = new Node(i, list);
		Console.WriteLine(Sum(list));
		Console.WriteLine(new Outer.Inner().Reveal(new Outer()));

		// overriding, hiding and base calls
		Base plain = new Base();
		Base derived = new Derived();
		MoreDerived more = new MoreDerived();
		Base moreAsBase = more;
		Console.WriteLine(plain.Call());
		Console.WriteLine(derived.Call());
		Console.WriteLine(moreAsBase.Call());
		Console.WriteLine(more.Who());
		Console.WriteLine(plain.Number + derived.Number * 10 + moreAsBase.Number * 100);

		return totalArea;
	}
}
