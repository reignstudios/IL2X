// Delegates of methods that are found by reflection (MethodInfo.CreateDelegate, Delegate.CreateDelegate), of
// delegate types that are found at run time (Expression.GetDelegateType), and the searches of
// RuntimeReflectionExtensions. The types are published as reflectable (--reflect).
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;

namespace Model
{
	public delegate int Binary(int a, int b);
	public delegate string Namer(Shape shape);

	public interface IShape
	{
		double Area();
		string Describe(string prefix);
	}

	public abstract class Shape : IShape
	{
		protected Shape(string name) { Name = name; }

		public string Name { get; }
		public abstract double Area();
		public virtual string Describe(string prefix) => prefix + Name;
		public string Plain(string suffix) => Name + suffix;
		public virtual string Kind() => "shape";
	}

	public sealed class Circle : Shape
	{
		private readonly double radius;

		public Circle(double radius) : base("circle") { this.radius = radius; }

		public override double Area() => 3 * radius * radius;
		public override string Describe(string prefix) => base.Describe(prefix) + "!";
		public double Scale(double factor) => radius * factor;
		public new string Kind() => "round";
	}

	public class Square : Shape, IShape
	{
		private readonly double side;

		public Square(double side) : base("square") { this.side = side; }

		public override double Area() => side * side;
		string IShape.Describe(string prefix) => prefix + "a square of " + side;
	}

	public struct Point
	{
		public int X;
		public int Y;

		public Point(int x, int y) { X = x; Y = y; }

		public int Sum() => X + Y;
		public void Move(int by) { X += by; Y += by; }
		public override string ToString() => "(" + X + ", " + Y + ")";
	}

	public static class Tools
	{
		public static int Add(int a, int b) => a + b;
		public static int Subtract(int a, int b) => a - b;
		public static string Show(object value) => "<" + value + ">";
		public static string Repeat(string text, int count)
		{
			string result = "";
			for (int i = 0; i != count; ++i) result += text;
			return result;
		}
		public static void Log(double value, string unit) => Console.WriteLine("log: " + value + " " + unit);
		public static string Format(double value) => "value " + value;
		public static string NameOf(IShape shape) => shape.Describe("named ");
		public static long Wide(int value) => value;
		public static T Same<T>(T value) => value;
	}

	public sealed class Described : IReflectableType
	{
		public string Title { get; set; } = "described";
		public int Size => 3;
		public event EventHandler? Changed;

		public TypeInfo GetTypeInfo() => typeof(Described).GetTypeInfo();
		public void Raise() => Changed?.Invoke(this, EventArgs.Empty);
	}
}

// not reflectable: the program makes delegates of these methods itself, which is what describes them
internal static class Plain
{
	public static int Twice(int value) => 2 * value;
}

internal struct Counter
{
	public int Count;

	public int Next(int step) => Count += step;
}

internal static class Program
{
	private static void Main()
	{
		StaticMethods();
		InstanceMethods();
		VirtualMethods();
		ValueTypes();
		FirstArguments();
		Variance();
		MethodsOfDelegates();
		Failures();
		DelegateTypes();
		RuntimeSearches();
	}

	private static void Try(string what, Func<object?> action)
	{
		try
		{
			Console.WriteLine(what + ": " + (action() ?? "null"));
		}
		catch (Exception exception)
		{
			Console.WriteLine(what + ": " + exception.GetType().Name);
		}
	}

	private static void StaticMethods()
	{
		Console.WriteLine("-- static methods");
		MethodInfo add = typeof(Model.Tools).GetMethod("Add")!;
		MethodInfo subtract = typeof(Model.Tools).GetMethod("Subtract")!;

		var plain = (Func<int, int, int>)add.CreateDelegate(typeof(Func<int, int, int>));
		Console.WriteLine("Func: " + plain(3, 4));
		Console.WriteLine("target: " + (plain.Target ?? "null"));
		Console.WriteLine("method: " + plain.Method.Name + ", same: " + (plain.Method == add));

		var own = (Model.Binary)add.CreateDelegate(typeof(Model.Binary));
		Console.WriteLine("Binary: " + own(5, 6));

		var typed = subtract.CreateDelegate<Func<int, int, int>>();
		Console.WriteLine("generic form: " + typed(9, 4));

		Delegate withNull = add.CreateDelegate(typeof(Model.Binary), null);
		Console.WriteLine("null first argument: " + withNull.DynamicInvoke(1, 2));

		Delegate viaDelegate = Delegate.CreateDelegate(typeof(Model.Binary), subtract);
		Console.WriteLine("Delegate.CreateDelegate: " + ((Model.Binary)viaDelegate)(10, 3));

		Console.WriteLine("equal to one of the same method: " + plain.Equals(add.CreateDelegate(typeof(Func<int, int, int>))));
		Console.WriteLine("equal to a compiled one: " + plain.Equals(new Func<int, int, int>(Model.Tools.Add)));
		Console.WriteLine("equal to one of another method: " + plain.Equals(subtract.CreateDelegate(typeof(Func<int, int, int>))));
		Console.WriteLine("equal to one of another type: " + plain.Equals(own));

		var both = (Model.Binary)Delegate.Combine(own, viaDelegate)!;
		Console.WriteLine("combined: " + both(20, 5) + ", " + both.GetInvocationList().Length + " methods");

		var show = (Func<object, string>)typeof(Model.Tools).GetMethod("Show")!.CreateDelegate(typeof(Func<object, string>));
		Console.WriteLine("Show: " + show(12));

		var log = typeof(Model.Tools).GetMethod("Log")!.CreateDelegate<Action<double, string>>();
		log(1.5, "m");
	}

	private static void InstanceMethods()
	{
		Console.WriteLine("-- instance methods");
		var circle = new Model.Circle(2);
		MethodInfo scale = typeof(Model.Circle).GetMethod("Scale")!;
		MethodInfo plain = typeof(Model.Shape).GetMethod("Plain")!;

		var bound = (Func<double, double>)scale.CreateDelegate(typeof(Func<double, double>), circle);
		Console.WriteLine("Scale: " + bound(1.5));
		Console.WriteLine("target is the circle: " + ReferenceEquals(bound.Target, circle));
		Console.WriteLine("method: " + bound.Method.Name);
		Console.WriteLine("DynamicInvoke: " + bound.DynamicInvoke(2.5));

		var inherited = plain.CreateDelegate<Func<string, string>>(circle);
		Console.WriteLine("of the base class: " + inherited("?"));

		Delegate viaDelegate = Delegate.CreateDelegate(typeof(Func<string, string>), new Model.Square(3), plain);
		Console.WriteLine("Delegate.CreateDelegate: " + ((Func<string, string>)viaDelegate)("."));

		// the object is the first argument of the delegate
		var open = (Func<Model.Circle, double, double>)scale.CreateDelegate(typeof(Func<Model.Circle, double, double>));
		Console.WriteLine("open: " + open(new Model.Circle(10), 2) + ", target: " + (open.Target ?? "null"));
		Console.WriteLine("open, DynamicInvoke: " + open.DynamicInvoke(new Model.Circle(4), 0.5));

		var openBase = plain.CreateDelegate<Func<Model.Shape, string, string>>();
		Console.WriteLine("open, of the base class: " + openBase(new Model.Square(1), "#"));
		var openDerived = plain.CreateDelegate<Func<Model.Circle, string, string>>();
		Console.WriteLine("open, with a derived class: " + openDerived(circle, "+"));

		var hidden = typeof(Model.Circle).GetMethod("Kind", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.CreateDelegate<Func<string>>(circle);
		Console.WriteLine("the method that hides: " + hidden());
	}

	private static void VirtualMethods()
	{
		Console.WriteLine("-- virtual methods");
		var circle = new Model.Circle(2);
		var square = new Model.Square(3);
		MethodInfo describe = typeof(Model.Shape).GetMethod("Describe")!;
		MethodInfo area = typeof(Model.Shape).GetMethod("Area")!;
		MethodInfo kind = typeof(Model.Shape).GetMethod("Kind")!;

		Console.WriteLine("override: " + describe.CreateDelegate<Func<string, string>>(circle)("a "));
		Console.WriteLine("no override: " + describe.CreateDelegate<Func<string, string>>(square)("a "));
		Console.WriteLine("abstract, circle: " + area.CreateDelegate<Func<double>>(circle)());
		Console.WriteLine("abstract, square: " + area.CreateDelegate<Func<double>>(square)());
		Console.WriteLine("hidden by a new method: " + kind.CreateDelegate<Func<string>>(circle)());

		MethodInfo ofInterface = typeof(Model.IShape).GetMethod("Describe")!;
		Console.WriteLine("interface, circle: " + ofInterface.CreateDelegate<Func<string, string>>(circle)("the "));
		Console.WriteLine("interface, square: " + ofInterface.CreateDelegate<Func<string, string>>(square)("the "));
		Console.WriteLine("interface, area: " + typeof(Model.IShape).GetMethod("Area")!.CreateDelegate<Func<double>>(square)());

		var overridden = describe.CreateDelegate<Func<string, string>>(circle);
		Console.WriteLine("DynamicInvoke: " + overridden.DynamicInvoke("one "));
		Console.WriteLine("method of: " + overridden.Method.DeclaringType!.Name);
	}

	private static void ValueTypes()
	{
		Console.WriteLine("-- value types");
		object box = new Model.Point(3, 4);
		var sum = typeof(Model.Point).GetMethod("Sum")!.CreateDelegate<Func<int>>(box);
		var move = typeof(Model.Point).GetMethod("Move")!.CreateDelegate<Action<int>>(box);
		var text = typeof(Model.Point).GetMethod("ToString")!.CreateDelegate<Func<string>>(box);

		Console.WriteLine("Sum: " + sum());
		move(10);
		Console.WriteLine("after Move: " + sum() + " " + text() + " " + box);
		Console.WriteLine("target is the box: " + ReferenceEquals(sum.Target, box));
		Console.WriteLine("DynamicInvoke: " + sum.DynamicInvoke());
		Console.WriteLine("method: " + move.Method.Name);
	}

	private static void FirstArguments()
	{
		Console.WriteLine("-- a static method with its first argument");
		MethodInfo repeat = typeof(Model.Tools).GetMethod("Repeat")!;
		var closed = (Func<int, string>)repeat.CreateDelegate(typeof(Func<int, string>), "ab");
		Console.WriteLine("Repeat: " + closed(3));
		Console.WriteLine("target: " + closed.Target);
		Console.WriteLine("DynamicInvoke: " + closed.DynamicInvoke(2));

		var named = typeof(Model.Tools).GetMethod("NameOf")!.CreateDelegate<Func<string>>(new Model.Circle(1));
		Console.WriteLine("NameOf: " + named());

		var shown = typeof(Model.Tools).GetMethod("Show")!.CreateDelegate<Func<string>>("text");
		Console.WriteLine("Show: " + shown());
	}

	private static void Variance()
	{
		Console.WriteLine("-- types that fit without being the same");
		MethodInfo show = typeof(Model.Tools).GetMethod("Show")!;
		var ofString = show.CreateDelegate<Func<string, string>>();
		Console.WriteLine("takes an object, given a string: " + ofString("s"));
		var returnsObject = show.CreateDelegate<Func<string, object>>();
		Console.WriteLine("returns a string as an object: " + returnsObject("o"));

		MethodInfo nameOf = typeof(Model.Tools).GetMethod("NameOf")!;
		var namer = (Model.Namer)nameOf.CreateDelegate(typeof(Model.Namer));
		Console.WriteLine("takes an interface, given a class: " + namer(new Model.Square(2)));
		var ofCircle = nameOf.CreateDelegate<Func<Model.Circle, object>>();
		Console.WriteLine("both: " + ofCircle(new Model.Circle(1)));
	}

	private static void MethodsOfDelegates()
	{
		Console.WriteLine("-- the methods of delegates the program makes");
		Func<int, int> twice = Plain.Twice;
		var again = twice.Method.CreateDelegate<Func<int, int>>();
		Console.WriteLine("static: " + again(21) + ", equal: " + again.Equals(twice));
		Console.WriteLine("as an object: " + twice.Method.CreateDelegate(typeof(Converter<int, int>)).DynamicInvoke(4));

		int added = 100;
		Func<int, int> closure = value => value + added;
		var closed = (Func<int, int>)closure.Method.CreateDelegate(typeof(Func<int, int>), closure.Target);
		added = 200;
		Console.WriteLine("closure: " + closed(1) + ", equal: " + closed.Equals(closure));

		object counter = new Counter { Count = 5 };
		Func<int, int> next = ((Counter)counter).Next;
		var boxed = next.Method.CreateDelegate<Func<int, int>>(counter);
		Console.WriteLine("value type: " + boxed(2) + " " + boxed(2) + " " + ((Counter)counter).Count);
	}

	private static void Failures()
	{
		Console.WriteLine("-- what does not fit");
		MethodInfo add = typeof(Model.Tools).GetMethod("Add")!;
		MethodInfo show = typeof(Model.Tools).GetMethod("Show")!;
		MethodInfo wide = typeof(Model.Tools).GetMethod("Wide")!;
		MethodInfo scale = typeof(Model.Circle).GetMethod("Scale")!;
		MethodInfo plain = typeof(Model.Shape).GetMethod("Plain")!;
		var circle = new Model.Circle(1);

		Try("no type", () => add.CreateDelegate(null!));
		Try("not a delegate type", () => add.CreateDelegate(typeof(string)));
		Try("System.Delegate", () => add.CreateDelegate(typeof(Delegate)));
		Try("System.MulticastDelegate", () => add.CreateDelegate(typeof(MulticastDelegate)));
		Try("fewer parameters", () => add.CreateDelegate(typeof(Func<int, int>)));
		Try("more parameters", () => add.CreateDelegate(typeof(Func<int, int, int, int>)));
		Try("another parameter type", () => add.CreateDelegate(typeof(Func<int, long, int>)));
		Try("another return type", () => add.CreateDelegate(typeof(Func<int, int, long>)));
		Try("no return value", () => add.CreateDelegate(typeof(Action<int, int>)));
		Try("an int as an object", () => add.CreateDelegate(typeof(Func<int, int, object>)));
		Try("an object for an int", () => add.CreateDelegate(typeof(Func<object, int, int>)));
		Try("a long for an int", () => wide.CreateDelegate(typeof(Func<int, int>)));
		Try("an object as a string", () => show.CreateDelegate(typeof(Func<object, Model.Shape>)));
		Try("a static method with an object it does not take", () => add.CreateDelegate(typeof(Func<int, int, int>), "x"));
		Try("a static method with a value for its first argument", () => add.CreateDelegate(typeof(Func<int, int>), 1));
		Try("a static method with the wrong first argument", () => show.CreateDelegate(typeof(Func<int>), "x"));
		Try("an instance method without an object", () => scale.CreateDelegate(typeof(Func<double, double>)));
		Try("an instance method with an object of another class", () => scale.CreateDelegate(typeof(Func<double, double>), new Model.Square(1)));
		Try("an instance method with a string", () => plain.CreateDelegate(typeof(Func<string, string>), "x"));
		Try("an instance method with too many parameters", () => plain.CreateDelegate(typeof(Func<string, string, string>), circle));
		Try("open, with a base class", () => scale.CreateDelegate(typeof(Func<Model.Shape, double, double>)));
		Try("open, with an object", () => scale.CreateDelegate(typeof(Func<Model.Circle, double, double>), circle));

		Try("Delegate.CreateDelegate, no type", () => Delegate.CreateDelegate(null!, add));
		Try("Delegate.CreateDelegate, no method", () => Delegate.CreateDelegate(typeof(Model.Binary), (MethodInfo)null!));
		Try("Delegate.CreateDelegate, does not fit", () => Delegate.CreateDelegate(typeof(Model.Binary), show));
		Try("Delegate.CreateDelegate, does not fit, no exception", () => Delegate.CreateDelegate(typeof(Model.Binary), show, false));
		Try("Delegate.CreateDelegate, fits, no exception", () => Delegate.CreateDelegate(typeof(Model.Binary), add, false)!.DynamicInvoke(2, 2));
		Try("Delegate.CreateDelegate, wrong object, no exception", () => Delegate.CreateDelegate(typeof(Func<double, double>), "x", scale, false));
		Try("Delegate.CreateDelegate, not a delegate type, no exception", () => Delegate.CreateDelegate(typeof(int), add, false));
	}

	private static void DelegateTypes()
	{
		Console.WriteLine("-- delegate types by their types");
		Type binary = Expression.GetDelegateType(typeof(int), typeof(int), typeof(int));
		Console.WriteLine(binary + ", the Func: " + (binary == typeof(Func<int, int, int>)));
		Type action = Expression.GetDelegateType(typeof(double), typeof(string), typeof(void));
		Console.WriteLine(action);
		Console.WriteLine(Expression.GetDelegateType(typeof(void)) + " " + Expression.GetDelegateType(typeof(string)));
		Console.WriteLine(Expression.GetFuncType(typeof(double), typeof(string)) + " " + Expression.GetActionType(typeof(int), typeof(int)));
		Console.WriteLine("Action: " + (Expression.GetActionType() == typeof(Action)));
		Console.WriteLine("TryGetFuncType: " + Expression.TryGetFuncType(new[] { typeof(int), typeof(int) }, out Type? func) + " " + func);
		Console.WriteLine("TryGetFuncType, none: " + Expression.TryGetFuncType(new Type[0], out func) + " " + (func == null));
		Console.WriteLine("TryGetActionType: " + Expression.TryGetActionType(new[] { typeof(int) }, out Type? made) + " " + made);
		Try("no types", () => Expression.GetDelegateType());
		Try("no array", () => Expression.GetDelegateType(null!));
		Try("no type in the array", () => Expression.GetDelegateType(typeof(int), null!));
		Try("a Func that returns nothing", () => Expression.GetFuncType(typeof(int), typeof(void)));
		Try("a Func of no types", () => Expression.GetFuncType());

		// the way a binding calls a method it only knows by name: the types of the method make the delegate type
		Call(null, typeof(Model.Tools).GetMethod("Format")!, 2.5);
		Call(null, typeof(Model.Tools).GetMethod("Add")!, 30, 12);
		Call(null, typeof(Model.Tools).GetMethod("Log")!, 7.5, "kg");
		Call(new Model.Circle(3), typeof(Model.Shape).GetMethod("Area")!);
		Call(new Model.Circle(3), typeof(Model.Circle).GetMethod("Scale")!, 2.0);
		Call(new Model.Square(2), typeof(Model.Shape).GetMethod("Describe")!, "it is ");
	}

	private static void Call(object? target, MethodInfo method, params object?[] arguments)
	{
		ParameterInfo[] parameters = method.GetParameters();
		var types = new Type[parameters.Length + 1];
		for (int i = 0; i != parameters.Length; ++i) types[i] = parameters[i].ParameterType;
		types[parameters.Length] = method.ReturnType;

		Type delegateType = Expression.GetDelegateType(types);
		Delegate made = method.IsStatic ? method.CreateDelegate(delegateType) : method.CreateDelegate(delegateType, target);
		Console.WriteLine(method.Name + " as " + delegateType + ": " + (made.DynamicInvoke(arguments) ?? "nothing"));
	}

	private static void RuntimeSearches()
	{
		Console.WriteLine("-- RuntimeReflectionExtensions");
		var described = new Model.Described();
		IReflectableType reflectable = described;
		Type type = reflectable.GetTypeInfo();
		Console.WriteLine("type: " + type);

		PropertyInfo? title = type.GetRuntimeProperty("Title");
		Console.WriteLine("Title: " + title!.GetValue(described));
		title.SetValue(described, "changed");
		Console.WriteLine("Title: " + described.Title);
		Console.WriteLine("no property: " + (type.GetRuntimeProperty("Missing") == null));

		var names = new List<string>();
		foreach (PropertyInfo property in type.GetRuntimeProperties()) names.Add(property.Name);
		names.Sort(string.CompareOrdinal);
		Console.WriteLine("properties: " + string.Join(", ", names));

		names.Clear();
		foreach (MethodInfo method in typeof(Model.Tools).GetRuntimeMethods())
		{
			if (method.DeclaringType == typeof(Model.Tools) && !method.IsGenericMethod) names.Add(method.Name);
		}
		names.Sort(string.CompareOrdinal);
		Console.WriteLine("methods: " + string.Join(", ", names));

		names.Clear();
		foreach (FieldInfo field in typeof(Model.Point).GetRuntimeFields()) names.Add(field.Name);
		names.Sort(string.CompareOrdinal);
		Console.WriteLine("fields: " + string.Join(", ", names));
		Console.WriteLine("field: " + typeof(Model.Point).GetRuntimeField("X")!.FieldType);

		MethodInfo? repeat = typeof(Model.Tools).GetRuntimeMethod("Repeat", new[] { typeof(string), typeof(int) });
		Console.WriteLine("method: " + repeat!.Name + ", other parameters: " + (typeof(Model.Tools).GetRuntimeMethod("Repeat", new[] { typeof(string) }) == null));

		EventInfo? changed = type.GetRuntimeEvent("Changed");
		Console.WriteLine("event: " + changed!.Name + ", events: " + new List<EventInfo>(type.GetRuntimeEvents()).Count);

		Func<int, int, int> add = Model.Tools.Add;
		Console.WriteLine("GetMethodInfo: " + add.GetMethodInfo().Name);
		Console.WriteLine("base definition: " + typeof(Model.Tools).GetMethod("Add")!.GetRuntimeBaseDefinition()!.Name);

		Try("no type", () => RuntimeReflectionExtensions.GetRuntimeProperty(null!, "Title"));
		Try("no delegate", () => RuntimeReflectionExtensions.GetMethodInfo(null!));
	}
}
