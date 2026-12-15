using System;
using System.Globalization;
using System.Runtime.CompilerServices;

// System.Index and System.Range (^1 and 1..3 of C#), FormattableString, and the exception of a switch
// expression without a matching arm.
internal static class Program
{
	private enum Shape
	{
		Circle,
		Square,
		Triangle
	}

	private static int Main()
	{
		Indices();
		Ranges();
		Spans();
		FormattableStrings();
		SwitchExpressions();
		return 0;
	}

	private static void Indices()
	{
		Console.WriteLine("-- indices");
		Index first = 0;
		Index third = 2;
		Index last = ^1;
		Index end = Index.End;
		Console.WriteLine(first + " " + third + " " + last + " " + end + " " + Index.Start + " " + new Index(3, true) + " " + Index.FromStart(4) + " " + Index.FromEnd(5));
		Console.WriteLine("values: " + third.Value + " " + third.IsFromEnd + " " + last.Value + " " + last.IsFromEnd);
		Console.WriteLine("offsets in 10: " + third.GetOffset(10) + " " + last.GetOffset(10) + " " + end.GetOffset(10));
		Console.WriteLine("equal: " + third.Equals(new Index(2)) + " " + third.Equals(new Index(2, true)) + " " + last.Equals((object)Index.FromEnd(1)) + " " + (third.GetHashCode() == new Index(2).GetHashCode()));

		int[] numbers = { 10, 20, 30, 40, 50 };
		Console.WriteLine("array: " + numbers[third] + " " + numbers[last] + " " + numbers[^5]);
		string text = "hello";
		Console.WriteLine("string: " + text[third] + " " + text[last]);
		Span<int> span = numbers;
		Console.WriteLine("span: " + span[^2]);

		try
		{
			_ = new Index(-1);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}

		try
		{
			Console.WriteLine(numbers[^6]);
		}
		catch (IndexOutOfRangeException)
		{
			Console.WriteLine("IndexOutOfRangeException");
		}
	}

	private static string Part(Range range, int length)
	{
		(int offset, int count) = range.GetOffsetAndLength(length);
		return offset + "+" + count;
	}

	private static void Spans()
	{
		Console.WriteLine("-- spans and memory by index and range");
		string text = "hello world";
		Console.WriteLine(text.AsSpan(6..).ToString() + "|" + text.AsSpan(..5).ToString() + "|" + text.AsSpan(^5..^1).ToString() + "|" + text.AsSpan(^3).ToString()
			+ "|" + text.AsSpan(11..).Length);
		Console.WriteLine(text.AsMemory(6..).ToString() + "|" + text.AsMemory(1..^1).ToString() + "|" + text.AsMemory(^5).ToString());

		int[] numbers = { 1, 2, 3, 4, 5 };
		Console.WriteLine(string.Join(",", numbers.AsSpan(1..3).ToArray()) + "|" + string.Join(",", numbers.AsSpan(^2).ToArray()) + "|"
			+ string.Join(",", numbers.AsMemory(..2).ToArray()) + "|" + string.Join(",", numbers.AsMemory(^1).ToArray()));

		string? none = null;
		Console.WriteLine(none.AsSpan(..0).Length + " " + none.AsMemory(0..0).Length);
		try
		{
			Console.WriteLine(text.AsSpan(5..20).Length);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}
		try
		{
			Console.WriteLine(none.AsSpan(1..2).Length);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("ArgumentNullException");
		}
	}

	private static void Ranges()
	{
		Console.WriteLine("-- ranges");
		Range middle = 1..4;
		Range fromEnd = ^3..^1;
		Range tail = 2..;
		Range head = ..2;
		Console.WriteLine(middle + " " + fromEnd + " " + tail + " " + head + " " + Range.All + " " + Range.StartAt(3) + " " + Range.EndAt(^2));
		Console.WriteLine("parts: " + middle.Start + " " + middle.End + " " + tail.End.IsFromEnd);
		Console.WriteLine("in 5: " + Part(middle, 5) + " " + Part(fromEnd, 5) + " " + Part(tail, 5) + " " + Part(head, 5) + " " + Part(Range.All, 5));
		Console.WriteLine("equal: " + middle.Equals(1..4) + " " + middle.Equals(1..^1) + " " + middle.Equals((object)new Range(1, 4)) + " " + (middle.GetHashCode() == (1..4).GetHashCode()));

		int[] numbers = { 10, 20, 30, 40, 50 };
		Console.WriteLine("array: " + string.Join(",", numbers[middle]) + " | " + string.Join(",", numbers[fromEnd]) + " | " + string.Join(",", numbers[tail]) + " | " + string.Join(",", numbers[head]) + " | " + numbers[5..].Length + " | " + string.Join(",", numbers[..]));
		Console.WriteLine("a copy: " + !ReferenceEquals(numbers[..], numbers));

		string text = "hello world";
		Console.WriteLine("string: " + text[middle] + " | " + text[^5..] + " | " + text[..5] + " | '" + text[3..3] + "'");

		Span<int> span = numbers;
		Console.WriteLine("span: " + span[1..^1].Length + " " + span[^2..][0]);

		try
		{
			(6..).GetOffsetAndLength(5);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}

		try
		{
			Console.WriteLine(numbers[3..2].Length);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}
	}

	private static void FormattableStrings()
	{
		Console.WriteLine("-- formattable strings");
		double value = 1234.5;
		string name = "width";
		FormattableString formattable = $"{name} = {value:F2} ({value,10:N1})";
		Console.WriteLine("format: " + formattable.Format);
		Console.WriteLine("arguments: " + formattable.ArgumentCount + " " + formattable.GetArgument(0) + " " + formattable.GetArguments().Length);
		Console.WriteLine("invariant: " + FormattableString.Invariant(formattable));
		Console.WriteLine("with a provider: " + formattable.ToString(CultureInfo.InvariantCulture));
		Console.WriteLine("as IFormattable: " + ((IFormattable)formattable).ToString(null, CultureInfo.InvariantCulture));
		Console.WriteLine("invariant of an interpolated string: " + FormattableString.Invariant($"{1.5}:{2}"));

		FormattableString made = FormattableStringFactory.Create("{0}-{1}-{0}", "a", 7);
		Console.WriteLine("made: " + FormattableString.Invariant(made) + ", " + made.ArgumentCount + " arguments");

		FormattableString plain = $"no arguments";
		Console.WriteLine("plain: " + FormattableString.Invariant(plain) + ", " + plain.ArgumentCount + " arguments");
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Corners(Shape shape) => shape switch
	{
		Shape.Circle => 0,
		Shape.Square => 4,
	};

	private static void SwitchExpressions()
	{
		Console.WriteLine("-- switch expressions");
		Console.WriteLine(Corners(Shape.Circle) + " " + Corners(Shape.Square));
		try
		{
			Console.WriteLine(Corners(Shape.Triangle));
		}
		catch (SwitchExpressionException exception)
		{
			Console.WriteLine("SwitchExpressionException, value " + exception.UnmatchedValue + ", is InvalidOperationException: " + (exception is InvalidOperationException));
			Console.WriteLine(exception.Message.Replace("\r\n", " | ").Replace("\n", " | "));
		}

		Console.WriteLine(new SwitchExpressionException().Message + " " + (new SwitchExpressionException().UnmatchedValue == null));
		Console.WriteLine(new SwitchExpressionException("own message").Message);
	}
}
