using System;
using System.Collections.Generic;

// Boxing: value types as objects, unboxing, virtual calls on boxed values and pattern matching.
internal interface IShape
{
	int Area { get; }
	void Grow();
}

internal struct Square : IShape
{
	public int Size;

	public int Area => Size * Size;
	public void Grow() => ++Size;
	public override string ToString() => "square " + Size.ToString();
}

internal struct Point
{
	public int X;
	public int Y;
}

internal struct Record
{
	public string Name;
	public Point Position;
	public double Weight;
}

internal enum Level : short
{
	Low = 1,
	High = 2
}

internal enum Kind
{
	First,
	Second
}

internal static class Program
{
	private static string Describe(object? value)
	{
		switch (value)
		{
			case null: return "null";
			case int number when number < 0: return "negative int";
			case int number: return "int " + number.ToString();
			case long number: return "long " + number.ToString();
			case bool flag: return flag ? "yes" : "no";
			case char c: return "char " + c.ToString();
			case string text: return "string " + text;
			case Point point: return "point " + (point.X + point.Y).ToString();
			case IShape shape: return "shape " + shape.Area.ToString();
			case Level level: return "level " + ((int)level).ToString();
			case double number: return "double " + ((int)(number * 10)).ToString();
			default: return "unknown";
		}
	}

	private static T Unbox<T>(object value) => (T)value;

	private static object Box<T>(T value) => value!;

	private static string Try<T>(object value)
	{
		try
		{
			return ((T)value)!.ToString()!;
		}
		catch (InvalidCastException)
		{
			return "no";
		}
	}

	// an enum unboxes as its underlying type, and that type or another enum of it unboxes as the enum; nothing else does
	private static void Enums()
	{
		object high = Level.High, day = DayOfWeek.Friday, kind = Kind.Second, number = 5, small = (short)2, unsigned = 3u;
		Console.WriteLine((short)high + " " + (int)day + " " + (int)kind + " " + (DayOfWeek)number + " " + (Level)small + " " + (Kind)day + " " + (DayOfWeek)kind);
		Console.WriteLine(Try<int>(high) + " " + Try<short>(day) + " " + Try<Level>(number) + " " + Try<Level>(day) + " " + Try<uint>(day) + " " + Try<DayOfWeek>(unsigned) + " " + Try<long>(day) + " " + Try<Point>(day));
		Console.WriteLine(Try<short>(high) + " " + Try<int>(kind) + " " + Try<Kind>(number) + " " + Try<DayOfWeek>(day) + " " + Try<int?>(day) + " " + Try<DayOfWeek?>(number));
		Console.WriteLine((high is short) + " " + (day is int) + " " + (number is DayOfWeek) + " " + (day is Kind) + " " + (day is DayOfWeek) + " " + (day is Enum) + " " + (number is Enum));
	}

	private static int Main()
	{
		object boxedInt = 42;
		object boxedLong = 42L;
		object boxedBool = true;
		object boxedChar = 'c';

		// boxed values keep their exact type
		Console.WriteLine((int)boxedInt + 1);
		Console.WriteLine((long)boxedLong + 1);
		Console.WriteLine(boxedInt is int);
		Console.WriteLine(boxedInt is long);
		Console.WriteLine(boxedLong is int);
		Console.WriteLine(boxedInt is ValueType);
		Console.WriteLine(boxedInt is IComparable<int>);
		Console.WriteLine(boxedInt is IComparable<long>);

		// virtual calls reach the value type
		Console.WriteLine(boxedInt.ToString());
		Console.WriteLine(boxedBool.ToString());
		Console.WriteLine(boxedChar.ToString());
		Console.WriteLine(boxedInt.GetHashCode());
		Console.WriteLine(boxedInt.Equals(42));
		Console.WriteLine(boxedInt.Equals(42L));
		Console.WriteLine(boxedInt.Equals(boxedLong));
		Console.WriteLine(object.Equals(boxedInt, 42));
		Console.WriteLine(boxedInt == (object)42);

		// a box is a copy
		Point point = new Point { X = 1, Y = 2 };
		object boxedPoint = point;
		point.X = 100;
		Point unboxed = (Point)boxedPoint;
		Console.WriteLine(unboxed.X + unboxed.Y);
		Console.WriteLine(boxedPoint.ToString());

		// interface calls change the boxed copy, not the original
		Square square = new Square { Size = 3 };
		IShape shape = square;
		shape.Grow();
		shape.Grow();
		Console.WriteLine(square.Area);
		Console.WriteLine(shape.Area);
		Console.WriteLine(shape.ToString());
		Console.WriteLine(((Square)shape).Size);

		// constrained calls on a value type do not box
		Console.WriteLine(square.ToString());
		Console.WriteLine(square.Size.ToString() + square.Size.GetHashCode().ToString());
		// value types without their own Equals are compared field by field
		Point same = new Point { X = 100, Y = 2 };
		Console.WriteLine(point.Equals(same));
		Console.WriteLine(point.Equals(unboxed));
		Console.WriteLine(boxedPoint.Equals(unboxed));
		Console.WriteLine(boxedPoint.Equals(point));
		Console.WriteLine(point.Equals(null));
		Console.WriteLine(point.Equals("point"));
		Console.WriteLine(point.GetHashCode() == same.GetHashCode());
		Record record = new Record { Name = new string('a', 3), Position = point, Weight = 1.5 };
		Record copy = new Record { Name = "aaa", Position = same, Weight = 1.5 };
		Console.WriteLine(record.Equals(copy));
		Console.WriteLine(record.GetHashCode() == copy.GetHashCode());
		copy.Position.Y++;
		Console.WriteLine(record.Equals(copy));
		Console.WriteLine(Level.High.Equals(Level.High));
		Console.WriteLine(Level.High.Equals(Level.Low));
		Console.WriteLine(Level.High.Equals((short)2));
		Console.WriteLine(object.Equals(Level.Low, Level.Low));
		Console.WriteLine(Level.Low.GetHashCode() == Level.Low.GetHashCode());

		// generic boxing and unboxing
		Console.WriteLine(Unbox<int>(boxedInt) + Unbox<long>(boxedLong));
		Console.WriteLine(Unbox<string>("text"));
		Console.WriteLine(Box(7).Equals(7));
		Console.WriteLine(Box("text") is string);
		Console.WriteLine(Unbox<Square>(Box(square)).Area);

		object[] values = { -5, 5, 5L, true, 'x', "text", new Point { X = 3, Y = 4 }, shape, Level.High, 2.55, null!, new object() };
		foreach (object value in values) Console.WriteLine(Describe(value));

		List<object> list = new List<object>();
		for (int i = 0; i < 5; ++i) list.Add(i * i);
		int sum = 0;
		foreach (object item in list) sum += (int)item;
		Console.WriteLine(sum);

		int caught = 0;
		try
		{
			Console.WriteLine((short)boxedInt);
		}
		catch (InvalidCastException)
		{
			++caught;
		}
		try
		{
			Console.WriteLine(Unbox<Point>(square));
		}
		catch (InvalidCastException)
		{
			++caught;
		}
		try
		{
			object? missing = sum > 0 ? null : boxedInt;
			Console.WriteLine((int)missing!);
		}
		catch (NullReferenceException)
		{
			++caught;
		}
		Console.WriteLine(caught);
		Enums();
		return sum + caught;
	}
}
