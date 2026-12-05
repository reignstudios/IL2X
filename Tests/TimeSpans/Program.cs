using System;
using System.Diagnostics;
using System.Threading;

// TimeSpan, and where time spans come from: Stopwatch.Elapsed.
internal static class Program
{
	private static void Print(string label, bool value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, long value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, double value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value.ToString());
	}

	private static void Print(string label, TimeSpan value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value.ToString());
	}

	private static void Parts()
	{
		var span = new TimeSpan(1, 2, 3, 4, 5);
		Print("span", span);
		Print("Ticks", span.Ticks);
		Print("Days", span.Days);
		Print("Hours", span.Hours);
		Print("Minutes", span.Minutes);
		Print("Seconds", span.Seconds);
		Print("Milliseconds", span.Milliseconds);
		Print("TotalDays", span.TotalDays);
		Print("TotalHours", span.TotalHours);
		Print("TotalMinutes", span.TotalMinutes);
		Print("TotalSeconds", span.TotalSeconds);
		Print("TotalMilliseconds", span.TotalMilliseconds);

		var negative = new TimeSpan(-1, -2, -3, -4, -5);
		Print("negative", negative);
		Print("negative: Hours", negative.Hours);
		Print("negative: Milliseconds", negative.Milliseconds);
		Print("negative: TotalSeconds", negative.TotalSeconds);

		Print("hours, minutes, seconds", new TimeSpan(25, 61, 61));
		Print("days, hours, minutes, seconds", new TimeSpan(10, 0, 0, 0));
		Print("ticks", new TimeSpan(1));
		Print("default", default(TimeSpan));
	}

	private static void Conversions()
	{
		Print("FromDays(1.5)", TimeSpan.FromDays(1.5));
		Print("FromHours(2.25)", TimeSpan.FromHours(2.25));
		Print("FromMinutes(90)", TimeSpan.FromMinutes(90));
		Print("FromSeconds(4.55)", TimeSpan.FromSeconds(4.55));
		Print("FromSeconds(-0.5)", TimeSpan.FromSeconds(-0.5));
		Print("FromMilliseconds(250)", TimeSpan.FromMilliseconds(250));
		Print("FromMilliseconds(1.5)", TimeSpan.FromMilliseconds(1.5));
		Print("FromTicks(12345678)", TimeSpan.FromTicks(12345678));
		Print("FromSeconds(1.5).Ticks", TimeSpan.FromSeconds(1.5).Ticks);
		Print("FromMilliseconds(250).TotalSeconds", TimeSpan.FromMilliseconds(250).TotalSeconds);

		Print("Zero", TimeSpan.Zero);
		Print("MaxValue", TimeSpan.MaxValue);
		Print("MinValue", TimeSpan.MinValue);

		try
		{
			TimeSpan.FromSeconds(double.NaN);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("NaN is no time span");
		}

		try
		{
			TimeSpan.FromDays(1E+10);
			Console.WriteLine("unreachable");
		}
		catch (OverflowException)
		{
			Console.WriteLine("too long");
		}
	}

	private static void Arithmetic()
	{
		TimeSpan minute = TimeSpan.FromMinutes(1);
		TimeSpan second = TimeSpan.FromSeconds(1);

		Print("sum", minute + second);
		Print("difference", second - minute);
		Print("negated", -minute);
		Print("Add", minute.Add(minute));
		Print("Subtract", minute.Subtract(second));
		Print("Duration", (second - minute).Duration());
		Print("Negate", second.Negate());

		Print("==", minute == TimeSpan.FromSeconds(60));
		Print("!=", minute != second);
		Print("<", second < minute);
		Print("<=", minute <= second);
		Print(">", second > minute);
		Print(">=", minute >= TimeSpan.FromSeconds(60));
		Print("CompareTo", second.CompareTo(minute) * 10 + minute.CompareTo(minute));
		Print("Compare", TimeSpan.Compare(minute, second));
		Print("Equals", minute.Equals(TimeSpan.FromSeconds(60)));
		Print("Equals (boxed)", minute.Equals((object)second));
		Print("same hash", minute.GetHashCode() == TimeSpan.FromSeconds(60).GetHashCode());

		try
		{
			Print("unreachable", TimeSpan.MaxValue + new TimeSpan(1));
		}
		catch (OverflowException)
		{
			Console.WriteLine("sum too long");
		}

		try
		{
			Print("unreachable", TimeSpan.MinValue.Duration());
		}
		catch (OverflowException)
		{
			Console.WriteLine("duration too long");
		}

		try
		{
			Print("unreachable", -TimeSpan.MinValue);
		}
		catch (OverflowException)
		{
			Console.WriteLine("negation too long");
		}
	}

	private static void Elapsed()
	{
		var watch = new Stopwatch();
		Print("new", watch.Elapsed);

		watch.Start();
		Thread.Sleep(50);
		watch.Stop();

		// timers are allowed to wake a little early, and a busy machine wakes late
		TimeSpan elapsed = watch.Elapsed;
		Print("slept about 50 ms", elapsed.TotalMilliseconds >= 40 && elapsed.TotalSeconds < 10);
		Print("Elapsed matches ElapsedMilliseconds", Math.Abs(elapsed.TotalMilliseconds - watch.ElapsedMilliseconds) <= 1);
		Print("stopped: time stands still", watch.Elapsed == elapsed);

		watch.Restart();
		Thread.Sleep(TimeSpan.FromMilliseconds(20));
		Print("slept a time span", watch.Elapsed > TimeSpan.FromMilliseconds(10));
		Console.WriteLine($"Render Time: {Math.Round(TimeSpan.FromMilliseconds(4554.9).TotalSeconds, 2)}s");
	}

	private static int Main()
	{
		Parts();
		Conversions();
		Arithmetic();
		Elapsed();
		return 0;
	}
}
