using IL2X;

namespace System
{
	/// <summary>
	/// The functions are those of <c>java.lang.Math</c> where Java has the function of .NET. A result of one
	/// that is not exact (a power, a sine) can differ in its last bit from the one another target computes.
	/// </summary>
	public static class Math
	{
		public const double PI = 3.14159265358979323846;
		public const double E = 2.7182818284590452354;
		public const double Tau = 6.283185307179586476925;

		// ---- absolute values ----

		public static sbyte Abs(sbyte value)
		{
			if (value >= 0) return value;
			if (value == sbyte.MinValue) ThrowNegateMinimum();
			return (sbyte)-value;
		}

		public static short Abs(short value)
		{
			if (value >= 0) return value;
			if (value == short.MinValue) ThrowNegateMinimum();
			return (short)-value;
		}

		public static int Abs(int value)
		{
			if (value >= 0) return value;
			if (value == int.MinValue) ThrowNegateMinimum();
			return -value;
		}

		public static long Abs(long value)
		{
			if (value >= 0) return value;
			if (value == long.MinValue) ThrowNegateMinimum();
			return -value;
		}

		[NativeExtern(NativeTarget.Java, "java/lang/Math.abs")]
		public static extern float Abs(float value);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.abs")]
		public static extern double Abs(double value);

		private static void ThrowNegateMinimum()
		{
			throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
		}

		// ---- the larger and the smaller of two ----

		public static sbyte Max(sbyte val1, sbyte val2) => val1 >= val2 ? val1 : val2;
		public static byte Max(byte val1, byte val2) => val1 >= val2 ? val1 : val2;
		public static short Max(short val1, short val2) => val1 >= val2 ? val1 : val2;
		public static ushort Max(ushort val1, ushort val2) => val1 >= val2 ? val1 : val2;
		public static int Max(int val1, int val2) => val1 >= val2 ? val1 : val2;
		public static uint Max(uint val1, uint val2) => val1 >= val2 ? val1 : val2;
		public static long Max(long val1, long val2) => val1 >= val2 ? val1 : val2;
		public static ulong Max(ulong val1, ulong val2) => val1 >= val2 ? val1 : val2;

		[NativeExtern(NativeTarget.Java, "java/lang/Math.max")]
		public static extern float Max(float val1, float val2);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.max")]
		public static extern double Max(double val1, double val2);

		public static sbyte Min(sbyte val1, sbyte val2) => val1 <= val2 ? val1 : val2;
		public static byte Min(byte val1, byte val2) => val1 <= val2 ? val1 : val2;
		public static short Min(short val1, short val2) => val1 <= val2 ? val1 : val2;
		public static ushort Min(ushort val1, ushort val2) => val1 <= val2 ? val1 : val2;
		public static int Min(int val1, int val2) => val1 <= val2 ? val1 : val2;
		public static uint Min(uint val1, uint val2) => val1 <= val2 ? val1 : val2;
		public static long Min(long val1, long val2) => val1 <= val2 ? val1 : val2;
		public static ulong Min(ulong val1, ulong val2) => val1 <= val2 ? val1 : val2;

		[NativeExtern(NativeTarget.Java, "java/lang/Math.min")]
		public static extern float Min(float val1, float val2);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.min")]
		public static extern double Min(double val1, double val2);

		// ---- functions ----

		[NativeExtern(NativeTarget.Java, "java/lang/Math.sqrt")]
		public static extern double Sqrt(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.cbrt")]
		public static extern double Cbrt(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.floor")]
		public static extern double Floor(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.ceil")]
		public static extern double Ceiling(double a);

		/// <summary>To the nearest whole number, and to the even one of two that are equally near.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/Math.rint")]
		public static extern double Round(double a);

		public static double Truncate(double d) => d < 0 ? Ceiling(d) : Floor(d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.pow")]
		public static extern double Pow(double x, double y);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.exp")]
		public static extern double Exp(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.log")]
		public static extern double Log(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.log10")]
		public static extern double Log10(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.sin")]
		public static extern double Sin(double a);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.cos")]
		public static extern double Cos(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.tan")]
		public static extern double Tan(double a);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.asin")]
		public static extern double Asin(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.acos")]
		public static extern double Acos(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.atan")]
		public static extern double Atan(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.atan2")]
		public static extern double Atan2(double y, double x);

		public static int Sign(int value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
		public static int Sign(long value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
	}
}
