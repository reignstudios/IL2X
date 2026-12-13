using System;
using System.Collections.Generic;
using System.Globalization;

public static class Program
{
	private const decimal Rate = 0.0725m;

	private static void Try(string label, Func<string> action)
	{
		try
		{
			Console.WriteLine(label + ": " + action());
		}
		catch (Exception e)
		{
			Console.WriteLine(label + ": " + e.GetType().Name);
		}
	}

	private static string Bits(decimal value)
	{
		int[] bits = decimal.GetBits(value);
		return bits[0].ToString("X8") + " " + bits[1].ToString("X8") + " " + bits[2].ToString("X8") + " scale " + ((bits[3] >> 16) & 0xFF).ToString() + (bits[3] < 0 ? " negative" : "");
	}

	/// <summary>Keeps the C# compiler from working out the result itself.</summary>
	private static decimal V(decimal value) => value;

	private static double F(double value) => value;

	private static float S(float value) => value;

	private static decimal Price(decimal amount, decimal tax = 0.19m) => amount + amount * tax;

	private static void Constants()
	{
		Console.WriteLine("-- constants --");
		Console.WriteLine(decimal.Zero);
		Console.WriteLine(decimal.One);
		Console.WriteLine(decimal.MinusOne);
		Console.WriteLine(decimal.MaxValue);
		Console.WriteLine(decimal.MinValue);
		Console.WriteLine(Rate);
		Console.WriteLine(1.50m);
		Console.WriteLine(-0.000m);
		Console.WriteLine(12345678901234567890.123456789m);
		Console.WriteLine(0.0000000000000000000000000001m);
		Console.WriteLine(Price(100m));
		Console.WriteLine(Price(100m, 0.07m));
		Console.WriteLine(Bits(1.50m));
		Console.WriteLine(Bits(-79228162514264337593543950335m));
		Console.WriteLine(Bits(new decimal(1, 2, 3, true, 4)));
		Console.WriteLine(new decimal(new int[] { 12345, 0, 0, 0x00030000 }));
		Console.WriteLine(new decimal(1.5).Scale);
		Try("bad scale", () => new decimal(1, 0, 0, false, 29).ToString());
		Try("bad bits", () => new decimal(new int[] { 1, 0, 0 }).ToString());
	}

	private static void Arithmetic()
	{
		Console.WriteLine("-- arithmetic --");
		decimal a = V(1.10m), b = V(2.205m);
		Console.WriteLine(a + b);
		Console.WriteLine(a - b);
		Console.WriteLine(b - a);
		Console.WriteLine(a * b);
		Console.WriteLine(b / a);
		Console.WriteLine(b % a);
		Console.WriteLine(-a);
		Console.WriteLine(+a);
		Console.WriteLine(V(0.1m) + V(0.2m) == V(0.3m));
		Console.WriteLine(V(1m) / V(3m));
		Console.WriteLine(V(2m) / V(3m));
		Console.WriteLine(V(20m) / V(3m));
		Console.WriteLine(-V(200m) / V(3m));
		Console.WriteLine(V(1.00m) / V(1m));
		Console.WriteLine(V(1m) / V(1.00m));
		Console.WriteLine(V(6m) / V(2.0m));
		Console.WriteLine(V(100m) / V(1.0m));
		Console.WriteLine(V(10m) / V(4m));
		Console.WriteLine(V(1m) / V(8m));
		Console.WriteLine(V(1m) / V(7m) * V(7m));
		Console.WriteLine(V(1.5m) * V(2.0m));
		Console.WriteLine(V(0.0000000000000001m) * V(0.0000000000000001m));
		Console.WriteLine(V(0.00000000000000015m) * V(0.0000000000001m));
		Console.WriteLine(V(1.2345678901234567890123456789m) * V(1.2345678901234567890123456789m));
		Console.WriteLine(V(79228162514264337593543950335m) - V(0.5m));
		Console.WriteLine(V(79228162514264337593543950335m) + V(0.4m));
		Console.WriteLine(V(7922816251426433759354395033.5m) + V(0.05m));
		Console.WriteLine(V(79228162514264337593543950335m) / V(3m));
		Console.WriteLine(V(79228162514264337593543950335m) * V(0.1m));
		Console.WriteLine(V(79228162514264337593543950335m) % V(7m));
		Console.WriteLine(-V(7.5m) % V(2m));
		Console.WriteLine(V(7.5m) % -V(2m));
		Console.WriteLine(V(5.25m) % V(0.5m));
		Console.WriteLine(V(1m) % V(0.3m));
		Console.WriteLine(V(0.1m) % V(79228162514264337593543950335m));

		decimal counter = V(1.5m);
		counter++;
		++counter;
		counter--;
		counter += V(0.25m);
		counter *= 2;
		Console.WriteLine(counter);

		decimal sum = 0;
		for (int i = 0; i < 1000; ++i) sum += V(0.001m);
		Console.WriteLine(sum);
		Console.WriteLine(sum == V(1m));

		Try("overflow add", () => (decimal.MaxValue + V(1m)).ToString());
		Try("overflow multiply", () => (decimal.MaxValue * V(1.1m)).ToString());
		Try("overflow divide", () => (decimal.MaxValue / V(0.5m)).ToString());
		Try("overflow subtract", () => (decimal.MinValue - V(1m)).ToString());
		Try("divide by zero", () => (V(1m) / decimal.Zero).ToString());
		Try("remainder by zero", () => (V(1m) % decimal.Zero).ToString());
	}

	private static void Rounding()
	{
		Console.WriteLine("-- rounding --");
		decimal[] values = { V(2.5m), V(3.5m), -V(2.5m), V(2.45m), V(2.55m), -V(0.5m), V(0.4999m), V(1234.5678m), -V(1234.5678m), V(7m), V(0.05m) };
		foreach (decimal value in values)
		{
			Console.WriteLine(value + ": " + decimal.Truncate(value) + " " + decimal.Floor(value) + " " + decimal.Ceiling(value) + " " + decimal.Round(value)
				+ " " + decimal.Round(value, 1) + " " + decimal.Round(value, 1, MidpointRounding.AwayFromZero) + " " + Math.Round(value, MidpointRounding.ToZero)
				+ " " + Math.Round(value, 1, MidpointRounding.ToNegativeInfinity) + " " + Math.Round(value, 1, MidpointRounding.ToPositiveInfinity));
		}
		Console.WriteLine(Math.Abs(-V(3.20m)) + " " + Math.Sign(-V(3.2m)) + " " + Math.Sign(V(0.0m)) + " " + Math.Max(V(1.5m), V(1.50m)) + " " + Math.Min(-V(1m), V(2m)) + " " + Math.Floor(-V(0.1m)) + " " + Math.Ceiling(V(0.1m)) + " " + Math.Truncate(-V(9.99m)));
		Console.WriteLine(decimal.Round(V(1.005m), 2) + " " + decimal.Round(V(1.015m), 2) + " " + decimal.Round(V(123.456m), 5) + " " + decimal.Round(V(0.00000000000000000000000000015m), 28));
		Try("round digits", () => decimal.Round(V(1m), 29).ToString());
	}

	private static void Comparing()
	{
		Console.WriteLine("-- comparing --");
		Console.WriteLine(V(1.0m) == V(1.00m));
		Console.WriteLine(V(1.0m).Equals(V(1.00m)));
		Console.WriteLine(V(1.0m).GetHashCode() == V(1.00m).GetHashCode());
		Console.WriteLine(((object)V(1.5m)).Equals(V(1.5m)));
		Console.WriteLine(((object)V(1.5m)).Equals(1.5));
		Console.WriteLine(V(1.5m) != V(1.6m));
		Console.WriteLine(-V(1m) < V(1m));
		Console.WriteLine(V(0.1m) > V(0.09m));
		Console.WriteLine(V(2m) <= V(2.0m));
		Console.WriteLine(-V(0.0m) >= V(0m));
		Console.WriteLine(decimal.Compare(V(1.5m), V(15m)) + " " + decimal.Compare(-V(1m), -V(2m)) + " " + V(3m).CompareTo(V(3.000m)) + " " + V(3m).CompareTo((object)V(4m)) + " " + V(3m).CompareTo(null));
		Console.WriteLine(decimal.MaxValue > decimal.MinValue);
		Console.WriteLine(V(79228162514264337593543950335m) > V(0.0000000000000000000000000001m));

		decimal[] values = { V(3.3m), -V(1m), V(10m), V(0.5m), V(3.30m), -V(7.25m), V(0m) };
		Array.Sort(values);
		Console.WriteLine(string.Join(" ", values));

		var list = new List<decimal> { V(2.5m), V(1m), V(2.50m), V(9m) };
		list.Sort();
		Console.WriteLine(string.Join(" ", list) + " " + list.IndexOf(V(2.500m)) + " " + list.Contains(V(9.0m)));

		var names = new Dictionary<decimal, string>();
		names[V(1.5m)] = "one and a half";
		names[V(1.50m)] = "the same";
		names[V(2m)] = "two";
		Console.WriteLine(names.Count + " " + names[V(1.500m)] + " " + names.ContainsKey(V(2.0m)));
	}

	private static void Conversions()
	{
		Console.WriteLine("-- conversions --");
		byte b = 200;
		sbyte sb = -100;
		short s = -30000;
		ushort us = 60000;
		char c = 'A';
		int i = int.MinValue;
		uint ui = uint.MaxValue;
		long l = long.MinValue;
		ulong ul = ulong.MaxValue;
		decimal fromByte = b, fromSByte = sb, fromShort = s, fromUShort = us, fromChar = c, fromInt = i, fromUInt = ui, fromLong = l, fromULong = ul;
		Console.WriteLine(fromByte + " " + fromSByte + " " + fromShort + " " + fromUShort + " " + fromChar + " " + fromInt + " " + fromUInt + " " + fromLong + " " + fromULong);

		Console.WriteLine((decimal)F(0.1) + " " + (decimal)F(1.5) + " " + (decimal)F(3.14159) + " " + (decimal)F(1e-5) + " " + (decimal)F(123456789.123456789) + " " + (decimal)F(1e20) + " " + (decimal)F(-2.5e-10) + " " + (decimal)F(0.0) + " " + (decimal)F(1e-30));
		Console.WriteLine((decimal)S(0.1f) + " " + (decimal)S(1.5f) + " " + (decimal)S(16777216f) + " " + (decimal)S(3.3e10f) + " " + (decimal)S(-1e-7f));
		Try("double too large", () => ((decimal)F(1e29)).ToString());
		Try("double nan", () => ((decimal)F(double.NaN)).ToString());

		decimal value = -V(1234.987m);
		Console.WriteLine((int)value + " " + (long)value + " " + (short)value + " " + (double)value + " " + (float)value + " " + (sbyte)V(12.9m) + " " + (byte)V(255.9m) + " " + (ushort)V(65535.5m) + " " + (uint)V(4294967295.9m) + " " + (ulong)V(18446744073709551615.9m) + " " + (char)V(65.7m));
		Console.WriteLine((int)V(2147483647.9m) + " " + (int)(-V(2147483648.9m)) + " " + (long)V(9223372036854775807.5m) + " " + (long)(-V(9223372036854775808.5m)) + " " + (uint)(-V(0.9m)));
		Console.WriteLine((double)decimal.MaxValue + " " + (double)V(0.1m) + " " + (double)(V(1m) / V(3m)) + " " + (float)(V(1m) / V(3m)) + " " + (double)V(0.0000000000000000000000000001m));
		Try("int overflow", () => ((int)V(2147483648m)).ToString());
		Try("int underflow", () => ((int)(-V(2147483649m))).ToString());
		Try("uint negative", () => ((uint)(-V(1m))).ToString());
		Try("byte overflow", () => ((byte)V(256m)).ToString());
		Try("long overflow", () => ((long)V(9223372036854775808m)).ToString());
		Try("ulong overflow", () => ((ulong)V(18446744073709551616m)).ToString());

		Console.WriteLine(Convert.ToDecimal(42) + " " + Convert.ToDecimal("12.50") + " " + Convert.ToDecimal(true) + " " + Convert.ToDecimal((object)7.25) + " " + Convert.ToDecimal((object)"3") + " " + Convert.ToDecimal(null) + " " + Convert.ToDecimal(2.5f));
		Console.WriteLine(Convert.ToInt32(V(2.5m)) + " " + Convert.ToInt32(V(3.5m)) + " " + Convert.ToInt32(-V(2.5m)) + " " + Convert.ToInt64(V(1.49m)) + " " + Convert.ToByte(V(254.5m)) + " " + Convert.ToDouble(V(1.25m)) + " " + Convert.ToBoolean(V(0.0m)) + " " + Convert.ToBoolean(V(0.1m)) + " " + Convert.ToString(V(1.20m)));
		object boxed = V(19.99m);
		Console.WriteLine(Convert.ToInt32(boxed) + " " + Convert.ToDouble(boxed) + " " + Convert.ToInt64(boxed) + " " + Convert.ToSingle(boxed) + " " + Convert.ToString(boxed) + " " + (boxed is decimal) + " " + (decimal)boxed);
		Try("decimal to char", () => Convert.ToChar(V(65m)).ToString());
		Try("object to decimal", () => Convert.ToDecimal(new object()).ToString());
		Console.WriteLine(decimal.ToOACurrency(V(12.34567m)) + " " + decimal.FromOACurrency(123456));
	}

	private static void Parsing()
	{
		Console.WriteLine("-- parsing --");
		string[] texts =
		{
			"0", "1", "-1", "+1", "1.50", "0.00", "-0.00", ".5", "5.", " 12 ", "1,234,567.891", "001.100", "79228162514264337593543950335", "-79228162514264337593543950335",
			"79228162514264337593543950336", "79228162514264337593543950335.4", "79228162514264337593543950335.5", "0.12345678901234567890123456789012345",
			"1.23456789012345678901234567895", "9.9999999999999999999999999999", "9.99999999999999999999999999995", "0.00000000000000000000000000005", "0.00000000000000000000000000004",
			"0.000000000000000000000000000050000001", "1e3", "abc", "", "1.2.3", "(5)", "$5", "0x10", "1 2", "--1", "12-", "1,,2", ",1", "123456789012345678901234567890"
		};
		foreach (string text in texts)
		{
			Console.WriteLine("'" + text + "': " + (decimal.TryParse(text, out decimal value) ? value.ToString() : "no"));
		}

		Console.WriteLine(decimal.Parse("1.5e3", NumberStyles.Float) + " " + decimal.Parse("1.50E1", NumberStyles.Float) + " " + decimal.Parse("15e-1", NumberStyles.Float) + " " + decimal.Parse("1E-28", NumberStyles.Float)
			+ " " + decimal.Parse("1E-30", NumberStyles.Float) + " " + decimal.Parse("0.5e-28", NumberStyles.Float) + " " + decimal.Parse("0E5", NumberStyles.Float) + " " + decimal.Parse("7.9e28", NumberStyles.Float));
		Console.WriteLine(decimal.Parse("(1,234.50)", NumberStyles.Currency) + " " + decimal.Parse("12-", NumberStyles.Number) + " " + decimal.Parse(" 42 ", NumberStyles.Integer) + " " + decimal.Parse("3.0", CultureInfo.InvariantCulture)
			+ " " + decimal.Parse("1234", NumberStyles.None) + " " + decimal.Parse("12.5".AsSpan()));
		Console.WriteLine(decimal.TryParse("1.5", NumberStyles.Integer, null, out decimal none) + " " + none + " " + decimal.TryParse((string?)null, out none) + " " + decimal.TryParse("7.50".AsSpan(), out decimal fromSpan) + " " + fromSpan);
		Try("parse null", () => decimal.Parse(null!).ToString());
		Try("parse text", () => decimal.Parse("one").ToString());
		Try("parse large", () => decimal.Parse("1e29", NumberStyles.Float).ToString());
		Try("parse hex", () => decimal.Parse("10", NumberStyles.HexNumber).ToString());
	}

	private static void Formatting()
	{
		Console.WriteLine("-- formatting --");
		decimal[] values = { 0m, 0.00m, 1m, -1m, 1.50m, 1234567.891m, -1234567.895m, 0.000012345m, 0.5m, 0.125m, 99.995m, 79228162514264337593543950335m, 0.0000000000000000000000000001m, -0.045m, 1000m };
		string[] formats = { "G", "g", "G0", "G3", "G10", "F", "F0", "F1", "F4", "N", "N0", "N3", "E", "E2", "e3", "E0", "C", "C0", "P", "P1", "R", "0.00", "#,##0.###", "000.0", "0.##E+0", "#.#;(#.#);zero", "0.0%" };
		foreach (decimal value in values)
		{
			var parts = new List<string>();
			foreach (string format in formats) parts.Add(value.ToString(format));
			Console.WriteLine(value + ": " + string.Join(" | ", parts));
		}

		decimal price = 19.990m;
		Console.WriteLine($"{price} {price:F1} {price,10:N2}| {price,-8}| {-price:C}");
		Console.WriteLine(string.Format("{0} {0:0.0} {1:E1}", price, 1500m));
		Console.WriteLine(price.ToString(CultureInfo.InvariantCulture) + " " + price.ToString("F2", CultureInfo.InvariantCulture) + " " + ((IFormattable)price).ToString("N1", null));

		Span<char> buffer = stackalloc char[8];
		Console.WriteLine(price.TryFormat(buffer, out int written) + " " + written + " " + new string(buffer.Slice(0, written)));
		Console.WriteLine(price.TryFormat(buffer, out written, "F6") + " " + written);
		Console.WriteLine(1234.5m.TryFormat(buffer, out written, "N1") + " " + new string(buffer.Slice(0, written)));
		Try("format D", () => 1m.ToString("D"));
		Try("format X", () => 1m.ToString("X"));

		object boxed = 2.50m;
		Console.WriteLine(boxed.ToString() + " " + boxed.GetType().FullName + " " + typeof(decimal).Name + " " + default(decimal) + " " + new decimal?(1.1m) + " " + (default(decimal?) == null));
	}

	private struct Money
	{
		public decimal Amount;
		public string Currency;

		public Money(decimal amount, string currency)
		{
			Amount = amount;
			Currency = currency;
		}

		public override string ToString() => Amount.ToString("N2") + " " + Currency;
	}

	private static void Uses()
	{
		Console.WriteLine("-- uses --");
		var items = new Money[] { new Money(19.99m, "EUR"), new Money(5m, "EUR"), new Money(0.01m, "EUR") };
		decimal total = 0m;
		foreach (Money item in items) total += item.Amount;
		Console.WriteLine(new Money(total, "EUR") + " " + new Money(total * (1 + Rate), "EUR") + " " + (total / items.Length));

		decimal balance = 1000m;
		for (int year = 0; year < 10; ++year) balance = decimal.Round(balance * 1.035m, 2);
		Console.WriteLine(balance);

		// a square root by Newton's method
		decimal root = 1m;
		for (int i = 0; i < 40; ++i) root = (root + 2m / root) / 2m;
		Console.WriteLine(root + " " + root * root);

		decimal factorial = 1m;
		for (int i = 2; i <= 27; ++i) factorial *= i;
		Console.WriteLine(factorial);

		decimal e = 0m, term = 1m;
		for (int i = 1; i < 30; ++i)
		{
			e += term;
			term /= i;
		}
		Console.WriteLine(e);
	}

	public static void Main()
	{
		Constants();
		Arithmetic();
		Rounding();
		Comparing();
		Conversions();
		Parsing();
		Formatting();
		Uses();
	}
}
