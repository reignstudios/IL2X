using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

// What a System.Type says about a type without any metadata about members: whether it is sealed, which
// interfaces it implements, and the answers that are the same for every type of a compiled program.

internal interface IShape
{
	double Area { get; }
}

internal interface INamed
{
	string Name { get; }
}

internal interface ISolid : IShape, INamed
{
	double Volume { get; }
}

internal abstract class Shape : IShape, IComparable<Shape>
{
	public abstract double Area { get; }
	public int CompareTo(Shape? other) => other == null ? 1 : Area.CompareTo(other.Area);
}

internal class Square : Shape, INamed
{
	public double Side = 2;
	public override double Area => Side * Side;
	public string Name => "square";
}

internal sealed class Cube : Square, ISolid
{
	public double Volume => Side * Side * Side;
}

internal static class Helpers
{
	public static int Twice(int value) => value * 2;
}

internal struct Point : IEquatable<Point>
{
	public int X, Y;
	public bool Equals(Point other) => other.X == X && other.Y == Y;
}

internal enum Color
{
	Red,
	Green
}

internal class Box<T> : IEnumerable<T>
{
	public T? Value;

	public IEnumerator<T> GetEnumerator()
	{
		yield return Value!;
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

// never created: the type is only known as a type object
internal class Unused : INamed, IDisposable
{
	public string Name => "unused";
	public void Dispose() { }
}

internal static class Program
{
	private static void Main()
	{
		Sealed();
		Interfaces();
		Constants();
		Members();
	}

	private static void Sealed()
	{
		Console.WriteLine("-- sealed");
		Type[] types =
		{
			typeof(Shape), typeof(Square), typeof(Cube), typeof(Helpers), typeof(Point), typeof(Color), typeof(IShape),
			typeof(int), typeof(string), typeof(object), typeof(int[]), typeof(Box<int>), typeof(Action), typeof(Exception)
		};
		foreach (Type type in types) Console.WriteLine(type.Name + ": sealed " + type.IsSealed + ", abstract " + type.IsAbstract);
	}

	private static void Interfaces()
	{
		Console.WriteLine("-- interfaces");
		object[] objects = { new Square(), new Cube(), new Point(), new Box<string>() };
		foreach (object value in objects) Console.WriteLine(value.GetType().Name + ": " + Names(value.GetType()));

		Console.WriteLine("Shape: " + Names(typeof(Shape)));
		Console.WriteLine("ISolid: " + Names(typeof(ISolid)));
		Console.WriteLine("IShape: " + Names(typeof(IShape)));
		Console.WriteLine("Unused: " + Names(typeof(Unused)));
		Console.WriteLine("Color: " + Names(typeof(Color), "System.IConvertible"));
		Console.WriteLine("Helpers: " + Names(typeof(Helpers)));

		// the types of the base class library implement what they implement in .NET, among others
		Console.WriteLine("List<int> is a list: " + Has(typeof(List<int>), typeof(IList<int>)) + " " + Has(typeof(List<int>), typeof(IEnumerable)) + " " + Has(typeof(List<int>), typeof(IList<string>)));
		Console.WriteLine("int[] is a list: " + Has(typeof(int[]), typeof(IList<int>)) + " " + Has(typeof(int[]), typeof(IList)) + " " + Has(typeof(int[]), typeof(IEnumerable<long>)));
		Console.WriteLine("string is comparable: " + Has(typeof(string), typeof(IComparable<string>)) + " " + Has(typeof(string), typeof(IEnumerable<char>)));
		Console.WriteLine("a type that was never created: " + typeof(INamed).IsAssignableFrom(typeof(Unused)) + " " + typeof(IShape).IsAssignableFrom(typeof(Unused)));
	}

	private static bool Has(Type type, Type wanted)
	{
		foreach (Type implemented in type.GetInterfaces())
		{
			if (implemented == wanted) return true;
		}
		return false;
	}

	/// <summary>The interfaces of a type by name; of the base class library only the ones that start with the given text.</summary>
	private static string Names(Type type, string? prefix = null)
	{
		var names = new List<string>();
		foreach (Type implemented in type.GetInterfaces())
		{
			string name = implemented.ToString();
			if (prefix != null && !name.StartsWith(prefix, StringComparison.Ordinal)) continue;
			names.Add(name);
		}
		names.Sort(string.CompareOrdinal);
		return names.Count == 0 ? "none" : string.Join(", ", names);
	}

	private static void Constants()
	{
		Console.WriteLine("-- what is the same for every type");
		Type type = typeof(Square);
		Console.WriteLine("by reference " + type.IsByRef + ", pointer " + type.IsPointer + ", generic parameter " + type.IsGenericParameter
			+ ", open " + type.ContainsGenericParameters + ", empty types " + Type.EmptyTypes.Length);
		Console.WriteLine("member type " + type.MemberType + ", " + (MemberTypes.Field | MemberTypes.Property));

		// a compiled program cannot make code while it runs; .NET can
		if (RuntimeFeature.IsDynamicCodeSupported != RuntimeFeature.IsDynamicCodeCompiled) Console.WriteLine("code at run time: supported and compiled differ");
	}

	private static void Members()
	{
		Console.WriteLine("-- members compare by what they describe");
		FieldInfo side = typeof(Square).GetField("Side")!;
		FieldInfo again = typeof(Square).GetField("Side")!;
		FieldInfo x = typeof(Point).GetField("X")!;
		MemberInfo member = side;
		Console.WriteLine("same field: " + (side == again) + " " + (side != again) + " " + (member == again) + " " + side.Equals(again));
		Console.WriteLine("other field: " + (side == x) + " " + (side != x) + " " + (member != x));
		Console.WriteLine("null: " + (side == null) + " " + (null == member) + " " + ((FieldInfo?)null == null));
		Console.WriteLine("field: " + side.MemberType + " of " + side.DeclaringType + " through " + side.ReflectedType + ", inherited: " + typeof(Cube).GetField("Side")!.DeclaringType);

		Func<int, int> twice = Helpers.Twice;
		MethodInfo method = twice.Method;
		MethodBase asBase = method;
		Console.WriteLine("method: " + method.MemberType + " of " + method.DeclaringType + ", " + (method == twice.Method) + " " + (asBase != method) + " " + (asBase == null));
	}
}
