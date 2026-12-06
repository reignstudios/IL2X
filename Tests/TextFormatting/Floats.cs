using System;
using System.Globalization;
using System.Text;

// a NaN is compared with itself on purpose
#pragma warning disable CS1718

internal static partial class Program
{
	private static string F(double value, string? format)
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

	private static string F(float value, string? format)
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

	private static string Bits(double value)
	{
		return BitConverter.DoubleToInt64Bits(value).ToString("X16");
	}

	private static string Bits(float value)
	{
		return BitConverter.SingleToInt32Bits(value).ToString("X8");
	}

	private static void FloatingPointFormatting()
	{
		Section("floating point formatting");

		double[] values =
		{
			0.0, -0.0, 1.0, -1.0, 0.5, 1.5, 2.5, 123.456, -123.456, 1234567.891, 0.000123456, 1e20, 1e-20, 0.1 + 0.2,
			1e15, 1e16, 123456789012345680.0, 0.1, 100.0, 1e-5, 0.0001, 9.995, 0.125, 999999.5, 3.141592653589793, -0.0001, -0.4, -0.5,
			double.MaxValue, double.MinValue, double.Epsilon, double.NaN, double.PositiveInfinity, double.NegativeInfinity
		};

		StringBuilder line = new StringBuilder();
		for (int v = 0; v < values.Length; ++v)
		{
			if (v != 0) line.Append(" | ");
			line.Append(values[v].ToString());
		}
		P("default", line.ToString());

		string[] formats =
		{
			"F0", "F1", "F2", "F6", "F15", "N0", "N2", "n4", "E", "E0", "E3", "e10", "G", "G1", "G3", "G7", "G15", "G17", "g5",
			"R", "r", "P", "P0", "P1", "C", "C2", "c0", "X", "D", "Q",
			"0", "0.00", "#.##", "#,##0.000", "0.0e+00", "0.###E-0", "000.0", "#", "0%", "#,#.0#;(#,#.0#);zero", "0.00000000000000000000",
			"#.#####################", "0,0", "0.0,", "#,##0;-#,##0;'none'", "0.00e0", "0.##e+000", "'<'0.0'>'", "0.0\\%", "##0.0#%", ".00", "0.;-0.;0."
		};

		for (int f = 0; f < formats.Length; ++f)
		{
			line = new StringBuilder();
			for (int v = 0; v < values.Length; ++v)
			{
				if (v != 0) line.Append(" | ");
				line.Append(F(values[v], formats[f]));
			}
			P("[" + formats[f] + "]", line.ToString());
		}

		float[] singles =
		{
			0f, -0f, 1f, -1.5f, 3.1415927f, 1e10f, 1e-10f, 16777216f, 0.1f, 123456.79f, 0.3f, 2.5f, 1e-5f, 33554432f, 9.99999f, -0.0004f, -0.4f,
			float.MaxValue, float.MinValue, float.Epsilon, float.NaN, float.PositiveInfinity, float.NegativeInfinity
		};

		line = new StringBuilder();
		for (int v = 0; v < singles.Length; ++v)
		{
			if (v != 0) line.Append(" | ");
			line.Append(singles[v].ToString());
		}
		P("float default", line.ToString());

		string[] singleFormats = { "F2", "F0", "E3", "G", "G5", "G9", "R", "N1", "0.000", "P0", "#,##0.##", "e", "C", "0.0#####E+0" };
		for (int f = 0; f < singleFormats.Length; ++f)
		{
			line = new StringBuilder();
			for (int v = 0; v < singles.Length; ++v)
			{
				if (v != 0) line.Append(" | ");
				line.Append(F(singles[v], singleFormats[f]));
			}
			P("float [" + singleFormats[f] + "]", line.ToString());
		}

		// shortest text that reads back as the same number, for numbers of all magnitudes
		ulong state = 0x243F6A8885A308D3UL;
		int doubleFailures = 0;
		int floatFailures = 0;
		for (int i = 0; i < 60; ++i)
		{
			state = state * 6364136223846793005UL + 1442695040888963407UL;
			double d = BitConverter.Int64BitsToDouble((long)state);
			float s = BitConverter.Int32BitsToSingle((int)(state >> 32));

			string doubleText = d.ToString();
			string singleText = s.ToString();
			if (BitConverter.DoubleToInt64Bits(double.Parse(doubleText)) != BitConverter.DoubleToInt64Bits(d) && !double.IsNaN(d)) ++doubleFailures;
			if (BitConverter.SingleToInt32Bits(float.Parse(singleText)) != BitConverter.SingleToInt32Bits(s) && !float.IsNaN(s)) ++floatFailures;
			P("random " + i.ToString(), doubleText + " " + singleText + " " + d.ToString("E5") + " " + s.ToString("G4"));
		}
		P("round trip failures", doubleFailures.ToString() + " " + floatFailures.ToString());

		// numbers around the powers of ten, where the number of digits changes
		line = new StringBuilder();
		double power = 1e-8;
		for (int i = 0; i < 28; ++i)
		{
			line.Append(power.ToString()).Append(' ').Append((power * 1.5).ToString("G3")).Append(' ').Append(((float)power).ToString()).Append("; ");
			power *= 10.0;
		}
		P("powers", line.ToString());

		// formatting into a buffer and through the interfaces
		char[] buffer = new char[10];
		Span<char> span = buffer;
		bool ok = 3.25.TryFormat(span, out int written, "F3", CultureInfo.InvariantCulture);
		P("TryFormat double", ok.ToString() + " " + written.ToString() + " " + new string(span.Slice(0, written)));
		ok = 1.5f.TryFormat(span, out written);
		P("TryFormat float", ok.ToString() + " " + written.ToString() + " " + new string(span.Slice(0, written)));
		ok = double.MaxValue.TryFormat(span, out written);
		P("TryFormat too small", ok.ToString() + " " + written.ToString());

		object[] boxes = { 1.5, 2.5f };
		IFormattable first = (IFormattable)boxes[0];
		IFormattable second = (IFormattable)boxes[1];
		P("IFormattable", first.ToString("F3", null) + " " + second.ToString("E1", CultureInfo.InvariantCulture) + " " + boxes[0].ToString() + " " + boxes[1].ToString() + " " + 1.5.ToString(CultureInfo.InvariantCulture) + " " + 2.5f.ToString(CultureInfo.InvariantCulture));
	}

	private static void FloatingPointParsing()
	{
		Section("floating point parsing");

		string[] texts =
		{
			"1.5", "-2.5e3", " 42 ", "1e400", "-1e400", "1e-400", "NaN", "Infinity", "-Infinity", "+Infinity", "nan", "infinity", "-INFINITY",
			".5", "5.", "1,234.5", "0x10", "", " ", "abc", "1.2.3", "1e", "e5", "--1", "+.5e-2", "1E+2", "4.9406564584124654E-324",
			"2.2250738585072011e-308", "0.1", "9007199254740993", "1.7976931348623157e308", "1.7976931348623159e308", "3.4028235E+38", "3.5e38",
			"1e-46", "16777217", "-0", "-0.0e5", "0.000000000000000000000000000000000000000000001", "123456789012345678901234567890",
			"1.0000000000000000000000000000000000000001", "(1.5)", "1.5-", "1 000", "1e+", "1e5.5", ".", "+", "1d", "1f", "\t1.25\n", "1.5\0"
		};

		for (int i = 0; i < texts.Length; ++i)
		{
			string text = texts[i];
			bool doubleOk = double.TryParse(text, out double d);
			bool floatOk = float.TryParse(text, out float s);
			string result = doubleOk.ToString() + " " + d.ToString() + " | " + floatOk.ToString() + " " + s.ToString();
			result += " | " + Try(() => double.Parse(text, CultureInfo.InvariantCulture).ToString("R"));
			result += " | " + Try(() => float.Parse(text.AsSpan()).ToString());
			result += " | " + Try(() => double.Parse(text, NumberStyles.Any).ToString());
			result += " | " + Try(() => double.Parse(text, NumberStyles.None).ToString());
			P("'" + text.Replace("\0", "\\0").Replace("\t", "\\t").Replace("\n", "\\n") + "'", result);
		}

		P("null", Try(() => double.Parse((string)null!).ToString()) + " " + double.TryParse((string?)null, out double none).ToString() + " " + none.ToString());
		P("negative zero", Bits(double.Parse("-0")) + " " + Bits(float.Parse("-0.0")) + " " + Bits(double.Parse("-1e-400")));

		bool ok = double.TryParse("1,234.5", NumberStyles.Float, CultureInfo.InvariantCulture, out double value);
		P("float style", ok.ToString() + " " + value.ToString());
		ok = double.TryParse("(1.5)", NumberStyles.Number | NumberStyles.AllowParentheses, CultureInfo.InvariantCulture, out value);
		P("parentheses", ok.ToString() + " " + value.ToString());
		ok = double.TryParse("1.5e2", NumberStyles.Number, CultureInfo.InvariantCulture, out value);
		P("number style", ok.ToString() + " " + value.ToString());
		ok = double.TryParse("1.5e2".AsSpan(), NumberStyles.Float, null, out value);
		P("span", ok.ToString() + " " + value.ToString());
		ok = double.TryParse("12-", NumberStyles.AllowTrailingSign, null, out value);
		P("trailing sign", ok.ToString() + " " + value.ToString());
		ok = double.TryParse("7.5", CultureInfo.InvariantCulture, out value);
		P("provider", ok.ToString() + " " + value.ToString());
		ok = float.TryParse("1,5,0.25", NumberStyles.Any, null, out float single);
		P("float thousands", ok.ToString() + " " + single.ToString());
		ok = float.TryParse(" 1e2 ".AsSpan(), out single);
		P("float span", ok.ToString() + " " + single.ToString());
		P("hex style", Try(() => double.Parse("10", NumberStyles.HexNumber).ToString()));

		// correctly rounded results for texts that are hard to convert
		string[] hard =
		{
			"0.1", "0.2", "0.3", "1.1", "2.675", "1e23", "8.98846567431158e307", "5e-324", "2.4703282292062328e-324", "2.4703282292062327e-324",
			"1.00000000000000011102230246251565404236316680908203125", "1.00000000000000011102230246251565404236316680908203124",
			"0.500000000000000166533453693773481063544750213623046875", "9007199254740992.5", "9007199254740993.5", "1.4e-45", "7e-46",
			"3.4028234664e38", "3.4028235677973366e38", "0.000001", "123456789e-20", "1797693134862315700000000000000000000000000000e263"
		};
		for (int i = 0; i < hard.Length; ++i)
		{
			P(hard[i], Bits(double.Parse(hard[i])) + " " + Bits(float.Parse(hard[i])));
		}
	}

	private static void FloatingPointHelpers()
	{
		Section("floating point helpers");

		double nan = double.NaN;
		double negativeZero = -0.0;

		P("double Max", Bits(double.Max(1.0, 2.0)) + " " + Bits(double.Max(nan, 1.0)) + " " + Bits(double.Max(1.0, nan)) + " " + Bits(double.Max(0.0, negativeZero)) + " " + Bits(double.Max(negativeZero, 0.0)) + " " + Bits(double.Max(double.NegativeInfinity, double.PositiveInfinity)));
		P("double Min", Bits(double.Min(1.0, 2.0)) + " " + Bits(double.Min(nan, 1.0)) + " " + Bits(double.Min(1.0, nan)) + " " + Bits(double.Min(0.0, negativeZero)) + " " + Bits(double.Min(negativeZero, 0.0)) + " " + Bits(double.Min(double.NegativeInfinity, double.PositiveInfinity)));
		P("double MaxNumber", Bits(double.MaxNumber(nan, 1.0)) + " " + Bits(double.MaxNumber(1.0, nan)) + " " + Bits(double.MaxNumber(negativeZero, 0.0)) + " " + Bits(double.MinNumber(nan, 1.0)) + " " + Bits(double.MinNumber(0.0, negativeZero)));
		P("double magnitude", double.MaxMagnitude(-3.0, 2.0).ToString() + " " + double.MinMagnitude(-3.0, 2.0).ToString() + " " + double.MaxMagnitude(-2.0, 2.0).ToString() + " " + double.MinMagnitude(-2.0, 2.0).ToString() + " " + double.MaxMagnitude(nan, 1.0).ToString() + " " + double.MaxMagnitudeNumber(nan, 1.0).ToString() + " " + double.MinMagnitudeNumber(-1.0, nan).ToString());
		P("double Clamp", double.Clamp(5.5, 0.0, 1.0).ToString() + " " + double.Clamp(-5.5, 0.0, 1.0).ToString() + " " + double.Clamp(0.25, 0.0, 1.0).ToString() + " " + double.Clamp(nan, 0.0, 1.0).ToString() + " " + Try(() => double.Clamp(0.0, 1.0, 0.0).ToString()));
		P("double Abs Sign", double.Abs(-2.5).ToString() + " " + Bits(double.Abs(negativeZero)) + " " + double.Abs(double.NegativeInfinity).ToString() + " " + double.Sign(-2.5).ToString() + " " + double.Sign(0.0).ToString() + " " + double.Sign(7.0).ToString() + " " + Try(() => double.Sign(double.NaN).ToString()));
		P("double rounding", double.Ceiling(1.2).ToString() + " " + double.Ceiling(-1.2).ToString() + " " + Bits(double.Ceiling(-0.5)) + " " + double.Floor(1.8).ToString() + " " + double.Floor(-1.2).ToString() + " " + double.Truncate(1.8).ToString() + " " + double.Truncate(-1.8).ToString() + " " + double.Round(2.5).ToString() + " " + double.Round(3.5).ToString() + " " + double.Round(-2.5).ToString() + " " + double.Round(2.4999).ToString() + " " + Bits(double.Round(-0.2)));
		P("double Round digits", double.Round(1.2345, 2).ToString() + " " + double.Round(0.125, 2).ToString() + " " + double.Round(1.005, 2).ToString() + " " + double.Round(-1.55, 1).ToString() + " " + double.Round(123.456, 0).ToString() + " " + double.Round(2.5e20, 3).ToString() + " " + double.Round(1.23456789012345, 15).ToString() + " " + Try(() => double.Round(1.0, 16).ToString()) + " " + Try(() => double.Round(1.0, -1).ToString()));

		double[] midpoints = { 2.5, 3.5, -2.5, -3.5, 2.4, 2.6, -2.4, -2.6, 0.5, -0.5 };
		MidpointRounding[] modes = { MidpointRounding.ToEven, MidpointRounding.AwayFromZero, MidpointRounding.ToZero, MidpointRounding.ToNegativeInfinity, MidpointRounding.ToPositiveInfinity };
		for (int m = 0; m < modes.Length; ++m)
		{
			StringBuilder line = new StringBuilder();
			for (int i = 0; i < midpoints.Length; ++i)
			{
				line.Append(double.Round(midpoints[i], modes[m]).ToString()).Append(' ');
				line.Append(float.Round((float)midpoints[i], modes[m]).ToString()).Append(' ');
				line.Append(double.Round(midpoints[i] / 4.0, 2, modes[m]).ToString()).Append(' ');
				line.Append(float.Round((float)midpoints[i] / 4f, 2, modes[m]).ToString()).Append(" | ");
			}
			P("mode " + ((int)modes[m]).ToString(), line.ToString());
		}

		P("double CopySign", double.CopySign(3.0, -1.0).ToString() + " " + double.CopySign(-3.0, 1.0).ToString() + " " + Bits(double.CopySign(0.0, negativeZero)) + " " + double.CopySign(nan, -1.0).ToString() + " " + double.CopySign(5.0, double.NegativeInfinity).ToString());
		P("double BitIncrement", double.BitIncrement(1.0).ToString("R") + " " + double.BitDecrement(1.0).ToString("R") + " " + double.BitIncrement(0.0).ToString() + " " + double.BitDecrement(0.0).ToString() + " " + double.BitIncrement(double.MaxValue).ToString() + " " + double.BitDecrement(double.NegativeInfinity).ToString() + " " + double.BitIncrement(double.NegativeInfinity).ToString() + " " + double.BitIncrement(nan).ToString() + " " + Bits(double.BitIncrement(-double.Epsilon)) + " " + double.BitIncrement(-1.0).ToString("R"));
		P("double FusedMultiplyAdd", double.FusedMultiplyAdd(2.0, 3.0, 4.0).ToString() + " " + double.FusedMultiplyAdd(0.1, 10.0, -1.0).ToString() + " " + double.FusedMultiplyAdd(1.0 + double.Epsilon * 4503599627370496.0, 1.0 - double.Epsilon * 4503599627370496.0, -1.0).ToString() + " " + double.FusedMultiplyAdd(1e308, 10.0, double.NegativeInfinity).ToString() + " " + double.FusedMultiplyAdd(nan, 1.0, 1.0).ToString() + " " + double.FusedMultiplyAdd(1e-200, 1e-200, 0.0).ToString() + " " + double.FusedMultiplyAdd(1.0000000000000002, 1.0000000000000002, -1.0000000000000004).ToString());
		P("double Lerp", double.Lerp(10.0, 20.0, 0.25).ToString() + " " + double.Lerp(10.0, 20.0, 0.0).ToString() + " " + double.Lerp(10.0, 20.0, 1.0).ToString() + " " + double.Lerp(-5.0, 5.0, 1.5).ToString());
		P("double tests", double.IsNaN(nan).ToString() + " " + double.IsNaN(1.0).ToString() + " " + double.IsInfinity(double.NegativeInfinity).ToString() + " " + double.IsPositiveInfinity(double.NegativeInfinity).ToString() + " " + double.IsNegativeInfinity(double.NegativeInfinity).ToString() + " " + double.IsFinite(double.MaxValue).ToString() + " " + double.IsFinite(nan).ToString() + " " + double.IsNegative(negativeZero).ToString() + " " + double.IsNegative(0.0).ToString() + " " + double.IsPositive(0.0).ToString() + " " + double.IsNormal(1.0).ToString() + " " + double.IsNormal(double.Epsilon).ToString() + " " + double.IsSubnormal(double.Epsilon).ToString() + " " + double.IsSubnormal(0.0).ToString());
		P("double integer tests", double.IsInteger(3.0).ToString() + " " + double.IsInteger(3.5).ToString() + " " + double.IsInteger(nan).ToString() + " " + double.IsEvenInteger(4.0).ToString() + " " + double.IsEvenInteger(3.0).ToString() + " " + double.IsOddInteger(3.0).ToString() + " " + double.IsOddInteger(3.5).ToString() + " " + double.IsPow2(8.0).ToString() + " " + double.IsPow2(0.25).ToString() + " " + double.IsPow2(6.0).ToString() + " " + double.IsPow2(-8.0).ToString() + " " + double.IsPow2(0.0).ToString() + " " + double.IsRealNumber(1.0).ToString() + " " + double.IsRealNumber(nan).ToString());
		P("double constants", double.Epsilon.ToString() + " " + double.MaxValue.ToString() + " " + double.MinValue.ToString() + " " + double.E.ToString() + " " + double.Pi.ToString() + " " + double.Tau.ToString() + " " + Bits(double.NegativeZero) + " " + Bits(double.NaN) + " " + Bits(double.PositiveInfinity));
		P("double compare", 1.0.CompareTo(2.0).ToString() + " " + 2.0.CompareTo(1.0).ToString() + " " + nan.CompareTo(1.0).ToString() + " " + 1.0.CompareTo(nan).ToString() + " " + nan.CompareTo(nan).ToString() + " " + nan.Equals(nan).ToString() + " " + (nan == nan).ToString() + " " + 0.0.Equals(negativeZero).ToString() + " " + 1.0.Equals((object)1.0f).ToString() + " " + 1.5.CompareTo((object)1.5).ToString() + " " + (1.5.GetHashCode() == 1.5.GetHashCode()).ToString() + " " + (0.0.GetHashCode() == negativeZero.GetHashCode()).ToString() + " " + (nan.GetHashCode() == (-nan).GetHashCode()).ToString());

		// the results of the C library and of .NET may differ in the last digits
		P("double Sqrt", double.Sqrt(2.0).ToString() + " " + double.Sqrt(144.0).ToString() + " " + double.Sqrt(-1.0).ToString() + " " + double.Sqrt(0.0).ToString());
		P("double trigonometry", double.Sin(1.0).ToString("F9") + " " + double.Cos(1.0).ToString("F9") + " " + double.Tan(1.0).ToString("F9") + " " + double.Asin(0.5).ToString("F9") + " " + double.Acos(0.5).ToString("F9") + " " + double.Atan(1.0).ToString("F9") + " " + double.Atan2(1.0, -1.0).ToString("F9") + " " + double.Asin(2.0).ToString() + " " + double.Atan(double.PositiveInfinity).ToString("F9"));
		(double sine, double cosine) = double.SinCos(0.5);
		P("double SinCos", sine.ToString("F9") + " " + cosine.ToString("F9"));
		P("double exponential", double.Exp(1.0).ToString("F9") + " " + double.Exp(0.0).ToString() + " " + double.Log(10.0).ToString("F9") + " " + double.Log(0.0).ToString() + " " + double.Log(-1.0).ToString() + " " + double.Log(8.0, 2.0).ToString("F9") + " " + double.Log2(8.0).ToString("F9") + " " + double.Log2(10.0).ToString("F9") + " " + double.Log2(0.0).ToString() + " " + double.Log2(-1.0).ToString() + " " + double.Log2(double.Epsilon).ToString("F9") + " " + double.Log10(1000.0).ToString("F9") + " " + double.Log10(2.0).ToString("F9") + " " + double.Pow(2.0, 10.0).ToString() + " " + double.Pow(2.0, 0.5).ToString("F9") + " " + double.Pow(-8.0, 1.0 / 3.0).ToString());
		P("double estimates", (double.Abs(double.ReciprocalEstimate(4.0) - 0.25) < 0.001).ToString() + " " + (double.Abs(double.ReciprocalSqrtEstimate(4.0) - 0.5) < 0.001).ToString());

		float single = float.NaN;
		float singleNegativeZero = -0f;

		P("float Max", Bits(float.Max(1f, 2f)) + " " + Bits(float.Max(single, 1f)) + " " + Bits(float.Max(1f, single)) + " " + Bits(float.Max(0f, singleNegativeZero)) + " " + Bits(float.Max(singleNegativeZero, 0f)) + " " + Bits(float.Max(float.NegativeInfinity, float.PositiveInfinity)));
		P("float Min", Bits(float.Min(1f, 2f)) + " " + Bits(float.Min(single, 1f)) + " " + Bits(float.Min(1f, single)) + " " + Bits(float.Min(0f, singleNegativeZero)) + " " + Bits(float.Min(singleNegativeZero, 0f)) + " " + Bits(float.Min(float.NegativeInfinity, float.PositiveInfinity)));
		P("float MaxNumber", Bits(float.MaxNumber(single, 1f)) + " " + Bits(float.MaxNumber(1f, single)) + " " + Bits(float.MaxNumber(singleNegativeZero, 0f)) + " " + Bits(float.MinNumber(single, 1f)) + " " + Bits(float.MinNumber(0f, singleNegativeZero)));
		P("float magnitude", float.MaxMagnitude(-3f, 2f).ToString() + " " + float.MinMagnitude(-3f, 2f).ToString() + " " + float.MaxMagnitude(-2f, 2f).ToString() + " " + float.MinMagnitude(-2f, 2f).ToString() + " " + float.MaxMagnitude(single, 1f).ToString() + " " + float.MaxMagnitudeNumber(single, 1f).ToString());
		P("float Clamp", float.Clamp(5.5f, 0f, 1f).ToString() + " " + float.Clamp(-5.5f, 0f, 1f).ToString() + " " + float.Clamp(0.25f, 0f, 1f).ToString() + " " + Try(() => float.Clamp(0f, 1f, 0f).ToString()));
		P("float Abs Sign", float.Abs(-2.5f).ToString() + " " + Bits(float.Abs(singleNegativeZero)) + " " + float.Sign(-2.5f).ToString() + " " + float.Sign(0f).ToString() + " " + float.Sign(7f).ToString() + " " + Try(() => float.Sign(float.NaN).ToString()));
		P("float rounding", float.Ceiling(1.2f).ToString() + " " + float.Ceiling(-1.2f).ToString() + " " + float.Floor(1.8f).ToString() + " " + float.Floor(-1.2f).ToString() + " " + float.Truncate(1.8f).ToString() + " " + float.Truncate(-1.8f).ToString() + " " + float.Round(2.5f).ToString() + " " + float.Round(3.5f).ToString() + " " + float.Round(-2.5f).ToString() + " " + float.Round(1.2345f, 2).ToString() + " " + float.Round(0.125f, 2).ToString() + " " + Try(() => float.Round(1f, 7).ToString()));
		P("float CopySign", float.CopySign(3f, -1f).ToString() + " " + float.CopySign(-3f, 1f).ToString() + " " + Bits(float.CopySign(0f, singleNegativeZero)));
		P("float BitIncrement", float.BitIncrement(1f).ToString() + " " + float.BitDecrement(1f).ToString() + " " + float.BitIncrement(0f).ToString() + " " + float.BitDecrement(0f).ToString() + " " + float.BitIncrement(float.MaxValue).ToString() + " " + float.BitDecrement(float.NegativeInfinity).ToString() + " " + float.BitIncrement(single).ToString());
		P("float FusedMultiplyAdd", float.FusedMultiplyAdd(2f, 3f, 4f).ToString() + " " + float.FusedMultiplyAdd(0.1f, 10f, -1f).ToString() + " " + float.FusedMultiplyAdd(1.0000001f, 1.0000001f, -1.0000002f).ToString() + " " + float.FusedMultiplyAdd(single, 1f, 1f).ToString() + " " + float.FusedMultiplyAdd(3e38f, 10f, float.NegativeInfinity).ToString());
		P("float Lerp", float.Lerp(10f, 20f, 0.25f).ToString() + " " + float.Lerp(10f, 20f, 0f).ToString() + " " + float.Lerp(10f, 20f, 1f).ToString());
		P("float tests", float.IsNaN(single).ToString() + " " + float.IsInfinity(float.NegativeInfinity).ToString() + " " + float.IsPositiveInfinity(float.PositiveInfinity).ToString() + " " + float.IsNegativeInfinity(float.PositiveInfinity).ToString() + " " + float.IsFinite(float.MaxValue).ToString() + " " + float.IsNegative(singleNegativeZero).ToString() + " " + float.IsNormal(float.Epsilon).ToString() + " " + float.IsSubnormal(float.Epsilon).ToString() + " " + float.IsInteger(3f).ToString() + " " + float.IsEvenInteger(3f).ToString() + " " + float.IsOddInteger(3f).ToString() + " " + float.IsPow2(0.5f).ToString() + " " + float.IsPow2(3f).ToString() + " " + float.IsPositive(singleNegativeZero).ToString() + " " + float.IsRealNumber(single).ToString());
		P("float constants", float.Epsilon.ToString() + " " + float.MaxValue.ToString() + " " + float.MinValue.ToString() + " " + float.E.ToString() + " " + float.Pi.ToString() + " " + float.Tau.ToString() + " " + Bits(float.NegativeZero) + " " + Bits(float.NaN) + " " + Bits(float.NegativeInfinity));
		P("float compare", 1f.CompareTo(2f).ToString() + " " + single.CompareTo(1f).ToString() + " " + 1f.CompareTo(single).ToString() + " " + single.Equals(single).ToString() + " " + (single == single).ToString() + " " + 0f.Equals(singleNegativeZero).ToString() + " " + 1f.Equals((object)1.0).ToString() + " " + (1.5f.GetHashCode() == 1.5f.GetHashCode()).ToString());
		P("float Sqrt", float.Sqrt(2f).ToString() + " " + float.Sqrt(144f).ToString() + " " + float.Sqrt(-1f).ToString());
		P("float trigonometry", float.Sin(1f).ToString("F5") + " " + float.Cos(1f).ToString("F5") + " " + float.Tan(1f).ToString("F5") + " " + float.Asin(0.5f).ToString("F5") + " " + float.Acos(0.5f).ToString("F5") + " " + float.Atan(1f).ToString("F5") + " " + float.Atan2(1f, -1f).ToString("F5"));
		P("float exponential", float.Exp(1f).ToString("F5") + " " + float.Log(10f).ToString("F5") + " " + float.Log(8f, 2f).ToString("F5") + " " + float.Log2(8f).ToString("F5") + " " + float.Log2(10f).ToString("F5") + " " + float.Log10(1000f).ToString("F5") + " " + float.Pow(2f, 10f).ToString() + " " + float.Pow(2f, 0.5f).ToString("F5"));
		P("float estimates", (float.Abs(float.ReciprocalEstimate(4f) - 0.25f) < 0.001f).ToString() + " " + (float.Abs(float.ReciprocalSqrtEstimate(4f) - 0.5f) < 0.001f).ToString());
	}
}
