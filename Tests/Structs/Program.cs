using System;

// Value types: copy semantics, methods, operators, ref/out/in parameters, nesting, nullable and enums.
internal struct Vector
{
	public int X;
	public int Y;

	public Vector(int x, int y)
	{
		X = x;
		Y = y;
	}

	public readonly int LengthSquared => X * X + Y * Y;

	public void Scale(int factor)
	{
		X *= factor;
		Y *= factor;
	}

	public static Vector operator +(Vector left, Vector right) => new Vector(left.X + right.X, left.Y + right.Y);
	public static Vector operator -(Vector value) => new Vector(-value.X, -value.Y);
	public static bool operator ==(Vector left, Vector right) => left.X == right.X && left.Y == right.Y;
	public static bool operator !=(Vector left, Vector right) => !(left == right);

	public override bool Equals(object? obj) => obj is Vector other && this == other;
	public override int GetHashCode() => X * 31 + Y;
	public override string ToString() => "(" + X.ToString() + ", " + Y.ToString() + ")";
}

internal struct Rectangle
{
	public Vector Min;
	public Vector Max;
	public byte Tag;

	public readonly int Area => (Max.X - Min.X) * (Max.Y - Min.Y);
}

internal readonly struct Money
{
	public readonly long Cents;
	public readonly char Currency;

	public Money(long cents, char currency)
	{
		Cents = cents;
		Currency = currency;
	}

	public Money Add(long cents) => new Money(Cents + cents, Currency);
}

internal struct Mixed
{
	public byte A;
	public long B;
	public short C;
	public double D;
	public bool E;
	public string? Name;
}

internal enum Color
{
	Red,
	Green,
	Blue = 10
}

[Flags]
internal enum Access : byte
{
	None = 0,
	Read = 1,
	Write = 2,
	Execute = 4,
	All = Read | Write | Execute
}

internal enum Big : long
{
	Small = 1,
	Huge = 0x100000000L
}

internal sealed class Holder
{
	public Vector Position;
	public Rectangle Bounds;
	public Color Color;
}

internal static class Program
{
	private static Vector s_origin = new Vector(1, 1);

	private static void Print(string label, int value)
	{
		Console.Write(label);
		Console.Write(": ");
		Console.WriteLine(value);
	}

	private static void ModifyCopy(Vector value) => value.X = 1000;
	private static void ModifyByRef(ref Vector value) => value.X = 1000;
	private static int ReadByIn(in Vector value) => value.X + value.Y;

	private static void Split(Vector value, out int x, out int y)
	{
		x = value.X;
		y = value.Y;
	}

	private static void Swap(ref int left, ref int right)
	{
		int temp = left;
		left = right;
		right = temp;
	}

	private static ref int Largest(int[] values)
	{
		int index = 0;
		for (int i = 1; i < values.Length; ++i)
		{
			if (values[i] > values[index]) index = i;
		}
		return ref values[index];
	}

	private static Rectangle MakeRectangle(int size)
	{
		Rectangle rectangle;
		rectangle.Min = new Vector(0, 0);
		rectangle.Max = new Vector(size, size * 2);
		rectangle.Tag = (byte)size;
		return rectangle;
	}

	private static int Sum(int? left, int? right)
	{
		int? sum = left + right;
		return sum ?? -1;
	}

	private static int Main()
	{
		// copies are independent
		Vector a = new Vector(3, 4);
		Vector b = a;
		b.X = 10;
		Print("a.X", a.X);
		Print("b.X", b.X);
		Print("length", a.LengthSquared);

		a.Scale(2);
		Console.WriteLine(a.ToString());
		Console.WriteLine((a + b).ToString());
		Console.WriteLine((-a).ToString());
		Console.WriteLine(a == b);
		Console.WriteLine(a != b);
		Console.WriteLine(a == new Vector(6, 8));

		// parameter passing
		ModifyCopy(a);
		Print("after copy", a.X);
		ModifyByRef(ref a);
		Print("after ref", a.X);
		Print("in", ReadByIn(in a));
		Split(b, out int x, out int y);
		Print("x", x);
		Print("y", y);
		Swap(ref x, ref y);
		Print("x", x);
		Print("y", y);
		Swap(ref a.X, ref a.Y);
		Console.WriteLine(a.ToString());

		// ref returns
		int[] numbers = { 4, 9, 2, 7 };
		Largest(numbers) = -1;
		Print("numbers[1]", numbers[1]);
		ref int largest = ref Largest(numbers);
		largest += 100;
		Print("numbers[3]", numbers[3]);

		// nested structs, in locals, fields, arrays and statics
		Rectangle rectangle = MakeRectangle(5);
		Print("area", rectangle.Area);
		rectangle.Max.Scale(2);
		Print("area", rectangle.Area);
		Print("tag", rectangle.Tag);

		Holder holder = new Holder();
		holder.Position = a;
		holder.Position.Scale(-1);
		holder.Bounds = rectangle;
		holder.Bounds.Min.X = 5;
		Console.WriteLine(holder.Position.ToString());
		Print("holder area", holder.Bounds.Area);
		Print("local area", rectangle.Area);

		Vector[] vectors = new Vector[4];
		for (int i = 0; i < vectors.Length; ++i) vectors[i] = new Vector(i, i * i);
		vectors[2].Scale(10);
		vectors[3].Y++;
		Vector total = default;
		foreach (Vector vector in vectors) total += vector;
		Console.WriteLine(total.ToString());

		s_origin.Scale(7);
		s_origin.Y += 1;
		Console.WriteLine(s_origin.ToString());

		// readonly structs and fields of different sizes
		Money money = new Money(1050, '$').Add(250);
		Console.Write(money.Currency);
		Console.WriteLine(money.Cents);

		Mixed mixed = default;
		Print("default", mixed.A + (int)mixed.B + mixed.C + (int)mixed.D + (mixed.E ? 1 : 0) + (mixed.Name == null ? 0 : 1));
		mixed.A = 200;
		mixed.B = -5000000000L;
		mixed.C = -3;
		mixed.D = 2.5;
		mixed.E = true;
		mixed.Name = "mixed";
		Mixed copy = mixed;
		copy.A++;
		Console.WriteLine(mixed.B + mixed.A + mixed.C);
		Console.WriteLine(copy.A + (int)(copy.D * 2) + copy.Name!.Length);

		// boxed equality goes through the overridden Equals
		object boxed = a;
		Console.WriteLine(boxed.Equals(a));
		Console.WriteLine(boxed.Equals(b));
		Console.WriteLine(boxed.GetHashCode() == a.GetHashCode());

		// nullable
		int? none = null;
		int? some = 5;
		Console.WriteLine(none.HasValue);
		Console.WriteLine(some.HasValue);
		Print("some", some.Value);
		Print("or default", none.GetValueOrDefault(9));
		Print("sum", Sum(some, 7));
		Print("sum", Sum(some, none));
		Console.WriteLine(some > 3);
		Console.WriteLine(none > 3);
		Console.WriteLine(some == 5);

		// enums
		Color color = Color.Blue;
		Print("color", (int)color);
		color = (Color)((int)color - 9);
		Console.WriteLine(color == Color.Green);
		holder.Color = color + 1;
		switch (holder.Color)
		{
			case Color.Red: Console.WriteLine("red"); break;
			case Color.Green: Console.WriteLine("green"); break;
			default: Print("other", (int)holder.Color); break;
		}

		Access access = Access.Read | Access.Execute;
		Console.WriteLine((access & Access.Write) != 0);
		Console.WriteLine((access & Access.Execute) != 0);
		access ^= Access.All;
		Print("access", (int)access);
		access = ~access;
		Print("inverted", (byte)access);

		Big big = Big.Huge;
		Console.WriteLine((long)big + (long)Big.Small);
		Console.WriteLine(big > Big.Small);

		return total.X + total.Y;
	}
}
