using System;

// Math and MathF. Results that every C library computes exactly are printed; the others are compared with
// a tolerance, because the last digit of a sine is up to the C library.
internal static class Program
{
	private static void Print(string label, double value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value.ToString());
	}

	private static void Print(string label, float value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value.ToString());
	}

	private static void Print(string label, long value)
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

	private static bool Close(float actual, float expected) => MathF.Abs(actual - expected) <= 0.00001f;

	private static bool Close(double actual, double expected) => Math.Abs(actual - expected) <= 0.0000000001;

	private static void Rounding()
	{
		// halves go to the even neighbor
		Print("Round(0.5)", Math.Round(0.5));
		Print("Round(1.5)", Math.Round(1.5));
		Print("Round(2.5)", Math.Round(2.5));
		Print("Round(-2.5)", Math.Round(-2.5));
		Print("Round(-3.5)", Math.Round(-3.5));
		Print("Round(2.4999)", Math.Round(2.4999));
		Print("Round(2.5001)", Math.Round(2.5001));
		Print("Round(-0.4)", Math.Round(-0.4));
		Print("Round(1E+300)", Math.Round(1E+300));
		Print("Round(4503599627370497.5)", Math.Round(4503599627370497.5));
		Print("Round(NaN)", Math.Round(double.NaN));

		Print("Round(4.5549, 2)", Math.Round(4.5549, 2));
		Print("Round(4.555, 2)", Math.Round(4.555, 2));
		Print("Round(2.345, 2)", Math.Round(2.345, 2));
		Print("Round(-2.675, 2)", Math.Round(-2.675, 2));
		Print("Round(1.005, 2)", Math.Round(1.005, 2));
		Print("Round(0.125, 2)", Math.Round(0.125, 2));
		Print("Round(0.375, 2)", Math.Round(0.375, 2));
		Print("Round(123.456, 0)", Math.Round(123.456, 0));
		Print("Round(123.456, 1)", Math.Round(123.456, 1));
		Print("Round(123.456, 5)", Math.Round(123.456, 5));
		Print("Round(0.1234567890123456, 15)", Math.Round(0.1234567890123456, 15));
		Print("Round(1E+20, 3)", Math.Round(1E+20, 3));
		Print("Round(-0.001, 2)", Math.Round(-0.001, 2));

		try
		{
			Print("unreachable", Math.Round(1.5, -1));
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("no negative digits");
		}

		Print("Truncate(2.7)", Math.Truncate(2.7));
		Print("Truncate(-2.7)", Math.Truncate(-2.7));
		Print("Floor(-2.5)", Math.Floor(-2.5));
		Print("Ceiling(-2.5)", Math.Ceiling(-2.5));
	}

	private static void Ranges()
	{
		Print("Clamp(5, 0, 10)", Math.Clamp(5, 0, 10));
		Print("Clamp(-5, 0, 10)", Math.Clamp(-5, 0, 10));
		Print("Clamp(15, 0, 10)", Math.Clamp(15, 0, 10));
		Print("Clamp(long)", Math.Clamp(5000000000L, -1L, 4000000000L));
		Print("Clamp(1.5f, 0f, 1f)", Math.Clamp(1.5f, 0f, 1f));
		Print("Clamp(-0.5f, 0f, 1f)", Math.Clamp(-0.5f, 0f, 1f));
		Print("Clamp(0.25f, 0f, 1f)", Math.Clamp(0.25f, 0f, 1f));
		Print("Clamp(double)", Math.Clamp(2.5, 3.0, 4.0));
		Print("Clamp(NaN)", Math.Clamp(float.NaN, 0f, 1f));

		try
		{
			Math.Clamp(1, 10, 0);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("the minimum is not above the maximum");
		}

		Print("Min(int)", Math.Min(3, -4));
		Print("Max(int)", Math.Max(3, -4));
		Print("Min(long)", Math.Min(3L, 5000000000L));
		Print("Max(long)", Math.Max(3L, 5000000000L));
		Print("Min(float)", Math.Min(1.5f, -1.5f));
		Print("Max(float)", Math.Max(1.5f, -1.5f));
		Print("Min(double)", Math.Min(1.5, 2.5));
		Print("Max(double)", Math.Max(1.5, 2.5));
		Print("Max(NaN)", Math.Max(1.5, double.NaN));
		Print("Abs(int)", Math.Abs(-7));
		Print("Abs(long)", Math.Abs(-7000000000L));
		Print("Abs(double)", Math.Abs(-7.5));
		Print("Abs(float)", Math.Abs(-7.5f));

		Print("Sign(-3)", Math.Sign(-3));
		Print("Sign(0)", Math.Sign(0));
		Print("Sign(3)", Math.Sign(3));
		Print("Sign(-0.5)", Math.Sign(-0.5));
		Print("Sign(0.0)", Math.Sign(0.0));
		Print("Sign(2.5)", Math.Sign(2.5));
		try
		{
			Math.Sign(double.NaN);
			Console.WriteLine("unreachable");
		}
		catch (ArithmeticException)
		{
			Console.WriteLine("NaN has no sign");
		}
	}

	private static void Functions()
	{
		Print("Sqrt(2)", Math.Sqrt(2.0));
		Print("Sqrt(144)", Math.Sqrt(144.0));
		Print("Pow(2, 10)", Math.Pow(2.0, 10.0));
		Print("Sin(0)", Math.Sin(0.0));
		Print("Cos(0)", Math.Cos(0.0));
		Print("Sin(1)", Close(Math.Sin(1.0), 0.8414709848078965));
		Print("Cos(1)", Close(Math.Cos(1.0), 0.5403023058681398));
		Print("Tan(1)", Close(Math.Tan(1.0), 1.5574077246549023));
		Print("Atan2(1, 1)", Close(Math.Atan2(1.0, 1.0), Math.PI / 4));
		Print("Exp(1)", Close(Math.Exp(1.0), Math.E));
		Print("Log(E)", Close(Math.Log(Math.E), 1.0));
		Print("Pow(2, 0.5)", Close(Math.Pow(2.0, 0.5), Math.Sqrt(2.0)));

		// MathF computes with floats: a float that went through a double sine can differ in its last bit
		Print("MathF.PI", MathF.PI);
		Print("MathF.E", MathF.E);
		Print("MathF.Abs(-1.5f)", MathF.Abs(-1.5f));
		Print("MathF.Sqrt(2f)", MathF.Sqrt(2f));
		Print("MathF.Sqrt(16f)", MathF.Sqrt(16f));
		Print("MathF.Sqrt(-1f)", MathF.Sqrt(-1f));
		Print("MathF.Floor(-1.5f)", MathF.Floor(-1.5f));
		Print("MathF.Floor(1.5f)", MathF.Floor(1.5f));
		Print("MathF.Ceiling(1.2f)", MathF.Ceiling(1.2f));
		Print("MathF.Ceiling(-1.2f)", MathF.Ceiling(-1.2f));
		Print("MathF.Truncate(-1.7f)", MathF.Truncate(-1.7f));
		Print("MathF.Round(2.5f)", MathF.Round(2.5f));
		Print("MathF.Round(3.5f)", MathF.Round(3.5f));
		Print("MathF.Min", MathF.Min(2f, 3f));
		Print("MathF.Max", MathF.Max(2f, 3f));
		Print("MathF.Pow(2f, 10f)", MathF.Pow(2f, 10f));
		Print("MathF.Pow(3f, 0f)", MathF.Pow(3f, 0f));
		Print("MathF.Sin(0f)", MathF.Sin(0f));
		Print("MathF.Cos(0f)", MathF.Cos(0f));
		Print("MathF.Sin(1f)", Close(MathF.Sin(1f), 0.84147096f));
		Print("MathF.Cos(1f)", Close(MathF.Cos(1f), 0.5403023f));
		Print("MathF.Tan(1f)", Close(MathF.Tan(1f), 1.5574077f));
		Print("MathF.Atan2(1f, 1f)", Close(MathF.Atan2(1f, 1f), MathF.PI / 4));
		Print("MathF.Exp(1f)", Close(MathF.Exp(1f), MathF.E));
		Print("MathF.Log(E)", Close(MathF.Log(MathF.E), 1f));
		Print("MathF.Pow(2f, 0.5f)", Close(MathF.Pow(2f, 0.5f), MathF.Sqrt(2f)));

		// what a ray tracer does with them
		float angle = 0.5f;
		float x = MathF.Cos(angle);
		float y = MathF.Sin(angle);
		Print("unit circle", Close(x * x + y * y, 1f));
		Print("color", (int)(Math.Clamp(MathF.Pow(0.5f, 1f / 2.2f), 0f, 1f) * 255f));
	}

	private static int Main()
	{
		Rounding();
		Ranges();
		Functions();
		return 0;
	}
}
