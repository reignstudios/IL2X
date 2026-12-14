using System;
using System.Collections.Generic;
using System.Reflection;

// MethodInfo.MakeGenericMethod: a reflectable type lists its generic methods, and the instantiations of them
// that are part of the program can be made and called. An instantiation is part of the program when the
// program calls it somewhere, or when the program is published with it as reflectable: Describe<double>,
// Pair<string, int>, Kind<long> and Box<int>.Combine<string> are only named in the project file.

namespace Model
{
	[AttributeUsage(AttributeTargets.Method)]
	public sealed class NoteAttribute : Attribute
	{
		public NoteAttribute(string text) { Text = text; }
		public string Text { get; }
	}

	public class Util
	{
		public int Calls;

		[Note("echo")]
		public static T Echo<T>(T value) => value;

		public static string Describe<T>(T value, string label = "value") => label + " " + typeof(T).Name + ": " + value;

		public static Dictionary<TKey, TValue> Pair<TKey, TValue>(TKey key, TValue value) where TKey : notnull
		{
			return new Dictionary<TKey, TValue> { { key, value } };
		}

		public static int Count<T>(List<T> items) => items.Count;

		public static T[] Repeat<T>(T value, int count)
		{
			var result = new T[count];
			for (int i = 0; i != count; ++i) result[i] = value;
			return result;
		}

		public T Remember<T>(T value)
		{
			++Calls;
			return value;
		}

		public virtual string Kind<T>() => "Util of " + typeof(T).Name;

		public static void Fail<T>(T value) => throw new InvalidOperationException("failed with " + value);

		public static string Plain(int value) => "plain " + value;

		public static string Twice<T>(T value) => "one argument";
		public static string Twice<T, U>(T first, U second) => "two arguments";

		private static string Hidden<T>() => "hidden " + typeof(T).Name;

		public static string CallHidden() => Hidden<byte>();
	}

	public class Derived : Util
	{
		public override string Kind<T>() => "Derived of " + typeof(T).Name;
	}

	public struct Counter
	{
		public int Total;

		public int Add<T>(T value) where T : struct
		{
			Total += value.GetHashCode();
			return Total;
		}
	}

	public class Box<T>
	{
		public T Value = default!;

		public string Combine<U>(U other) => Value + "/" + other;
	}
}

internal static class Program
{
	private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

	private static void Main()
	{
		// what makes these instantiations part of the program
		Console.WriteLine("called: " + Model.Util.Echo(1) + " " + Model.Util.Echo("text") + " " + Model.Util.Count(new List<string> { "a" })
			+ " " + Model.Util.Repeat('x', 2).Length + " " + new Model.Util().Remember(2.5) + " " + new Model.Derived().Kind<int>()
			+ " " + Model.Util.Twice(1) + " " + Model.Util.Twice(1, "b") + " " + Model.Util.CallHidden() + " " + new Model.Counter().Add(3));
		try
		{
			Model.Util.Fail(1);
		}
		catch (InvalidOperationException exception)
		{
			Console.WriteLine("called: " + exception.Message);
		}

		Listing();
		Definitions();
		Instantiations();
		Calls();
		Published();
		Errors();
	}

	private static void Listing()
	{
		Console.WriteLine("-- listing");
		var lines = new List<string>();
		foreach (MethodInfo method in typeof(Model.Util).GetMethods(Declared))
		{
			lines.Add(method.Name + "/" + method.GetParameters().Length + " generic " + method.IsGenericMethod + " definition " + method.IsGenericMethodDefinition
				+ " open " + method.ContainsGenericParameters + (method.IsStatic ? " static" : " instance") + (method.IsPublic ? " public" : " private"));
		}
		lines.Sort(StringComparer.Ordinal);
		foreach (string line in lines) Console.WriteLine(line);

		Console.WriteLine("by name: " + (typeof(Model.Util).GetMethod("Echo") != null) + " " + (typeof(Model.Util).GetMethod("echo") != null)
			+ " " + (typeof(Model.Util).GetMethod("Hidden") != null) + " " + (typeof(Model.Util).GetMethod("Hidden", BindingFlags.NonPublic | BindingFlags.Static) != null));
		Console.WriteLine("inherited: " + (typeof(Model.Derived).GetMethod("Echo") != null) + " " + (typeof(Model.Derived).GetMethod("Remember") != null)
			+ " " + typeof(Model.Derived).GetMethod("Kind")!.DeclaringType + " " + typeof(Model.Derived).GetMethod("Kind", Declared)!.DeclaringType);
	}

	private static void Definitions()
	{
		Console.WriteLine("-- definitions");
		MethodInfo echo = typeof(Model.Util).GetMethod("Echo")!;
		Console.WriteLine(echo.Name + " of " + echo.DeclaringType + ": " + echo.MemberType + " " + echo.Attributes);
		Console.WriteLine("same object: " + (echo == typeof(Model.Util).GetMethod("Echo")) + " " + echo.Equals(typeof(Model.Util).GetMethod("Echo")));
		Console.WriteLine("definition of itself: " + (echo.GetGenericMethodDefinition() == echo));
		foreach (object attribute in echo.GetCustomAttributes(false)) Console.WriteLine("attribute: " + attribute.GetType().Name + " " + ((Model.NoteAttribute)attribute).Text);

		MethodInfo describe = typeof(Model.Util).GetMethod("Describe")!;
		ParameterInfo[] parameters = describe.GetParameters();
		Console.WriteLine("parameters: " + parameters[0].Name + " at " + parameters[0].Position + ", " + parameters[1].Name + " at " + parameters[1].Position);
		Console.WriteLine("label: " + parameters[1].ParameterType + " optional " + parameters[1].IsOptional + " default " + parameters[1].HasDefaultValue + " '" + parameters[1].DefaultValue + "'");
		Console.WriteLine("returns: " + describe.ReturnType + ", " + typeof(Model.Util).GetMethod("Count")!.ReturnType + ", " + typeof(Model.Util).GetMethod("Fail")!.ReturnType);

		MethodInfo plain = typeof(Model.Util).GetMethod("Plain")!;
		Console.WriteLine("plain: generic " + plain.IsGenericMethod + " definition " + plain.IsGenericMethodDefinition + " arguments " + plain.GetGenericArguments().Length);
	}

	private static void Instantiations()
	{
		Console.WriteLine("-- instantiations");
		MethodInfo echo = typeof(Model.Util).GetMethod("Echo")!;
		MethodInfo ofInt = echo.MakeGenericMethod(typeof(int));
		Console.WriteLine(ofInt);
		Console.WriteLine(ofInt.Name + " of " + ofInt.DeclaringType + ": generic " + ofInt.IsGenericMethod + " definition " + ofInt.IsGenericMethodDefinition
			+ " open " + ofInt.ContainsGenericParameters + " static " + ofInt.IsStatic + " public " + ofInt.IsPublic + " " + ofInt.Attributes);
		Console.WriteLine("returns " + ofInt.ReturnType + ", takes " + ofInt.GetParameters()[0].ParameterType + " " + ofInt.GetParameters()[0].Name);
		Console.WriteLine("arguments: " + ofInt.GetGenericArguments().Length + " " + ofInt.GetGenericArguments()[0]);
		Console.WriteLine("definition: " + (ofInt.GetGenericMethodDefinition() == echo) + " " + (ofInt == echo) + " " + ofInt.Equals(echo));
		Console.WriteLine("made twice: " + (ofInt == echo.MakeGenericMethod(typeof(int))) + " " + ofInt.Equals(echo.MakeGenericMethod(new[] { typeof(int) }))
			+ " " + (ofInt.GetHashCode() == echo.MakeGenericMethod(typeof(int)).GetHashCode()));
		Console.WriteLine("other arguments: " + (ofInt == echo.MakeGenericMethod(typeof(string))) + " " + echo.MakeGenericMethod(typeof(string)).ReturnType);
		foreach (object attribute in ofInt.GetCustomAttributes(false)) Console.WriteLine("attribute: " + ((Model.NoteAttribute)attribute).Text);

		MethodInfo count = typeof(Model.Util).GetMethod("Count")!.MakeGenericMethod(typeof(string));
		Console.WriteLine(count);
		Console.WriteLine("takes " + count.GetParameters()[0].ParameterType);
		MethodInfo repeat = typeof(Model.Util).GetMethod("Repeat")!.MakeGenericMethod(typeof(char));
		Console.WriteLine(repeat);
		Console.WriteLine("returns " + repeat.ReturnType);

		foreach (MethodInfo method in typeof(Model.Util).GetMethods())
		{
			if (method.Name != "Twice") continue;
			Type[] arguments = method.GetParameters().Length == 1 ? new[] { typeof(int) } : new[] { typeof(int), typeof(string) };
			MethodInfo made = method.MakeGenericMethod(arguments);
			Console.WriteLine(made + ": " + made.GetGenericArguments().Length + " type argument(s), " + made.Invoke(null, arguments.Length == 1 ? new object[] { 1 } : new object[] { 1, "b" }));
		}
	}

	private static void Calls()
	{
		Console.WriteLine("-- calls");
		Type util = typeof(Model.Util);
		Console.WriteLine(util.GetMethod("Echo")!.MakeGenericMethod(typeof(int)).Invoke(null, new object[] { 7 }));
		Console.WriteLine(util.GetMethod("Echo")!.MakeGenericMethod(typeof(string)).Invoke(null, new object[] { "seven" }));
		Console.WriteLine(util.GetMethod("Echo")!.MakeGenericMethod(typeof(string)).Invoke(null, new object?[] { null }) == null);
		Console.WriteLine(util.GetMethod("Count")!.MakeGenericMethod(typeof(string)).Invoke(null, new object[] { new List<string> { "a", "b", "c" } }));
		Console.WriteLine(new string((char[])util.GetMethod("Repeat")!.MakeGenericMethod(typeof(char)).Invoke(null, new object[] { 'z', 3 })!));

		var target = new Model.Util();
		MethodInfo remember = util.GetMethod("Remember")!.MakeGenericMethod(typeof(double));
		Console.WriteLine(remember.Invoke(target, new object[] { 1.25 }) + " after " + target.Calls + " call(s)");
		Console.WriteLine(remember.Invoke(target, new object[] { 3 }) + " after " + target.Calls + " call(s)");

		MethodInfo kind = util.GetMethod("Kind")!.MakeGenericMethod(typeof(int));
		Console.WriteLine(kind.Invoke(new Model.Util(), null) + ", " + kind.Invoke(new Model.Derived(), new object[0]));
		Console.WriteLine(util.GetMethod("Hidden", BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(typeof(byte)).Invoke(null, null));

		object counter = new Model.Counter { Total = 10 };
		MethodInfo add = typeof(Model.Counter).GetMethod("Add")!.MakeGenericMethod(typeof(int));
		Console.WriteLine(add.Invoke(counter, new object[] { 5 }) + " then " + add.Invoke(counter, new object[] { 6 }) + ", total " + ((Model.Counter)counter).Total);
	}

	private static void Published()
	{
		Console.WriteLine("-- published");
		Type util = typeof(Model.Util);
		MethodInfo describe = util.GetMethod("Describe")!.MakeGenericMethod(typeof(double));
		Console.WriteLine(describe);
		Console.WriteLine(describe.Invoke(null, new object[] { 2.5, "half" }));
		Console.WriteLine(describe.Invoke(null, new object[] { 2.5, describe.GetParameters()[1].DefaultValue! }));

		MethodInfo pair = util.GetMethod("Pair")!.MakeGenericMethod(typeof(string), typeof(int));
		Console.WriteLine(pair.ReturnType + " of " + pair.GetGenericArguments()[0] + " and " + pair.GetGenericArguments()[1]);
		var made = (Dictionary<string, int>)pair.Invoke(null, new object[] { "answer", 42 })!;
		Console.WriteLine(made.Count + " entry: " + made["answer"]);

		MethodInfo kind = util.GetMethod("Kind")!.MakeGenericMethod(typeof(long));
		Console.WriteLine(kind.Invoke(new Model.Util(), null) + ", " + kind.Invoke(new Model.Derived(), null));

		// the type of the box is one the program only knows by its name
		Type boxType = Type.GetType("Model.Box`1[System.Int32]", true)!;
		object box = Activator.CreateInstance(boxType)!;
		boxType.GetField("Value")!.SetValue(box, 12);
		MethodInfo combine = boxType.GetMethod("Combine")!;
		Console.WriteLine(combine.Name + " of " + combine.DeclaringType + ": definition " + combine.IsGenericMethodDefinition);
		MethodInfo combined = combine.MakeGenericMethod(typeof(string));
		Console.WriteLine(combined + ": " + combined.Invoke(box, new object[] { "twelve" }));
	}

	private static void Errors()
	{
		Console.WriteLine("-- errors");
		Type util = typeof(Model.Util);
		MethodInfo echo = util.GetMethod("Echo")!;
		MethodInfo ofInt = echo.MakeGenericMethod(typeof(int));
		MethodInfo plain = util.GetMethod("Plain")!;

		Try("no type arguments", () => echo.MakeGenericMethod());
		Try("too many type arguments", () => echo.MakeGenericMethod(typeof(int), typeof(int)));
		Try("null", () => echo.MakeGenericMethod(null!));
		Try("null type argument", () => echo.MakeGenericMethod(new Type[] { null! }));
		Try("of a method that is not generic", () => plain.MakeGenericMethod(typeof(int)));
		Try("of an instantiation", () => ofInt.MakeGenericMethod(typeof(int)));
		Try("definition of a method that is not generic", () => plain.GetGenericMethodDefinition());
		Try("calling a definition", () => echo.Invoke(null, new object[] { 1 }));
		Try("argument of another type", () => ofInt.Invoke(null, new object[] { "one" }));
		Try("too few arguments", () => ofInt.Invoke(null, new object[0]));
		Try("no target", () => util.GetMethod("Remember")!.MakeGenericMethod(typeof(double)).Invoke(null, new object[] { 1.0 }));
		Try("wrong target", () => util.GetMethod("Remember")!.MakeGenericMethod(typeof(double)).Invoke("text", new object[] { 1.0 }));
		Try("more than one Twice", () => util.GetMethod("Twice"));

		try
		{
			util.GetMethod("Fail")!.MakeGenericMethod(typeof(int)).Invoke(null, new object[] { 9 });
		}
		catch (TargetInvocationException exception)
		{
			Console.WriteLine("exception of the method: " + exception.InnerException!.GetType().Name + ", " + exception.InnerException.Message);
		}
	}

	private static void Try(string what, Func<object?> action)
	{
		try
		{
			Console.WriteLine(what + ": " + action());
		}
		catch (Exception exception)
		{
			Console.WriteLine(what + ": " + exception.GetType().Name);
		}
	}
}
