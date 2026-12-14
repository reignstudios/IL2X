using System;
using System.Collections.Generic;
using System.Reflection;

// Type.GetType and Assembly.GetType with names that are only known when the program runs: they find the types
// the program has a runtime description of. Every type that is looked for here is one the program uses
// somewhere, or one it is published with as reflectable (Model.Named).

namespace Model
{
	public class Widget
	{
		public int Size = 3;
	}

	public class Outer
	{
		public class Inner
		{
			public class Deep { }
		}
	}

	public struct Point
	{
		public int X;
	}

	public enum Shade { Light, Dark }

	public interface IShape { }

	public class Pair<TKey, TValue> { }

	public class Named
	{
		public override string ToString() => "a Named";
	}
}

static class Program
{
	// what the program uses, so that it is there to be found
	static readonly Type[] used =
	{
		typeof(Model.Widget), typeof(Model.Outer.Inner), typeof(Model.Outer.Inner.Deep), typeof(Model.Point), typeof(Model.Shade), typeof(Model.IShape),
		typeof(int), typeof(string), typeof(Uri), typeof(List<>), typeof(Model.Pair<,>), typeof(Model.Widget[]), typeof(int[]), typeof(int[,]), typeof(string[][]),
		typeof(List<int>), typeof(Dictionary<string, Model.Widget>), typeof(List<Model.Pair<int, string>>), typeof(Model.Pair<int, string>[]), typeof(int?),
		typeof(Model.Widget[,])
	};

	// a generic type without type arguments prints its type parameters in .NET, which a compiled program does not have
	static string Show(Type? type) => type == null ? "null" : type.IsGenericTypeDefinition ? type.FullName! : type.ToString();

	static string Try(Func<Type?> action)
	{
		try
		{
			return Show(action());
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}

	static void ByName()
	{
		Console.WriteLine("-- by name");
		string[] names =
		{
			"Model.Widget", "Model.Outer+Inner", "Model.Outer+Inner+Deep", "Model.Point", "Model.Shade", "Model.IShape", "System.Int32", "System.String",
			"System.Collections.Generic.List`1", "Model.Pair`2", "Model.Widget, TypesByName", "Model.Widget, TypesByName, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",
			" Model.Widget", "Model.Widget ,TypesByName", "Model.Widget,typesbyname", "System.Int32, System.Private.CoreLib", "System.Int32, mscorlib", "System.Uri, System", "System.String, System.Runtime",
			"Model.Missing", "model.widget", "Widget", "Model.Widget, NoSuchAssembly", "System.Int32, TypesByName", "Model.Widget, System.Private.CoreLib", "Model.Outer.Inner", "Model.Outer+Missing"
		};
		foreach (string name in names) Console.WriteLine(name + " -> " + Show(Type.GetType(name)));

		Type widget = Type.GetType(names[0])!;
		Console.WriteLine(object.ReferenceEquals(widget, typeof(Model.Widget)) + " " + (Type.GetType(names[1]) == typeof(Model.Outer.Inner)) + " " + (Type.GetType(names[6]) == typeof(int))
			+ " " + (Type.GetType(names[8]) == typeof(List<>)) + " " + widget.Name + " " + widget.Namespace + " " + widget.IsClass + " " + Type.GetType(names[3])!.IsValueType + " " + Type.GetType(names[4])!.IsEnum
			+ " " + Type.GetType(names[5])!.IsInterface + " " + (widget.Assembly == typeof(Program).Assembly) + " " + ((Model.Widget)Activator.CreateInstance(typeof(Model.Widget))!).Size);
	}

	static void ArraysAndGenerics()
	{
		Console.WriteLine("-- arrays and generic types");
		string[] names =
		{
			"Model.Widget[]", "System.Int32[]", "System.Int32[,]", "System.String[][]", "Model.Widget[], TypesByName", "System.Int32[], System.Private.CoreLib",
			"System.Collections.Generic.List`1[System.Int32]", "System.Collections.Generic.List`1[[System.Int32, System.Private.CoreLib]]", "System.Collections.Generic.List`1[[System.Int32]]",
			"System.Collections.Generic.Dictionary`2[[System.String, System.Private.CoreLib],[Model.Widget, TypesByName]]",
			"System.Collections.Generic.Dictionary`2[[System.String, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e], [Model.Widget, TypesByName, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]], System.Private.CoreLib",
			"System.Collections.Generic.List`1[[Model.Pair`2[[System.Int32, System.Private.CoreLib],[System.String, System.Private.CoreLib]], TypesByName]]",
			"Model.Pair`2[System.Int32,System.String][]", "Model.Pair`2[[System.Int32, System.Private.CoreLib],[System.String, System.Private.CoreLib]][], TypesByName", "System.Nullable`1[System.Int32]",
			"System.Collections.Generic.List`1[Model.Missing]", "System.Collections.Generic.List`1[[System.Int32, NoSuchAssembly]]", "Model.Missing[]", "Model.Widget[", "System.Collections.Generic.List`1[[System.Int32", "Model.Widget]"
		};
		foreach (string name in names) Console.WriteLine(name + " -> " + Try(() => Type.GetType(name)));

		Console.WriteLine((Type.GetType(names[0]) == typeof(Model.Widget[])) + " " + (Type.GetType(names[2]) == typeof(int[,])) + " " + (Type.GetType(names[3]) == typeof(string[][]))
			+ " " + (Type.GetType(names[7]) == typeof(List<int>)) + " " + (Type.GetType(names[10]) == typeof(Dictionary<string, Model.Widget>)) + " " + (Type.GetType(names[11]) == typeof(List<Model.Pair<int, string>>))
			+ " " + (Type.GetType(names[13]) == typeof(Model.Pair<int, string>[])) + " " + (Type.GetType(names[14]) == typeof(int?)) + " " + Type.GetType(names[2])!.GetArrayRank() + " " + Show(Type.GetType(names[0])!.GetElementType())
			+ " " + (typeof(Model.Widget[,]).Assembly == typeof(Model.Widget).Assembly) + " " + (typeof(Model.Widget[]).Assembly == typeof(Program).Assembly) + " " + (typeof(int[,]).Assembly == typeof(int).Assembly));
	}

	static void Errors()
	{
		Console.WriteLine("-- errors and case");
		string[] names = { "Model.Widget", "Model.Missing", "Model.Widget, NoSuchAssembly", "Model.Missing, TypesByName", "System.Missing, System.Private.CoreLib", "model.widget", "MODEL.OUTER+inner", "SYSTEM.INT32", "model.WIDGET, TYPESBYNAME", "Model.Widget[" };
		foreach (string name in names)
		{
			Console.WriteLine(name + " -> " + Try(() => Type.GetType(name, true)) + " | " + Try(() => Type.GetType(name, false)) + " | " + Try(() => Type.GetType(name, true, true)) + " | " + Try(() => Type.GetType(name, false, true))
				+ " | " + Try(() => Type.GetType(name, true, false)));
		}

		string? none = null;
		Console.WriteLine(Try(() => Type.GetType(none!)) + " " + Try(() => Type.GetType(none!, false)) + " " + Try(() => Type.GetType(none!, true, true)) + " " + Try(() => Type.GetType(string.Concat("", ""))) + " " + Try(() => Type.GetType(string.Concat("", ""), true))
			+ " " + Try(() => Type.GetType(string.Concat(" ", ""), true)));

		// names the compiler reads where they are written
		Console.WriteLine(Show(Type.GetType("Model.Widget", true)) + " " + Show(Type.GetType("Model.Widget", false, false)) + " " + Show(Type.GetType("Model.Missing", false)) + " " + Try(() => Type.GetType("Model.Missing", true))
			+ " " + Show(Type.GetType("model.widget", false, true)) + " " + Show(Type.GetType("System.Int32[]")) + " " + Show(Type.GetType("System.Collections.Generic.List`1[System.Int32]", true)) + " " + Try(() => Type.GetType("Model.Widget, NoSuchAssembly", true)));

		Func<string, Type?> byDelegate = Type.GetType;
		Console.WriteLine(Show(byDelegate(names[0])) + " " + Show(byDelegate(names[1])) + " " + Show(byDelegate("System.Int32")));
	}

	static void InAssembly()
	{
		Console.WriteLine("-- in an assembly");
		Assembly program = typeof(Program).Assembly;
		Assembly core = typeof(int).Assembly;
		string[] names = { "Model.Widget", "Model.Outer+Inner", "Model.Pair`2", "Model.Widget[]", "Model.Pair`2[[System.Int32, System.Private.CoreLib],[System.String, System.Private.CoreLib]]", "System.Int32", "System.String", "Model.Missing", "model.widget", "SYSTEM.int32", "Program" };
		foreach (string name in names)
		{
			Console.WriteLine(name + " -> " + Try(() => program.GetType(name)) + " | " + Try(() => core.GetType(name)) + " | " + Try(() => program.GetType(name, true)) + " | " + Try(() => core.GetType(name, false))
				+ " | " + Try(() => program.GetType(name, false, true)) + " | " + Try(() => core.GetType(name, true, true)));
		}

		string? none = null;
		Console.WriteLine(Try(() => program.GetType("Model.Widget, TypesByName")) + " " + Try(() => program.GetType(none!)) + " " + Try(() => program.GetType(string.Concat("", ""))) + " " + Try(() => program.GetType(none!, true, true))
			+ " " + (Assembly.GetExecutingAssembly().GetType(names[0]) == typeof(Model.Widget)) + " " + (Assembly.Load("TypesByName").GetType(names[1], true) == typeof(Model.Outer.Inner)));

#pragma warning disable CS0618
		Assembly? partial = Assembly.LoadWithPartialName("TypesByName");
		Console.WriteLine((partial == program) + " " + (Assembly.LoadWithPartialName("NoSuchAssembly") == null) + " " + Try(() => Assembly.LoadWithPartialName(none!)!.GetType("x")));
#pragma warning restore CS0618
	}

	static void Reflectable()
	{
		Console.WriteLine("-- a type the program is published with");
		string name = string.Concat("Model.", "Named");
		Type named = Type.GetType(name, true)!;
		object created = Activator.CreateInstance(named)!;
		Console.WriteLine(named + " " + named.Name + " " + created + " " + (created.GetType() == named) + " " + (typeof(Program).Assembly.GetType(name) == named) + " " + (Type.GetType(name + ", TypesByName") == named));
	}

	static void Main()
	{
		Console.WriteLine(used.Length);
		ByName();
		ArraysAndGenerics();
		Errors();
		InAssembly();
		Reflectable();
	}
}
