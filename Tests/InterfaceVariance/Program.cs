using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Variance of generic interfaces: an object that implements an interface with one type argument is used
// through the same interface with another (IEnumerable<string> as IEnumerable<object>).

class Animal
{
	public string Name;
	public Animal(string name) { Name = name; }
	public virtual string Describe() => "animal " + Name;
}

class Dog : Animal
{
	public Dog(string name) : base(name) { }
	public override string Describe() => "dog " + Name;
}

class Puppy : Dog
{
	public Puppy(string name) : base(name) { }
	public override string Describe() => "puppy " + Name;
}

interface IProducer<out T>
{
	T Produce();
	string Kind { get; }
}

interface IConsumer<in T>
{
	string Consume(T value);
}

interface IConverter<in TIn, out TOut>
{
	TOut Convert(TIn value);
}

interface IPair<out TFirst, TSecond>
{
	TFirst First { get; }
	TSecond Second { get; }
}

sealed class DogProducer : IProducer<Dog>
{
	private int count;
	public Dog Produce() => new Dog("made" + ++count);
	public string Kind => "class";
}

struct PuppyProducer : IProducer<Puppy>
{
	public string Prefix;
	public Puppy Produce() => new Puppy(Prefix + "pup");
	public string Kind => "struct";
}

sealed class AnimalConsumer : IConsumer<Animal>
{
	public string Consume(Animal value) => "consumed " + value.Describe();
}

sealed class ObjectConsumer : IConsumer<object>
{
	public string Consume(object value) => "object " + value;
}

sealed class AnimalToPuppy : IConverter<Animal, Puppy>
{
	public Puppy Convert(Animal value) => new Puppy("son of " + value.Name);
}

sealed class Pair<TFirst, TSecond> : IPair<TFirst, TSecond>
{
	public Pair(TFirst first, TSecond second) { First = first; Second = second; }
	public TFirst First { get; }
	public TSecond Second { get; }
}

sealed class ByName : IComparer<Animal>, IEqualityComparer<Animal>
{
	public int Compare(Animal x, Animal y) => string.CompareOrdinal(x.Name, y.Name);
	public bool Equals(Animal x, Animal y) => x.Name == y.Name;
	public int GetHashCode(Animal value) => value.Name.GetHashCode();
}

sealed class TwoKinds : IProducer<Dog>, IProducer<string>
{
	Dog IProducer<Dog>.Produce() => new Dog("two");
	string IProducer<string>.Produce() => "text";
	string IProducer<Dog>.Kind => "dogs";
	string IProducer<string>.Kind => "strings";
}

static class Program
{
	static void AddRange<T>(IList<T> target, IEnumerable<T> items)
	{
		foreach (T item in items) target.Add(item);
	}

	static string Join(IEnumerable<object> items)
	{
		string text = "";
		foreach (object item in items) text += (text.Length == 0 ? "" : ",") + item;
		return text;
	}

	static string Describe(IEnumerable<Animal> animals)
	{
		string text = "";
		using (IEnumerator<Animal> enumerator = animals.GetEnumerator())
		{
			while (enumerator.MoveNext()) text += (text.Length == 0 ? "" : ", ") + enumerator.Current.Describe();
		}
		return text;
	}

	static IEnumerable<Dog> Dogs()
	{
		yield return new Dog("yield1");
		yield return new Puppy("yield2");
	}

	static string Try(Func<object> cast)
	{
		try
		{
			return cast() == null ? "null" : "ok";
		}
		catch (InvalidCastException)
		{
			return "InvalidCastException";
		}
	}

	static void Collections()
	{
		Console.WriteLine("-- collections");
		var dogs = new List<Dog> { new Dog("rex"), new Puppy("bo") };
		IEnumerable<Animal> animals = dogs;
		Console.WriteLine(Describe(animals));
		Console.WriteLine(Describe(dogs.Where(dog => dog.Name.Length > 2)));
		Console.WriteLine(Describe(dogs.Select(dog => new Puppy(dog.Name + "2"))));
		Console.WriteLine(Describe(Dogs()));
		Console.WriteLine(Describe(new HashSet<Puppy> { new Puppy("set") }));
		Console.WriteLine(Describe(new Dictionary<string, Dog> { ["a"] = new Dog("value") }.Values));
		Console.WriteLine(Describe(new Queue<Dog>(dogs)));

		var all = new List<Animal> { new Animal("first") };
		AddRange(all, dogs);
		AddRange(all, dogs.Where(dog => dog is Puppy));
		Console.WriteLine(Describe(all));

		var strings = new List<string> { "a", "b", "c" };
		Console.WriteLine(Join(strings));
		Console.WriteLine(Join(strings.Select(text => text + text)));
		Console.WriteLine(Join(dogs.Select(dog => dog.Name)));
		Console.WriteLine(string.Join("|", (IEnumerable<object>)strings));

		IReadOnlyList<Animal> list = dogs;
		Console.WriteLine(list.Count + " " + list[1].Describe());
		IReadOnlyCollection<object> collection = dogs;
		Console.WriteLine(collection.Count);
		Console.WriteLine(animals.Count() + " " + animals.First().Describe() + " " + animals.Last().Describe());
		Console.WriteLine(animals.OfType<Puppy>().Count() + " " + animals.Cast<Dog>().Count());

		IEnumerable<IEnumerable<object>> nested = new List<List<string>> { strings, new List<string> { "x" } };
		foreach (IEnumerable<object> inner in nested) Console.WriteLine(Join(inner));
		IEnumerable<IEnumerable<object>> arrays = new IEnumerable<string>[] { strings, new[] { "y", "z" } };
		foreach (IEnumerable<object> inner in arrays) Console.WriteLine(Join(inner));

		IEnumerable plain = dogs;
		int count = 0;
		foreach (object item in plain) ++count;
		Console.WriteLine(count);
	}

	static void Casts()
	{
		Console.WriteLine("-- casts");
		object dogs = new List<Dog> { new Dog("rex") };
		object numbers = new List<int> { 1, 2 };
		object objects = new List<object> { "text" };
		Console.WriteLine(dogs is IEnumerable<Animal>);
		Console.WriteLine(dogs is IEnumerable<object>);
		Console.WriteLine(dogs is IEnumerable<Dog>);
		Console.WriteLine(dogs is IEnumerable<Puppy>);
		Console.WriteLine(dogs is IEnumerable<string>);
		Console.WriteLine(dogs is IReadOnlyList<Animal>);
		Console.WriteLine(dogs is IList<Animal>);
		Console.WriteLine(dogs is ICollection<Animal>);
		Console.WriteLine(numbers is IEnumerable<object>);
		Console.WriteLine(numbers is IEnumerable<int>);
		Console.WriteLine(numbers is IEnumerable<IComparable>);
		Console.WriteLine(objects is IEnumerable<string>);
		Console.WriteLine(objects is IEnumerable<object>);
		Console.WriteLine(Try(() => (IEnumerable<Animal>)dogs));
		Console.WriteLine(Try(() => (IEnumerable<Puppy>)dogs));
		Console.WriteLine(Try(() => (IEnumerable<object>)numbers));
		Console.WriteLine(Try(() => dogs as IEnumerable<Puppy>));
		Console.WriteLine(Try(() => dogs as IEnumerable<object>));
		Console.WriteLine(Describe((IEnumerable<Animal>)dogs));
	}

	static void Own()
	{
		Console.WriteLine("-- interfaces of the program");
		IProducer<Animal> producer = new DogProducer();
		Console.WriteLine(producer.Produce().Describe() + " " + producer.Produce().Describe() + " " + producer.Kind);
		IProducer<object> anything = new DogProducer();
		Console.WriteLine(((Animal)anything.Produce()).Describe());

		object boxed = new PuppyProducer { Prefix = "boxed " };
		Console.WriteLine(boxed is IProducer<Animal>);
		Console.WriteLine(boxed is IProducer<Puppy>);
		Console.WriteLine(boxed is IProducer<string>);
		var animalProducer = (IProducer<Animal>)boxed;
		Console.WriteLine(animalProducer.Produce().Describe() + " " + animalProducer.Kind);

		IConsumer<Dog> consumer = new AnimalConsumer();
		Console.WriteLine(consumer.Consume(new Dog("in")));
		IConsumer<Puppy> puppies = new AnimalConsumer();
		Console.WriteLine(puppies.Consume(new Puppy("in")));
		IConsumer<string> texts = new ObjectConsumer();
		Console.WriteLine(texts.Consume("words"));
		object objectConsumer = new ObjectConsumer();
		object animalConsumer = new AnimalConsumer();
		Console.WriteLine(objectConsumer is IConsumer<Animal>);
		Console.WriteLine(animalConsumer is IConsumer<object>);
		Console.WriteLine(animalConsumer is IConsumer<Puppy>);
		Console.WriteLine(objectConsumer is IConsumer<int>);

		IConverter<Dog, Animal> converter = new AnimalToPuppy();
		Console.WriteLine(converter.Convert(new Dog("father")).Describe());
		object converterObject = new AnimalToPuppy();
		Console.WriteLine(converterObject is IConverter<Puppy, object>);
		Console.WriteLine(converterObject is IConverter<object, Puppy>);
		Console.WriteLine(converterObject is IConverter<Animal, string>);

		IPair<Animal, int> pair = new Pair<Dog, int>(new Dog("pair"), 7);
		Console.WriteLine(pair.First.Describe() + " " + pair.Second);
		object pairObject = new Pair<Dog, Dog>(new Dog("a"), new Dog("b"));
		Console.WriteLine(pairObject is IPair<Animal, Dog>);
		Console.WriteLine(pairObject is IPair<Animal, Animal>);

		object two = new TwoKinds();
		Console.WriteLine(((IProducer<Animal>)two).Kind + " " + ((IProducer<Animal>)two).Produce().Describe());
		Console.WriteLine(((IProducer<string>)two).Kind + " " + ((IProducer<string>)two).Produce());
		Console.WriteLine(two is IProducer<object>);
	}

	static void Comparers()
	{
		Console.WriteLine("-- comparers");
		var dogs = new List<Dog> { new Dog("rex"), new Puppy("bo"), new Dog("ace") };
		dogs.Sort(new ByName());
		Console.WriteLine(Describe(dogs));
		IComparer<Puppy> comparer = new ByName();
		Console.WriteLine(Math.Sign(comparer.Compare(new Puppy("a"), new Puppy("b"))));

		var set = new HashSet<Dog>(new ByName()) { new Dog("same"), new Puppy("same"), new Dog("other") };
		Console.WriteLine(set.Count);
		var lookup = new Dictionary<Dog, int>(new ByName());
		lookup[new Dog("key")] = 1;
		lookup[new Puppy("key")] = 2;
		Console.WriteLine(lookup.Count + " " + lookup[new Dog("key")]);
		Console.WriteLine(Describe(dogs.OrderByDescending(dog => dog, new ByName())));
		Console.WriteLine(dogs.Contains(new Puppy("ace"), new ByName()));

		IComparable<string> comparable = "b";
		Console.WriteLine(Math.Sign(comparable.CompareTo("a")));
	}

	static void Types()
	{
		Console.WriteLine("-- types");
		Console.WriteLine(typeof(IEnumerable<Animal>).IsAssignableFrom(typeof(List<Dog>)));
		Console.WriteLine(typeof(IEnumerable<Dog>).IsAssignableFrom(typeof(List<Animal>)));
		Console.WriteLine(typeof(IEnumerable<object>).IsAssignableFrom(typeof(IEnumerable<string>)));
		Console.WriteLine(typeof(IEnumerable<string>).IsAssignableFrom(typeof(IEnumerable<object>)));
		Console.WriteLine(typeof(IEnumerable<object>).IsAssignableFrom(typeof(List<int>)));
		Console.WriteLine(typeof(IConsumer<Dog>).IsAssignableFrom(typeof(AnimalConsumer)));
		Console.WriteLine(typeof(IConsumer<object>).IsAssignableFrom(typeof(AnimalConsumer)));
		Console.WriteLine(typeof(IProducer<Animal>).IsAssignableFrom(typeof(PuppyProducer)));
		Console.WriteLine(typeof(IProducer<Animal>).IsInstanceOfType(new DogProducer()));
		Console.WriteLine(Array.IndexOf(typeof(List<Dog>).GetInterfaces(), typeof(IEnumerable<Dog>)) >= 0);
		Console.WriteLine(Array.IndexOf(typeof(List<Dog>).GetInterfaces(), typeof(IEnumerable<Animal>)) >= 0);
		Console.WriteLine(typeof(List<Dog>).GetInterfaces().Length);
		Console.WriteLine(typeof(DogProducer).GetInterfaces().Length + " " + typeof(DogProducer).GetInterfaces()[0]);
	}

	static void Main()
	{
		Collections();
		Casts();
		Own();
		Comparers();
		Types();
	}
}
