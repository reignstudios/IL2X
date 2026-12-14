using System;
using System.Collections;
using System.Collections.Generic;

// Arrays of an element type that is only known at run time: Array.CreateInstance and Type.MakeArrayType.
// The array types of Model.Named are not used anywhere in the program: the project names them as reflectable
// (IL2XReflect), which is what makes them part of it.

namespace Model
{
	public class Item
	{
		public string Name = "";
		public override string ToString() => "item " + Name;
	}

	public struct Point
	{
		public int X, Y;
		public override string ToString() => X + "/" + Y;
	}

	public class Named
	{
		public int Number;
		public override string ToString() => "named " + Number;
	}
}

static class Program
{
	static string Describe(Array array) => array.GetType() + ", rank " + array.Rank + ", length " + array.Length;

	static string Try(Func<object?> create)
	{
		try
		{
			return create()?.ToString() ?? "null";
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}

	// what a serializer does with the elements it read
	static Array ToArray(Type elementType, IList values)
	{
		Array array = Array.CreateInstance(elementType, values.Count);
		values.CopyTo(array, 0);
		return array;
	}

	static void Main()
	{
		Console.WriteLine("-- one dimension");
		Array numbers = Array.CreateInstance(typeof(int), 3);
		Console.WriteLine(Describe(numbers) + ", " + (numbers is int[]) + " " + (numbers is long[]) + " " + (numbers.GetType() == typeof(int[])));
		int[] typed = (int[])numbers;
		typed[1] = 5;
		Console.WriteLine(string.Join(",", typed));

		Array words = Array.CreateInstance(typeof(string), 2);
		IList wordList = words;
		wordList[0] = "a";
		wordList[1] = "b";
		Console.WriteLine(Describe(words) + ", " + string.Join(",", (string[])words) + ", " + (words is object[]) + " " + (words is IEnumerable<string>));

		Array items = Array.CreateInstance(typeof(Model.Item), 2);
		((Model.Item[])items)[1] = new Model.Item { Name = "x" };
		Console.WriteLine(Describe(items) + ", " + (((Model.Item[])items)[0] == null) + ", " + ((IList)items)[1]);

		Array points = Array.CreateInstance(typeof(Model.Point), 2);
		((Model.Point[])points)[1].X = 4;
		Console.WriteLine(Describe(points) + ", " + ((IList)points)[0] + " " + ((IList)points)[1]);

		Array empty = Array.CreateInstance(typeof(double), 0);
		Console.WriteLine(Describe(empty) + ", " + (empty is double[]));

		Console.WriteLine("-- filled from lists");
		Console.WriteLine(string.Join(",", (int[])ToArray(typeof(int), new List<int> { 1, 2, 3 })));
		Console.WriteLine(string.Join(",", (string[])ToArray(typeof(string), new List<string> { "x", "y" })));
		Console.WriteLine(string.Join(",", (Model.Point[])ToArray(typeof(Model.Point), new List<Model.Point> { new Model.Point { X = 1, Y = 2 } })));
		var lists = (List<int>[])ToArray(typeof(List<int>), new List<List<int>> { new List<int> { 7 }, new List<int>() });
		Console.WriteLine(lists.Length + " " + lists[0][0] + " " + lists[1].Count);
		var rows = (int[][])ToArray(typeof(int[]), new List<int[]> { new[] { 1 }, new[] { 2, 3 } });
		Console.WriteLine(rows.GetType() + " " + rows[1][1]);

		Console.WriteLine("-- more dimensions");
		Array grid = Array.CreateInstance(typeof(int), 2, 3);
		((int[,])grid)[1, 2] = 7;
		Console.WriteLine(Describe(grid) + ", " + grid.GetLength(0) + "x" + grid.GetLength(1) + ", " + ((int[,])grid)[1, 2] + " " + ((int[,])grid)[0, 0]);
		Array cube = Array.CreateInstance(typeof(byte), 2, 3, 4);
		Console.WriteLine(Describe(cube) + ", " + (cube is byte[,,]) + ", " + cube.GetLength(2));
		Console.WriteLine(Describe(Array.CreateInstance(typeof(double), new[] { 4 })));
		Console.WriteLine(Describe(Array.CreateInstance(typeof(double), new[] { 2, 2 })));
		Console.WriteLine(Describe(Array.CreateInstance(typeof(string), new[] { 2, 1 }, new[] { 0, 0 })));
		Console.WriteLine(Describe(Array.CreateInstanceFromArrayType(typeof(long[]), 2)));

		Console.WriteLine("-- array types");
		Console.WriteLine(typeof(int).MakeArrayType() + " " + (typeof(int).MakeArrayType() == typeof(int[])) + " " + typeof(string).MakeArrayType().GetElementType()
			+ " " + typeof(int[]).MakeArrayType() + " " + (typeof(int[]).MakeArrayType() == typeof(int[][])));
		Console.WriteLine(typeof(int).MakeArrayType(2) + " " + (typeof(int).MakeArrayType(2) == typeof(int[,])) + " " + typeof(byte).MakeArrayType(3).GetArrayRank()
			+ " " + typeof(Model.Item).MakeArrayType().IsArray + " " + typeof(Model.Item).MakeArrayType().GetElementType());

		Console.WriteLine("-- array types the program only names as reflectable");
		Type named = typeof(Model.Named);
		Array made = Array.CreateInstance(named, 2);
		IList madeList = made;
		madeList[0] = new Model.Named { Number = 1 };
		Console.WriteLine(Describe(made) + ", " + madeList[0] + ", " + (madeList[1] == null) + ", " + (made is object[]) + " " + (made is IEnumerable<Model.Named>)
			+ " " + ((ICollection<Model.Named>)made).Count);
		foreach (object? element in made) Console.WriteLine(element ?? "null");
		Console.WriteLine(Describe(Array.CreateInstance(named, 2, 2)) + ", " + named.MakeArrayType() + " " + named.MakeArrayType(2) + " " + (named.MakeArrayType() == made.GetType()));
		Array jagged = Array.CreateInstance(named.MakeArrayType(), 3);
		Console.WriteLine(Describe(jagged) + ", " + jagged.GetType().GetElementType());
		Array ofLists = Array.CreateInstance(typeof(List<Model.Named>), 1);
		Console.WriteLine(Describe(ofLists));

		Console.WriteLine("-- errors");
		Console.WriteLine(Try(() => Array.CreateInstance(null!, 1)));
		Console.WriteLine(Try(() => Array.CreateInstance(typeof(int), -1)));
		Console.WriteLine(Try(() => Array.CreateInstance(typeof(int), 1, -1)));
		Console.WriteLine(Try(() => Array.CreateInstance(typeof(int), new int[0])));
		Console.WriteLine(Try(() => Array.CreateInstance(typeof(int), (int[])null!)));
		Console.WriteLine(Try(() => Array.CreateInstance(typeof(int), new[] { 1, -2 })));
		Console.WriteLine(Try(() => Array.CreateInstance(typeof(int), new[] { 1 }, new[] { 0, 0 })));
		Console.WriteLine(Try(() => Array.CreateInstance(typeof(void), 1)));
		Console.WriteLine(Try(() => Array.CreateInstanceFromArrayType(typeof(int), 1)));
		Console.WriteLine(Try(() => Array.CreateInstanceFromArrayType(typeof(int[,]), 1)));
		Console.WriteLine(Try(() => typeof(int).MakeArrayType(0)));
	}
}
