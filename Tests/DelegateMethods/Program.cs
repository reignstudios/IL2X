using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

// The methods delegates are made of, described at run time (Delegate.Method, parameters, attributes,
// DynamicInvoke), and a Nullable<T> as an object: its value in a box, or null.

internal enum Source
{
	Route = 1,
	Query = 2,
	Body = 3
}

[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class FromAttribute : Attribute
{
	public FromAttribute(Source source)
	{
		Source = source;
	}

	public FromAttribute(Source source, string name) : this(source)
	{
		Name = name;
	}

	public Source Source { get; }
	public string? Name { get; set; }
	public int Order;
}

[AttributeUsage(AttributeTargets.Method)]
internal sealed class RouteAttribute : Attribute
{
	public RouteAttribute(string template, params string[] verbs)
	{
		Template = template;
		Verbs = verbs;
	}

	public string Template { get; }
	public string[] Verbs { get; }
	public Type? Produces { get; set; }
	public object? Tag { get; set; }
	public double Weight { get; set; }
	public char Separator { get; set; }
	public long Limit { get; set; }
}

internal sealed class MarkerAttribute : Attribute
{
}

internal struct Money
{
	public int Cents;

	public Money(int cents)
	{
		Cents = cents;
	}

	public string Show(string currency) => (Cents / 100) + "." + (Cents % 100).ToString("00") + " " + currency;

	public override string ToString() => "Money(" + Cents + ")";
}

internal class Greeter
{
	private readonly string greeting;

	public Greeter(string greeting)
	{
		this.greeting = greeting;
	}

	public string Greet(string name, int times = 2, bool shout = false)
	{
		var text = new StringBuilder();
		for (int i = 0; i != times; ++i)
		{
			if (i != 0) text.Append(' ');
			text.Append(greeting).Append(' ').Append(name);
		}
		return shout ? text.ToString().ToUpperInvariant() : text.ToString();
	}

	public virtual string Kind() => "greeter";
}

internal sealed class LoudGreeter : Greeter
{
	public LoudGreeter() : base("HEY")
	{
	}

	public override string Kind() => "loud";
}

internal delegate string Formatter(int number, string? suffix);

internal static class Program
{
	private static int Main()
	{
		NullableBoxes();
		Descriptions();
		Attributes();
		Invocation();
		Lambdas();
		return 0;
	}

	// ---- Nullable<T> as an object ----

	private static object? AsObject<T>(T value) => value;

	private static string TypeOf(object? value) => value == null ? "null" : value.GetType().Name;

	private static T Back<T>(object? value) => (T)value!;

	private static bool Is<T>(object? value) => value is T;

	private static void NullableBoxes()
	{
		Console.WriteLine("-- nullable boxes --");
		int? five = 5;
		int? none = null;
		object? boxedFive = five;
		object? boxedNone = none;
		Console.WriteLine(TypeOf(boxedFive) + " " + TypeOf(boxedNone) + " " + (boxedNone == null) + " " + boxedFive);
		Console.WriteLine(TypeOf(AsObject(five)) + " " + TypeOf(AsObject(none)) + " " + TypeOf(AsObject<Money?>(new Money(250))) + " " + TypeOf(AsObject<Money?>(null)));
		Console.WriteLine((boxedFive is int) + " " + (boxedFive is int?) + " " + (boxedNone is int?) + " " + (boxedFive is long?) + " " + Is<int?>(boxedFive) + " " + Is<int?>(null)
			+ " " + Is<int?>(5L) + " " + Is<int>(boxedFive));

		int? back = (int?)boxedFive;
		int? backNone = (int?)boxedNone;
		Console.WriteLine(back.HasValue + " " + back.GetValueOrDefault() + " " + backNone.HasValue + " " + Back<int?>(7).GetValueOrDefault() + " " + Back<int?>(null).HasValue
			+ " " + Back<Money?>(new Money(120))!.Value.Show("EUR"));

		try
		{
			Back<int?>("text");
		}
		catch (InvalidCastException)
		{
			Console.WriteLine("string to int?: InvalidCastException");
		}

		try
		{
			Back<int?>(5L);
		}
		catch (InvalidCastException)
		{
			Console.WriteLine("long to int?: InvalidCastException");
		}

		// a method of object on a Nullable<T> works on the box
		Console.WriteLine(five.GetType().Name + " " + five.ToString() + " [" + none.ToString() + "] " + five.Equals(5) + " " + none.Equals(null) + " " + five.GetHashCode() + " " + none.GetHashCode());
		try
		{
			Console.WriteLine(none.GetType().Name);
		}
		catch (NullReferenceException)
		{
			Console.WriteLine("GetType of no value: NullReferenceException");
		}

		IComparable<int> comparable = five;
		IFormattable? formattable = (double?)1.5;
		Console.WriteLine(comparable.CompareTo(3) + " " + TypeOf(formattable) + " " + ((IComparable<int>?)none == null));

		object?[] mixed = { five, none, (Source?)Source.Query, (Source?)null, (Money?)new Money(1), (bool?)true };
		var text = new StringBuilder();
		foreach (object? item in mixed) text.Append(TypeOf(item)).Append('=').Append(item ?? "null").Append(' ');
		Console.WriteLine(text.ToString().TrimEnd());

		var list = new List<object?>();
		list.Add((long?)9);
		list.Add((long?)null);
		Console.WriteLine(list.Contains(9L) + " " + list.Contains(null) + " " + list.IndexOf(9L) + " " + string.Format("{0}|{1}|{2}", five, none, (char?)'c'));

		Console.WriteLine(Nullable.GetUnderlyingType(typeof(int?)) + " " + Nullable.GetUnderlyingType(typeof(Money?)) + " " + (Nullable.GetUnderlyingType(typeof(int)) == null)
			+ " " + (Nullable.GetUnderlyingType(typeof(string)) == null) + " " + (Nullable.GetUnderlyingType(typeof(int[])) == null) + " " + typeof(int?).Name + " " + typeof(int?).IsValueType
			+ " " + (typeof(int?).GetElementType() == null) + " " + typeof(int[]).GetElementType());
	}

	// ---- what a delegate says about its method ----

	[Route("/items/{id}", "GET", "HEAD", Produces = typeof(Money), Tag = 12, Weight = 0.5, Separator = ';', Limit = 5000000000L)]
	private static Money Price([From(Source.Route)] int id, [From(Source.Query, "q", Order = 3)] [Marker] string? filter, double factor = 1.5, Source source = Source.Body, string? note = null,
		int? limit = null, long big = long.MaxValue, char mark = 'x', bool flag = true, Money money = default)
	{
		return new Money((int)(id * 100 * factor) + (filter != null ? filter.Length : 0) + (limit ?? 0));
	}

	public static void Log(string message, object? detail)
	{
		Console.WriteLine("log: " + message + " " + (detail ?? "null"));
	}

	private static int Fail(int value)
	{
		if (value < 0) throw new InvalidOperationException("negative " + value);
		return value * 2;
	}

	private static string Suffix(int number, string? suffix) => number + (suffix ?? "?");

	private static string Describe(Delegate handler)
	{
		MethodInfo method = handler.Method;
		var text = new StringBuilder();
		text.Append(method.DeclaringType!.Name).Append('.').Append(method.Name).Append(" returns ").Append(method.ReturnType.Name)
			.Append(method.IsStatic ? " static" : " instance").Append(method.IsPublic ? " public" : " non-public").Append(" (");

		ParameterInfo[] parameters = method.GetParameters();
		for (int i = 0; i != parameters.Length; ++i)
		{
			ParameterInfo parameter = parameters[i];
			if (i != 0) text.Append(", ");
			text.Append(parameter.Position).Append(':').Append(parameter.ParameterType.Name).Append(' ').Append(parameter.Name);
			if (parameter.IsOptional) text.Append(" optional");
			if (parameter.HasDefaultValue) text.Append(" = ").Append(parameter.DefaultValue == null ? "null" : parameter.DefaultValue.GetType().Name + " " + parameter.DefaultValue);
			else text.Append(parameter.DefaultValue == DBNull.Value ? "" : " unexpected default");
		}
		return text.Append(')').ToString();
	}

	private static void Descriptions()
	{
		Console.WriteLine("-- descriptions --");
		Console.WriteLine(Describe(new Func<int, string?, double, Source, string?, int?, long, char, bool, Money, Money>(Price)));
		Console.WriteLine(Describe(new Action<string, object?>(Log)));
		Console.WriteLine(Describe(new Func<string, int, bool, string>(new Greeter("hello").Greet)));
		Console.WriteLine(Describe(new Func<string>(new LoudGreeter().Kind)));
		Console.WriteLine(Describe(new Func<string, string>(new Money(5).Show)));
		Console.WriteLine(Describe(new Formatter(Suffix)));
		Console.WriteLine(Describe(new Func<string>(new Money(7).ToString)));

		Func<int, int> fail = Fail;
		Func<int, int> again = Fail;
		Console.WriteLine(fail.Method + " | " + new Action<string, object?>(Log).Method + " | " + new Func<string, string>(new Money(5).Show).Method
			+ " | " + ReferenceEquals(fail.Method, again.Method) + " " + fail.Method.Equals(again.Method) + " " + (fail.Method == new Formatter(Suffix).Method)
			+ " | " + (fail.Method.ReturnType == typeof(int)) + " " + (new Action<string, object?>(Log).Method.ReturnType == typeof(void)) + " " + typeof(void).Name
			+ " | " + fail.Method.GetParameters()[0].Member.Name + " " + fail.Method.GetParameters()[0]);

		// the last method of a combined delegate
		Action<string, object?> both = Log;
		both += Ignore;
		Console.WriteLine(both.Method.Name + " " + both.GetInvocationList().Length);

		var context = new NullabilityInfoContext();
		ParameterInfo[] parameters = new Func<int, string?, double, Source, string?, int?, long, char, bool, Money, Money>(Price).Method.GetParameters();
		var states = new StringBuilder();
		foreach (ParameterInfo parameter in parameters) states.Append(parameter.Name).Append('=').Append(context.Create(parameter).ReadState).Append(' ');
		foreach (ParameterInfo parameter in new Action<string, object?>(Log).Method.GetParameters()) states.Append(parameter.Name).Append('=').Append(context.Create(parameter).WriteState).Append(' ');
		Console.WriteLine(states.ToString().TrimEnd());
	}

	private static void Ignore(string message, object? detail)
	{
	}

	private static string Value(object? value)
	{
		if (value == null) return "null";
		if (value is string text) return "\"" + text + "\"";
		if (value is Type type) return "typeof(" + type.Name + ")";
		if (value is string[] texts) return "[" + string.Join(",", texts) + "]";
		if (value is double number) return number.ToString(System.Globalization.CultureInfo.InvariantCulture);
		return value.GetType().Name + " " + value;
	}

	// Attributes compilers and the runtime make up (NullableContext, Optional) are not part of what IL2X describes.
	private static object[] Own(object[] attributes)
	{
		var own = new List<object>();
		foreach (object attribute in attributes)
		{
			if (!(attribute.GetType().Namespace ?? "").StartsWith("System.Runtime")) own.Add(attribute);
		}
		return own.ToArray();
	}

	private static string Show(object[] attributes)
	{
		var lines = new List<string>();
		foreach (object attribute in Own(attributes))
		{
			if (attribute is FromAttribute from) lines.Add("From(" + from.Source + ", " + Value(from.Name) + ", " + from.Order + ")");
			else if (attribute is RouteAttribute route)
			{
				lines.Add("Route(" + Value(route.Template) + ", " + Value(route.Verbs) + ", " + Value(route.Produces) + ", " + Value(route.Tag) + ", " + Value(route.Weight)
					+ ", " + Value(route.Separator) + ", " + Value(route.Limit) + ")");
			}
			else lines.Add(attribute.GetType().Name);
		}

		// the order of attributes is not part of what .NET promises
		lines.Sort(StringComparer.Ordinal);
		return lines.Count + ": " + string.Join(" ", lines);
	}

	private static void Attributes()
	{
		Console.WriteLine("-- attributes --");
		MethodInfo method = new Func<int, string?, double, Source, string?, int?, long, char, bool, Money, Money>(Price).Method;
		Console.WriteLine("method " + Show(method.GetCustomAttributes(false)));

		foreach (ParameterInfo parameter in method.GetParameters())
		{
			object[] all = Own(parameter.GetCustomAttributes(false));
			if (all.Length == 0) continue;
			Console.WriteLine(parameter.Name + " " + Show(all) + " | From " + parameter.GetCustomAttributes(typeof(FromAttribute), false).Length + " " + parameter.IsDefined(typeof(FromAttribute), false)
				+ " Marker " + parameter.IsDefined(typeof(MarkerAttribute), false) + " Attribute " + Own(parameter.GetCustomAttributes(typeof(Attribute), true)).Length
				+ " Route " + parameter.IsDefined(typeof(RouteAttribute), true));
		}

		// each question creates the attributes anew
		object first = method.GetParameters()[0].GetCustomAttributes(false)[0];
		object second = method.GetParameters()[0].GetCustomAttributes(false)[0];
		Console.WriteLine("new objects: " + !ReferenceEquals(first, second) + " " + Own(new Action<string, object?>(Log).Method.GetCustomAttributes(false)).Length
			+ " " + new Action<string, object?>(Log).Method.GetParameters()[1].GetCustomAttributes(typeof(FromAttribute), false).Length);
	}

	// ---- calling with objects ----

	private static string Try(Delegate handler, params object?[]? arguments)
	{
		try
		{
			object? result = handler.DynamicInvoke(arguments);
			return result == null ? "null" : result.GetType().Name + " " + result;
		}
		catch (TargetInvocationException exception)
		{
			return "TargetInvocationException(" + exception.InnerException!.GetType().Name + ": " + exception.InnerException.Message + ")";
		}
		catch (Exception exception)
		{
			return exception.GetType().Name;
		}
	}

	private static void Invocation()
	{
		Console.WriteLine("-- invocation --");
		Delegate price = new Func<int, string?, double, Source, string?, int?, long, char, bool, Money, Money>(Price);
		Console.WriteLine(Try(price, 3, "abc", 2.0, Source.Query, null, 4, 1L, 'c', false, new Money(1)));
		Console.WriteLine(Try(price, 3, null, 1.0, Source.Query, "note", null, 1L, 'c', false, null));
		Console.WriteLine(Try(price, null, null, null, null, null, null, null, null, null, null));
		Console.WriteLine(Try(price, 3, "abc"));
		Console.WriteLine(Try(price, 3L, "abc", 2.0, Source.Query, null, 4, 1L, 'c', false, new Money(1)));
		Console.WriteLine(Try(price, 3, "abc", 2.0, 2, null, 4, 1L, 'c', false, new Money(1)));
		Console.WriteLine(Try(price, 3, "abc", 2.0, Source.Query, null, 4L, 1L, 'c', false, new Money(1)));
		Console.WriteLine(Try(price, 3, 5, 2.0, Source.Query, null, 4, 1L, 'c', false, new Money(1)));

		// numbers widen like in a call, and a number is taken for an enum; nothing narrows
		Console.WriteLine(Try(price, (short)3, "abc", 2, (byte)2, null, 4, 7, 'c', false, new Money(1)) + " | " + Try(price, 'a', "abc", 2.5f, Source.Query, null, 4, 7u, 'c', false, new Money(1))
			+ " | " + Try(price, 3, "abc", 2.0, 2L, null, 4, 1L, 'c', false, new Money(1)) + " | " + Try(price, 3, "abc", 2.0, 2, null, (short)4, 1L, 'c', false, new Money(1))
			+ " | " + Try(price, 3, "abc", 2.0, 2, null, 4, 1L, 99, false, new Money(1)) + " | " + Try(price, 3, "abc", 2.0, 2, null, 4, 1L, 'c', 1, new Money(1))
			+ " | " + Try(price, Source.Body, "abc", 2.0, 2, null, 4, Source.Query, 'c', false, new Money(1)) + " | " + Try(price, 3, "abc", 2.0, DayOfWeek.Friday, null, 4, 1L, 'c', false, new Money(1)));

		var greeter = new Greeter("hi");
		Console.WriteLine(Try(new Func<string, int, bool, string>(greeter.Greet), "ann", 3, true));
		Console.WriteLine(Try(new Func<string>(new LoudGreeter().Kind)) + " " + Try(new Func<string>(((Greeter)new LoudGreeter()).Kind)));
		Console.WriteLine(Try(new Func<string, string>(new Money(1234).Show), "USD") + " | " + Try(new Func<string>(new Money(7).ToString)));
		Console.WriteLine(Try(new Action<string, object?>(Log), "first", 5) + " " + Try(new Action<string, object?>(Log), "second", null));
		Console.WriteLine(Try(new Func<int, int>(Fail), 21) + " " + Try(new Func<int, int>(Fail), -3) + " " + Try(new Func<int, int>(Fail)) + " " + Try(new Func<int, int>(Fail), null)
			+ " " + Try(new Func<int, int>(Fail), "x"));
		Console.WriteLine(Try(new Formatter(Suffix), 4, "th") + " " + Try(new Formatter(Suffix), 4, null));
		Console.WriteLine(Try(new Func<string>(new Greeter("x").Kind), (object?[]?)null));

		// through the method itself
		MethodInfo greet = new Func<string, int, bool, string>(greeter.Greet).Method;
		Console.WriteLine(greet.Invoke(new Greeter("yo"), new object?[] { "bob", 1, false }) + " | " + greet.Invoke(new LoudGreeter(), new object?[] { "bob", 2, false }));
		try
		{
			greet.Invoke(null, new object?[] { "bob", 1, false });
		}
		catch (TargetException)
		{
			Console.WriteLine("no target: TargetException");
		}

		try
		{
			greet.Invoke("not a greeter", new object?[] { "bob", 1, false });
		}
		catch (TargetException)
		{
			Console.WriteLine("wrong target: TargetException");
		}

		MethodInfo show = new Func<string, string>(new Money(1).Show).Method;
		Console.WriteLine(show.Invoke(new Money(999), new object?[] { "GBP" }) + " | " + new Func<int, int>(Fail).Method.Invoke(null, new object?[] { 4 })
			+ " | " + (new Action<string, object?>(Ignore).Method.Invoke(null, new object?[] { "a", "b" }) == null));

		// the arguments of the caller stay as they are
		var arguments = new object?[] { null };
		Try(new Func<int, int>(Fail), arguments);
		Console.WriteLine("arguments: " + (arguments[0] == null));

		// every method of a combined delegate is called
		Action<string, object?> both = Log;
		both += Log;
		Console.WriteLine(Try(both, "twice", 2));
	}

	// ---- what a Minimal API does with its handlers ----

	private static readonly List<KeyValuePair<string, Delegate>> s_routes = new List<KeyValuePair<string, Delegate>>();

	private static void Map(string pattern, Delegate handler) => s_routes.Add(new KeyValuePair<string, Delegate>(pattern, handler));

	private static void Lambdas()
	{
		Console.WriteLine("-- lambdas --");
		int calls = 0;
		Map("/", () => "root");
		Map("/add", (int a, int b) => a + b);
		Map("/count", () => ++calls);
		Map("/greet", ([From(Source.Query, "who")] string? name, int times = 1) => new Greeter("hello").Greet(name ?? "nobody", times));
		Map("/price", (Money money, Source? source) => money.Show(source.HasValue ? source.Value.ToString() : "none"));
		Map("/nothing", (string text) => { Console.WriteLine("nothing: " + text); });

		var values = new Dictionary<string, object?>
		{
			{ "a", 2 }, { "b", 40 }, { "name", "ann" }, { "times", 2 }, { "money", new Money(4250) }, { "source", Source.Route }, { "text", "called" }
		};

		for (int round = 0; round != 2; ++round)
		{
			foreach (KeyValuePair<string, Delegate> route in s_routes)
			{
				ParameterInfo[] parameters = route.Value.Method.GetParameters();
				var arguments = new object?[parameters.Length];
				var shape = new StringBuilder();
				for (int i = 0; i != parameters.Length; ++i)
				{
					ParameterInfo parameter = parameters[i];
					bool known = round == 0 && values.ContainsKey(parameter.Name!);
					arguments[i] = known ? values[parameter.Name!] : parameter.HasDefaultValue ? parameter.DefaultValue : null;
					shape.Append(i != 0 ? ", " : "").Append(parameter.ParameterType.Name).Append(' ').Append(parameter.Name);
					foreach (object attribute in parameter.GetCustomAttributes(typeof(FromAttribute), false)) shape.Append(" from ").Append(((FromAttribute)attribute).Source).Append(' ').Append(((FromAttribute)attribute).Name);
				}

				object? result = route.Value.DynamicInvoke(arguments);
				Console.WriteLine(route.Key + " (" + shape + ") -> " + route.Value.Method.ReturnType.Name + " " + (result ?? "null"));
			}
		}
		Console.WriteLine("calls: " + calls);
	}
}
