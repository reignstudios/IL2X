using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

// System.Numerics.BigInteger: integers of any size.

static class Program
{
	static string Try(Func<object> action)
	{
		try
		{
			return action().ToString()!;
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}

	static string Hex(byte[] bytes) => BitConverter.ToString(bytes);

	static void Main()
	{
		Console.WriteLine("-- construction");
		Console.WriteLine(new BigInteger(0) + " " + new BigInteger(-5) + " " + new BigInteger(int.MinValue) + " " + new BigInteger(uint.MaxValue) + " " + new BigInteger(long.MinValue)
			+ " " + new BigInteger(long.MaxValue) + " " + new BigInteger(ulong.MaxValue));
		Console.WriteLine(new BigInteger(1e30) + " " + new BigInteger(-123456.789) + " " + new BigInteger(0.5) + " " + new BigInteger(3.9f) + " " + new BigInteger(double.MaxValue).ToString().Length
			+ " " + new BigInteger(4503599627370497.0) + " " + new BigInteger(1.5e-300));
		Console.WriteLine(new BigInteger(79228162514264337593543950335m) + " " + new BigInteger(-12345.678m) + " " + new BigInteger(0.999m));
		Console.WriteLine(new BigInteger(new byte[] { 1, 2 }) + " " + new BigInteger(new byte[] { 0xFF }) + " " + new BigInteger(new byte[] { 0xFF, 0x00 }) + " " + new BigInteger(new byte[0])
			+ " " + new BigInteger(new byte[] { 0x00, 0x00, 0x00, 0x00, 0xFF }) + " " + new BigInteger(new byte[] { 0x80 }) + " " + new BigInteger(new byte[] { 0xFF, 0xFF }, isUnsigned: true)
			+ " " + new BigInteger(new byte[] { 0x01, 0x00 }, isBigEndian: true) + " " + new BigInteger(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }));
		Console.WriteLine(Try(() => new BigInteger(double.NaN)) + " " + Try(() => new BigInteger(double.PositiveInfinity)) + " " + Try(() => new BigInteger((byte[])null!)));
		Console.WriteLine(BigInteger.Zero + " " + BigInteger.One + " " + BigInteger.MinusOne + " " + default(BigInteger) + " " + (default(BigInteger) == BigInteger.Zero));

		Console.WriteLine("-- text");
		BigInteger big = BigInteger.Parse("123456789012345678901234567890");
		BigInteger negative = BigInteger.Parse("-98765432109876543210987654321098765432109876543210");
		Console.WriteLine(big + " " + negative + " " + BigInteger.Parse("  +42  ") + " " + BigInteger.Parse("000000000000000000000000000007") + " " + BigInteger.Parse("-0"));
		Console.WriteLine(BigInteger.Parse("1000000000") + " " + BigInteger.Parse("999999999") + " " + BigInteger.Parse("4294967296") + " " + BigInteger.Parse("18446744073709551616")
			+ " " + BigInteger.Parse("1,234,567", NumberStyles.AllowThousands) + " " + BigInteger.Parse("12-", NumberStyles.AllowTrailingSign) + " " + BigInteger.Parse("77", CultureInfo.InvariantCulture));
		Console.WriteLine(BigInteger.Parse("FF", NumberStyles.HexNumber) + " " + BigInteger.Parse("0FF", NumberStyles.HexNumber) + " " + BigInteger.Parse("7f", NumberStyles.HexNumber)
			+ " " + BigInteger.Parse("80", NumberStyles.HexNumber) + " " + BigInteger.Parse("0123456789abcdef0123456789ABCDEF", NumberStyles.HexNumber)
			+ " " + BigInteger.Parse("FFFFFFFF", NumberStyles.HexNumber) + " " + BigInteger.Parse("F00000000", NumberStyles.HexNumber) + " " + BigInteger.Parse("100000000", NumberStyles.HexNumber));
		Console.WriteLine(BigInteger.TryParse("12x", out BigInteger bad) + " " + bad + " " + BigInteger.TryParse("", out _) + " " + BigInteger.TryParse(null, out _) + " " + BigInteger.TryParse("-", out _)
			+ " " + BigInteger.TryParse(" 5", NumberStyles.None, null, out _) + " " + BigInteger.TryParse("1.0", out _) + " " + BigInteger.TryParse("12345678901234567890", out BigInteger good) + " " + good);
		Console.WriteLine(Try(() => BigInteger.Parse("abc")) + " " + Try(() => BigInteger.Parse(null!)) + " " + Try(() => big.ToString("Q")));
		Console.WriteLine(big.ToString("D") + " " + big.ToString("R") + " " + big.ToString("G") + " " + new BigInteger(-42).ToString("D6") + " " + new BigInteger(42).ToString("d1") + " " + big.ToString(CultureInfo.InvariantCulture));
		Console.WriteLine(big.ToString("N") + " " + big.ToString("N0") + " " + new BigInteger(-1234).ToString("N1") + " " + new BigInteger(999).ToString("N0") + " " + new BigInteger(-1000).ToString("F") + " " + big.ToString("F0"));
		foreach (long value in new long[] { 0, 1, 7, 8, 15, 16, 127, 128, 255, 256, 65535, -1, -8, -9, -128, -129, -255, -256, -32768, int.MaxValue, int.MinValue, long.MinValue })
		{
			Console.Write(new BigInteger(value).ToString("X") + " ");
		}
		Console.WriteLine();
		Console.WriteLine(big.ToString("x") + " " + negative.ToString("X") + " " + new BigInteger(255).ToString("X8") + " " + new BigInteger(-255).ToString("x8") + " " + $"{big:N0}|{negative,60}|{BigInteger.One:D3}");
		Span<char> buffer = stackalloc char[12];
		Console.WriteLine(new BigInteger(-1234567).TryFormat(buffer, out int written) + " " + written + " " + new string(buffer.Slice(0, written)) + " " + big.TryFormat(buffer, out written) + " " + written);

		Console.WriteLine("-- arithmetic");
		BigInteger a = BigInteger.Parse("340282366920938463463374607431768211456");
		BigInteger b = BigInteger.Parse("18446744073709551557");
		Console.WriteLine((a + b) + " " + (a - b) + " " + (b - a) + " " + (a - a) + " " + (-a + b));
		Console.WriteLine((a * b) + " " + (a * -b) + " " + (a * 0) + " " + (big * big * big));
		Console.WriteLine((a / b) + " " + (a % b) + " " + (-a / b) + " " + (-a % b) + " " + (a / -b) + " " + (a % -b) + " " + (b / a) + " " + (b % a));
		Console.WriteLine((big / 1000000007) + " " + (big % 1000000007) + " " + (negative / big) + " " + (negative % big) + " " + (a / a) + " " + (a * b / b == a) + " " + ((a * b + 12345) % b));
		BigInteger quotient = BigInteger.DivRem(negative, big, out BigInteger remainder);
		(BigInteger Quotient, BigInteger Remainder) both = BigInteger.DivRem(a, b);
		Console.WriteLine(quotient + " " + remainder + " " + (quotient * big + remainder == negative) + " " + both.Quotient + " " + both.Remainder);
		Console.WriteLine(Try(() => a / BigInteger.Zero) + " " + Try(() => a % 0) + " " + Try(() => BigInteger.DivRem(a, 0, out _)));
		BigInteger counter = uint.MaxValue;
		counter++;
		++counter;
		Console.WriteLine(counter + " " + counter-- + " " + --counter + " " + +counter + " " + -counter);
		Console.WriteLine(BigInteger.Add(a, b) + " " + BigInteger.Subtract(a, b) + " " + BigInteger.Multiply(b, b) + " " + BigInteger.Divide(a, b) + " " + BigInteger.Remainder(a, b) + " " + BigInteger.Negate(b));
		Console.WriteLine(BigInteger.Abs(negative) + " " + BigInteger.Abs(big) + " " + BigInteger.Max(a, b) + " " + BigInteger.Min(a, negative) + " " + BigInteger.Pow(2, 200) + " " + BigInteger.Pow(-3, 5) + " " + BigInteger.Pow(big, 0)
			+ " " + BigInteger.Pow(0, 0) + " " + Try(() => BigInteger.Pow(2, -1)));
		Console.WriteLine(BigInteger.ModPow(4, 13, 497) + " " + BigInteger.ModPow(-3, 3, 5) + " " + BigInteger.ModPow(big, a, b) + " " + BigInteger.ModPow(big, 0, 1) + " " + Try(() => BigInteger.ModPow(2, 3, 0))
			+ " " + BigInteger.GreatestCommonDivisor(big, 1234567890) + " " + BigInteger.GreatestCommonDivisor(-48, 18) + " " + BigInteger.GreatestCommonDivisor(0, -7) + " " + BigInteger.GreatestCommonDivisor(a, b * 6));

		// factorials and a long division that needs the correction step
		BigInteger factorial = 1;
		for (int i = 2; i <= 60; ++i) factorial *= i;
		Console.WriteLine(factorial + " " + (factorial / BigInteger.Pow(10, 14) % 1000000) + " " + (BigInteger.Parse("340282366920938463463374607431768211455") / BigInteger.Parse("18446744073709551615"))
			+ " " + (BigInteger.Parse("79228162514264337593543950336") * 7 / BigInteger.Parse("79228162514264337593543950335")) + " " + (BigInteger.Pow(2, 96) - 1) % (BigInteger.Pow(2, 64) - BigInteger.Pow(2, 32)));

		Console.WriteLine("-- bits");
		Console.WriteLine((BigInteger.One << 100) + " " + (big << 3) + " " + (big >> 3) + " " + (negative >> 5) + " " + (new BigInteger(-1) >> 10) + " " + (new BigInteger(-16) >> 4) + " " + (new BigInteger(-17) >> 4)
			+ " " + (big >> 200) + " " + (negative >> 200) + " " + (big << -64) + " " + (big >> -1) + " " + (BigInteger.One << 32 >> 32) + " " + (BigInteger.One << 0));
		Console.WriteLine((big & 0xFFFF) + " " + (big | 0xFFFF) + " " + (big ^ big) + " " + (negative & big) + " " + (negative | big) + " " + (negative ^ big) + " " + ~big + " " + ~negative + " " + ~BigInteger.Zero
			+ " " + (new BigInteger(-1) & big) + " " + (new BigInteger(-256) & 0xFFF) + " " + (new BigInteger(-256) | 0xFF) + " " + (new BigInteger(6) ^ -1));
		Console.WriteLine(big.IsEven + " " + big.IsZero + " " + big.IsOne + " " + big.IsPowerOfTwo + " " + (BigInteger.One << 77).IsPowerOfTwo + " " + BigInteger.Zero.IsEven + " " + BigInteger.Zero.IsPowerOfTwo
			+ " " + big.Sign + " " + negative.Sign + " " + BigInteger.Zero.Sign + " " + BigInteger.One.IsOne + " " + BigInteger.MinusOne.IsOne + " " + new BigInteger(-7).IsEven);
		Console.WriteLine(big.GetBitLength() + " " + negative.GetBitLength() + " " + BigInteger.Zero.GetBitLength() + " " + new BigInteger(8).GetBitLength() + " " + new BigInteger(-8).GetBitLength()
			+ " " + new BigInteger(-9).GetBitLength() + " " + new BigInteger(-1).GetBitLength() + " " + new BigInteger(255).GetBitLength());
		Console.WriteLine(Hex(big.ToByteArray()) + " " + Hex(new BigInteger(0).ToByteArray()) + " " + Hex(new BigInteger(255).ToByteArray()) + " " + Hex(new BigInteger(-1).ToByteArray()) + " " + Hex(new BigInteger(-128).ToByteArray())
			+ " " + Hex(new BigInteger(-129).ToByteArray()) + " " + Hex(new BigInteger(-4294967296).ToByteArray()) + " " + Hex(new BigInteger(255).ToByteArray(isUnsigned: true)) + " " + Hex(new BigInteger(258).ToByteArray(isBigEndian: true))
			+ " " + Hex(negative.ToByteArray()) + " " + big.GetByteCount() + " " + new BigInteger(255).GetByteCount(true) + " " + Try(() => negative.ToByteArray(isUnsigned: true)));
		Console.WriteLine((new BigInteger(big.ToByteArray()) == big) + " " + (new BigInteger(negative.ToByteArray()) == negative) + " " + new BigInteger(-128).TryWriteBytes(new byte[1], out int bytes) + " " + bytes
			+ " " + big.TryWriteBytes(new byte[4], out bytes) + " " + bytes);

		Console.WriteLine("-- comparing");
		Console.WriteLine((a > b) + " " + (a < b) + " " + (a >= a) + " " + (a <= b) + " " + (a == b) + " " + (a != b) + " " + (negative < big) + " " + (negative < -a) + " " + (-a < -b) + " " + a.CompareTo(b) + " " + b.CompareTo(a)
			+ " " + a.CompareTo(a) + " " + BigInteger.Compare(negative, big));
		BigInteger five = 5;
		Console.WriteLine((five == 5) + " " + (five != 5L) + " " + (five < 6) + " " + (5 >= five) + " " + (4 > five) + " " + (five == 5UL) + " " + (ulong.MaxValue > five) + " " + (five <= ulong.MaxValue) + " " + (a > long.MaxValue)
			+ " " + (long.MinValue > negative) + " " + five.CompareTo(5L) + " " + five.CompareTo(6UL) + " " + five.CompareTo((object)BigInteger.Zero) + " " + five.CompareTo(null) + " " + Try(() => five.CompareTo("5")));
		Console.WriteLine(five.Equals(5L) + " " + five.Equals(5UL) + " " + five.Equals((object)new BigInteger(5)) + " " + five.Equals((object)5) + " " + five.Equals(BigInteger.Parse("5")) + " " + (a.GetHashCode() == BigInteger.Parse(a.ToString()).GetHashCode())
			+ " " + (BigInteger.Zero.GetHashCode() == (a - a).GetHashCode()));
		var numbers = new List<BigInteger> { big, negative, 0, a, -1, b, 1 };
		numbers.Sort();
		Console.WriteLine(string.Join(" ", numbers));
		var set = new HashSet<BigInteger> { big, BigInteger.Parse(big.ToString()), big + 1 - 1, a };
		var names = new Dictionary<BigInteger, string> { [a] = "a", [b] = "b" };
		Console.WriteLine(set.Count + " " + names[BigInteger.Parse("18446744073709551557")] + " " + names.ContainsKey(big) + " " + Comparer<BigInteger>.Default.Compare(a, b) + " " + ((IComparable)a).CompareTo(b));

		Console.WriteLine("-- conversions");
		BigInteger fromByte = (byte)200, fromShort = (short)-300, fromChar = 'A', fromUInt = 4000000000u, fromULong = 18000000000000000000ul, fromNative = (nint)(-7);
		Console.WriteLine(fromByte + " " + fromShort + " " + fromChar + " " + fromUInt + " " + fromULong + " " + fromNative + " " + (BigInteger)3.99 + " " + (BigInteger)(-3.99f) + " " + (BigInteger)123.9m);
		Console.WriteLine((int)new BigInteger(-123) + " " + (long)BigInteger.Parse("-9223372036854775808") + " " + (ulong)BigInteger.Parse("18446744073709551615") + " " + (uint)new BigInteger(4000000000) + " " + (short)new BigInteger(-32768)
			+ " " + (ushort)new BigInteger(65535) + " " + (byte)new BigInteger(255) + " " + (sbyte)new BigInteger(-128) + " " + (char)new BigInteger(66) + " " + (int)BigInteger.Zero + " " + (int)new BigInteger(int.MinValue));
		Console.WriteLine(Try(() => (int)a) + " " + Try(() => (long)BigInteger.Parse("9223372036854775808")) + " " + Try(() => (long)BigInteger.Parse("-9223372036854775809")) + " " + Try(() => (ulong)new BigInteger(-1))
			+ " " + Try(() => (ulong)BigInteger.Parse("18446744073709551616")) + " " + Try(() => (byte)new BigInteger(256)) + " " + Try(() => (sbyte)new BigInteger(128)) + " " + Try(() => (uint)new BigInteger(-1))
			+ " " + Try(() => (int)new BigInteger(2147483648)) + " " + Try(() => (short)new BigInteger(-32769)));
		Console.WriteLine(((double)big).ToString("R") + " " + ((double)negative).ToString("R") + " " + (double)BigInteger.Zero + " " + (double)new BigInteger(-1) + " " + ((double)BigInteger.Parse("9007199254740993")).ToString("R")
			+ " " + ((double)BigInteger.Parse("9007199254740995")).ToString("R") + " " + ((double)(BigInteger.One << 1023)).ToString("R") + " " + (double)(BigInteger.One << 1024) + " " + (double)-(BigInteger.One << 2000)
			+ " " + ((float)big).ToString("R") + " " + ((double)BigInteger.Pow(10, 22)).ToString("R") + " " + ((double)(BigInteger.Pow(2, 64) - 1)).ToString("R"));
		Console.WriteLine((decimal)BigInteger.Parse("12345678901234567890123456789") + " " + Try(() => (decimal)big) + " " + (decimal)new BigInteger(-12345) + " " + (decimal)BigInteger.Parse("79228162514264337593543950335") + " " + Try(() => (decimal)BigInteger.Parse("79228162514264337593543950336"))
			+ " " + (decimal)BigInteger.Zero);
		Console.WriteLine(Math.Round(BigInteger.Log(big), 6) + " " + Math.Round(BigInteger.Log10(big), 6) + " " + Math.Round(BigInteger.Log(BigInteger.One << 4000, 2), 6) + " " + BigInteger.Log(0) + " " + BigInteger.Log(-1)
			+ " " + BigInteger.Log(1) + " " + Math.Round(BigInteger.Log10(BigInteger.Pow(10, 500)), 6));

		Console.WriteLine("-- as objects");
		object boxed = big;
		IFormattable formattable = big;
		Console.WriteLine(boxed + " " + boxed.Equals(BigInteger.Parse("123456789012345678901234567890")) + " " + formattable.ToString("N0", null) + " " + string.Format("{0:X}", new BigInteger(255)) + " " + boxed.GetType()
			+ " " + (boxed is IComparable<BigInteger>) + " " + (boxed is IEquatable<BigInteger>));
	}
}
