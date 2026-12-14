// Objects that are made without running a constructor (RuntimeHelpers.GetUninitializedObject and
// FormatterServices.GetUninitializedObject): of a type that is named at the call, of the types the program is
// published with as reflectable (--reflect) and of types the program creates objects of itself.
#pragma warning disable SYSLIB0050
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;

namespace Model
{
	public interface IShape
	{
		string Describe();
	}

	public abstract class Shape : IShape
	{
		public string Label = "shape";
		public abstract double Area { get; }
		public virtual string Describe() => GetType().Name + " '" + (Label ?? "null") + "' area " + Area;
	}

	// only ever made without a constructor, by a name the program reads at run time
	public class Circle : Shape
	{
		public double Radius = 1;
		public readonly List<int> Marks = new List<int>();

		public Circle() { Console.WriteLine("  Circle constructor"); }
		public override double Area => Radius * Radius * 3;
		public override string ToString() => "Circle " + Radius + " marks " + (Marks == null ? "null" : Marks.Count.ToString());
	}

	public class Square : Shape
	{
		public double Side { get; set; } = 2;

		public Square(double side) { Side = side; Console.WriteLine("  Square constructor"); }
		public override double Area => Side * Side;
		public override string Describe() => "square of " + Side;
	}

	public struct Point
	{
		public int X;
		public int Y;
		public string Name;

		public Point(int x, int y) { X = x; Y = y; Name = "point"; }
		public override string ToString() => "(" + X + ", " + Y + ", " + (Name ?? "null") + ")";
	}

	public enum Level { Low, High }

	public class Counted
	{
		public static int Created;
		public int Number = ++Created;

		static Counted() { Console.WriteLine("  Counted static constructor"); }
		public Counted() { }
	}

	public static class Tools
	{
		public static int Value = 1;
	}

	public class Pair<TFirst, TSecond>
	{
		public TFirst First = default!;
		public TSecond Second = default!;
		public string Text = "pair";

		public override string ToString() => "Pair<" + typeof(TFirst).Name + ", " + typeof(TSecond).Name + "> " + First + " " + Second + " " + (Text ?? "null");
	}
}

namespace UninitializedObjects
{
	using Model;

	// named at the call only: not reflectable
	public class Local
	{
		public int Number = 5;
		public string Text = "set";
		public Local() { Console.WriteLine("  Local constructor"); }
		public virtual string Describe() => "Local " + Number + " " + (Text ?? "null");
	}

	public sealed class Derived : Local
	{
		public override string Describe() => "Derived " + Number + " " + (Text ?? "null");
	}

	public static class Program
	{
		private static T Make<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

		private static void Try(string what, Type? type)
		{
			try
			{
				object made = RuntimeHelpers.GetUninitializedObject(type!);
				Console.WriteLine("  " + what + ": " + made.GetType() + " " + made);
			}
			catch (Exception e)
			{
				Console.WriteLine("  " + what + ": " + e.GetType().Name);
			}
		}

		private static string Show(object made) => made.GetType() + " " + made;

		private static Type Find(string name)
		{
			return Type.GetType(name) ?? throw new InvalidOperationException("no type " + name);
		}

		public static void Main()
		{
			Console.WriteLine("named at the call:");
			var local = (Local)RuntimeHelpers.GetUninitializedObject(typeof(Local));
			Console.WriteLine("  " + local.Describe());
			local.Number = 9;
			local.Text = "written";
			Console.WriteLine("  " + local.Describe());
			Console.WriteLine("  " + Make<Derived>().Describe());
			Console.WriteLine("  " + Make<Pair<int, string>>());
			Console.WriteLine("  " + (RuntimeHelpers.GetUninitializedObject(typeof(Local)) == RuntimeHelpers.GetUninitializedObject(typeof(Local)) ? "same" : "another object each time"));

			Console.WriteLine("by name:");
			object circle = RuntimeHelpers.GetUninitializedObject(Find("Model.Circle"));
			Console.WriteLine("  " + circle);
			Console.WriteLine("  " + ((IShape)circle).Describe());
			var shape = (Shape)circle;
			shape.Label = "round";
			((Circle)shape).Radius = 2;
			Console.WriteLine("  " + shape.Describe());

			object square = FormatterServices.GetUninitializedObject(Find("Model.Square"));
			Console.WriteLine("  " + ((IShape)square).Describe());
			((Square)square).Side = 3;
			Console.WriteLine("  " + ((Shape)square).Area);
			Console.WriteLine("  " + FormatterServices.GetSafeUninitializedObject(Find("Model.Circle")).GetType());

			Console.WriteLine("values:");
			object point = RuntimeHelpers.GetUninitializedObject(Find("Model.Point"));
			Console.WriteLine("  " + point.GetType() + " " + point);
			var unboxed = (Point)point;
			unboxed.X = 4;
			Console.WriteLine("  " + unboxed + " and still " + point);
			Try("an enum", Find("Model.Level"));
			Try("a nullable point", typeof(Point?));
			object boxed = 12L;
			Try("a long like one the program boxes", boxed.GetType());
			Console.WriteLine("  an int: " + Show(RuntimeHelpers.GetUninitializedObject(typeof(int))));
			Console.WriteLine("  a nullable int: " + Show(RuntimeHelpers.GetUninitializedObject(typeof(int?))));
			Console.WriteLine("  a decimal: " + Show(RuntimeHelpers.GetUninitializedObject(typeof(decimal))));
			Console.WriteLine("  a guid: " + Show(FormatterServices.GetUninitializedObject(typeof(Guid))));
			Console.WriteLine("  a day: " + Show(RuntimeHelpers.GetUninitializedObject(typeof(DayOfWeek))));
			Console.WriteLine("  a generic value: " + Make<KeyValuePair<int, string>>() + " and " + (Make<double?>().HasValue ? "a double" : "no double"));

			Console.WriteLine("static constructors:");
			Console.WriteLine("  before");
			var counted = (Counted)RuntimeHelpers.GetUninitializedObject(typeof(Counted));
			Console.WriteLine("  made: number " + counted.Number + ", created " + Counted.Created);
			Console.WriteLine("  constructed: number " + new Counted().Number + ", created " + Counted.Created);

			Console.WriteLine("types of the program:");
			var list = new List<string> { "a" };
			Try("a list like one the program has", list.GetType());
			Try("an exception like one the program has", new InvalidOperationException("x").GetType());
			Try("an object like one the program has", new object().GetType());

			Console.WriteLine("not possible:");
			Try("null", null);
			Try("a string", typeof(string));
			Try("an array", typeof(int[]));
			Try("an array of arrays", typeof(string[][]));
			Try("an interface", typeof(IShape));
			Try("an abstract class", Find("Model.Shape"));
			Try("a static class", typeof(Tools));
			Try("an open generic type", typeof(Pair<,>));
			Try("void", typeof(void));

			try
			{
				FormatterServices.GetUninitializedObject(null!);
			}
			catch (Exception e)
			{
				Console.WriteLine("  null for the formatter: " + e.GetType().Name);
			}
		}
	}
}
