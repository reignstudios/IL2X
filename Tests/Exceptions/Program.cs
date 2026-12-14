using System;

// Exceptions: throw, catch by type and with filters (when), finally, nesting, rethrow, runtime exceptions
// and unwinding.
internal class AppException : Exception
{
	public int Code { get; }

	public AppException(string message, int code) : base(message)
	{
		Code = code;
	}
}

internal sealed class FatalException : AppException
{
	public FatalException(string message) : base(message, 99)
	{
	}

	public override string Message => "fatal: " + base.Message;
}

internal sealed class Guard : IDisposable
{
	private readonly string name;

	public Guard(string name)
	{
		this.name = name;
	}

	public void Dispose() => Program.Log("dispose " + name);
}

internal static class Program
{
	private static int s_depth;

	public static void Log(string message)
	{
		Console.WriteLine(message);
	}

	private static void Throw(int kind)
	{
		switch (kind)
		{
			case 1: throw new AppException("app", 7);
			case 2: throw new FatalException("disk");
			case 3: throw new InvalidOperationException("invalid");
			case 4: throw new ArgumentNullException("argument");
			default: return;
		}
	}

	private static string Classify(int kind)
	{
		try
		{
			Throw(kind);
			return "none";
		}
		catch (FatalException exception)
		{
			return "fatal " + exception.Code.ToString();
		}
		catch (AppException exception)
		{
			return "app " + exception.Code.ToString();
		}
		catch (ArgumentException exception)
		{
			return "argument " + exception.ParamName;
		}
		catch (Exception exception)
		{
			return "other " + exception.Message;
		}
	}

	private static int FinallyOrder(int kind)
	{
		int result = 0;
		try
		{
			Log("try");
			try
			{
				Throw(kind);
				Log("inner done");
				result = 1;
			}
			finally
			{
				Log("inner finally");
				result += 10;
			}
			Log("after inner");
		}
		catch (AppException exception)
		{
			Log("caught " + exception.Message);
			result += 100;
		}
		finally
		{
			Log("outer finally");
			result += 1000;
		}
		return result;
	}

	private static int ReturnThroughFinally(int value)
	{
		try
		{
			if (value > 0) return value * 2;
			return -1;
		}
		finally
		{
			Log("finally " + value.ToString());
		}
	}

	private static int LoopWithFinally()
	{
		int sum = 0;
		for (int i = 0; i < 6; ++i)
		{
			try
			{
				if (i == 1) continue;
				if (i == 4) break;
				sum += i;
			}
			finally
			{
				sum += 100;
			}
		}
		return sum;
	}

	private static void Rethrow()
	{
		try
		{
			Throw(2);
		}
		catch (AppException)
		{
			Log("rethrowing");
			throw;
		}
	}

	private static void Wrap()
	{
		try
		{
			Throw(3);
		}
		catch (Exception exception)
		{
			throw new AppException("wrapped", 5 + (exception.InnerException == null ? 0 : 1));
		}
	}

	private static void Recurse(int depth)
	{
		++s_depth;
		try
		{
			if (depth == 0) throw new AppException("bottom", s_depth);
			Recurse(depth - 1);
		}
		finally
		{
			--s_depth;
		}
	}

	// locals changed inside a try block must keep their values in the handler
	private static int LocalsSurvive(int limit)
	{
		int count = 0;
		long total = 0;
		string last = "none";
		try
		{
			for (int i = 0; i < 100; ++i)
			{
				++count;
				total += i * 1000000000L;
				last = i.ToString();
				if (i == limit) throw new AppException("stop", i);
			}
		}
		catch (AppException exception)
		{
			Log(last + " " + total.ToString() + " " + exception.Code.ToString());
			return count;
		}
		return -1;
	}

	private static int RuntimeExceptions(int zero)
	{
		int caught = 0;
		string? text = zero == 0 ? null : "text";
		int[] array = new int[2];
		object boxed = 5;
		object word = "word";

		try { caught += text!.Length; }
		catch (NullReferenceException) { caught += 1; }

		try { caught += array[2 + zero]; }
		catch (IndexOutOfRangeException) { caught += 10; }

		try { caught += 10 / zero; }
		catch (DivideByZeroException) { caught += 100; }

		try { caught += (int)(10L % zero); }
		catch (DivideByZeroException) { caught += 1000; }

		try { caught += ((string)boxed).Length; }
		catch (InvalidCastException) { caught += 10000; }

		try { caught += (int)(long)boxed; }
		catch (InvalidCastException) { caught += 100000; }

		try { caught += ((AppException)word).Code; }
		catch (InvalidCastException) { caught += 1000000; }

		try { caught += (int.MinValue + zero) / (zero - 1); }
		catch (OverflowException) { caught += 10000000; }

		try
		{
			Exception? missing = zero == 0 ? null : new Exception();
			throw missing!;
		}
		catch (NullReferenceException) { caught += 100000000; }

		return caught;
	}

	// ---- filters: catch ... when ----

	private static bool Check(string name, bool result)
	{
		Log("filter " + name + " = " + result);
		return result;
	}

	private static bool Failing(Exception exception)
	{
		// an exception that leaves a filter means "no", and is gone
		throw new InvalidOperationException("thrown in a filter for " + exception.Message);
	}

	private static bool Guarded(AppException exception)
	{
		// a filter with exception handling of its own
		try
		{
			if (exception.Code > 5) Throw(3);
			return false;
		}
		catch (InvalidOperationException)
		{
			return true;
		}
		finally
		{
			Log("filter finally");
		}
	}

	private static string FilterByCode(int code)
	{
		try
		{
			throw new AppException("coded", code);
		}
		catch (AppException exception) when (exception.Code == 1)
		{
			return "one";
		}
		catch (AppException exception) when (exception.Code == 2 || exception.Code == 3)
		{
			return "two or three: " + exception.Code;
		}
		catch (AppException exception) when (exception.Code > 100)
		{
			return "large";
		}
		catch (AppException exception)
		{
			return "other: " + exception.Code;
		}
	}

	private static string FilterByKind(int kind, bool flag)
	{
		int attempts = 0;
		string state = "start";
		try
		{
			try
			{
				++attempts;
				state = "thrown";
				Throw(kind);
				return "nothing thrown";
			}
			catch (FatalException) when (Check("fatal", flag))
			{
				return "fatal taken";
			}
			catch (AppException exception) when (Check("app " + state + " " + attempts, exception.Code == 7 && flag))
			{
				return "app taken";
			}
			catch (InvalidOperationException) when (flag)
			{
				return "invalid taken";
			}
			catch when (kind == 4 && Check("anything", flag))
			{
				return "anything taken";
			}
		}
		catch (Exception exception)
		{
			// no filter said yes: the exception went on
			return "outer: " + exception.GetType().Name;
		}
	}

	private static void Filters()
	{
		for (int code = 0; code <= 4; ++code) Log(FilterByCode(code));
		Log(FilterByCode(1000));

		for (int kind = 0; kind <= 4; ++kind)
		{
			Log(FilterByKind(kind, true));
			Log(FilterByKind(kind, false));
		}

		// a filter that throws
		try
		{
			Throw(1);
		}
		catch (AppException exception) when (Failing(exception))
		{
			Log("not reached");
		}
		catch (AppException exception)
		{
			Log("after a filter that threw: " + exception.Message);
		}

		// a filter that handles exceptions itself; the exception of the handler is still the first one
		try
		{
			Throw(1);
		}
		catch (AppException exception) when (Guarded(exception))
		{
			Log("guarded: " + exception.Message + " " + exception.Code);
		}

		// throw; in a handler with a filter, and a filter in a loop
		int taken = 0;
		int passed = 0;
		for (int i = 0; i < 10; ++i)
		{
			try
			{
				try
				{
					throw new AppException("loop", i);
				}
				catch (AppException exception) when (exception.Code % 2 == 0)
				{
					++taken;
					if (i == 4) throw;
				}
			}
			catch (AppException exception) when (exception.Code == 4)
			{
				Log("thrown again: " + exception.Code);
			}
			catch (AppException)
			{
				++passed;
			}
		}
		Log("taken " + taken + ", passed " + passed);

		// a filter sees what the try block did, and what it does itself stays
		int seen = 0;
		string where = "before";
		try
		{
			where = "inside";
			Throw(3);
		}
		catch (Exception exception) when ((seen = where.Length + exception.Message.Length) < 0)
		{
			Log("not reached");
		}
		catch (InvalidOperationException)
		{
			Log("seen " + seen + " " + where);
		}

		// a filter far up the stack
		try
		{
			Recurse(20);
		}
		catch (AppException exception) when (exception.Code == 21)
		{
			Log("depth " + exception.Code + " now " + s_depth);
		}
	}

	// several exceptions in one, given as a list
	private static void Aggregates()
	{
		var failures = new System.Collections.Generic.List<Exception> { new InvalidOperationException("first"), new ArgumentException("second") };
		var aggregate = new AggregateException("Failed twice.", failures);
		failures.Clear();
		Log(aggregate.Message);
		Log(aggregate.InnerExceptions.Count.ToString());
		Log(aggregate.InnerException!.Message);
		Log(new AggregateException(new System.Collections.Generic.List<Exception> { new FormatException("only") }).Message);
		Log(new AggregateException("Nothing failed.", new System.Collections.Generic.List<Exception>()).InnerExceptions.Count.ToString());

		try
		{
			new AggregateException("no list", (System.Collections.Generic.IEnumerable<Exception>)null!);
		}
		catch (ArgumentNullException exception)
		{
			Log("no list: " + exception.ParamName);
		}

		try
		{
			new AggregateException("no element", new System.Collections.Generic.List<Exception> { null! });
		}
		catch (ArgumentException)
		{
			Log("no element: ArgumentException");
		}
	}

	private static int Main()
	{
		for (int kind = 0; kind <= 4; ++kind) Log(Classify(kind));

		Log(FinallyOrder(0).ToString());
		Log(FinallyOrder(1).ToString());
		try
		{
			FinallyOrder(3);
		}
		catch (InvalidOperationException exception)
		{
			Log("escaped: " + exception.Message);
		}

		Log(ReturnThroughFinally(21).ToString());
		Log(ReturnThroughFinally(-5).ToString());
		Log(LoopWithFinally().ToString());

		try
		{
			Rethrow();
		}
		catch (Exception exception)
		{
			Log(exception.Message);
			Log((exception is FatalException).ToString());
		}

		try
		{
			Wrap();
		}
		catch (AppException exception)
		{
			Log(exception.Message + " " + exception.Code.ToString());
		}

		try
		{
			Recurse(50);
		}
		catch (AppException exception)
		{
			Log("depth " + exception.Code.ToString() + " now " + s_depth.ToString());
		}

		Log(LocalsSurvive(37).ToString());
		Log(RuntimeExceptions(0).ToString());

		// using disposes on both paths
		using (new Guard("normal"))
		{
			Log("in using");
		}
		try
		{
			using (new Guard("first"))
			using (new Guard("second"))
			{
				Throw(1);
			}
		}
		catch (AppException)
		{
			Log("after using");
		}

		// exceptions thrown inside handlers
		int stage = 0;
		try
		{
			try
			{
				Throw(1);
			}
			catch (AppException)
			{
				stage = 1;
				Throw(3);
			}
			finally
			{
				stage += 10;
			}
		}
		catch (InvalidOperationException)
		{
			stage += 100;
		}
		Log(stage.ToString());

		Filters();
		Aggregates();

		Log(new Exception().Message);
		Log(new InvalidCastException().Message);
		return stage;
	}
}
