using System;
using System.Globalization;
using System.Text;

internal static partial class Program
{
	private static string F(int value, string? format)
	{
		try
		{
			return Ascii(value.ToString(format, CultureInfo.InvariantCulture));
		}
		catch (FormatException)
		{
			return "FormatException";
		}
	}

	private static string F(long value, string? format)
	{
		try
		{
			return Ascii(value.ToString(format, CultureInfo.InvariantCulture));
		}
		catch (FormatException)
		{
			return "FormatException";
		}
	}

	private static string F(ulong value, string? format)
	{
		try
		{
			return Ascii(value.ToString(format, CultureInfo.InvariantCulture));
		}
		catch (FormatException)
		{
			return "FormatException";
		}
	}

	private static void IntegerFormatting()
	{
		Section("integer formatting");

		int[] values = { 0, 1, -1, 42, -42, 255, 1234567, -1234567, int.MaxValue, int.MinValue };
		string[] formats =
		{
			"D", "D5", "d12", "X", "x", "X8", "x3", "N", "N0", "N3", "n1", "F", "F0", "F3", "E", "E2", "e3", "E0",
			"G", "G3", "g10", "G1", "P", "P0", "p1", "C", "C0", "c3", "B", "b8", "R", "D0", "X0", "Z", "D100"
		};

		for (int f = 0; f < formats.Length; ++f)
		{
			StringBuilder line = new StringBuilder();
			for (int v = 0; v < values.Length; ++v)
			{
				if (v != 0) line.Append(" | ");
				string text = F(values[v], formats[f]);
				// the one hundred digits of D100 are not worth a line each
				line.Append(text.Length > 40 ? "length " + text.Length.ToString() : text);
			}
			P(formats[f], line.ToString());
		}

		string[] patterns =
		{
			"0", "00000", "#", "#,##0", "#,#", "0.00", "#.##", "000-00", "(#)", "#;(#);zero", "0;minus 0", "0%", "#%",
			"0.0e+0", "0.###E+00", "0e0", "0E-00", "'lit' 0", "\"q\"0", "\\#0", "#,##0,", "0,,", "0,.0", "00.00;neg 0.0",
			"x#y", "0.0#;;nil", "##,#", "#0.0#", "0 0 0", "+0;-0;0", "0.", ".0", "#,0.00", "000,000", ";;", "0;;"
		};

		for (int f = 0; f < patterns.Length; ++f)
		{
			StringBuilder line = new StringBuilder();
			for (int v = 0; v < values.Length - 2; ++v)
			{
				if (v != 0) line.Append(" | ");
				line.Append(F(values[v], patterns[f]));
			}
			P("[" + patterns[f] + "]", line.ToString());
		}

		// the other integer types
		string[] common = { null!, "", "D", "D6", "X", "x4", "N0", "E3", "G", "G4", "P1", "F2", "C", "B", "#,##0.0", "0000" };
		for (int f = 0; f < common.Length; ++f)
		{
			string? format = common[f];
			StringBuilder line = new StringBuilder();
			line.Append(F(long.MaxValue, format)).Append(" | ");
			line.Append(F(long.MinValue, format)).Append(" | ");
			line.Append(F(-1234567890123L, format)).Append(" | ");
			line.Append(F(ulong.MaxValue, format)).Append(" | ");
			line.Append(F(12345678901234567890UL, format));
			P("64 " + (format ?? "null"), line.ToString());
		}

		for (int f = 0; f < common.Length; ++f)
		{
			string? format = common[f];
			StringBuilder line = new StringBuilder();
			try
			{
				line.Append(Ascii(uint.MaxValue.ToString(format))).Append(" | ");
				line.Append(Ascii(((uint)123456).ToString(format, null))).Append(" | ");
				line.Append(Ascii(short.MinValue.ToString(format))).Append(" | ");
				line.Append(Ascii(((short)-1).ToString(format, CultureInfo.InvariantCulture))).Append(" | ");
				line.Append(Ascii(ushort.MaxValue.ToString(format))).Append(" | ");
				line.Append(Ascii(sbyte.MinValue.ToString(format))).Append(" | ");
				line.Append(Ascii(((sbyte)-1).ToString(format))).Append(" | ");
				line.Append(Ascii(((sbyte)100).ToString(format))).Append(" | ");
				line.Append(Ascii(byte.MaxValue.ToString(format))).Append(" | ");
				line.Append(Ascii(((byte)7).ToString(format)));
			}
			catch (FormatException)
			{
				line.Append("FormatException");
			}
			P("small " + (format ?? "null"), line.ToString());
		}

		// plain ToString and the provider overloads
		P("int", int.MinValue.ToString() + " " + int.MaxValue.ToString() + " " + 0.ToString() + " " + (-7).ToString(CultureInfo.InvariantCulture));
		P("uint", uint.MinValue.ToString() + " " + uint.MaxValue.ToString() + " " + 7u.ToString(CultureInfo.InvariantCulture));
		P("long", long.MinValue.ToString() + " " + long.MaxValue.ToString() + " " + (-7L).ToString(CultureInfo.InvariantCulture));
		P("ulong", ulong.MinValue.ToString() + " " + ulong.MaxValue.ToString() + " " + 7UL.ToString(CultureInfo.InvariantCulture));
		P("short", short.MinValue.ToString() + " " + short.MaxValue.ToString() + " " + ((short)-7).ToString(CultureInfo.InvariantCulture));
		P("ushort", ushort.MinValue.ToString() + " " + ushort.MaxValue.ToString() + " " + ((ushort)7).ToString(CultureInfo.InvariantCulture));
		P("sbyte", sbyte.MinValue.ToString() + " " + sbyte.MaxValue.ToString() + " " + ((sbyte)-7).ToString(CultureInfo.InvariantCulture));
		P("byte", byte.MinValue.ToString() + " " + byte.MaxValue.ToString() + " " + ((byte)7).ToString(CultureInfo.InvariantCulture));

		// formatting into a buffer
		char[] buffer = new char[12];
		Span<char> span = buffer;
		bool ok = 1234567.TryFormat(span, out int written, "N0", CultureInfo.InvariantCulture);
		P("TryFormat int", ok.ToString() + " " + written.ToString() + " " + new string(span.Slice(0, written)));
		ok = long.MinValue.TryFormat(span, out written);
		P("TryFormat too small", ok.ToString() + " " + written.ToString());
		ok = ((byte)200).TryFormat(span, out written, "X4");
		P("TryFormat byte", ok.ToString() + " " + written.ToString() + " " + new string(span.Slice(0, written)));
		ok = 123456789012UL.TryFormat(span, out written);
		P("TryFormat ulong", ok.ToString() + " " + written.ToString() + " " + new string(span.Slice(0, written)));
		ok = ((short)-5).TryFormat(span.Slice(0, 2), out written);
		P("TryFormat exact", ok.ToString() + " " + written.ToString() + " " + new string(span.Slice(0, written)));

		// through the interfaces, on boxed values
		object[] boxes = { 255, 255u, 255L, 255UL, (short)255, (ushort)255, (sbyte)127, (byte)255 };
		StringBuilder formatted = new StringBuilder();
		for (int i = 0; i < boxes.Length; ++i)
		{
			IFormattable formattable = (IFormattable)boxes[i];
			formatted.Append(formattable.ToString("X", null)).Append(' ').Append(formattable.ToString(null, CultureInfo.InvariantCulture)).Append(' ');
			formatted.Append(boxes[i].ToString()).Append("; ");
		}
		P("IFormattable", formatted.ToString());
	}

	private static void IntegerParsing()
	{
		Section("integer parsing");

		string[] texts =
		{
			"123", " -42 ", "+7", "000123", "2147483647", "2147483648", "-2147483648", "-2147483649", "", " ", "abc", "12a",
			"1_000", "1,234", "12.0", "1e3", "(5)", "0x1F", "FF", "-0", "+-1", "- 1", "12\0\0", "\t8\n", "99999999999999999999", "5-", "$5"
		};

		for (int i = 0; i < texts.Length; ++i)
		{
			string text = texts[i];
			bool ok = int.TryParse(text, out int value);
			string result = ok.ToString() + " " + value.ToString();
			result += " | " + Try(() => int.Parse(text).ToString());
			result += " | " + Try(() => int.Parse(text, NumberStyles.Any, CultureInfo.InvariantCulture).ToString());
			result += " | " + Try(() => int.Parse(text, NumberStyles.HexNumber).ToString());
			result += " | " + Try(() => int.Parse(text, NumberStyles.None).ToString());
			result += " | " + Try(() => uint.Parse(text).ToString());
			result += " | " + Try(() => long.Parse(text.AsSpan()).ToString());
			result += " | " + Try(() => byte.Parse(text).ToString());
			result += " | " + Try(() => sbyte.Parse(text, CultureInfo.InvariantCulture).ToString());
			P("'" + text.Replace("\0", "\\0").Replace("\t", "\\t").Replace("\n", "\\n") + "'", result);
		}

		P("null", Try(() => int.Parse((string)null!).ToString()));
		P("TryParse null", int.TryParse((string?)null, out int none).ToString() + " " + none.ToString());

		// the styles one by one
		P("thousands", Try(() => int.Parse("1,234,567", NumberStyles.AllowThousands).ToString()));
		P("thousands odd", Try(() => int.Parse("1,2,3", NumberStyles.AllowThousands).ToString()));
		P("parentheses", Try(() => int.Parse("(123)", NumberStyles.AllowParentheses).ToString()));
		P("exponent", Try(() => int.Parse("12e2", NumberStyles.AllowExponent).ToString()));
		P("exponent negative", Try(() => int.Parse("1200e-2", NumberStyles.AllowExponent).ToString()));
		P("exponent fraction", Try(() => int.Parse("125e-1", NumberStyles.AllowExponent).ToString()));
		P("decimal point", Try(() => int.Parse("12.00", NumberStyles.AllowDecimalPoint).ToString()));
		P("decimal fraction", Try(() => int.Parse("12.50", NumberStyles.AllowDecimalPoint).ToString()));
		P("trailing sign", Try(() => int.Parse("123-", NumberStyles.AllowTrailingSign).ToString()));
		P("leading white", Try(() => int.Parse("  5", NumberStyles.AllowLeadingWhite).ToString()));
		P("trailing white only", Try(() => int.Parse("  5", NumberStyles.AllowTrailingWhite).ToString()));
		P("no sign allowed", Try(() => int.Parse("-5", NumberStyles.None).ToString()));
		P("number", Try(() => int.Parse(" -1,000.00 ", NumberStyles.Number).ToString()));
		P("hex lower", Try(() => int.Parse("ff", NumberStyles.HexNumber).ToString()));
		P("hex white", Try(() => int.Parse(" 7F ", NumberStyles.HexNumber).ToString()));
		P("hex 32 bits", Try(() => int.Parse("FFFFFFFF", NumberStyles.HexNumber).ToString()));
		P("hex 33 bits", Try(() => int.Parse("100000000", NumberStyles.HexNumber).ToString()));
		P("hex zeros", Try(() => int.Parse("0000000000FF", NumberStyles.AllowHexSpecifier).ToString()));
		P("hex sign", Try(() => int.Parse("-FF", NumberStyles.HexNumber).ToString()));
		P("hex short", Try(() => short.Parse("FFFF", NumberStyles.HexNumber).ToString()) + " " + Try(() => short.Parse("8000", NumberStyles.HexNumber).ToString()) + " " + Try(() => short.Parse("10000", NumberStyles.HexNumber).ToString()));
		P("hex sbyte", Try(() => sbyte.Parse("80", NumberStyles.HexNumber).ToString()) + " " + Try(() => sbyte.Parse("7f", NumberStyles.HexNumber).ToString()));
		P("hex byte", Try(() => byte.Parse("fF", NumberStyles.HexNumber).ToString()) + " " + Try(() => byte.Parse("100", NumberStyles.HexNumber).ToString()));
		P("hex ushort", Try(() => ushort.Parse("ABCD", NumberStyles.HexNumber).ToString()));
		P("hex uint", Try(() => uint.Parse("DEADBEEF", NumberStyles.HexNumber).ToString()));
		P("hex long", Try(() => long.Parse("FFFFFFFFFFFFFFFF", NumberStyles.HexNumber).ToString()) + " " + Try(() => long.Parse("7FFFFFFFFFFFFFFF", NumberStyles.HexNumber).ToString()));
		P("hex ulong", Try(() => ulong.Parse("FFFFFFFFFFFFFFFF", NumberStyles.HexNumber).ToString()) + " " + Try(() => ulong.Parse("10000000000000000", NumberStyles.HexNumber).ToString()));
		P("invalid styles", Try(() => int.Parse("1", NumberStyles.HexNumber | NumberStyles.AllowThousands).ToString()));

		// the ends of the ranges
		P("long", Try(() => long.Parse("-9223372036854775808").ToString()) + " " + Try(() => long.Parse("9223372036854775807").ToString()) + " " + Try(() => long.Parse("9223372036854775808").ToString()) + " " + Try(() => long.Parse("-9223372036854775809").ToString()));
		P("ulong", Try(() => ulong.Parse("18446744073709551615").ToString()) + " " + Try(() => ulong.Parse("18446744073709551616").ToString()) + " " + Try(() => ulong.Parse("-1").ToString()) + " " + Try(() => ulong.Parse("-0").ToString()));
		P("uint", Try(() => uint.Parse("4294967295").ToString()) + " " + Try(() => uint.Parse("4294967296").ToString()) + " " + Try(() => uint.Parse("-1").ToString()));
		P("short", Try(() => short.Parse("-32768").ToString()) + " " + Try(() => short.Parse("32767").ToString()) + " " + Try(() => short.Parse("32768").ToString()) + " " + Try(() => short.Parse("-32769").ToString()));
		P("ushort", Try(() => ushort.Parse("65535").ToString()) + " " + Try(() => ushort.Parse("65536").ToString()) + " " + Try(() => ushort.Parse("-1").ToString()));
		P("sbyte", Try(() => sbyte.Parse("-128").ToString()) + " " + Try(() => sbyte.Parse("127").ToString()) + " " + Try(() => sbyte.Parse("128").ToString()) + " " + Try(() => sbyte.Parse("-129").ToString()));
		P("byte", Try(() => byte.Parse("255").ToString()) + " " + Try(() => byte.Parse("256").ToString()) + " " + Try(() => byte.Parse("-1").ToString()));

		// TryParse in its variations
		bool parsed = int.TryParse("42".AsSpan(), out int number);
		P("TryParse span", parsed.ToString() + " " + number.ToString());
		parsed = int.TryParse(" 12 ", NumberStyles.None, null, out number);
		P("TryParse none", parsed.ToString() + " " + number.ToString());
		parsed = int.TryParse("7fffffff", NumberStyles.HexNumber, CultureInfo.InvariantCulture, out number);
		P("TryParse hex", parsed.ToString() + " " + number.ToString());
		parsed = int.TryParse("1,5".AsSpan(), NumberStyles.AllowThousands, null, out number);
		P("TryParse thousands span", parsed.ToString() + " " + number.ToString());
		parsed = int.TryParse("12", CultureInfo.InvariantCulture, out number);
		P("TryParse provider", parsed.ToString() + " " + number.ToString());
		parsed = long.TryParse("-99999999999", out long big);
		P("TryParse long", parsed.ToString() + " " + big.ToString());
		parsed = ulong.TryParse("99999999999999999999", out ulong huge);
		P("TryParse ulong overflow", parsed.ToString() + " " + huge.ToString());
		parsed = byte.TryParse("300", out byte small);
		P("TryParse byte overflow", parsed.ToString() + " " + small.ToString());
		parsed = sbyte.TryParse("-128", out sbyte signed);
		P("TryParse sbyte", parsed.ToString() + " " + signed.ToString());
		parsed = short.TryParse("1e2", NumberStyles.Float, null, out short exponent);
		P("TryParse short float", parsed.ToString() + " " + exponent.ToString());
		parsed = ushort.TryParse("65535", out ushort word);
		P("TryParse ushort", parsed.ToString() + " " + word.ToString());
		parsed = uint.TryParse("+12", out uint unsigned);
		P("TryParse uint", parsed.ToString() + " " + unsigned.ToString());

		// bool and char
		string[] booleans = { "true", "True", "TRUE", " false ", "False", "yes", "", "1", "tru", "false\0", "\0true" };
		for (int i = 0; i < booleans.Length; ++i)
		{
			string text = booleans[i];
			bool ok = bool.TryParse(text, out bool value);
			P("bool '" + text.Replace("\0", "\\0") + "'", ok.ToString() + " " + value.ToString() + " | " + Try(() => bool.Parse(text).ToString()));
		}
		P("bool null", Try(() => bool.Parse((string)null!).ToString()) + " " + bool.TryParse((string?)null, out bool nothing).ToString());
		P("bool span", bool.Parse("true".AsSpan()).ToString() + " " + bool.TryParse(" FALSE".AsSpan(), out bool fromSpan).ToString() + " " + fromSpan.ToString());
		P("bool text", true.ToString() + " " + false.ToString() + " " + bool.TrueString + " " + bool.FalseString + " " + true.ToString(CultureInfo.InvariantCulture));
		P("bool compare", true.CompareTo(false).ToString() + " " + false.CompareTo(true).ToString() + " " + true.CompareTo(true).ToString() + " " + true.Equals(true).ToString() + " " + true.Equals((object)false).ToString());

		P("char parse", Try(() => char.Parse("x").ToString()) + " " + Try(() => char.Parse("xy").ToString()) + " " + Try(() => char.Parse("").ToString()) + " " + Try(() => char.Parse(null!).ToString()));
		bool charOk = char.TryParse("q", out char parsedChar);
		P("char TryParse", charOk.ToString() + " " + parsedChar.ToString() + " " + char.TryParse("qq", out parsedChar).ToString() + " " + char.TryParse(null, out parsedChar).ToString());
	}

	private static void IntegerHelpers()
	{
		Section("integer helpers");

		// not a constant: the JIT compiler of .NET 10 fails on Log2 of a negative constant
		int minusOne = int.Parse("-1");

		P("int Max Min", int.Max(3, -7).ToString() + " " + int.Min(3, -7).ToString() + " " + int.Max(int.MinValue, int.MaxValue).ToString());
		P("int Clamp", int.Clamp(15, 0, 10).ToString() + " " + int.Clamp(-5, 0, 10).ToString() + " " + int.Clamp(5, 0, 10).ToString() + " " + Try(() => int.Clamp(1, 10, 0).ToString()));
		P("int Abs", int.Abs(-5).ToString() + " " + int.Abs(5).ToString() + " " + int.Abs(int.MaxValue).ToString() + " " + Try(() => int.Abs(int.MinValue).ToString()));
		P("int Sign", int.Sign(-9).ToString() + " " + int.Sign(0).ToString() + " " + int.Sign(9).ToString());
		P("int IsPow2", int.IsPow2(64).ToString() + " " + int.IsPow2(0).ToString() + " " + int.IsPow2(-8).ToString() + " " + int.IsPow2(6).ToString() + " " + int.IsPow2(1).ToString());
		P("int Log2", int.Log2(1).ToString() + " " + int.Log2(1000).ToString() + " " + int.Log2(int.MaxValue).ToString() + " " + int.Log2(0).ToString() + " " + Try(() => int.Log2(minusOne).ToString()) + " " + Try(() => long.Log2(minusOne).ToString()) + " " + Try(() => short.Log2((short)minusOne).ToString()) + " " + Try(() => sbyte.Log2((sbyte)minusOne).ToString()) + " " + Try(() => nint.Log2(minusOne).ToString()));
		P("int LeadingZeroCount", int.LeadingZeroCount(0).ToString() + " " + int.LeadingZeroCount(1).ToString() + " " + int.LeadingZeroCount(-1).ToString() + " " + int.LeadingZeroCount(0x00F00000).ToString());
		P("int TrailingZeroCount", int.TrailingZeroCount(0).ToString() + " " + int.TrailingZeroCount(1).ToString() + " " + int.TrailingZeroCount(int.MinValue).ToString() + " " + int.TrailingZeroCount(0x00F00000).ToString());
		P("int PopCount", int.PopCount(0).ToString() + " " + int.PopCount(-1).ToString() + " " + int.PopCount(0x10101010).ToString());
		P("int Rotate", int.RotateLeft(0x12345678, 8).ToString("X8") + " " + int.RotateRight(0x12345678, 8).ToString("X8") + " " + int.RotateLeft(1, 33).ToString() + " " + int.RotateRight(1, 1).ToString() + " " + int.RotateLeft(5, 0).ToString() + " " + int.RotateLeft(1, -1).ToString());

		(int quotient, int remainder) = int.DivRem(17, 5);
		(int Quotient, int Remainder) negative = int.DivRem(-17, 5);
		P("int DivRem", quotient.ToString() + " " + remainder.ToString() + " " + negative.Quotient.ToString() + " " + negative.Remainder.ToString() + " " + Try(() => int.DivRem(1, 0).Quotient.ToString()));
		P("int parity", int.IsEvenInteger(4).ToString() + " " + int.IsEvenInteger(-3).ToString() + " " + int.IsOddInteger(4).ToString() + " " + int.IsOddInteger(-3).ToString() + " " + int.IsEvenInteger(0).ToString());
		P("int sign tests", int.IsNegative(-1).ToString() + " " + int.IsNegative(0).ToString() + " " + int.IsPositive(0).ToString() + " " + int.IsPositive(-1).ToString());
		P("int magnitude", int.MaxMagnitude(-9, 5).ToString() + " " + int.MinMagnitude(-9, 5).ToString() + " " + int.MaxMagnitude(-5, 5).ToString() + " " + int.MinMagnitude(-5, 5).ToString() + " " + int.MaxMagnitude(int.MinValue, int.MaxValue).ToString());
		P("int CopySign", int.CopySign(5, -1).ToString() + " " + int.CopySign(-5, 1).ToString() + " " + int.CopySign(5, 0).ToString() + " " + int.CopySign(0, -3).ToString() + " " + Try(() => int.CopySign(int.MinValue, 1).ToString()));
		P("int compare", 5.CompareTo(7).ToString() + " " + 7.CompareTo(5).ToString() + " " + 5.CompareTo(5).ToString() + " " + 5.Equals(5).ToString() + " " + 5.Equals((object)5L).ToString() + " " + 5.CompareTo((object)3).ToString() + " " + Try(() => 5.CompareTo((object)"x").ToString()) + " " + 5.GetHashCode().ToString());

		P("uint", uint.Max(3, 7).ToString() + " " + uint.Min(3, 7).ToString() + " " + uint.Clamp(50, 1, 9).ToString() + " " + uint.IsPow2(0x80000000).ToString() + " " + uint.Log2(0x80000000).ToString() + " " + uint.LeadingZeroCount(1).ToString() + " " + uint.TrailingZeroCount(0).ToString() + " " + uint.PopCount(uint.MaxValue).ToString() + " " + uint.RotateLeft(0x80000001, 1).ToString() + " " + uint.RotateRight(1, 4).ToString("X") + " " + uint.DivRem(17, 5).Remainder.ToString() + " " + uint.IsEvenInteger(2).ToString() + " " + uint.IsOddInteger(2).ToString() + " " + uint.Sign(0).ToString() + " " + uint.Sign(9).ToString());
		P("long", long.Max(3, -7).ToString() + " " + long.Min(3, -7).ToString() + " " + long.Clamp(50, 1, 9).ToString() + " " + long.Abs(-5000000000).ToString() + " " + Try(() => long.Abs(long.MinValue).ToString()) + " " + long.Sign(-5000000000).ToString() + " " + long.IsPow2(1L << 40).ToString() + " " + long.Log2(1L << 40).ToString() + " " + long.LeadingZeroCount(1).ToString() + " " + long.TrailingZeroCount(0).ToString() + " " + long.PopCount(-1).ToString() + " " + long.RotateLeft(1, 63).ToString() + " " + long.RotateRight(1, 1).ToString() + " " + long.DivRem(-17, 5).Quotient.ToString() + " " + long.IsNegative(-1).ToString() + " " + long.CopySign(7, -1).ToString() + " " + long.MaxMagnitude(-9, 5).ToString() + " " + long.MinMagnitude(-9, 5).ToString());
		P("ulong", ulong.Max(3, 7).ToString() + " " + ulong.Min(3, 7).ToString() + " " + ulong.Clamp(50, 1, 9).ToString() + " " + ulong.IsPow2(1UL << 63).ToString() + " " + ulong.Log2(ulong.MaxValue).ToString() + " " + ulong.LeadingZeroCount(0).ToString() + " " + ulong.TrailingZeroCount(1UL << 63).ToString() + " " + ulong.PopCount(0xF0F0F0F0F0F0F0F0).ToString() + " " + ulong.RotateLeft(0x8000000000000001, 1).ToString() + " " + ulong.RotateRight(1, 1).ToString("X") + " " + ulong.DivRem(17, 5).Quotient.ToString() + " " + ulong.IsOddInteger(ulong.MaxValue).ToString());
		P("short", short.Max(3, -7).ToString() + " " + short.Min(3, -7).ToString() + " " + short.Clamp(50, 1, 9).ToString() + " " + short.Abs(-5).ToString() + " " + Try(() => short.Abs(short.MinValue).ToString()) + " " + short.Sign(-5).ToString() + " " + short.IsPow2(64).ToString() + " " + short.Log2(1000).ToString() + " " + short.LeadingZeroCount(1).ToString() + " " + short.TrailingZeroCount(0).ToString() + " " + short.PopCount(-1).ToString() + " " + short.RotateLeft(0x4001, 2).ToString() + " " + short.RotateRight(1, 1).ToString() + " " + short.DivRem(-17, 5).Remainder.ToString() + " " + short.IsNegative(-1).ToString() + " " + short.CopySign(7, -1).ToString() + " " + short.MaxMagnitude(-9, 5).ToString());
		P("ushort", ushort.Max(3, 7).ToString() + " " + ushort.Min(3, 7).ToString() + " " + ushort.Clamp(50, 1, 9).ToString() + " " + ushort.IsPow2(0x8000).ToString() + " " + ushort.Log2(0x8000).ToString() + " " + ushort.LeadingZeroCount(1).ToString() + " " + ushort.TrailingZeroCount(0).ToString() + " " + ushort.PopCount(0xFFFF).ToString() + " " + ushort.RotateLeft(0x8001, 1).ToString() + " " + ushort.RotateRight(1, 1).ToString() + " " + ushort.DivRem(17, 5).Quotient.ToString());
		P("sbyte", sbyte.Max(3, -7).ToString() + " " + sbyte.Min(3, -7).ToString() + " " + sbyte.Clamp(50, 1, 9).ToString() + " " + sbyte.Abs(-5).ToString() + " " + Try(() => sbyte.Abs(sbyte.MinValue).ToString()) + " " + sbyte.Sign(-5).ToString() + " " + sbyte.IsPow2(64).ToString() + " " + sbyte.Log2(100).ToString() + " " + sbyte.LeadingZeroCount(1).ToString() + " " + sbyte.TrailingZeroCount(0).ToString() + " " + sbyte.PopCount(-1).ToString() + " " + sbyte.RotateLeft(0x41, 2).ToString() + " " + sbyte.RotateRight(1, 1).ToString() + " " + sbyte.DivRem(-17, 5).Quotient.ToString() + " " + sbyte.CopySign(7, -1).ToString() + " " + sbyte.MinMagnitude(-9, 5).ToString());
		P("byte", byte.Max(3, 7).ToString() + " " + byte.Min(3, 7).ToString() + " " + byte.Clamp(50, 1, 9).ToString() + " " + byte.IsPow2(128).ToString() + " " + byte.Log2(255).ToString() + " " + byte.LeadingZeroCount(1).ToString() + " " + byte.TrailingZeroCount(0).ToString() + " " + byte.PopCount(0xF1).ToString() + " " + byte.RotateLeft(0x81, 1).ToString() + " " + byte.RotateRight(1, 1).ToString() + " " + byte.DivRem(17, 5).Remainder.ToString() + " " + byte.IsEvenInteger(0).ToString());

		// every bit position once
		int checksum = 0;
		for (int bit = 0; bit < 64; ++bit)
		{
			ulong value = 1UL << bit;
			checksum += (int)ulong.LeadingZeroCount(value) * 3 + (int)ulong.TrailingZeroCount(value) * 5 + (int)ulong.Log2(value) * 7 + (int)ulong.PopCount(value - 1);
			if (bit < 32) checksum += int.LeadingZeroCount((int)(1u << bit)) + int.TrailingZeroCount((int)(1u << bit)) * 11 + (int)uint.Log2(1u << bit) * 13;
		}
		P("bit checksum", checksum);
	}

	private static unsafe void Pointers()
	{
		Section("IntPtr and UIntPtr");

		IntPtr pointer = new IntPtr(42);
		P("IntPtr", pointer.ToString() + " " + pointer.ToInt32().ToString() + " " + pointer.ToInt64().ToString() + " " + new IntPtr(-7L).ToString() + " " + IntPtr.Zero.ToString() + " " + ((long)pointer.ToPointer()).ToString());
		P("IntPtr arithmetic", IntPtr.Add(pointer, 8).ToString() + " " + IntPtr.Subtract(pointer, 50).ToString() + " " + (pointer + 3).ToString() + " " + (pointer - 3).ToString());
		P("IntPtr equality", (pointer == new IntPtr(42)).ToString() + " " + (pointer != IntPtr.Zero).ToString() + " " + pointer.Equals(new IntPtr(42)).ToString() + " " + pointer.Equals((object)42).ToString() + " " + pointer.CompareTo(new IntPtr(50)).ToString() + " " + (IntPtr.Zero == default(IntPtr)).ToString());
		P("IntPtr size", (IntPtr.Size == sizeof(void*)).ToString() + " " + (UIntPtr.Size == sizeof(nuint)).ToString() + " " + (IntPtr.MaxValue == (IntPtr.Size == 8 ? unchecked((nint)long.MaxValue) : (nint)int.MaxValue)).ToString() + " " + (IntPtr.MinValue < IntPtr.Zero).ToString() + " " + (UIntPtr.MinValue == UIntPtr.Zero).ToString());
		P("IntPtr text", new IntPtr(255).ToString("X4") + " " + new IntPtr(-1234567).ToString("N0", CultureInfo.InvariantCulture) + " " + new IntPtr(5).ToString(CultureInfo.InvariantCulture) + " " + IntPtr.Parse("-123").ToString() + " " + IntPtr.Parse("7F", NumberStyles.HexNumber).ToString() + " " + Try(() => IntPtr.Parse("x").ToString()));
		bool parsed = IntPtr.TryParse("77", out IntPtr value);
		P("IntPtr TryParse", parsed.ToString() + " " + value.ToString() + " " + IntPtr.TryParse("seven", out value).ToString());
		P("IntPtr overflow", Try(() => new IntPtr(long.MaxValue).ToInt32().ToString()));
		P("nint helpers", nint.Max(3, 9).ToString() + " " + nint.Min(3, 9).ToString() + " " + nint.Abs(-5).ToString() + " " + nint.Sign(-5).ToString() + " " + nint.Clamp(50, 1, 9).ToString() + " " + nint.IsNegative(-1).ToString() + " " + nint.IsPow2(64).ToString() + " " + nint.Log2(1024).ToString() + " " + nint.TrailingZeroCount(8).ToString() + " " + nint.PopCount(255).ToString() + " " + nint.CopySign(5, -1).ToString() + " " + nint.DivRem(17, 5).Remainder.ToString() + " " + nint.IsEvenInteger(6).ToString() + " " + nint.MaxMagnitude(-9, 5).ToString());

		UIntPtr unsigned = new UIntPtr(7u);
		P("UIntPtr", unsigned.ToString() + " " + unsigned.ToUInt32().ToString() + " " + unsigned.ToUInt64().ToString() + " " + UIntPtr.Zero.ToString() + " " + new UIntPtr(123456789UL).ToString() + " " + ((ulong)unsigned.ToPointer()).ToString());
		P("UIntPtr arithmetic", UIntPtr.Add(unsigned, 8).ToString() + " " + UIntPtr.Subtract(unsigned, 2).ToString() + " " + (unsigned + 3).ToString() + " " + (unsigned - 3).ToString());
		P("UIntPtr equality", (unsigned == new UIntPtr(7u)).ToString() + " " + (unsigned != UIntPtr.Zero).ToString() + " " + unsigned.Equals(new UIntPtr(7u)).ToString() + " " + unsigned.CompareTo(new UIntPtr(5u)).ToString());
		P("UIntPtr text", new UIntPtr(255u).ToString("x4") + " " + UIntPtr.Parse("123").ToString() + " " + UIntPtr.Parse("ff", NumberStyles.HexNumber).ToString() + " " + Try(() => UIntPtr.Parse("-1").ToString()));
		P("nuint helpers", nuint.Max(3, 9).ToString() + " " + nuint.Min(3, 9).ToString() + " " + nuint.Clamp(50, 1, 9).ToString() + " " + nuint.IsPow2(64).ToString() + " " + nuint.Log2(1024).ToString() + " " + nuint.TrailingZeroCount(8).ToString() + " " + nuint.PopCount(255).ToString() + " " + nuint.DivRem(17, 5).Quotient.ToString() + " " + nuint.IsOddInteger(7).ToString());
	}
}
