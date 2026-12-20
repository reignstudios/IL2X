using System;
using System.Runtime.CompilerServices;

// A static constructor that throws has failed for good: the access that ran it throws
// TypeInitializationException with the exception of the constructor inside, the constructor is not run again,
// and every later access to the type throws that same exception object.

internal static class Log
{
	public static int FailingRuns;
	public static int OuterRuns;
	public static int RecursiveRuns;
}

internal class Failing
{
	public static int Value;
	public int Instance = 1;

	static Failing()
	{
		Log.FailingRuns += 1;
		Value = 5;
		throw new InvalidOperationException("constructor failed");
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static int Read() => Value;
}

// its constructor needs a type that has failed
internal class Outer
{
	public static readonly int Copy;

	static Outer()
	{
		Log.OuterRuns += 1;
		Copy = Failing.Value;
	}
}

// its constructor catches the failure of another type and ends normally
internal class Catches
{
	public static readonly string Seen;

	static Catches()
	{
		try
		{
			Seen = Failing.Read().ToString();
		}
		catch (TypeInitializationException e)
		{
			Seen = "caught " + e.TypeName;
		}
	}
}

// no constructor of its own: the initializer of a field throws
internal class FieldInitializer
{
	public static int Value = Compute();

	private static int Compute() => throw new ArgumentException("initializer failed");
}

internal struct FailingStruct
{
	public static int Count;
	public int Field;

	static FailingStruct()
	{
		Count = 1;
		throw new NotSupportedException("struct failed");
	}
}

internal class Generic<T>
{
	public static int Count;

	static Generic()
	{
		Count = 7;
		if (default(T) is int) throw new FormatException("no integers");
	}
}

// the constructor needs its own type again before it throws: that access goes on with what is there
internal class Recursive
{
	public static int Value;

	static Recursive()
	{
		Log.RecursiveRuns += 1;
		Value = 3;
		int seen = Read();
		throw new InvalidOperationException("saw " + seen);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static int Read() => Value;
}

// an exception the constructor catches itself does no harm
internal class Recovers
{
	public static readonly string State;

	static Recovers()
	{
		try
		{
			throw new InvalidOperationException("inside");
		}
		catch (InvalidOperationException e)
		{
			State = "recovered from " + e.Message;
		}
	}
}

namespace Deep.Space
{
	internal class Station
	{
		public static int Crew = Count();

		private static int Count() => Dock.Ships + 1;
	}

	internal class Dock
	{
		public static int Ships;

		static Dock()
		{
			throw new IndexOutOfRangeException("dock");
		}
	}
}

internal static class Program
{
	private static TypeInitializationException? Catch(Func<int> access)
	{
		try
		{
			int value = access();
			Console.WriteLine("  no exception, value " + value);
			return null;
		}
		catch (TypeInitializationException e)
		{
			return e;
		}
	}

	private static void Describe(Exception? e, string indent)
	{
		while (e != null)
		{
			string line = indent + e.GetType().Name + ": " + e.Message;
			if (e is TypeInitializationException failure) line += " [" + failure.TypeName + "]";
			Console.WriteLine(line);
			e = e.InnerException;
			indent += "  ";
		}
	}

	private static void Main()
	{
		Console.WriteLine("first access:");
		var first = Catch(() => Failing.Value);
		Describe(first, "  ");

		Console.WriteLine("later accesses:");
		var field = Catch(() => Failing.Value);
		var method = Catch(() => Failing.Read());
		var instance = Catch(() => new Failing().Instance);
		Console.WriteLine("  same object: " + ReferenceEquals(first, field) + " " + ReferenceEquals(first, method) + " " + ReferenceEquals(first, instance));
		Console.WriteLine("  same inner object: " + ReferenceEquals(first!.InnerException, instance!.InnerException));
		Console.WriteLine("  constructor ran " + Log.FailingRuns + " time(s)");

		Console.WriteLine("a constructor that needs the failed type:");
		var outer = Catch(() => Outer.Copy);
		Describe(outer, "  ");
		Console.WriteLine("  inner is the exception of the failed type: " + ReferenceEquals(outer!.InnerException, first));
		Console.WriteLine("  again the same: " + ReferenceEquals(outer, Catch(() => Outer.Copy)) + ", ran " + Log.OuterRuns + " time(s)");

		Console.WriteLine("a constructor that catches the failure:");
		Console.WriteLine("  " + Catches.Seen);

		Console.WriteLine("a field initializer:");
		var initializer = Catch(() => FieldInitializer.Value);
		Describe(initializer, "  ");
		Console.WriteLine("  again the same: " + ReferenceEquals(initializer, Catch(() => FieldInitializer.Value)));

		Console.WriteLine("a struct:");
		var structure = Catch(() => FailingStruct.Count);
		Describe(structure, "  ");
		Console.WriteLine("  again the same: " + ReferenceEquals(structure, Catch(() => FailingStruct.Count)));

		Console.WriteLine("a generic class:");
		var generic = Catch(() => Generic<int>.Count);
		Console.WriteLine("  " + generic!.InnerException!.GetType().Name + ": " + generic.InnerException.Message);
		Catch(() => Generic<string>.Count);
		Console.WriteLine("  again the same: " + ReferenceEquals(generic, Catch(() => Generic<int>.Count)));

		Console.WriteLine("a constructor that needs its own type:");
		var recursive = Catch(() => Recursive.Value);
		Describe(recursive, "  ");
		Console.WriteLine("  again the same: " + ReferenceEquals(recursive, Catch(() => Recursive.Read())) + ", ran " + Log.RecursiveRuns + " time(s)");

		Console.WriteLine("a constructor that catches its own exception:");
		Console.WriteLine("  " + Recovers.State);

		Console.WriteLine("types in a namespace:");
		var station = Catch(() => Deep.Space.Station.Crew);
		Describe(station, "  ");

		Console.WriteLine("with a finally block on the way:");
		try
		{
			try
			{
				Console.WriteLine("  value " + Failing.Read());
			}
			finally
			{
				Console.WriteLine("  finally");
			}
		}
		catch (Exception e)
		{
			Console.WriteLine("  " + e.GetType().Name + ", the same: " + ReferenceEquals(e, first));
		}
	}
}