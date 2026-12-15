using System;
using System.Collections.Generic;

// Tuples of five and more elements (ValueTuple with up to seven elements and a rest), and the tuple classes
// (System.Tuple).
internal static class Program
{
	private static (int Id, string Name, double Weight, bool Active, char Grade) Five(int id)
	{
		return (id, "n" + id, id * 1.5, id % 2 == 0, (char)('A' + id));
	}

	private static (int, int, int, int, int, int) Six(int start) => (start, start + 1, start + 2, start + 3, start + 4, start + 5);

	private static (double X, double Y, double Z, double W, double A, double B, double C, double D, double E) Nine()
	{
		return (1, 2, 3, 4, 5, 6, 7, 8, 9);
	}

	private static string Try(Func<object> action)
	{
		try
		{
			return action().ToString()!;
		}
		catch (ArgumentException)
		{
			return "ArgumentException";
		}
	}

	private static int Main()
	{
		Console.WriteLine("-- five to seven");
		var five = Five(2);
		Console.WriteLine(five.Id + " " + five.Name + " " + five.Weight + " " + five.Active + " " + five.Grade);
		five.Name = "changed";
		var (id, name, weight, active, grade) = five;
		Console.WriteLine(id + " " + name + " " + weight + " " + active + " " + grade);
		Console.WriteLine(Five(3).Equals(Five(3)) + " " + Five(3).Equals(Five(4)) + " " + (Five(3) == Five(3)) + " " + (Five(3) != Five(4)));
		Console.WriteLine(Five(3).CompareTo(Five(4)) + " " + Five(4).CompareTo(Five(3)) + " " + Five(4).CompareTo(Five(4)));

		var six = Six(10);
		Console.WriteLine(six.Item1 + six.Item2 + six.Item3 + six.Item4 + six.Item5 + six.Item6);
		Console.WriteLine(six.Equals(Six(10)) + " " + six.Equals((object)Six(10)) + " " + six.Equals((object)Six(11)) + " " + six.Equals("text"));
		Console.WriteLine((10, 11, 12, 13, 14, 15).CompareTo((10, 11, 12, 13, 14, 16)) + " " + (10, 11, 12, 13, 14, 15).CompareTo((10, 11, 12, 13, 13, 99)));
		Console.WriteLine(six.GetHashCode() == Six(10).GetHashCode());

		var seven = (1, "two", 3L, 4.5f, '5', (byte)6, 7m);
		Console.WriteLine(seven.Item1 + " " + seven.Item2 + " " + seven.Item3 + " " + seven.Item4 + " " + seven.Item5 + " " + seven.Item6 + " " + seven.Item7);
		Console.WriteLine(seven.Equals((1, "two", 3L, 4.5f, '5', (byte)6, 7m)) + " " + seven.Equals((1, "two", 3L, 4.5f, '5', (byte)6, 8m)));
		Console.WriteLine(seven.CompareTo((1, "two", 3L, 4.5f, '5', (byte)6, 8m)));

		Console.WriteLine("-- eight and more");
		var eight = (1, 2, 3, 4, 5, 6, 7, 8);
		Console.WriteLine(eight.Item1 + " " + eight.Item7 + " " + eight.Item8 + " " + eight.Rest.Item1);
		var nine = Nine();
		Console.WriteLine(nine.X + " " + nine.C + " " + nine.D + " " + nine.E + " " + nine.Rest.Item2);
		nine.E = 90;
		Console.WriteLine(nine.Rest.Item2 + " " + nine.Equals(Nine()) + " " + Nine().Equals(Nine()) + " " + Nine().CompareTo(nine));
		var explicitRest = new ValueTuple<int, int, int, int, int, int, int, ValueTuple<string>>(1, 2, 3, 4, 5, 6, 7, new ValueTuple<string>("eight"));
		Console.WriteLine(explicitRest.Item8 + " " + explicitRest.Rest.Item1);
		object boxed = eight;
		Console.WriteLine((boxed is IComparable) + " " + (boxed is IEquatable<(int, int, int, int, int, int, int, int)>) + " " + (boxed is IEquatable<(int, int, int, int, int, int, int)>));
		Console.WriteLine(((IComparable)boxed).CompareTo((1, 2, 3, 4, 5, 6, 7, 9)) + " " + ((IComparable)boxed).CompareTo(null));
		Console.WriteLine(Try(() => ((IComparable)boxed).CompareTo(8)));

		Console.WriteLine("-- as keys");
		var byKey = new Dictionary<(int, int, int, int, int, int), string>();
		byKey[Six(0)] = "zero";
		byKey[Six(1)] = "one";
		byKey[Six(0)] = "zero again";
		Console.WriteLine(byKey.Count + " " + byKey[Six(0)] + " " + byKey[(1, 2, 3, 4, 5, 6)] + " " + byKey.ContainsKey(Six(2)));
		var list = new List<(int, string, int, int, int)> { (2, "b", 0, 0, 1), (1, "z", 0, 0, 0), (2, "a", 0, 0, 5), (2, "b", 0, 0, 0) };
		list.Sort();
		foreach (var item in list) Console.Write(item.Item1 + item.Item2 + item.Item5 + " ");
		Console.WriteLine();

		Console.WriteLine("-- tuple classes");
		Tuple<int, string> pair = Tuple.Create(1, "one");
		Console.WriteLine(pair.Item1 + " " + pair.Item2 + " " + pair);
		Console.WriteLine(pair.Equals(Tuple.Create(1, "one")) + " " + pair.Equals(Tuple.Create(1, "two")) + " " + pair.Equals(null) + " " + pair.Equals("one") + " " + (pair == Tuple.Create(1, "one")));
		Console.WriteLine(pair.GetHashCode() == new Tuple<int, string>(1, "one").GetHashCode());
		Console.WriteLine(Math.Sign(((IComparable)pair).CompareTo(Tuple.Create(1, "two"))) + " " + ((IComparable)pair).CompareTo(Tuple.Create(0, "zzz")) + " " + ((IComparable)pair).CompareTo(null));
		Console.WriteLine(Try(() => ((IComparable)pair).CompareTo(Tuple.Create(1, 2))));
		Console.WriteLine(Tuple.Create(7) + " " + Tuple.Create(1, 2, 3) + " " + Tuple.Create("a", 'b', 3.5, true) + " " + Tuple.Create<string?, object?>(null, null));
		Console.WriteLine(Tuple.Create(1, 2, 3, 4, 5) + " " + Tuple.Create(1, 2, 3, 4, 5, 6) + " " + Tuple.Create(1, 2, 3, 4, 5, 6, 7));
		var triple = new Tuple<string, int[], Tuple<int, int>>("t", new[] { 4, 5 }, Tuple.Create(6, 7));
		Console.WriteLine(triple.Item1 + " " + triple.Item2.Length + " " + triple.Item3.Item2 + " " + triple.Item3);
		var set = new HashSet<Tuple<int, int>> { Tuple.Create(1, 2), Tuple.Create(1, 2), Tuple.Create(2, 1) };
		Console.WriteLine(set.Count + " " + set.Contains(Tuple.Create(2, 1)) + " " + set.Contains(Tuple.Create(2, 2)));
		var sorted = new List<Tuple<int, string>> { Tuple.Create(2, "b"), Tuple.Create(1, "z"), Tuple.Create(2, "a") };
		sorted.Sort((left, right) => ((IComparable)left).CompareTo(right));
		foreach (Tuple<int, string> item in sorted) Console.Write(item + " ");
		Console.WriteLine();
		return 0;
	}
}
