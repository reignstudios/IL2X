using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// IDynamicInterfaceCastable: an object that says at run time which interfaces it can be used through. Its
// class does not implement them; the object names an interface marked
// [DynamicInterfaceCastableImplementation] whose methods then run with the object as 'this'. This is what
// the code the .NET SDK writes for COM interfaces ([GeneratedComInterface]) rests on.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal interface IState
{
	int Number { get; set; }
	string Text { get; }
}

internal interface ITest
{
	int GetNumber();
	string Describe(string prefix, int times);
	int Value { get; set; }
	string Fallback() => "ITest default " + GetNumber();
}

internal interface IDerived : ITest
{
	string Both(int extra);
}

internal interface IGeneric<T>
{
	T Echo(T value);
	string NameOf();
}

internal interface INever
{
	void Nothing();
}

internal interface IPlain
{
	string Plain();
}

internal interface IMarker
{
}

// the code for ITest on an object that is not an ITest: 'this' is that object
[DynamicInterfaceCastableImplementation]
internal interface ITestImpl : ITest
{
	int ITest.GetNumber() => ((IState)this).Number;

	string ITest.Describe(string prefix, int times)
	{
		var builder = new System.Text.StringBuilder(prefix);
		for (int i = 0; i < times; ++i) builder.Append(((IState)this).Text);
		return builder.ToString();
	}

	int ITest.Value
	{
		get => ((IState)this).Number * 2;
		set => ((IState)this).Number = value;
	}

	// a method of its own, called with the object cast to this interface
	string Own(int a) => "own " + (a + ((IState)this).Number) + " " + Helper();

	private string Helper() => "helper " + GetNumber();
}

[DynamicInterfaceCastableImplementation]
internal interface IDerivedImpl : IDerived
{
	int ITest.GetNumber() => ((IState)this).Number + 1000;
	string ITest.Describe(string prefix, int times) => prefix + "/derived/" + times;
	int ITest.Value { get => -1; set => ((IState)this).Number = -value; }
	string ITest.Fallback() => "derived fallback";
	string IDerived.Both(int extra) => GetNumber() + "+" + extra + "=" + (GetNumber() + extra);
}

[DynamicInterfaceCastableImplementation]
internal interface IGenericImpl<T> : IGeneric<T>
{
	T IGeneric<T>.Echo(T value) => value;
	string IGeneric<T>.NameOf() => typeof(T).Name + " of " + ((IState)this).Text;
}

[DynamicInterfaceCastableImplementation]
internal interface IMarkerImpl : IMarker
{
}

[DynamicInterfaceCastableImplementation]
internal interface INeverImpl : INever
{
	void INever.Nothing() => Console.WriteLine("nothing of " + ((IState)this).Text);
}

// implements INever as well, but is not marked as an implementation
internal interface INeverUnmarked : INever
{
	void INever.Nothing() { }
}

internal interface IPartial
{
	int Has();
	int HasNot();
}

[DynamicInterfaceCastableImplementation]
internal interface IPartialImpl : IPartial
{
	int IPartial.Has() => 1;
}

// an ordinary class with the same interface: calls through ITest reach both kinds of object
internal sealed class Ordinary : ITest
{
	public int GetNumber() => 7;
	public string Describe(string prefix, int times) => prefix + "ordinary" + times;
	public int Value { get; set; } = 70;
}

// An object that is asked. What a class answers for an interface is the same for all its objects: .NET
// remembers for each class what it found for a method, so the answer of one object stands for the others.
internal abstract class Castable : IDynamicInterfaceCastable, IState, IPlain
{
	private readonly string name;

	protected Castable(string name, int number)
	{
		this.name = name;
		Number = number;
	}

	public int Number { get; set; }
	public string Text => name;
	public string Plain() => "plain " + name;

	/// <summary>Whether the questions the objects are asked are printed.</summary>
	public static bool Loud;

	/// <summary>The interface with the code for the interface, or null when the object cannot be used through it.</summary>
	protected abstract Type Implementation(Type interfaceType);

	public virtual bool IsInterfaceImplemented(RuntimeTypeHandle interfaceType, bool throwIfNotImplemented)
	{
		Type type = Type.GetTypeFromHandle(interfaceType);
		bool known = Implementation(type) != null;
		if (Loud) Console.WriteLine("    [" + name + " asked for " + type.Name + ", throw=" + throwIfNotImplemented + ": " + known + "]");
		return known;
	}

	public virtual RuntimeTypeHandle GetInterfaceImplementation(RuntimeTypeHandle interfaceType)
	{
		Type implementation = Implementation(Type.GetTypeFromHandle(interfaceType));
		return implementation != null ? implementation.TypeHandle : default;
	}
}

internal sealed class TestCastable : Castable
{
	public TestCastable(string name, int number) : base(name, number) { }

	protected override Type Implementation(Type interfaceType) =>
		interfaceType == typeof(ITest) || interfaceType == typeof(ITestImpl) ? typeof(ITestImpl)
		: interfaceType == typeof(IMarker) ? typeof(IMarkerImpl)
		: interfaceType == typeof(INever) ? typeof(INeverImpl)
		: null;
}

internal sealed class DerivedCastable : Castable
{
	public DerivedCastable(string name, int number) : base(name, number) { }

	protected override Type Implementation(Type interfaceType) =>
		interfaceType == typeof(ITest) || interfaceType == typeof(IDerived) ? typeof(IDerivedImpl) : null;
}

internal sealed class GenericCastable : Castable
{
	public GenericCastable(string name) : base(name, 0) { }

	protected override Type Implementation(Type interfaceType) =>
		interfaceType == typeof(IGeneric<int>) ? typeof(IGenericImpl<int>)
		: interfaceType == typeof(IGeneric<string>) ? typeof(IGenericImpl<string>)
		: null;
}

// cannot be used through anything, and says so with an exception of its own when the cast would throw
internal sealed class ThrowingCastable : Castable
{
	public ThrowingCastable(string name) : base(name, 0) { }

	protected override Type Implementation(Type interfaceType) => null;

	public override bool IsInterfaceImplemented(RuntimeTypeHandle interfaceType, bool throwIfNotImplemented)
	{
		base.IsInterfaceImplemented(interfaceType, throwIfNotImplemented);
		if (throwIfNotImplemented) throw new NotSupportedException(Text + " is no " + Type.GetTypeFromHandle(interfaceType).Name);
		return false;
	}
}

// says yes to ITest, but names no code for it
internal sealed class EmptyCastable : Castable
{
	public EmptyCastable(string name) : base(name, 0) { }

	protected override Type Implementation(Type interfaceType) => null;
	public override bool IsInterfaceImplemented(RuntimeTypeHandle interfaceType, bool throwIfNotImplemented) => true;
}

// names what the constructor is given, whatever that is
internal sealed class WrongCastable<TInterface, TNamed> : Castable
{
	public WrongCastable(string name) : base(name, 0) { }

	protected override Type Implementation(Type interfaceType) => interfaceType == typeof(TInterface) ? typeof(TNamed) : null;
}
internal static class Program
{
	private static void Main()
	{
		Casts();
		Calls();
		Inheritance();
		Generics();
		OwnMethods();
		Mixed();
		Errors();
		Many();
	}

	private static void Casts()
	{
		Console.WriteLine("-- casts");
		Castable.Loud = true;
		object castable = new TestCastable("first", 5);

		Console.WriteLine("is ITest: " + (castable is ITest));
		Console.WriteLine("is IDerived: " + (castable is IDerived));
		Console.WriteLine("as ITest: " + (castable as ITest != null));
		Console.WriteLine("as IDerived: " + (castable as IDerived != null));
		Console.WriteLine("is IState: " + (castable is IState));
		Console.WriteLine("is IPlain: " + (castable is IPlain) + ", " + ((IPlain)castable).Plain());
		Console.WriteLine("is IGeneric<int>: " + (castable is IGeneric<int>));
		Console.WriteLine("is IDynamicInterfaceCastable: " + (castable is IDynamicInterfaceCastable));

		// the object is asked; its class alone does not say
		Console.WriteLine("IsInstanceOfType ITest: " + typeof(ITest).IsInstanceOfType(castable));
		Console.WriteLine("IsInstanceOfType IDerived: " + typeof(IDerived).IsInstanceOfType(castable));
		Console.WriteLine("IsInstanceOfType IState: " + typeof(IState).IsInstanceOfType(castable) + ", " + typeof(string).IsInstanceOfType(castable));
		Console.WriteLine("IsAssignableFrom ITest: " + typeof(ITest).IsAssignableFrom(castable.GetType()));

		ITest test = (ITest)castable;
		Console.WriteLine("cast to ITest: same object " + ReferenceEquals(test, castable));
		try
		{
			var derived = (IDerived)castable;
			Console.WriteLine("cast to IDerived: no exception " + (derived != null));
		}
		catch (InvalidCastException)
		{
			Console.WriteLine("cast to IDerived: InvalidCastException");
		}

		object throwing = new ThrowingCastable("thrower");
		Console.WriteLine("is ITest: " + (throwing is ITest));
		try
		{
			_ = (ITest)throwing;
			Console.WriteLine("cast: no exception");
		}
		catch (Exception exception)
		{
			Console.WriteLine("cast: " + exception.GetType().Name + ": " + exception.Message);
		}

		object nothing = null;
		Console.WriteLine("null is ITest: " + (nothing is ITest) + ", cast of null: " + ((ITest)nothing == null));
		Console.WriteLine("is IMarker: " + (castable is IMarker) + ", cast: " + ((IMarker)castable != null));
		Castable.Loud = false;
	}

	private static void Calls()
	{
		Console.WriteLine("-- calls");
		ITest test = (ITest)(object)new TestCastable("abc", 21);
		Console.WriteLine("GetNumber: " + test.GetNumber());
		Console.WriteLine("Describe: " + test.Describe("<", 3));
		Console.WriteLine("Value: " + test.Value);
		test.Value = 50;
		Console.WriteLine("Value after set: " + test.Value + ", GetNumber: " + test.GetNumber());
		Console.WriteLine("Fallback: " + test.Fallback());
		((INever)test).Nothing();
		Func<int> number = test.GetNumber;
		Func<string, int, string> describe = test.Describe;
		Console.WriteLine("delegates: " + number() + ", " + describe("d", 2));

		Console.WriteLine("in an array: " + Sum(test, new Ordinary()));
		Console.WriteLine("constrained: " + Constrained(test));
	}

	private static int Sum(params ITest[] tests)
	{
		int sum = 0;
		foreach (ITest test in tests) sum += test.GetNumber();
		return sum;
	}

	private static string Constrained<T>(T value) where T : ITest => value.Describe("T:", 1) + " " + value.GetNumber();

	private static void Inheritance()
	{
		Console.WriteLine("-- interfaces that extend each other");
		object castable = new DerivedCastable("d", 3);
		IDerived derived = (IDerived)castable;
		Console.WriteLine("Both: " + derived.Both(4));
		Console.WriteLine("GetNumber through IDerived: " + derived.GetNumber());
		Console.WriteLine("Describe through IDerived: " + derived.Describe("p", 9));
		Console.WriteLine("Fallback through IDerived: " + derived.Fallback());
		derived.Value = 12;
		Console.WriteLine("Value: " + derived.Value + ", Number: " + ((IState)castable).Number);

		ITest test = derived;
		Console.WriteLine("GetNumber through ITest: " + test.GetNumber());

		// the same interface with other code, by what the class of the object names
		object other = new TestCastable("e", 3);
		Console.WriteLine("other GetNumber: " + ((ITest)other).GetNumber() + ", is IDerived: " + (other is IDerived));
	}

	private static void Generics()
	{
		Console.WriteLine("-- generic interfaces");
		object castable = new GenericCastable("g");
		var ints = (IGeneric<int>)castable;
		var strings = (IGeneric<string>)castable;
		Console.WriteLine(ints.Echo(42) + ", " + ints.NameOf());
		Console.WriteLine(strings.Echo("text") + ", " + strings.NameOf());
		Console.WriteLine("is IGeneric<long>: " + (castable is IGeneric<long>) + ", is ITest: " + (castable is ITest));
	}

	private static void OwnMethods()
	{
		Console.WriteLine("-- methods of the implementation interface");
		object castable = new TestCastable("own", 8);
		var implementation = (ITestImpl)castable;
		Console.WriteLine(implementation.Own(2));
		Console.WriteLine("GetNumber through ITestImpl: " + implementation.GetNumber());
	}

	private static void Mixed()
	{
		Console.WriteLine("-- ordinary and asked objects together");
		var list = new List<object>
		{
			new Ordinary(),
			new TestCastable("m1", 1),
			"a string",
			new DerivedCastable("m2", 2),
			new GenericCastable("m3"),
		};
		foreach (object item in list)
		{
			string text = item switch
			{
				IDerived derived => "IDerived " + derived.Both(1),
				ITest test => "ITest " + test.GetNumber() + " " + test.Describe("x", 1),
				IPlain plain => "IPlain " + plain.Plain(),
				_ => "other " + item,
			};
			Console.WriteLine(text);
		}
	}

	private static void Errors()
	{
		Console.WriteLine("-- errors");

		// says yes, but has no code for the interface
		Report("no implementation", () => ((ITest)(object)new EmptyCastable("yes")).GetNumber());

		// names something that is not an interface
		Report("a class", () => ((ITest)(object)new WrongCastable<ITest, Ordinary>("c")).GetNumber());

		// names an interface that is not marked
		Report("not marked", () => ((INever)(object)new WrongCastable<INever, INeverUnmarked>("n")).Nothing());

		// names the code for another interface
		Report("another interface", () => ((ITest)(object)new WrongCastable<ITest, IGenericImpl<int>>("o")).GetNumber());

		// names code that has a body for one method of the interface only
		var partial = (IPartial)(object)new WrongCastable<IPartial, IPartialImpl>("p");
		Report("a method with a body", () => Console.WriteLine("Has: " + partial.Has()));
		Report("a method without a body", () => partial.HasNot());
	}

	private static void Report(string what, Action action)
	{
		try
		{
			action();
			Console.WriteLine(what + ": no exception");
		}
		catch (Exception exception)
		{
			Console.WriteLine(what + ": " + exception.GetType().Name);
		}
	}

	private static void Many()
	{
		Console.WriteLine("-- many objects");
		long total = 0;
		var kept = new List<ITest>();
		for (int i = 0; i < 2000; ++i)
		{
			object castable = (i & 1) == 0 ? new TestCastable("k" + i, i) : new DerivedCastable("k" + i, i);
			var test = (ITest)castable;
			total += test.GetNumber() + test.Describe("p", 2).Length;
			if (i % 100 == 0) kept.Add(test);
		}
		foreach (ITest test in kept) total += test.Value;
		Console.WriteLine("total: " + total + ", kept: " + kept.Count);
	}
}