using System;

#pragma warning disable CS1718 // comparing a value with itself is how NaN behaviour is tested

// Integer and floating point arithmetic, shifts, comparisons and numeric conversions.
internal static class Program
{
	private static int s_seed = 12345;

	// values the C# compiler cannot fold into constants
	private static int Next()
	{
		s_seed = s_seed * 1103515245 + 12345;
		return s_seed;
	}

	private static void Print(string label, long value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, ulong value)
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

	private static void Int32Tests(int a, int b)
	{
		Print("a", a);
		Print("b", b);
		Print("a + b", a + b);
		Print("a - b", a - b);
		Print("a * b", a * b);
		Print("a / 7", a / 7);
		Print("a % 7", a % 7);
		Print("b / -3", b / -3);
		Print("b % -3", b % -3);
		Print("-a", -a);
		Print("~a", ~a);
		Print("a & b", a & b);
		Print("a | b", a | b);
		Print("a ^ b", a ^ b);
		Print("a << 3", a << 3);
		Print("a >> 3", a >> 3);
		Print("b >> 3", b >> 3);
		Print("a >>> 3", a >>> 3);
		Print("b >>> 3", b >>> 3);

		// shift counts are masked to the width of the type
		int count = (a & 3) + 33;
		Print("a << count", a << count);
		Print("a >> count", a >> count);

		Print("a < b", a < b);
		Print("a <= b", a <= b);
		Print("a > b", a > b);
		Print("a >= b", a >= b);
		Print("a == b", a == b);
		Print("a != b", a != b);

		// overflow wraps around
		int max = int.MaxValue - (a & 1);
		Print("max + 2", max + 2);
		int min = int.MinValue + (a & 1);
		Print("min - 2", min - 2);
		Print("max * 2", max * 2);
	}

	private static void UInt32Tests(uint a, uint b)
	{
		Print("ua", a);
		Print("ub", b);
		Print("ua + ub", a + b);
		Print("ua - ub", a - b);
		Print("ua * ub", a * b);
		Print("ua / 7", a / 7);
		Print("ua % 7", a % 7);
		Print("ua / ub", a / (b | 1));
		Print("ua >> 5", a >> 5);
		Print("ua << 5", a << 5);
		Print("ua < ub", a < b);
		Print("ua >= ub", a >= b);
		Print("(int)ua < (int)ub", (int)a < (int)b);
	}

	private static void Int64Tests(long a, long b)
	{
		Print("la", a);
		Print("lb", b);
		Print("la + lb", a + b);
		Print("la - lb", a - b);
		Print("la * lb", a * b);
		Print("la / 1000", a / 1000);
		Print("la % 1000", a % 1000);
		Print("la / lb", a / (b | 1));
		Print("la >> 7", a >> 7);
		Print("la >>> 7", a >>> 7);
		Print("la << 7", a << 7);
		Print("la & lb", a & b);
		Print("la ^ lb", a ^ b);
		Print("la < lb", a < b);
		Print("-la", -a);

		ulong ua = (ulong)a;
		ulong ub = (ulong)b;
		Print("ula / 1000", ua / 1000);
		Print("ula % 1000", ua % 1000);
		Print("ula > ulb", ua > ub);
		Print("ula * ulb", ua * ub);
		Print("ulong max", ulong.MaxValue - (ua & 1));
		Print("long min", long.MinValue + (a & 1));
	}

	private static void ConversionTests(int a, long l)
	{
		Print("(byte)a", (byte)a);
		Print("(sbyte)a", (sbyte)a);
		Print("(short)a", (short)a);
		Print("(ushort)a", (ushort)a);
		Print("(char)a", (char)a);
		Print("(long)a", (long)a);
		Print("(long)(uint)a", (long)(uint)a);
		Print("(ulong)a", (ulong)a);
		Print("(int)l", (int)l);
		Print("(uint)l", (uint)l);
		Print("(short)l", (short)l);
		Print("(byte)l", (byte)l);

		// small types are extended when they are loaded
		byte small = (byte)(a | 0x80);
		sbyte signed = (sbyte)small;
		Print("small", small);
		Print("signed", signed);
		small += 200;
		Print("small += 200", small);
		short narrow = (short)(a | 0x8000);
		Print("narrow", narrow);
		Print("narrow * 2", narrow * 2);
		Print("(ushort)narrow", (ushort)narrow);

		char letter = (char)('a' + (a & 7));
		Print("letter", letter);
		Print("letter + 1", (char)(letter + 1));

		nint native = a;
		nuint unsignedNative = (nuint)(uint)a;
		Print("native", native);
		Print("native * 2", native * 2);
		Print("unsignedNative / 3", unsignedNative / 3);
	}

	private static void FloatTests(int a, int b)
	{
		double d = a / 1024.0;
		double e = b / 4096.0;
		Print("(long)d", (long)d);
		Print("(long)e", (long)e);
		Print("(long)(d + e)", (long)(d + e));
		Print("(long)(d - e)", (long)(d - e));
		Print("(long)(d * e)", (long)(d * e));
		Print("(long)(d / e * 1000)", (long)(d / e * 1000));
		Print("(long)(d % 97)", (long)(d % 97));
		Print("(long)-d", (long)-d);
		Print("d < e", d < e);
		Print("d >= e", d >= e);
		Print("d == d", d == d);

		float f = (float)d;
		float g = f * 0.5f + 1.25f;
		Print("(int)f", (int)f);
		Print("(int)g", (int)g);
		Print("(int)(f / 3)", (int)(f / 3));
		Print("f < g", f < g);

		Print("(int)3.99", (int)(3.99 + (a & 0)));
		Print("(int)-3.99", (int)(-3.99 - (a & 0)));
		Print("(long)1e15", (long)(1e15 + (a & 0)));
		Print("(uint)3e9", (uint)(3e9 + (a & 0)));
		Print("(double)int", (long)((double)a * 2.5));
		Print("(double)uint", (long)((double)(uint)a * 2.5));
		Print("(double)long", (long)((double)((long)a << 20) / 3));
		Print("(float)int", (long)((float)(a >> 12) * 1.5f));

		Print("sqrt", (long)(Math.Sqrt(2.0 + (a & 0)) * 1000000));
		Print("floor", (long)Math.Floor(-2.5 + (a & 0)));
		Print("ceiling", (long)Math.Ceiling(-2.5 + (a & 0)));
		Print("pow", (long)Math.Pow(2.0 + (a & 0), 20.0));
		Print("abs", (long)Math.Abs(-7.25 + (a & 0)));

		double zero = a & 0;
		double nan = zero / zero;
		double infinity = 1.0 / zero;
		Print("nan == nan", nan == nan);
		Print("nan != nan", nan != nan);
		Print("nan < 1", nan < 1.0);
		Print("nan > 1", nan > 1.0);
		Print("!(nan < 1)", !(nan < 1.0));
		Print("!(nan >= 1)", !(nan >= 1.0));
		Print("IsNaN", double.IsNaN(nan));
		Print("infinity > max", infinity > double.MaxValue);
		Print("-infinity < min", -infinity < double.MinValue);
		Print("const nan", double.IsNaN(double.NaN));
		Print("const infinity", double.PositiveInfinity == infinity);
	}

	private static int Main()
	{
		int a = Next();
		int b = Next();
		if (b > 0) b = -b;

		Int32Tests(a, b);
		UInt32Tests((uint)a, (uint)b);
		Int64Tests((long)a * b, ((long)b << 20) + a);
		ConversionTests(a, ((long)a << 24) ^ b);
		FloatTests(a, b);

		Print("Math.Abs", Math.Abs(b));
		Print("Math.Min", Math.Min(a, b));
		Print("Math.Max", Math.Max((long)a, b));
		return (a & 0x3F) + 1;
	}
}
