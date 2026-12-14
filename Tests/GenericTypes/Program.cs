// What a type says about the generic type it was made of: typeof(List<>), GetGenericTypeDefinition,
// GetGenericArguments and MakeGenericType among the instantiations the program has.
using System;
using System.Collections.Generic;

namespace Model
{
	public interface IShape<T>
	{
		T Size { get; }
	}

	public class Box<T>
	{
		public T? Value;

		public class Inner
		{
		}

		public struct Pair<U>
		{
			public T First;
			public U Second;
		}
	}

	public struct Cell<T> : IShape<T>
	{
		public T Size => default!;
	}

	public abstract class Shape<T> : IShape<T>
	{
		public abstract T Size { get; }
	}

	public sealed class Named : Box<string>, IShape<int>
	{
		public int Size => 1;
	}
}

internal static class Program
{
	private static void Main()
	{
		Definitions();
		Instantiations();
		Finding();
		Making();
		Errors();
	}

	// the name of a type as C# writes it
	private static string Text(Type type)
	{
		if (type.IsArray) return Text(type.GetElementType()!) + "[]";
		if (!type.IsGenericType) return type.Name;

		string name = type.Name;
		int tick = name.IndexOf('`');
		if (tick >= 0) name = name.Substring(0, tick);
		if (type.IsGenericTypeDefinition) return name + "<>";

		Type[] arguments = type.GetGenericArguments();
		string text = name + "<";
		for (int i = 0; i != arguments.Length; ++i) text += (i != 0 ? ", " : "") + Text(arguments[i]);
		return text + ">";
	}

	private static string Kind(Type type)
	{
		return (type.IsInterface ? "interface" : type.IsValueType ? "struct" : type.IsAbstract ? "abstract class" : "class")
			+ (type.IsGenericType ? " generic" : "") + (type.IsGenericTypeDefinition ? " definition" : "") + (type.IsConstructedGenericType ? " constructed" : "")
			+ (type.ContainsGenericParameters ? " open" : "");
	}

	private static void Definitions()
	{
		Console.WriteLine("-- definitions");
		Type[] definitions =
		{
			typeof(List<>), typeof(Dictionary<,>), typeof(IEnumerable<>), typeof(IDictionary<,>), typeof(Nullable<>), typeof(KeyValuePair<,>),
			typeof(Model.Box<>), typeof(Model.Box<>.Inner), typeof(Model.Box<>.Pair<>), typeof(Model.Cell<>), typeof(Model.Shape<>), typeof(Model.IShape<>)
		};
		foreach (Type definition in definitions)
		{
			Console.WriteLine(definition.FullName + " | " + definition.Name + " | " + definition.Namespace + " | " + Text(definition) + ": " + Kind(definition));
		}

		Console.WriteLine(typeof(List<>) == typeof(List<>));
		Console.WriteLine(typeof(List<>) == typeof(List<int>));
		Console.WriteLine((object)typeof(List<>) == typeof(List<int>).GetGenericTypeDefinition());
		Console.WriteLine(typeof(List<>).GetGenericTypeDefinition() == typeof(List<>));
		Console.WriteLine(typeof(Dictionary<,>).Equals(typeof(Dictionary<string, int>).GetGenericTypeDefinition()));
		Console.WriteLine(typeof(List<>).Assembly == typeof(List<int>).Assembly);
		Console.WriteLine(typeof(Model.Box<>).Assembly == typeof(Program).Assembly);
		Console.WriteLine(typeof(List<>).GenericTypeArguments.Length);
	}

	private static Type Hidden(object value) => value.GetType();

	private static void Instantiations()
	{
		Console.WriteLine("-- instantiations");
		Type[] types =
		{
			typeof(List<int>), typeof(List<string>), typeof(Dictionary<string, int>), typeof(Dictionary<int, List<string>>), typeof(int?), typeof(KeyValuePair<string, double>),
			typeof(IEnumerable<string>), typeof(Model.Box<int>), typeof(Model.Box<int>.Inner), typeof(Model.Box<int>.Pair<string>), typeof(Model.Cell<double>),
			typeof(Model.Shape<long>), typeof(Model.Named), typeof(List<int>[]), typeof(int[]), typeof(string), typeof(int), typeof(Func<int, string>), typeof(Action),
			Hidden(new List<Model.Cell<byte>>()), Hidden(new Dictionary<string, object>().Keys), Hidden(new Model.Cell<Model.Named>()), Hidden((1, "one"))
		};
		foreach (Type type in types)
		{
			string made = type.IsGenericType ? " of " + Text(type.GetGenericTypeDefinition()) + " with " + type.GetGenericArguments().Length + "/" + type.GenericTypeArguments.Length : "";
			Console.WriteLine(Text(type) + ": " + Kind(type) + made);
		}

		Console.WriteLine(Text(typeof(Model.Named).BaseType!) + " " + Text(typeof(Model.Named).BaseType!.GetGenericTypeDefinition()));
		Console.WriteLine(In<int>() + " " + In<string>() + " " + In<List<double>>());
	}

	// in generic code
	private static string In<T>()
	{
		return Text(typeof(T)) + "/" + Text(typeof(List<T>)) + "/" + (typeof(List<T>).GetGenericTypeDefinition() == typeof(List<>))
			+ "/" + Text(typeof(Dictionary<string, T>).GetGenericArguments()[1]);
	}

	// which instantiation of a generic interface a type implements
	private static string Implemented(Type type, Type definition)
	{
		if (type.IsInterface && type.IsGenericType && type.GetGenericTypeDefinition() == definition) return Text(type);
		string? found = null;
		foreach (Type implemented in type.GetInterfaces())
		{
			if (!implemented.IsGenericType || implemented.GetGenericTypeDefinition() != definition) continue;
			string text = Text(implemented);
			if (found == null || string.CompareOrdinal(text, found) < 0) found = text;
		}
		return found ?? "none";
	}

	private static bool IsNullable(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>);

	private static void Finding()
	{
		Console.WriteLine("-- finding");
		Type[] types = { typeof(List<int>), typeof(Dictionary<string, int>), typeof(Queue<string>), typeof(string), typeof(Model.Named), typeof(Model.Cell<double>), typeof(IList<long>), typeof(int) };
		foreach (Type type in types)
		{
			Console.WriteLine(Text(type) + ": " + Implemented(type, typeof(IEnumerable<>)) + " | " + Implemented(type, typeof(IList<>)) + " | "
				+ Implemented(type, typeof(IDictionary<,>)) + " | " + Implemented(type, typeof(Model.IShape<>)));
		}

		Console.WriteLine(IsNullable(typeof(int?)) + " " + IsNullable(typeof(int)) + " " + IsNullable(typeof(List<int>)) + " " + IsNullable(typeof(DayOfWeek?))
			+ " " + Text(Nullable.GetUnderlyingType(typeof(DayOfWeek?))!) + " " + Text(typeof(double?).GetGenericArguments()[0]));
	}

	private static Type Argument(Type type) => Environment.TickCount == int.MinValue ? typeof(object) : type;

	private static void Making()
	{
		Console.WriteLine("-- making");
		Type list = typeof(List<>).MakeGenericType(Argument(typeof(string)));
		Console.WriteLine(Text(list) + " " + (list == typeof(List<string>)) + " " + (list == typeof(List<int>)));
		Console.WriteLine(Text(typeof(List<>).MakeGenericType(Argument(typeof(int)))));
		Console.WriteLine(Text(typeof(Dictionary<,>).MakeGenericType(Argument(typeof(string)), Argument(typeof(int)))));
		Console.WriteLine(Text(typeof(Dictionary<,>).MakeGenericType(typeof(int), typeof(List<>).MakeGenericType(typeof(string)))));
		Console.WriteLine(Text(typeof(IEnumerable<>).MakeGenericType(Argument(typeof(string)))));
		Console.WriteLine(Text(typeof(Nullable<>).MakeGenericType(Argument(typeof(int)))) + " " + (typeof(Nullable<>).MakeGenericType(Argument(typeof(int))) == typeof(int?)));
		Console.WriteLine(Text(typeof(KeyValuePair<,>).MakeGenericType(typeof(string), typeof(double))));
		Console.WriteLine(Text(typeof(Model.Box<>.Pair<>).MakeGenericType(typeof(int), typeof(string))) + " " + Text(typeof(Model.Box<>.Inner).MakeGenericType(typeof(int))));
		Console.WriteLine(Text(typeof(Model.Cell<>).MakeGenericType(Argument(typeof(double)))));

		// what was made is the type: objects of it are instances
		object numbers = new List<int> { 1, 2, 3 };
		Console.WriteLine(typeof(List<>).MakeGenericType(Argument(typeof(int))).IsInstanceOfType(numbers) + " " + list.IsInstanceOfType(numbers)
			+ " " + typeof(IEnumerable<>).MakeGenericType(Argument(typeof(int))).IsAssignableFrom(numbers.GetType()));
		Console.WriteLine(Made<string>() + " " + Made<int>());
	}

	private static string Made<T>() => Text(typeof(List<>).MakeGenericType(typeof(T))) + (typeof(List<>).MakeGenericType(typeof(T)) == typeof(List<T>) ? "" : "?");

	private static string Fails(Action action)
	{
		try
		{
			action();
			return "nothing";
		}
		catch (Exception exception)
		{
			return exception.GetType().Name;
		}
	}

	private static void Errors()
	{
		Console.WriteLine("-- errors");
		Console.WriteLine(Fails(() => typeof(string).GetGenericTypeDefinition()));
		Console.WriteLine(Fails(() => typeof(int[]).GetGenericTypeDefinition()));
		Console.WriteLine(Fails(() => typeof(List<int>).MakeGenericType(typeof(int))));
		Console.WriteLine(Fails(() => typeof(string).MakeGenericType(typeof(int))));
		Console.WriteLine(Fails(() => typeof(List<>).MakeGenericType(typeof(int), typeof(int))));
		Console.WriteLine(Fails(() => typeof(Dictionary<,>).MakeGenericType(typeof(int))));
		Console.WriteLine(Fails(() => typeof(List<>).MakeGenericType(null!)));
		Console.WriteLine(Fails(() => typeof(List<>).MakeGenericType(new Type[] { null! })));
		Console.WriteLine(typeof(string).GetGenericArguments().Length + " " + typeof(int[]).GetGenericArguments().Length + " " + typeof(string).GenericTypeArguments.Length);
	}
}
