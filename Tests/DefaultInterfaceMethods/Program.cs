using System;
using System.Collections.Generic;

// Default interface methods: a method an interface implements itself, which a class gets when it does not
// implement the method, and which an interface that extends the interface can implement in its place.
// That last form is what the .NET SDK writes for COM interfaces ([GeneratedComInterface]): an interface
// that implements every method of the interface it stands for.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal interface ICalc
{
	int Add(int a, int b);
	int Twice(int a) => Add(a, a);
	string Name => "calc";
	string Describe() => Name + ": " + Twice(4);
}

// implements a method of the interface it extends, and replaces a default
internal interface ICalcImpl : ICalc
{
	int ICalc.Add(int a, int b) => a + b;
	string ICalc.Name => "impl";
}

// one more level: the most derived interface decides
internal interface ILoudCalc : ICalcImpl
{
	int ICalc.Add(int a, int b) => (a + b) * 10;
	int ICalc.Twice(int a) => 2000 + a;
}

// abstract again: a class has to implement it
internal interface IAbstractCalc : ICalcImpl
{
	abstract int ICalc.Add(int a, int b);
}

internal sealed class Plain : ICalc
{
	public int Add(int a, int b) => a + b + 100;
}

internal sealed class FromInterface : ICalcImpl
{
}

internal sealed class Loud : ILoudCalc
{
}

// both interfaces named: the most derived one decides, whatever the order
internal sealed class LoudBoth : ICalcImpl, ILoudCalc
{
}

internal sealed class LoudBothReversed : ILoudCalc, ICalcImpl, ICalc
{
}

// a method of the class goes before every interface
internal class Own : ILoudCalc
{
	public int Add(int a, int b) => a - b;
	string ICalc.Name => "own";
}

internal sealed class OwnDerived : Own
{
}

// the base class does not know the interface that implements the method
internal class Base : ICalc
{
	public virtual int Add(int a, int b) => a * b;
}

internal sealed class DerivedWithInterface : Base, ICalcImpl
{
}

internal sealed class DerivedOverrides : Base, ICalcImpl
{
	public override int Add(int a, int b) => a * b + 1;
}

internal sealed class MustImplement : IAbstractCalc
{
	int ICalc.Add(int a, int b) => 7;
}

internal struct ValueCalc : ICalcImpl
{
	public int Offset;
	string ICalc.Name => "value " + Offset;
}

// generic interfaces
internal interface ISource<T>
{
	T Get();
	string Show() => "source of " + typeof(T).Name + ": " + Get();
}

internal interface IDefaultSource<T> : ISource<T>
{
	T ISource<T>.Get() => default!;
}

internal interface IFortyTwo : ISource<int>, ISource<string>
{
	int ISource<int>.Get() => 42;
	string ISource<string>.Get() => "forty-two";
}

internal sealed class Defaults<T> : IDefaultSource<T>
{
}

internal sealed class Both : IFortyTwo
{
}

// generic methods
internal interface IConverter
{
	string Convert<T>(T value);
	string ConvertAll<T>(T[] values)
	{
		string result = "";
		foreach (T value in values) result += Convert(value) + ";";
		return result;
	}
}

internal interface IBracketConverter : IConverter
{
	string IConverter.Convert<T>(T value) => "[" + value + "]";
}

internal sealed class Brackets : IBracketConverter
{
}

// static members
internal interface IShape
{
	static virtual string Kind() => "shape";
	static abstract int Corners();
}

internal interface ISquare : IShape
{
	static string IShape.Kind() => "square";
	static int IShape.Corners() => 4;
}

internal struct Square : ISquare
{
}

internal struct Triangle : IShape
{
	public static int Corners() => 3;
}

// two branches that meet in a class, which decides
internal interface ILeft : ICalc
{
	int ICalc.Add(int a, int b) => -1;
}

internal interface IRight : ICalc
{
	int ICalc.Add(int a, int b) => -2;
}

internal sealed class Diamond : ILeft, IRight
{
	public int Add(int a, int b) => -3;
}

internal static class Program
{
	private static void Show(string title, ICalc calc)
	{
		Console.WriteLine("  " + title + ": " + calc.Add(2, 3) + ", " + calc.Twice(5) + ", " + calc.Describe());
	}

	private static string Constrained<T>(T calc) where T : ICalc => calc.Add(1, 1) + " " + calc.Name;

	private static string Static<T>() where T : IShape => T.Kind() + " " + T.Corners();

	private static void Main()
	{
		Console.WriteLine("Through the interface:");
		Show("class", new Plain());
		Show("interface", new FromInterface());
		Show("derived interface", new Loud());
		Show("both", new LoudBoth());
		Show("both, reversed", new LoudBothReversed());
		Show("own", new Own());
		Show("own, derived", new OwnDerived());
		Show("base class", new Base());
		Show("base class and interface", new DerivedWithInterface());
		Show("override and interface", new DerivedOverrides());
		Show("abstract again", new MustImplement());
		Show("struct", new ValueCalc { Offset = 3 });

		Console.WriteLine("Through the interface that implements:");
		ICalcImpl impl = new FromInterface();
		Console.WriteLine("  " + impl.Add(20, 22) + ", " + impl.Twice(1) + ", " + impl.Name);
		impl = new Loud();
		Console.WriteLine("  " + impl.Add(20, 22) + ", " + impl.Twice(1) + ", " + impl.Name);
		ILoudCalc loud = new Own();
		Console.WriteLine("  " + loud.Add(20, 22) + ", " + loud.Twice(1) + ", " + loud.Name);

		Console.WriteLine("Type parameters:");
		Console.WriteLine("  " + Constrained(new FromInterface()) + ", " + Constrained(new Loud()) + ", " + Constrained(new OwnDerived())
			+ ", " + Constrained(new ValueCalc { Offset = 9 }) + ", " + Constrained<ICalc>(new DerivedWithInterface()));

		Console.WriteLine("Delegates:");
		Func<int, int, int> add = ((ICalc)new Loud()).Add;
		Func<int, int> twice = ((ICalc)new FromInterface()).Twice;
		Console.WriteLine("  " + add(1, 2) + ", " + twice(8));

		Console.WriteLine("Generic interfaces:");
		Console.WriteLine("  " + ((ISource<int>)new Defaults<int>()).Show() + ", " + ((ISource<double>)new Defaults<double>()).Show()
			+ ", " + (((ISource<string>)new Defaults<string>()).Get() == null));
		Console.WriteLine("  " + ((ISource<int>)new Both()).Show() + ", " + ((ISource<string>)new Both()).Show());

		Console.WriteLine("Generic methods:");
		IConverter converter = new Brackets();
		Console.WriteLine("  " + converter.Convert(5) + " " + converter.Convert("text") + " " + converter.ConvertAll(new[] { 1.5, 2.5 }));

		Console.WriteLine("Static members:");
		Console.WriteLine("  " + Static<Square>() + ", " + Static<Triangle>());

		Console.WriteLine("A class decides between two interfaces:");
		Show("diamond", new Diamond());

		var list = new List<ICalc> { new Plain(), new FromInterface(), new Loud(), new Own(), new DerivedWithInterface(), new ValueCalc() };
		int sum = 0;
		foreach (ICalc calc in list) sum += calc.Add(1, 2) + calc.Twice(3);
		Console.WriteLine("Sum: " + sum);
	}
}
