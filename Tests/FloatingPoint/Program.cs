using System;

// Floating point: formatting of float and double values, Math and MathF, NaN and signed zero behaviour.
internal static class Program
{
	private static int s_seed = 2024;

	// values the C# compiler cannot fold into constants
	private static double D(double value) => value + (s_seed - 2024);
	private static float F(float value) => value + (s_seed - 2024);

	private static void Print(string label, double value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, float value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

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

	private static void DoubleFormatting()
	{
		Console.WriteLine("-- double.ToString --");
		double[] values =
		{
			0.0, -0.0, 1.0, -1.0, 0.5, 0.1, 0.25, 1.5, 100.0, 60.0, 123.456, -98765.4321, 3.141592653589793,
			0.001, 0.0001, 0.00001, 0.000012345, 1e14, 1e15, 1e16, 1e17, 1e18, 123456789012345678.0, 1e21, 1e22, 1e23,
			1e100, 1e-100, 1.7976931348623157E+308, 5e-324, 2.2250738585072014E-308, 9007199254740992.0, 9007199254740993.0,
			4.35, 0.3, 2.5e-5, 1234567.890625, 299792458.0, 6.02214076e23, 1.602176634e-19
		};
		for (int i = 0; i != values.Length; ++i) Console.WriteLine(values[i].ToString());

		Print("0.1 + 0.2", D(0.1) + D(0.2));
		Print("1 / 3", D(1.0) / D(3.0));
		Print("2 / 3", D(2.0) / D(3.0));
		Print("10 / 4", D(10.0) / D(4.0));
		Print("1e308 * 10", D(1e308) * D(10.0));
		Print("-1e308 * 10", D(-1e308) * D(10.0));
		Print("0 / 0", D(0.0) / D(0.0));
		Print("-(0)", -D(0.0));
		Print("sum", SumOfTenths(10));
		Print("milliseconds / 1000d", 15023L / 1000d);

		object boxed = D(2.75);
		Console.WriteLine("boxed: " + boxed.ToString());
		Console.WriteLine("concat: " + D(0.125).ToString() + " and " + F(0.125f).ToString());
	}

	private static double SumOfTenths(int count)
	{
		double sum = 0.0;
		for (int i = 0; i != count; ++i) sum += D(0.1);
		return sum;
	}

	private static void SingleFormatting()
	{
		Console.WriteLine("-- float.ToString --");
		float[] values =
		{
			0.0f, -0.0f, 1.0f, -1.0f, 0.5f, 0.1f, 0.2f, 0.3f, 1.5f, 100.0f, 123.456f, -98765.43f, 3.1415927f,
			0.001f, 0.0001f, 0.00001f, 1e7f, 1e8f, 1e9f, 1e10f, 16777216f, 16777217f, 299792458f, 3.4028235E+38f, 1E-45f,
			1.17549435E-38f, 0.8f, 10000f, 20480f, 0.33333334f
		};
		for (int i = 0; i != values.Length; ++i) Console.WriteLine(values[i].ToString());

		Print("0.1f + 0.2f", F(0.1f) + F(0.2f));
		Print("1f / 3f", F(1f) / F(3f));
		Print("16777216f + 1f", F(16777216f) + F(1f));
		Print("3e38f * 10f", F(3e38f) * F(10f));
		Print("0f / 0f", F(0f) / F(0f));
		Print("(float)0.1", (float)D(0.1));
		Print("(double)0.1f", (double)F(0.1f));
		Print("(float)1e40", (float)D(1e40));
	}

	private static void MathFunctions()
	{
		Console.WriteLine("-- Math --");
		Print("Sqrt(2)", Math.Sqrt(D(2.0)));
		Print("Sqrt(144)", Math.Sqrt(D(144.0)));
		Print("Sqrt(-1)", Math.Sqrt(D(-1.0)));
		Print("Abs(-2.5)", Math.Abs(D(-2.5)));
		Print("Floor(-2.5)", Math.Floor(D(-2.5)));
		Print("Ceiling(-2.5)", Math.Ceiling(D(-2.5)));
		Print("Floor(2.5)", Math.Floor(D(2.5)));
		Print("Ceiling(2.5)", Math.Ceiling(D(2.5)));
		Print("Pow(2, 10)", Math.Pow(D(2.0), D(10.0)));
		Print("Pow(10, -2) * 1e6", (long)(Math.Pow(D(10.0), D(-2.0)) * 1e6 + 0.5));
		Print("Sin(1) * 1e6", (long)(Math.Sin(D(1.0)) * 1e6));
		Print("Cos(1) * 1e6", (long)(Math.Cos(D(1.0)) * 1e6));
		Print("Tan(0.5) * 1e6", (long)(Math.Tan(D(0.5)) * 1e6));
		Print("Atan2(1, 1) * 1e6", (long)(Math.Atan2(D(1.0), D(1.0)) * 1e6));
		Print("Exp(1) * 1e6", (long)(Math.Exp(D(1.0)) * 1e6));
		Print("Log(10) * 1e6", (long)(Math.Log(D(10.0)) * 1e6));
		Print("PI", Math.PI);
		Print("E", Math.E);

		Console.WriteLine("-- MathF --");
		Print("Sqrt(2)", MathF.Sqrt(F(2f)));
		Print("Sqrt(144)", MathF.Sqrt(F(144f)));
		Print("Sqrt(0.01)", MathF.Sqrt(F(0.01f)));
		Print("Sqrt(-1)", MathF.Sqrt(F(-1f)));
		Print("Abs(-2.5)", MathF.Abs(F(-2.5f)));
		Print("Abs(float)", Math.Abs(F(-7.25f)));
		Print("Floor(-2.5)", MathF.Floor(F(-2.5f)));
		Print("Ceiling(-2.5)", MathF.Ceiling(F(-2.5f)));
		Print("Pow(2, 10)", MathF.Pow(F(2f), F(10f)));
		Print("Pow(3, 4)", MathF.Pow(F(3f), F(4f)));
		Print("Sin(1) * 1e4", (long)(MathF.Sin(F(1f)) * 1e4f));
		Print("Cos(1) * 1e4", (long)(MathF.Cos(F(1f)) * 1e4f));
		Print("Tan(0.5) * 1e4", (long)(MathF.Tan(F(0.5f)) * 1e4f));
		Print("Atan2(1, 1) * 1e4", (long)(MathF.Atan2(F(1f), F(1f)) * 1e4f));
		Print("Exp(1) * 1e4", (long)(MathF.Exp(F(1f)) * 1e4f));
		Print("Log(10) * 1e4", (long)(MathF.Log(F(10f)) * 1e4f));
		Print("PI", MathF.PI);
		Print("E", MathF.E);
	}

	private static void MinMax()
	{
		Console.WriteLine("-- Min and Max --");
		Print("Min(1.5, 2.5)", Math.Min(D(1.5), D(2.5)));
		Print("Max(1.5, 2.5)", Math.Max(D(1.5), D(2.5)));
		Print("Min(2.5, 1.5)", Math.Min(D(2.5), D(1.5)));
		Print("Max(2.5, 1.5)", Math.Max(D(2.5), D(1.5)));
		Print("Min(NaN, 1)", Math.Min(D(double.NaN), D(1.0)));
		Print("Min(1, NaN)", Math.Min(D(1.0), D(double.NaN)));
		Print("Max(NaN, 1)", Math.Max(D(double.NaN), D(1.0)));
		Print("Max(1, NaN)", Math.Max(D(1.0), D(double.NaN)));
		Print("Min(0, -0)", Math.Min(D(0.0), -D(0.0)));
		Print("Min(-0, 0)", Math.Min(-D(0.0), D(0.0)));
		Print("Max(0, -0)", Math.Max(D(0.0), -D(0.0)));
		Print("Max(-0, 0)", Math.Max(-D(0.0), D(0.0)));
		Print("Max(-Infinity, 3)", Math.Max(D(double.NegativeInfinity), D(3.0)));
		Print("Min(Infinity, 3)", Math.Min(D(double.PositiveInfinity), D(3.0)));

		Print("MinF(1.5, 2.5)", MathF.Min(F(1.5f), F(2.5f)));
		Print("MaxF(1.5, 2.5)", MathF.Max(F(1.5f), F(2.5f)));
		Print("MinF(NaN, 1)", MathF.Min(F(float.NaN), F(1f)));
		Print("MinF(1, NaN)", MathF.Min(F(1f), F(float.NaN)));
		Print("MaxF(NaN, 1)", MathF.Max(F(float.NaN), F(1f)));
		Print("MaxF(1, NaN)", MathF.Max(F(1f), F(float.NaN)));
		Print("MinF(0, -0)", MathF.Min(F(0f), -F(0f)));
		Print("MaxF(-0, 0)", MathF.Max(-F(0f), F(0f)));
		Print("Math.Min(float)", Math.Min(F(-3f), F(4f)));
		Print("Math.Max(float)", Math.Max(F(-3f), F(4f)));

		// clamping the way a renderer does it
		float sum = 0f;
		for (int i = -4; i <= 8; ++i) sum += MathF.Min(1f, MathF.Max(0f, F(i) * 0.25f));
		Print("clamped sum", sum);
	}

	private static void Classification()
	{
		Console.WriteLine("-- classification --");
		double nan = D(0.0) / D(0.0);
		double infinity = D(1.0) / D(0.0);
		Print("IsNaN(NaN)", double.IsNaN(nan));
		Print("IsNaN(1)", double.IsNaN(D(1.0)));
		Print("IsInfinity(Infinity)", double.IsInfinity(infinity));
		Print("IsInfinity(-Infinity)", double.IsInfinity(-infinity));
		Print("IsInfinity(NaN)", double.IsInfinity(nan));
		Print("IsPositiveInfinity(-Infinity)", double.IsPositiveInfinity(-infinity));
		Print("IsNegativeInfinity(-Infinity)", double.IsNegativeInfinity(-infinity));
		Print("IsFinite(1)", double.IsFinite(D(1.0)));
		Print("IsFinite(Infinity)", double.IsFinite(infinity));
		Print("IsFinite(NaN)", double.IsFinite(nan));
		Print("IsNegative(-0)", double.IsNegative(-D(0.0)));
		Print("IsNegative(0)", double.IsNegative(D(0.0)));
		Print("IsNegative(-1)", double.IsNegative(D(-1.0)));
		Print("float.IsNaN(NaN)", float.IsNaN(F(0f) / F(0f)));
		Print("float.IsInfinity(Infinity)", float.IsInfinity(F(1f) / F(0f)));
		Print("float.IsFinite(1)", float.IsFinite(F(1f)));
		Print("float.IsNegative(-0)", float.IsNegative(-F(0f)));

		Print("bits of 1.0", BitConverter.DoubleToInt64Bits(D(1.0)));
		Print("bits of -2.0", BitConverter.DoubleToInt64Bits(D(-2.0)));
		Print("bits of 1.0f", BitConverter.SingleToInt32Bits(F(1f)));
		Print("from bits", BitConverter.Int64BitsToDouble(0x4009_21FB_5444_2D18L + (s_seed - 2024)));
		Print("from bits (float)", BitConverter.Int32BitsToSingle(0x40490FDB + (s_seed - 2024)));
	}

	private static int Main()
	{
		DoubleFormatting();
		SingleFormatting();
		MathFunctions();
		MinMax();
		Classification();
		return 0;
	}
}
