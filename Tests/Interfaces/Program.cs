using System;
using System.Collections;
using System.Collections.Generic;

// Interfaces: dispatch on classes and structs, explicit implementations, inheritance, generics and iterators.
internal interface INamed
{
	string Name { get; }
}

internal interface IAnimal : INamed
{
	string Sound();
	int Legs { get; }
}

internal interface IPet
{
	string Owner { get; set; }
	string Sound();
}

internal class Dog : IAnimal, IPet
{
	public string Name => "dog";
	public virtual string Sound() => "woof";
	public int Legs => 4;
	public string Owner { get; set; } = "nobody";
}

internal class Puppy : Dog
{
	public override string Sound() => "yip";
}

internal class Parrot : IAnimal, IPet
{
	public string Name => "parrot";
	public int Legs => 2;
	public string Owner { get; set; } = "pirate";

	// different implementations for the two interfaces
	string IAnimal.Sound() => "squawk";
	string IPet.Sound() => "hello";
}

internal interface ICounter
{
	int Count { get; }
	void Increment();
}

internal struct StructCounter : ICounter
{
	private int count;

	public int Count => count;
	public void Increment() => ++count;
}

internal sealed class ClassCounter : ICounter
{
	public int Count { get; private set; }
	public void Increment() => Count += 2;
}

internal struct Version : IComparable<Version>, IEquatable<Version>
{
	public int Major;
	public int Minor;

	public Version(int major, int minor)
	{
		Major = major;
		Minor = minor;
	}

	public int CompareTo(Version other) => Major != other.Major ? Major - other.Major : Minor - other.Minor;
	public bool Equals(Version other) => Major == other.Major && Minor == other.Minor;
}

internal sealed class Resource : IDisposable
{
	private readonly string name;

	public Resource(string name)
	{
		this.name = name;
		Console.WriteLine("open " + name);
	}

	public void Dispose() => Console.WriteLine("close " + name);
}

internal sealed class Range : IEnumerable<int>
{
	private readonly int start;
	private readonly int end;

	public Range(int start, int end)
	{
		this.start = start;
		this.end = end;
	}

	public IEnumerator<int> GetEnumerator() => new Enumerator(start, end);
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	private sealed class Enumerator : IEnumerator<int>
	{
		private readonly int end;
		private int current;

		public Enumerator(int start, int end)
		{
			current = start - 1;
			this.end = end;
		}

		public int Current => current;
		object? IEnumerator.Current => current;
		public bool MoveNext() => ++current < end;
		public void Reset() => throw new NotSupportedException();
		public void Dispose() => Console.WriteLine("enumerator disposed");
	}
}

internal static class Program
{
	private static void Describe(IAnimal animal)
	{
		Console.WriteLine(animal.Name + " says " + animal.Sound() + " on " + animal.Legs.ToString() + " legs");
	}

	private static void Count<T>(ref T counter, int times) where T : ICounter
	{
		for (int i = 0; i < times; ++i) counter.Increment();
	}

	private static void CountBoxed(ICounter counter, int times)
	{
		for (int i = 0; i < times; ++i) counter.Increment();
	}

	private static T Largest<T>(T[] values) where T : IComparable<T>
	{
		T largest = values[0];
		for (int i = 1; i < values.Length; ++i)
		{
			if (values[i].CompareTo(largest) > 0) largest = values[i];
		}
		return largest;
	}

	private static IEnumerable<int> Squares(int count)
	{
		for (int i = 1; i <= count; ++i) yield return i * i;
	}

	private static IEnumerator<string> Words()
	{
		yield return "one";
		yield return "two";
		try
		{
			yield return "three";
		}
		finally
		{
			Console.WriteLine("iterator finally");
		}
	}

	private static int Sum(IEnumerable<int> values)
	{
		int sum = 0;
		foreach (int value in values) sum += value;
		return sum;
	}

	private static int Main()
	{
		IAnimal[] animals = { new Dog(), new Puppy(), new Parrot() };
		foreach (IAnimal animal in animals) Describe(animal);

		foreach (IAnimal animal in animals)
		{
			IPet pet = (IPet)animal;
			if (animal is Dog) pet.Owner = "Alice";
			Console.WriteLine(pet.Owner + ": " + pet.Sound());
		}

		INamed named = animals[1];
		Console.WriteLine(named.Name);
		object boxedAnimal = animals[2];
		Console.WriteLine(boxedAnimal is IPet);
		Console.WriteLine(boxedAnimal is IDisposable);
		Console.WriteLine(boxedAnimal as IDisposable == null);
		Console.WriteLine(((INamed)boxedAnimal).Name);

		// constrained calls work on the struct itself, interface calls on a boxed copy
		StructCounter structCounter = default;
		Count(ref structCounter, 5);
		Console.WriteLine(structCounter.Count);
		CountBoxed(structCounter, 5);
		Console.WriteLine(structCounter.Count);

		ICounter boxed = structCounter;
		CountBoxed(boxed, 3);
		Console.WriteLine(boxed.Count);
		Console.WriteLine(structCounter.Count);

		ClassCounter classCounter = new ClassCounter();
		Count(ref classCounter, 5);
		CountBoxed(classCounter, 5);
		Console.WriteLine(classCounter.Count);

		// generic interfaces
		Version[] versions = { new Version(1, 2), new Version(3, 0), new Version(2, 9), new Version(3, 0) };
		Version latest = Largest(versions);
		Console.WriteLine(latest.Major * 10 + latest.Minor);
		Console.WriteLine(Largest(new[] { 3, 9, 4 }));
		Console.WriteLine(Largest(new[] { "pear", "zebra", "apple" }));
		IEquatable<Version> equatable = versions[1];
		Console.WriteLine(equatable.Equals(versions[3]));
		Console.WriteLine(equatable.Equals(versions[0]));
		IComparable<int> comparable = 5;
		Console.WriteLine(comparable.CompareTo(7));

		// using and foreach over interfaces
		using (Resource outer = new Resource("outer"))
		using (new Resource("inner"))
		{
			Console.WriteLine("working");
		}

		Console.WriteLine(Sum(new Range(1, 5)));
		Console.WriteLine(Sum(Squares(4)));
		Console.WriteLine(Sum(new List<int> { 5, 6, 7 }));

		IEnumerator<string> words = Words();
		while (words.MoveNext()) Console.WriteLine(words.Current);
		words.Dispose();

		int early = 0;
		foreach (int square in Squares(100))
		{
			if (square > 50) break;
			early += square;
		}
		return early;
	}
}
