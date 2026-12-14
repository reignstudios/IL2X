using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

internal static partial class Program
{
	/// <summary>A value type with formats of its own.</summary>
	private struct Point : IFormattable
	{
		public int X;
		public int Y;

		public Point(int x, int y)
		{
			X = x;
			Y = y;
		}

		public override string ToString()
		{
			return "(" + X.ToString() + ", " + Y.ToString() + ")";
		}

		public string ToString(string? format, IFormatProvider? provider)
		{
			if (format == null) return "<" + X.ToString() + " " + Y.ToString() + ">";
			return "<" + X.ToString(format, provider) + " " + Y.ToString(format, provider) + ">";
		}
	}

	/// <summary>A class that only has ToString.</summary>
	private sealed class Named
	{
		private readonly string _name;

		public Named(string name)
		{
			_name = name;
		}

		public override string ToString()
		{
			return "Named(" + _name + ")";
		}
	}

	private static unsafe void Builders()
	{
		Section("StringBuilder");

		StringBuilder builder = new StringBuilder();
		P("empty", builder.Length.ToString() + " [" + builder.ToString() + "] " + (builder.Capacity >= 0).ToString() + " " + builder.MaxCapacity.ToString());

		builder.Append("text").Append(' ').Append('x', 3).Append(' ').Append(true).Append(' ').Append(false);
		builder.Append(' ').Append((sbyte)-8).Append(' ').Append((byte)8).Append(' ').Append((short)-16).Append(' ').Append((ushort)16);
		builder.Append(' ').Append(-32).Append(' ').Append(32u).Append(' ').Append(-64L).Append(' ').Append(64UL);
		builder.Append(' ').Append(1.5f).Append(' ').Append(-2.25).Append(' ').Append((object)"object").Append(' ').Append((object?)null).Append((string?)null);
		builder.Append(' ').Append(new char[] { 'a', 'b', 'c' }).Append(' ').Append(new char[] { 'a', 'b', 'c', 'd' }, 1, 2).Append(' ').Append("substring", 3, 6);
		builder.Append(' ').Append("span".AsSpan(1)).Append(' ').Append(new Named("n")).Append(' ').Append(new Point(1, 2)).Append((char[]?)null);
		P("Append", builder.ToString() + " " + builder.Length.ToString());

		char[] letters = { 'p', 'q', 'r' };
		fixed (char* pointer = letters)
		{
			builder.Clear().Append(pointer, 2);
		}
		StringBuilder other = new StringBuilder("other");
		builder.Append(other).Append(other, 1, 3).Append((StringBuilder?)null);
		P("Append more", builder.ToString() + " " + builder.Length.ToString() + " " + Try(() => new StringBuilder().Append("abc", 2, 5).ToString()) + " " + Try(() => new StringBuilder().Append('x', -1).ToString()));

		builder.Clear();
		builder.AppendLine("one").AppendLine().Append("two").AppendLine();
		P("AppendLine", Lines(builder.ToString()) + " " + (builder.Length == 6 + 3 * Environment.NewLine.Length).ToString());

		// constructors
		P("ctor", new StringBuilder(64).Length.ToString() + " " + (new StringBuilder(64).Capacity >= 64).ToString() + " " + new StringBuilder("init").ToString() + " " + new StringBuilder("init", 32).ToString() + " " + new StringBuilder("initial", 2, 3, 16).ToString() + " " + new StringBuilder(4, 8).MaxCapacity.ToString() + " " + new StringBuilder((string?)null).Length.ToString() + " " + Try(() => new StringBuilder(-1).ToString()) + " " + Try(() => new StringBuilder(4, 2).ToString()) + " " + Try(() => new StringBuilder("abc", 2, 5, 8).ToString()));
		P("max capacity", Try(() => new StringBuilder(2, 4).Append("hello").ToString()) + " " + Try(() => new StringBuilder(2, 4).Append("hell").ToString()));

		// length, capacity and the indexer
		builder = new StringBuilder("0123456789");
		builder.Length = 4;
		string truncated = builder.ToString();
		builder.Length = 6;
		P("Length", truncated + " " + builder.Length.ToString() + " " + ((int)builder[5]).ToString() + " " + Codes(builder.ToString()) + " " + Try(() => { new StringBuilder().Length = -1; return "set"; }));
		builder.Clear().Append("abcdef");
		builder[0] = 'A';
		builder[5] = 'F';
		P("indexer", builder.ToString() + " " + builder[2].ToString() + " " + Try(() => builder[6].ToString()) + " " + Try(() => { builder[-1] = 'x'; return "set"; }));
		int ensured = builder.EnsureCapacity(100);
		P("capacity", (ensured >= 100).ToString() + " " + (builder.Capacity >= 100).ToString() + " " + builder.ToString() + " " + Try(() => builder.EnsureCapacity(-1).ToString()));
		builder.Capacity = 200;
		P("capacity set", (builder.Capacity >= 200).ToString() + " " + builder.ToString() + " " + Try(() => { builder.Capacity = 2; return "set"; }));

		// reading
		char[] target = { '.', '.', '.', '.', '.', '.' };
		builder.CopyTo(1, target, 2, 3);
		Span<char> span = new char[4];
		builder.CopyTo(2, span, 4);
		P("reading", builder.ToString(1, 3) + " [" + builder.ToString(6, 0) + "] " + new string(target) + " " + new string(span) + " " + Try(() => builder.ToString(4, 5)) + " " + Try(() => { builder.CopyTo(0, target, 4, 5); return "copied"; }));
		P("Equals", builder.Equals(new StringBuilder("AbcdeF")).ToString() + " " + builder.Equals(new StringBuilder("abcdef")).ToString() + " " + builder.Equals((StringBuilder?)null).ToString() + " " + builder.Equals("AbcdeF".AsSpan()).ToString() + " " + builder.Equals("Abc".AsSpan()).ToString());

		// changing
		builder = new StringBuilder("Hello World");
		builder.Insert(5, ",").Insert(0, "> ").Insert(builder.Length, '!').Insert(2, 42).Insert(2, true).Insert(0, 1.5).Insert(0, 'c').Insert(1, new char[] { 'x', 'y' }).Insert(0, (string?)null).Insert(3, "ab", 2).Insert(0, (object)"o").Insert(0, 7L).Insert(0, "span".AsSpan(2));
		P("Insert", builder.ToString() + " " + Try(() => new StringBuilder("abc").Insert(4, "x").ToString()) + " " + Try(() => new StringBuilder("abc").Insert(-1, 'x').ToString()) + " " + new StringBuilder("abc").Insert(3, "x").ToString() + " " + new StringBuilder("ab").Insert(1, (short)5).Insert(1, (byte)6).Insert(1, 7u).Insert(1, 8UL).Insert(1, 2.5f).ToString());
		builder = new StringBuilder("Hello World");
		builder.Remove(5, 1).Remove(0, 1).Remove(builder.Length - 1, 1);
		P("Remove", builder.ToString() + " " + new StringBuilder("abc").Remove(0, 3).Length.ToString() + " " + new StringBuilder("abc").Remove(3, 0).ToString() + " " + Try(() => new StringBuilder("abc").Remove(2, 2).ToString()) + " " + Try(() => new StringBuilder("abc").Remove(-1, 1).ToString()));
		builder = new StringBuilder("one two one two one");
		P("Replace", builder.Replace("one", "1").ToString() + " " + builder.Replace('t', 'T').ToString() + " " + builder.Replace("Two", "three", 2, 5).ToString() + " " + builder.Replace('1', 'I', 0, 3).ToString() + " " + builder.Replace("I", "").ToString() + " " + builder.Replace("three", null).ToString() + " " + new StringBuilder("aaaa").Replace("aa", "a").ToString() + " " + new StringBuilder("aaa").Replace("a", "aa").ToString() + " " + new StringBuilder("abc").Replace("x", "y").ToString() + " " + Try(() => new StringBuilder("abc").Replace("", "y").ToString()) + " " + Try(() => new StringBuilder("abc").Replace(null!, "y").ToString()) + " " + Try(() => new StringBuilder("abc").Replace("a", "b", 2, 5).ToString()));

		// joining
		List<int> numbers = new List<int>();
		numbers.Add(1);
		numbers.Add(2);
		numbers.Add(3);
		builder = new StringBuilder();
		builder.AppendJoin(", ", new string[] { "a", "b", "c" }).Append(" | ").AppendJoin('-', new string[] { "a", "b" }).Append(" | ").AppendJoin(", ", new object[] { 1, "x", 2.5 }).Append(" | ").AppendJoin(';', new object[] { 'c', true }).Append(" | ").AppendJoin("+", numbers).Append(" | ").AppendJoin('+', numbers).Append(" | ").AppendJoin(", ", new string[0]).Append("|");
		P("AppendJoin", builder.ToString());

		// AppendFormat
		builder = new StringBuilder();
		builder.AppendFormat("{0}", 1).Append(' ').AppendFormat("{0}-{1}", 1, "two").Append(' ').AppendFormat("{0}-{1}-{2}", 1, "two", 3.5).Append(' ').AppendFormat("{0}{1}{2}{3}", 1, 2, 3, 4).Append(' ').AppendFormat("{0,4:X2}|{1,-4}|", 255, 'c').Append(' ').AppendFormat(CultureInfo.InvariantCulture, "{0:N1}", 1234.56).Append(' ').AppendFormat(CultureInfo.InvariantCulture, "{0}{1}", 'a', 'b').Append(' ').AppendFormat((IFormatProvider?)null, "{0}{1}{2}", 'a', 'b', 'c').Append(' ').AppendFormat((IFormatProvider?)null, "{0}{1}{2}{3}", new object[] { 'a', 'b', 'c', 'd' });
		P("AppendFormat", builder.ToString() + " " + Try(() => new StringBuilder().AppendFormat("{1}", 1).ToString()) + " " + Try(() => new StringBuilder().AppendFormat(null!, 1).ToString()));

		// interpolated strings appended directly
		int count = 3;
		double ratio = 0.125;
		string name = "name";
		builder = new StringBuilder("start ");
		builder.Append($"count={count} ratio={ratio:P1} name={name,6}|{name,-6}| ");
		builder.Append(CultureInfo.InvariantCulture, $"{ratio * 10000:N2} {count:D3} {new Point(3, 4)} {new Point(3, 4):X2} {new Named("x")} {'c'} {true} {(object?)null}|");
		builder.AppendLine($" hex={count + 252:x}");
		builder.AppendLine(CultureInfo.InvariantCulture, $"{name.AsSpan(1)}{ratio,8:F2}{count,-3}.");
		P("interpolated", Lines(builder.ToString()));

		// growth
		builder = new StringBuilder(1);
		int sum = 0;
		for (int i = 0; i < 2000; ++i)
		{
			builder.Append(i).Append(',');
		}
		string all = builder.ToString();
		for (int i = 0; i < all.Length; ++i) sum += all[i] * (i % 7 + 1);
		P("growth", all.Length.ToString() + " " + sum.ToString() + " " + builder.Length.ToString() + " " + all.Substring(all.Length - 10));
	}

	private static void CompositeFormatting()
	{
		Section("composite formatting");

		P("simple", string.Format("{0}", 42) + " " + string.Format("{0} {1}", "a", "b") + " " + string.Format("{0} {1} {2}", 1, 2, 3) + " " + string.Format("{0} {1} {2} {3}", 1, 2, 3, 4) + " " + string.Format("{1} {0} {1}", "x", "y") + " " + string.Format("no holes") + " " + string.Format("", 1).Length.ToString());
		P("alignment", "[" + string.Format("{0,5}", 42) + "] [" + string.Format("{0,-5}", 42) + "] [" + string.Format("{0,1}", 12345) + "] [" + string.Format("{0,0}", 1) + "] [" + string.Format("{0, 6}", "ab") + "] [" + string.Format("{0 ,-6 }", "ab") + "] [" + string.Format("{0,10:F2}", 3.14159) + "] [" + string.Format("{0,-10:E1}", 31415.9) + "]");
		P("formats", string.Format("{0:X4} {0:x} {0:D5} {0:N0} {0:F1} {0:E2} {0:P0} {0:#,##0.0} {0:000000}", 48879) + " " + string.Format("{0:F3} {0:0.0} {0:G3} {0:E} {0:R} {0:P}", 2.71828) + " " + string.Format("{0:F1} {1:X} {2:N0} {3:D3} {4:x2} {5:F0}", 1.25f, 255L, 1234567u, (short)7, (byte)10, 2.5));
		P("escapes", string.Format("{{0}}") + " " + string.Format("{{{0}}}", 1) + " " + string.Format("{0}}}", 1) + " " + string.Format("{{{{") + " " + string.Format("a{{b}}c{0}d", 1) + " " + string.Format("{0:0.0}}}", 1.5));
		P("arguments", string.Format("{0}|{1}|{2}|{3}|{4}|{5}|{6}", 'c', true, "s", 1.5f, 2.5, (object?)null, 9L) + " " + string.Format("{0}{1}", null, "x") + " " + string.Format("{0}", (object?)null).Length.ToString() + " " + string.Format("{0} {1}", new Named("n"), new Point(1, 2)) + " " + string.Format("{0:D2} {0,8:X}|", new Point(10, 11)) + " " + string.Format("{0}", new object[] { "array" }) + " " + string.Format("{0}{1}{2}{3}{4}", 1, 2, 3, 4, 5) + " " + string.Format("{4}{3}{2}{1}{0}", new object[] { 1, 2, 3, 4, 5 }));
		P("provider", string.Format(CultureInfo.InvariantCulture, "{0:N2}", 1234.5) + " " + string.Format(CultureInfo.InvariantCulture, "{0} {1}", 1, 2) + " " + string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", 1, 2, 3) + " " + string.Format((IFormatProvider?)null, "{0} {1} {2} {3}", 1, 2, 3, 4) + " " + string.Format(NumberFormatInfo.InvariantInfo, "{0:F1}", 0.25));
		P("errors", Try(() => string.Format("{0", 1)) + " " + Try(() => string.Format("{1}", 1)) + " " + Try(() => string.Format("}", 1)) + " " + Try(() => string.Format("{", 1)) + " " + Try(() => string.Format("{0}{", 1)) + " " + Try(() => string.Format("{a}", 1)) + " " + Try(() => string.Format("{0,}", 1)) + " " + Try(() => string.Format("{0,x}", 1)) + " " + Try(() => string.Format("{-1}", 1)) + " " + Try(() => string.Format("{0:X", 1)) + " " + Try(() => string.Format("{}", 1)) + " " + Try(() => string.Format("{0:Q}", 1)) + " " + Try(() => string.Format(null!, 1)) + " " + Try(() => string.Format("{0}", (object[])null!)) + " " + Try(() => string.Format("{0} {2}", 1, 2)));
		P("long", string.Format("{0}{1}{2}{3}{4}{5}{6}{7}{8}{9}{10}{11}", 'a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'i', 'j', 'k', 'l') + " " + string.Format("{10}{11}{0}", 'a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'i', 'j', 'k', 'l') + " " + string.Format("{0,-3}|{1,3}|{2,-3:D2}|{3,5:0.0}|", 1, 2, 3, 4.25));

		Console.Write("console: {0}", 1);
		Console.Write(" {0}-{1}", "a", 2.5);
		Console.Write(" {0}{1}{2}", 'x', true, 3L);
		Console.Write(" {0}{1}{2}{3}", 1, 2, 3, 4);
		Console.WriteLine(" {0:X2}|{1,3}|{2}", 255, 7, null);
	}

	private static void Interpolation()
	{
		Section("interpolated strings");

		int i = 255;
		long l = -1234567890123L;
		uint u = 4000000000;
		ulong ul = 18000000000000000000;
		short s = -7;
		ushort us = 65535;
		sbyte sb = -8;
		byte b = 200;
		double d = 1234.5678;
		float f = 0.1f;
		char c = 'q';
		bool flag = true;
		string text = "text";
		string? nothing = null;
		object boxed = 42;
		object? nullObject = null;
		Point point = new Point(5, 6);
		Named named = new Named("x");
		int? nullable = 5;
		int? empty = null;
		double? nullableDouble = 2.5;
		DateTime? nullableDate = new DateTime(2024, 5, 6);

		P("plain", $"{i} {l} {u} {ul} {s} {us} {sb} {b} {d} {f} {c} {flag} {text} {nothing} {boxed} {nullObject} {point} {named} {nullable} {empty}|");
		P("formats", $"{i:X} {i:x8} {i:D5} {i:N0} {l:N0} {u:X} {ul:E3} {s:D4} {us:X} {sb:X} {b:X2} {d:F2} {d:E3} {d:N1} {d:0.0} {f:F3} {f:R} {d:C} {point:D3} {boxed:X4} {nullable:D3} {empty:D3} {nullableDouble:F2} {nullableDouble} {nullableDate:yyyy-MM-dd} {nullable,4:X}|".Replace('\u00A4', '$'));
		P("alignment", $"[{i,6}] [{i,-6}] [{text,8}] [{text,-8}] [{c,3}] [{flag,-6}] [{d,12:F1}] [{d,-12:E2}] [{i,2}] [{nothing,4}] [{point,10}] [{named,-10}] [{boxed,5:X}] [{nullObject,3}] [{l,20:N0}] [{f,7}] [{b,5:X2}] [{us,-7}]");
		P("mixed", $"a{i}b{text}c{d:F1}d{c}e{flag}f{l}g{f}h{point}i{named}j{nothing}k{i + 1}l{text.Length}m{text.ToUpper()}n{(i > 100 ? "big" : "small")}o");
		P("literal only", $"just {{braces}} and text" + $"");
		P("spans", $"{text.AsSpan(1)}|{text.AsSpan(1, 2),5}|{text.AsSpan(0, 2),-5}|");
		P("nested", $"outer {$"inner {i:X}"} {string.Format("{0:D4}", i)} {string.Join(",", new string[] { $"{c}", $"{flag}" })}");
		P("provider", string.Create(CultureInfo.InvariantCulture, $"{d:N2} {i} {f} {point:X} {text,6}|") + " " + string.Create(null, $"{d:F1}"));

		// more holes than fit the guess of the handler, and long values
		string longText = new string('z', 300);
		string result = $"{longText}{i}{longText}{d}{longText}";
		P("long", result.Length.ToString() + " " + result.Substring(298, 8) + " " + result.Substring(result.Length - 3));

		// the handler used directly
		DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(4, 3);
		handler.AppendLiteral("a=");
		handler.AppendFormatted(1);
		handler.AppendLiteral(", b=");
		handler.AppendFormatted(2.5, "F2");
		handler.AppendFormatted("s", 3);
		handler.AppendFormatted<int>(7, -3, "D2");
		handler.AppendFormatted("xyz".AsSpan(1));
		handler.AppendFormatted((object)"o", 2);
		handler.AppendFormatted(point);
		handler.AppendFormatted(point, 9, "D2");
		handler.AppendFormatted((string?)null);
		handler.AppendFormatted<string?>(null);
		handler.AppendFormatted('c', 2);
		string first = handler.ToString();
		string second = handler.ToStringAndClear();
		P("handler", first + "| " + (first == second).ToString() + " [" + handler.ToStringAndClear() + "]");

		DefaultInterpolatedStringHandler withProvider = new DefaultInterpolatedStringHandler(0, 1, CultureInfo.InvariantCulture);
		withProvider.AppendFormatted(1234.5, 12, "N2");
		P("handler provider", withProvider.ToStringAndClear());

		// values that change while the string is built are read in order
		int counter = 0;
		P("order", $"{++counter} {++counter} {counter++} {counter}");
	}
}
