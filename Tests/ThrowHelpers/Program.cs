using System;
using System.Collections;

// The static methods of the exception classes that check an argument and throw (ArgumentNullException.ThrowIfNull
// and its relatives), the actual value of ArgumentOutOfRangeException, and Exception.Data.
internal sealed class Resource
{
	private bool disposed;

	public void Dispose() => disposed = true;

	public int Read()
	{
		ObjectDisposedException.ThrowIf(disposed, this);
		return 7;
	}

	public int ReadByType()
	{
		ObjectDisposedException.ThrowIf(disposed, typeof(Resource));
		return 8;
	}
}

internal static class Program
{
	private static void Show(string label, Action action)
	{
		try
		{
			action();
			Console.WriteLine(label + ": no exception");
		}
		catch (ArgumentOutOfRangeException exception)
		{
			Console.WriteLine(label + ": out of range, " + exception.ParamName + ", " + (exception.ActualValue ?? "no value") + ", " + exception.Message.Replace(Environment.NewLine, " | "));
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine(label + ": null, " + exception.ParamName + ", " + exception.Message);
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine(label + ": argument, " + exception.ParamName + ", " + exception.Message);
		}
		catch (ObjectDisposedException exception)
		{
			Console.WriteLine(label + ": disposed, " + exception.ObjectName + ", " + exception.Message.Replace(Environment.NewLine, " | "));
		}
	}

	private static int Length(string? text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return text.Length;
	}

	private static string Name(string? name)
	{
		ArgumentException.ThrowIfNullOrEmpty(name);
		return name;
	}

	private static string Title(string? title)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(title, "heading");
		return title;
	}

	private static int Index(int index, int count)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(index, 0);
		ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);
		return index;
	}

	private static double Ratio(double ratio)
	{
		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(ratio, 0.0);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(ratio, 1.0, "share");
		return ratio;
	}

	private static string Mode(string mode)
	{
		ArgumentOutOfRangeException.ThrowIfEqual(mode, "none");
		return mode;
	}

	private static int Version(int version)
	{
		ArgumentOutOfRangeException.ThrowIfNotEqual(version, 2);
		return version;
	}

	private static unsafe int First(int* values)
	{
		ArgumentNullException.ThrowIfNull(values);
		return *values;
	}

	private static unsafe int Main()
	{
		Show("length", () => Console.WriteLine(Length("four")));
		Show("length null", () => Length(null));
		Show("name", () => Console.WriteLine(Name("n")));
		Show("name null", () => Name(null));
		Show("name empty", () => Name(""));
		Show("title", () => Console.WriteLine(Title(" t ")));
		Show("title blank", () => Title("  "));
		Show("title null", () => Title(null));

		Show("index", () => Console.WriteLine(Index(2, 3)));
		Show("index low", () => Index(-1, 3));
		Show("index high", () => Index(3, 3));
		Show("ratio", () => Console.WriteLine(Ratio(0.5)));
		Show("ratio zero", () => Ratio(0.0));
		Show("ratio high", () => Ratio(1.5));
		Show("mode", () => Console.WriteLine(Mode("fast")));
		Show("mode none", () => Mode("none"));
		Show("version", () => Console.WriteLine(Version(2)));
		Show("version 3", () => Version(3));

		int value = 5;
		Console.WriteLine(First(&value));
		try
		{
			First(null);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("pointer: " + exception.ParamName);
		}

		var resource = new Resource();
		Show("read", () => Console.WriteLine(resource.Read()));
		resource.Dispose();
		Show("read disposed", () => resource.Read());
		Show("read disposed by type", () => resource.ReadByType());

		// the constructors with a value
		Show("constructed", () => throw new ArgumentOutOfRangeException("size", 12, "Too large."));
		Show("constructed null value", () => throw new ArgumentOutOfRangeException("size", null, "Too large."));
		var inner = new InvalidOperationException("inner");
		var outer = new ArgumentOutOfRangeException("Outer.", inner);
		Console.WriteLine(outer.Message + " " + (outer.InnerException == inner) + " " + (outer.ParamName == null));
		var outerNull = new ArgumentNullException("Outer null.", inner);
		Console.WriteLine(outerNull.Message + " " + (outerNull.InnerException == inner) + " " + (outerNull.ParamName == null));

		// Exception.Data
		var exceptionWithData = new InvalidOperationException("data");
		IDictionary data = exceptionWithData.Data;
		Console.WriteLine(data.Count);
		data["attempt"] = 3;
		data["file"] = "a.txt";
		Console.WriteLine(exceptionWithData.Data.Count + " " + exceptionWithData.Data["attempt"] + " " + exceptionWithData.Data["file"]);
		Console.WriteLine(ReferenceEquals(data, exceptionWithData.Data));
		Console.WriteLine(new Exception().Data.Contains("attempt"));
		return 0;
	}
}
