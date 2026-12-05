using System;
using System.Collections.Generic;

// Generics: classes, structs, methods, constraints, statics per instantiation and nested instantiations.
internal sealed class Stack<T>
{
	private T[] items = new T[2];
	private int count;

	public static int Instances;

	public Stack()
	{
		++Instances;
	}

	public int Count => count;

	public void Push(T item)
	{
		if (count == items.Length) Array.Resize(ref items!, count * 2);
		items[count++] = item;
	}

	public T Pop()
	{
		if (count == 0) throw new InvalidOperationException("empty");
		T item = items[--count];
		items[count] = default!;
		return item;
	}

	public bool TryPeek(out T? item)
	{
		if (count == 0)
		{
			item = default;
			return false;
		}
		item = items[count - 1];
		return true;
	}
}

internal struct Pair<TFirst, TSecond>
{
	public TFirst First;
	public TSecond Second;

	public Pair(TFirst first, TSecond second)
	{
		First = first;
		Second = second;
	}

	public Pair<TSecond, TFirst> Swap() => new Pair<TSecond, TFirst>(Second, First);
	public override string ToString() => First!.ToString() + "/" + Second!.ToString();
}

internal class Node<T>
{
	public T Value;
	public Node<T>? Left;
	public Node<T>? Right;

	public Node(T value)
	{
		Value = value;
	}
}

internal sealed class Tree<T> where T : IComparable<T>
{
	private Node<T>? root;
	public int Count { get; private set; }

	public bool Add(T value)
	{
		if (root == null)
		{
			root = new Node<T>(value);
			++Count;
			return true;
		}

		Node<T> node = root;
		while (true)
		{
			int order = value.CompareTo(node.Value);
			if (order == 0) return false;
			if (order < 0)
			{
				if (node.Left == null) { node.Left = new Node<T>(value); break; }
				node = node.Left;
			}
			else
			{
				if (node.Right == null) { node.Right = new Node<T>(value); break; }
				node = node.Right;
			}
		}
		++Count;
		return true;
	}

	public void Visit(Action<T> visitor) => Visit(root, visitor);

	private static void Visit(Node<T>? node, Action<T> visitor)
	{
		if (node == null) return;
		Visit(node.Left, visitor);
		visitor(node.Value);
		Visit(node.Right, visitor);
	}
}

internal static class Cache<T>
{
	public static T? Value;
	public static int Writes;

	public static void Set(T value)
	{
		Value = value;
		++Writes;
	}
}

internal abstract class Converter<TFrom, TTo>
{
	public abstract TTo Convert(TFrom value);

	public TTo[] ConvertAll(TFrom[] values)
	{
		TTo[] result = new TTo[values.Length];
		for (int i = 0; i < values.Length; ++i) result[i] = Convert(values[i]);
		return result;
	}
}

internal sealed class LengthConverter : Converter<string, int>
{
	public override int Convert(string value) => value.Length;
}

internal static class Program
{
	private static void Swap<T>(ref T left, ref T right)
	{
		T temp = left;
		left = right;
		right = temp;
	}

	private static T Max<T>(T left, T right) where T : IComparable<T> => left.CompareTo(right) >= 0 ? left : right;

	private static bool AreEqual<T>(T left, T right) => left!.Equals(right);

	private static string Describe<T>(T value) => value == null ? "null" : value.ToString()!;

	private static int CountDefaults<T>(T[] values) where T : struct, IEquatable<T>
	{
		int count = 0;
		foreach (T value in values)
		{
			if (value.Equals(default(T))) ++count;
		}
		return count;
	}

	private static TResult[] Map<T, TResult>(List<T> source, Func<T, TResult> selector)
	{
		TResult[] result = new TResult[source.Count];
		for (int i = 0; i < source.Count; ++i) result[i] = selector(source[i]);
		return result;
	}

	private static Pair<T, T> Twice<T>(T value) => new Pair<T, T>(value, value);

	private static (int Min, int Max) Range(int[] values)
	{
		int min = values[0];
		int max = values[0];
		foreach (int value in values)
		{
			if (value < min) min = value;
			if (value > max) max = value;
		}
		return (min, max);
	}

	private static int Main()
	{
		Stack<int> numbers = new Stack<int>();
		for (int i = 1; i <= 5; ++i) numbers.Push(i * i);
		Console.WriteLine(numbers.Pop() + numbers.Pop());
		Console.WriteLine(numbers.Count);
		Console.WriteLine(numbers.TryPeek(out int top));
		Console.WriteLine(top);

		Stack<string> words = new Stack<string>();
		Console.WriteLine(words.TryPeek(out string? none));
		Console.WriteLine(none == null);
		words.Push("first");
		words.Push("second");
		words.Push("third");
		Console.WriteLine(words.Pop() + words.Pop() + words.Pop());
		new Stack<string>();
		Console.WriteLine(Stack<int>.Instances);
		Console.WriteLine(Stack<string>.Instances);
		Console.WriteLine(Stack<long>.Instances);

		Pair<int, string> pair = new Pair<int, string>(7, "seven");
		Pair<string, int> swapped = pair.Swap();
		Console.WriteLine(pair.ToString());
		Console.WriteLine(swapped.ToString());
		Console.WriteLine(Twice(Twice(3)).ToString());
		Console.WriteLine(new Pair<long, Pair<bool, char>>(1L << 40, new Pair<bool, char>(true, 'x')).ToString());

		int a = 1;
		int b = 2;
		Swap(ref a, ref b);
		string s = "s";
		string t = "t";
		Swap(ref s, ref t);
		Swap(ref pair.First, ref a);
		Console.WriteLine(a * 100 + b * 10 + pair.First);
		Console.WriteLine(s + t);

		Console.WriteLine(Max(3, 9));
		Console.WriteLine(Max(-3L, -9L));
		Console.WriteLine(Max("apple", "banana"));
		Console.WriteLine(Max('x', 'c'));
		Console.WriteLine(AreEqual(5, 5));
		Console.WriteLine(AreEqual("a", "b"));
		Console.WriteLine(AreEqual(pair, pair));
		Console.WriteLine(Describe(12));
		Console.WriteLine(Describe("text"));
		Console.WriteLine(Describe<string?>(null));
		Console.WriteLine(Describe(true));
		Console.WriteLine(CountDefaults(new[] { 0, 1, 0, 2 }));
		Console.WriteLine(CountDefaults(new[] { false, false, true }));
		// lists of value types, references and nested lists
		List<int> list = new List<int>();
		for (int i = 0; i < 20; ++i) list.Add(i);
		list.RemoveAt(0);
		list.Insert(3, 100);
		list[5] = -1;
		int sum = 0;
		foreach (int value in list) sum += value;
		Console.WriteLine(sum);
		Console.WriteLine(list.Count);

		string[] mapped = Map(list, value => (value * 2).ToString());
		Console.WriteLine(mapped[3] + "," + mapped[5] + "," + mapped[19]);
		long[] widened = Map(list, value => (long)value << 33);
		Console.WriteLine(widened[19]);

		List<List<string>> nested = new List<List<string>>();
		for (int i = 0; i < 3; ++i)
		{
			List<string> inner = new List<string>();
			for (int j = 0; j <= i; ++j) inner.Add(i.ToString() + j.ToString());
			nested.Add(inner);
		}
		foreach (List<string> inner in nested)
		{
			foreach (string text in inner) Console.Write(text + " ");
		}
		Console.WriteLine();

		List<Pair<int, string>> pairs = new List<Pair<int, string>>();
		pairs.Add(new Pair<int, string>(1, "one"));
		pairs.Add(new Pair<int, string>(2, "two"));
		Pair<int, string>[] array = pairs.ToArray();
		Console.WriteLine(array[1].Second + array.Length.ToString());

		// generic class with a constraint and a delegate
		Tree<int> tree = new Tree<int>();
		int[] keys = { 50, 20, 70, 20, 10, 60, 90, 50, 30 };
		foreach (int key in keys) tree.Add(key);
		Console.WriteLine(tree.Count);
		int order = 0;
		tree.Visit(value => order = order * 3 + value);
		Console.WriteLine(order);

		Tree<string> names = new Tree<string>();
		names.Add("m");
		names.Add("c");
		names.Add("x");
		names.Add("a");
		string joined = "";
		names.Visit(value => joined += value);
		Console.WriteLine(joined);

		// statics exist once per instantiation
		Cache<int>.Set(5);
		Cache<int>.Set(6);
		Cache<string>.Set("cached");
		Console.WriteLine(Cache<int>.Value + Cache<int>.Writes);
		Console.WriteLine(Cache<string>.Value + Cache<string>.Writes.ToString());
		Console.WriteLine(Cache<long>.Writes);

		// tuples
		(int min, int max) = Range(new[] { 4, -2, 9, 3 });
		var named = (Name: "tuple", Value: 3L << 32, Flag: true);
		Console.WriteLine(min * max);
		Console.WriteLine(named.Name + named.Value.ToString() + named.Flag.ToString());
		Console.WriteLine((1, "a").Equals((1, "a")));
		Console.WriteLine((1, "a").Equals((2, "a")));
		(a, b) = (b, a);
		Console.WriteLine(a * 10 + b);

		// generic base class with an abstract method
		Converter<string, int> converter = new LengthConverter();
		int[] lengths = converter.ConvertAll(new[] { "a", "bcd", "ef" });
		Console.WriteLine(lengths[0] * 100 + lengths[1] * 10 + lengths[2]);

		return tree.Count + list.Count;
	}
}
