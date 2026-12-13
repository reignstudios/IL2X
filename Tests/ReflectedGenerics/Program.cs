// Instantiations of generic types a program is published with as reflectable (--reflect, IL2XReflect in the
// project file): nothing in the program names them, a serializer or the like makes them from a generic type
// and type arguments it finds at run time (Type.MakeGenericType), creates them and calls their members.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Model
{
	public sealed class Item
	{
		public Item(string name, int count) { Name = name; Count = count; }

		public string Name { get; }
		public int Count { get; }
		public override string ToString() => Name + " x" + Count;
	}

	public sealed class Pair<TFirst, TSecond>
	{
		public TFirst First;
		public TSecond Second;

		public Pair() { First = default!; Second = default!; }
		public Pair(TFirst first, TSecond second) { First = first; Second = second; }

		public TSecond Other => Second;
		public Pair<TSecond, TFirst> Swap() => new Pair<TSecond, TFirst>(Second, First);
		public bool Holds(TFirst value) => EqualityComparer<TFirst>.Default.Equals(First, value);
		public override string ToString() => "(" + First + ", " + Second + ")";
	}

	public class Outer<T>
	{
		public sealed class Inner<U>
		{
			public T? Left;
			public U? Right;

			public string Describe() => typeof(T).Name + "/" + typeof(U).Name + ": " + Left + " " + Right;
		}
	}
}

internal static class Program
{
	private static string Names(Type[] types)
	{
		string result = "";
		foreach (Type type in types) result += (result.Length == 0 ? "" : ", ") + type.Name;
		return result;
	}

	private static string Items(object collection)
	{
		string result = "";
		foreach (object? item in (IEnumerable)collection) result += (result.Length == 0 ? "" : "; ") + item;
		return result;
	}

	private static void Lists()
	{
		Type type = typeof(List<>).MakeGenericType(typeof(Model.Item));
		Console.WriteLine("made: " + type + ", generic: " + type.IsGenericType + ", of " + type.GetGenericTypeDefinition().Name + " with " + Names(type.GetGenericArguments()));

		object list = Activator.CreateInstance(type)!;
		Console.WriteLine("created: " + (list.GetType() == type) + ", an IList: " + (list is IList));

		((IList)list).Add(new Model.Item("bolt", 4));
		type.GetMethod("Add")!.Invoke(list, new object[] { new Model.Item("nut", 9) });
		Console.WriteLine("Count: " + type.GetProperty("Count")!.GetValue(list) + ", [1]: " + type.GetProperty("Item")!.GetValue(list, new object[] { 1 }));
		Console.WriteLine("items: " + Items(list));

		ConstructorInfo constructor = type.GetConstructor(Type.EmptyTypes)!;
		object second = constructor.Invoke(null);
		Console.WriteLine("constructor without parameters: " + (second.GetType() == type) + ", Count: " + ((ICollection)second).Count);

		ConstructorInfo withCapacity = type.GetConstructor(new[] { typeof(int) })!;
		object third = withCapacity.Invoke(new object[] { 32 });
		Console.WriteLine("constructor with a capacity: " + type.GetProperty("Capacity")!.GetValue(third));

		type.GetMethod("Clear")!.Invoke(list, null);
		Console.WriteLine("after Clear: " + ((ICollection)list).Count);
	}

	private static void Dictionaries()
	{
		Type type = typeof(Dictionary<,>).MakeGenericType(typeof(string), typeof(Model.Item[]));
		Console.WriteLine("made: " + type + " with " + Names(type.GetGenericArguments()));

		object dictionary = Activator.CreateInstance(type)!;
		((IDictionary)dictionary).Add("screws", new[] { new Model.Item("short", 2), new Model.Item("long", 3) });
		((IDictionary)dictionary)["none"] = new Model.Item[0];
		Console.WriteLine("Count: " + type.GetProperty("Count")!.GetValue(dictionary)
			+ ", ContainsKey: " + type.GetMethod("ContainsKey")!.Invoke(dictionary, new object[] { "screws" })
			+ " " + type.GetMethod("ContainsKey")!.Invoke(dictionary, new object[] { "nails" }));

		var items = (Model.Item[])((IDictionary)dictionary)["screws"]!;
		Console.WriteLine("screws: " + items.Length + ", " + items[1]);
	}

	private static void OwnTypes()
	{
		Type type = typeof(Model.Pair<,>).MakeGenericType(typeof(long), typeof(string));
		Console.WriteLine("made: " + type);

		object pair = Activator.CreateInstance(type, 5L, "five")!;
		Console.WriteLine("created with arguments: " + pair);
		Console.WriteLine("First: " + type.GetField("First")!.GetValue(pair) + " (" + type.GetField("First")!.FieldType.Name + "), Other: " + type.GetProperty("Other")!.GetValue(pair));

		type.GetField("Second")!.SetValue(pair, "cinq");
		Console.WriteLine("Holds(5): " + type.GetMethod("Holds")!.Invoke(pair, new object[] { 5L }) + ", Holds(6): " + type.GetMethod("Holds")!.Invoke(pair, new object[] { 6L }));

		object swapped = type.GetMethod("Swap")!.Invoke(pair, null)!;
		Console.WriteLine("Swap: " + swapped + ", a " + swapped.GetType());

		object empty = Activator.CreateInstance(type)!;
		Console.WriteLine("created without arguments: " + empty);

		Type inner = typeof(Model.Outer<>.Inner<>).MakeGenericType(typeof(int), typeof(string));
		object nested = Activator.CreateInstance(inner)!;
		inner.GetField("Left")!.SetValue(nested, 7);
		inner.GetField("Right")!.SetValue(nested, "seven");
		Console.WriteLine("nested: " + inner.GetMethod("Describe")!.Invoke(nested, null));
	}

	private static void NotNamed()
	{
		// .NET makes any instantiation at run time; a compiled program only has the ones it uses and the ones
		// it was published with, and says how to add one that is missing
		bool compiled = !RuntimeFeature.IsDynamicCodeSupported;
		bool asExpected;
		try
		{
			Type type = typeof(Model.Pair<,>).MakeGenericType(typeof(byte), typeof(Model.Item));
			asExpected = !compiled && type.GetGenericArguments().Length == 2;
		}
		catch (NotSupportedException e)
		{
			asExpected = compiled && e.Message.Contains("--reflect \"Model.Pair`2[System.Byte,Model.Item]\"");
		}
		Console.WriteLine("an instantiation nothing names: " + (asExpected ? "as expected" : "not as expected"));
	}

	private static int Main()
	{
		Lists();
		Dictionaries();
		OwnTypes();
		NotNamed();
		return 0;
	}
}
