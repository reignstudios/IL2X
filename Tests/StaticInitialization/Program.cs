using System;

// Static fields and static constructors: types are initialized once, before their first use.
internal static class Log
{
	public static int Count;

	public static void Write(string message)
	{
		++Count;
		Console.WriteLine(message);
	}
}

internal class First
{
	public static int Value;

	// an explicit static constructor runs exactly when the type is first used
	static First()
	{
		Log.Write("First initialized");
		Value = 10;
	}

	public static int Twice() => Value * 2;
}

internal class Second
{
	public static readonly int Value;
	public int Instance = 5;

	static Second()
	{
		Log.Write("Second initialized");
		Value = First.Value + 1;
	}
}

internal class Unused
{
	public static int Value = 1;

	static Unused()
	{
		Log.Write("Unused initialized");
	}
}

internal class Generic<T>
{
	public static readonly string Name;
	public static int Uses;

	static Generic()
	{
		Name = default(T) == null ? "reference" : "value";
		Log.Write("Generic initialized: " + Name);
	}

	public static int Use() => ++Uses;
}

internal struct Config
{
	public static readonly Config Default = new Config(640, 480);
	public static int Created;

	public readonly int Width;
	public readonly int Height;

	public Config(int width, int height)
	{
		Width = width;
		Height = height;
		++Created;
	}
}

internal static class Tables
{
	// initialized by field initializers only
	public static readonly int[] Squares = MakeSquares(6);
	public static readonly string Title = "tables";
	public static long Total = Squares[5] + Title.Length;
	public const int Constant = 77;

	private static int[] MakeSquares(int count)
	{
		int[] squares = new int[count];
		for (int i = 0; i < count; ++i) squares[i] = i * i;
		return squares;
	}
}

internal class Parent
{
	static Parent()
	{
		Log.Write("Parent initialized");
	}

	public Parent()
	{
		Log.Write("Parent constructed");
	}
}

internal class Child : Parent
{
	public static int Marker = 3;

	static Child()
	{
		Log.Write("Child initialized");
	}

	public Child()
	{
		Log.Write("Child constructed");
	}
}

internal static class Program
{
	private static readonly int s_start;

	static Program()
	{
		Log.Write("Program initialized");
		s_start = 1;
	}

	private static int Main()
	{
		Log.Write("Main started");
		Console.WriteLine(s_start);

		Console.WriteLine(Second.Value);
		Console.WriteLine(First.Twice());
		Console.WriteLine(First.Value + Second.Value);
		Console.WriteLine(new Second().Instance);

		for (int i = 0; i < 3; ++i) Generic<int>.Use();
		Generic<string>.Use();
		Console.WriteLine(Generic<int>.Uses * 10 + Generic<string>.Uses);
		Console.WriteLine(Generic<int>.Name + " " + Generic<string>.Name);

		Console.WriteLine(Config.Default.Width + Config.Default.Height);
		Console.WriteLine(Config.Created);
		Console.WriteLine(Tables.Squares[4] + Tables.Total + Tables.Constant);
		Console.WriteLine(Tables.Title);

		Log.Write("creating child");
		new Child();
		new Child();
		Console.WriteLine(Child.Marker);

		Console.WriteLine(Log.Count);
		return Log.Count;
	}
}
