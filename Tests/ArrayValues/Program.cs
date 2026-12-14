using System;
using System.Collections;

// Array.GetValue and SetValue: the elements of an array whose type is not known where it is used, as objects.

struct Point
{
	public int X, Y;
	public override string ToString() => X + "/" + Y;
}

enum Shade { Dark, Light }

static class Program
{
	static string Try(Action action)
	{
		try
		{
			action();
			return "ok";
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}

	static string Show(Array array)
	{
		string text = "";
		foreach (object? element in array) text += (text.Length == 0 ? "" : ",") + (element ?? "null");
		return "[" + text + "]";
	}

	// what a serializer does: every element by its indices
	static string Walk(Array array, int[] indices, int dimension)
	{
		string text = "[";
		for (int i = 0; i != array.GetLength(dimension); ++i)
		{
			indices[dimension] = i;
			if (i != 0) text += ",";
			text += dimension == array.Rank - 1 ? array.GetValue(indices)?.ToString() ?? "null" : Walk(array, indices, dimension + 1);
		}
		return text + "]";
	}

	static void Main()
	{
		Console.WriteLine("-- one dimension");
		Array numbers = new[] { 1, 2, 3 };
		object? second = numbers.GetValue(1);
		Console.WriteLine(second + " " + second!.GetType() + " " + numbers.GetValue(2L) + " " + numbers.GetValue(new[] { 0 }));
		numbers.SetValue(7, 0);
		numbers.SetValue(8, 1L);
		numbers.SetValue(9, new[] { 2 });
		Console.WriteLine(Show(numbers));

		Array words = new string?[] { "a", null, "c" };
		Console.WriteLine(words.GetValue(0) + " " + (words.GetValue(1) == null) + " " + words.GetValue(2));
		words.SetValue("b", 1);
		words.SetValue(null, 2);
		Console.WriteLine(Show(words));

		Array points = new Point[2];
		points.SetValue(new Point { X = 1, Y = 2 }, 1);
		object boxed = points.GetValue(1)!;
		((Point[])points)[1].X = 5;
		Console.WriteLine(Show(points) + " " + boxed);
		points.SetValue(null, 1);
		Console.WriteLine(Show(points));

		Array shades = new Shade[2];
		shades.SetValue(Shade.Light, 0);
		Console.WriteLine(Show(shades) + " " + shades.GetValue(0)!.GetType());

		Array maybe = new int?[2];
		maybe.SetValue(4, 0);
		Console.WriteLine(Show(maybe) + " " + maybe.GetValue(0)!.GetType() + " " + (maybe.GetValue(1) == null));

		Array wide = new long?[] { null, 5 };
		wide.SetValue(long.MaxValue, 0);
		wide.SetValue(null, 1);
		Array small = new byte?[] { 1, null };
		small.SetValue((byte)200, 1);
		Array maybePoints = new Point?[2];
		maybePoints.SetValue(new Point { X = 6, Y = 7 }, 1);
		Console.WriteLine(Show(wide) + " " + Show(small) + " " + Show(maybePoints) + " " + maybePoints.GetValue(1)!.GetType() + " " + ((Point?[])maybePoints)[1]!.Value.Y);

		Array pairs = new System.Collections.Generic.KeyValuePair<string, int>[2];
		pairs.SetValue(new System.Collections.Generic.KeyValuePair<string, int>("k", 1), 0);
		Console.WriteLine(Show(pairs) + " " + ((System.Collections.Generic.KeyValuePair<string, int>)pairs.GetValue(0)!).Key);

		Array objects = new object?[] { 1, "two", null };
		objects.SetValue(3.5, 2);
		Console.WriteLine(Show(objects));

		Array rows = new int[][] { new[] { 1 }, new[] { 2, 3 } };
		Console.WriteLine(((int[])rows.GetValue(1)!).Length);
		rows.SetValue(new int[4], 0);
		Console.WriteLine(((int[][])rows)[0].Length);

		Console.WriteLine("-- the non generic list of an array");
		IList list = new[] { 1.5, 2.5 };
		list[1] = 4.0;
		Console.WriteLine(list[0] + " " + list[1] + " " + Try(() => list[0] = "x") + " " + Try(() => _ = list[2]) + " " + Try(() => list[-1] = 1.0));
		IList structs = new Point[1];
		structs[0] = null;
		Console.WriteLine(structs[0]);

		Console.WriteLine("-- more dimensions");
		Array grid = new int[2, 3] { { 1, 2, 3 }, { 4, 5, 6 } };
		Console.WriteLine(grid.GetValue(1, 2) + " " + grid.GetValue(0, 0) + " " + grid.GetValue(new[] { 1, 0 }));
		grid.SetValue(9, 0, 1);
		grid.SetValue(8, new[] { 1, 1 });
		Console.WriteLine(Walk(grid, new int[2], 0));

		Array cube = new string?[2, 2, 2];
		cube.SetValue("x", 1, 0, 1);
		cube.SetValue("y", new[] { 0, 1, 0 });
		Console.WriteLine(cube.GetValue(1, 0, 1) + " " + (cube.GetValue(0, 0, 0) == null) + " " + Walk(cube, new int[3], 0));

		Array pointGrid = new Point[1, 2];
		pointGrid.SetValue(new Point { X = 3, Y = 4 }, 0, 1);
		pointGrid.SetValue(null, 0, 0);
		Console.WriteLine(Walk(pointGrid, new int[2], 0));

		Array four = new long[1, 2, 1, 2];
		four.SetValue(5L, 0, 1, 0, 1);
		Console.WriteLine(Walk(four, new int[4], 0) + " " + four.GetValue(0, 1, 0, 1));

		Console.WriteLine("-- errors");
		Console.WriteLine(Try(() => numbers.GetValue(3)) + " " + Try(() => numbers.GetValue(-1)) + " " + Try(() => numbers.SetValue(1, 3)));
		Console.WriteLine(Try(() => numbers.SetValue("text", 0)) + " " + Try(() => words.SetValue(1, 0)) + " " + Try(() => points.SetValue(1, 0)));
		Console.WriteLine(Try(() => numbers.GetValue(0, 0)) + " " + Try(() => grid.GetValue(0)) + " " + Try(() => grid.SetValue(1, 0)) + " " + Try(() => grid.GetValue(0, 0, 0)));
		Console.WriteLine(Try(() => grid.GetValue(2, 0)) + " " + Try(() => grid.GetValue(0, 3)) + " " + Try(() => grid.SetValue(1, 0, -1)) + " " + Try(() => grid.SetValue("x", 0, 0)));
		Console.WriteLine(Try(() => grid.GetValue((int[])null!)) + " " + Try(() => grid.GetValue(new[] { 1 })) + " " + Try(() => grid.SetValue(1, new[] { 1, 2, 3 })));
	}
}
