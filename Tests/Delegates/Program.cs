using System;
using System.Collections.Generic;

// Delegates: static and instance targets, lambdas, closures, generic delegates and delegates as data.
internal delegate int BinaryOperation(int left, int right);
internal delegate void Mutator(ref int value);
internal delegate T Factory<T>();

internal class Accumulator
{
	private int total;

	public Accumulator(int start)
	{
		total = start;
	}

	public int Add(int value)
	{
		total += value;
		return total;
	}

	public virtual string Describe() => "accumulator " + total.ToString();
}

internal sealed class NamedAccumulator : Accumulator
{
	public NamedAccumulator() : base(1000)
	{
	}

	public override string Describe() => "named " + base.Describe();
}

internal static class Program
{
	private static int Add(int left, int right) => left + right;
	private static int Multiply(int left, int right) => left * right;
	private static void Double(ref int value) => value *= 2;
	private static T Identity<T>(T value) => value;

	private static int Fold(int[] values, int seed, BinaryOperation operation)
	{
		int result = seed;
		foreach (int value in values) result = operation(result, value);
		return result;
	}

	private static List<T> Filter<T>(List<T> source, Predicate<T> predicate)
	{
		List<T> result = new List<T>();
		foreach (T item in source)
		{
			if (predicate(item)) result.Add(item);
		}
		return result;
	}

	private static Func<int> MakeCounter(int step)
	{
		int count = 0;
		return () => count += step;
	}

	private static Func<int, int> Compose(Func<int, int> first, Func<int, int> second) => value => second(first(value));

	private static Action[] MakeActions(List<string> log)
	{
		Action[] actions = new Action[3];
		for (int i = 0; i < actions.Length; ++i)
		{
			int captured = i; // one variable per iteration
			actions[i] = () => log.Add("action " + captured.ToString());
		}
		return actions;
	}

	private static int Main()
	{
		int[] values = { 1, 2, 3, 4, 5 };

		// static methods
		BinaryOperation operation = Add;
		Console.WriteLine(operation(3, 4));
		Console.WriteLine(Fold(values, 0, operation));
		operation = Multiply;
		Console.WriteLine(Fold(values, 1, operation));
		Console.WriteLine(operation.Invoke(6, 7));

		// lambdas without captured state
		Console.WriteLine(Fold(values, 0, (left, right) => left - right));
		Console.WriteLine(Fold(values, int.MinValue, (left, right) => left > right ? left : right));

		// instance methods
		Accumulator accumulator = new Accumulator(10);
		Func<int, int> add = accumulator.Add;
		add(5);
		add(6);
		Console.WriteLine(add(0));
		Console.WriteLine(add.Target == accumulator);

		// virtual methods are bound to the runtime type of the target
		Accumulator named = new NamedAccumulator();
		Func<string> describe = named.Describe;
		Console.WriteLine(describe());
		Func<string> toString = named.ToString;
		Console.WriteLine(toString());

		// closures
		Func<int> byTwo = MakeCounter(2);
		Func<int> byTen = MakeCounter(10);
		byTwo();
		byTwo();
		byTen();
		Console.WriteLine(byTwo() + byTen());

		int local = 5;
		Action<int> bump = amount => local += amount;
		bump(3);
		bump(4);
		Console.WriteLine(local);

		Func<int, int> pipeline = Compose(Compose(value => value + 1, value => value * 10), value => value - 3);
		Console.WriteLine(pipeline(4));

		List<string> log = new List<string>();
		Action[] actions = MakeActions(log);
		for (int i = actions.Length - 1; i >= 0; --i) actions[i]();
		foreach (string entry in log) Console.WriteLine(entry);

		// generic delegates over generic code
		List<int> numbers = new List<int>();
		for (int i = 1; i <= 12; ++i) numbers.Add(i);
		List<int> even = Filter(numbers, number => number % 2 == 0);
		int threshold = 8;
		List<int> large = Filter(even, number => number > threshold);
		Console.WriteLine(even.Count * 10 + large.Count);

		List<string> words = new List<string> { "kiwi", "fig", "banana", "plum" };
		List<string> shortWords = Filter(words, word => word.Length <= 4);
		Console.WriteLine(shortWords[0] + shortWords[1] + shortWords[2]);

		Func<string, string> identity = Identity;
		Factory<long> factory = () => 1L << 40;
		Comparison<int> descending = (left, right) => right - left;
		Console.WriteLine(identity("same"));
		Console.WriteLine(factory());
		Console.WriteLine(descending(1, 5));

		// ref parameters and null delegates
		Mutator mutator = Double;
		int number2 = 21;
		mutator(ref number2);
		Console.WriteLine(number2);

		Action? missing = null;
		missing?.Invoke();
		try
		{
			missing!();
		}
		catch (NullReferenceException)
		{
			Console.WriteLine("null delegate");
		}

		// delegates as fields of a table
		BinaryOperation[] table = { Add, Multiply, (left, right) => left % right };
		int result = 0;
		for (int i = 0; i < table.Length; ++i) result += table[i](17, 5);
		Console.WriteLine(result);
		Console.WriteLine(table[0].Equals(operation));
		operation = Add;
		Console.WriteLine(table[0].Equals(operation));

		return result;
	}
}
