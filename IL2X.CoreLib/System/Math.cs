using IL2X;

namespace System
{
	public static class Math
	{
		public const double PI = 3.14159265358979323846;
		public const double E = 2.7182818284590452354;

		public static int Abs(int value)
		{
			if (value >= 0) return value;
			if (value == int.MinValue) throw new OverflowException();
			return -value;
		}

		public static long Abs(long value)
		{
			if (value >= 0) return value;
			if (value == long.MinValue) throw new OverflowException();
			return -value;
		}

		public static int Min(int val1, int val2) => val1 <= val2 ? val1 : val2;
		public static int Max(int val1, int val2) => val1 >= val2 ? val1 : val2;
		public static long Min(long val1, long val2) => val1 <= val2 ? val1 : val2;
		public static long Max(long val1, long val2) => val1 >= val2 ? val1 : val2;

		// Floating point functions map straight onto the C standard library.

		[NativeExtern(NativeTarget.C, "fabs", Header = "<math.h>")]
		public static extern double Abs(double value);

		[NativeExtern(NativeTarget.C, "sqrt", Header = "<math.h>")]
		public static extern double Sqrt(double d);

		[NativeExtern(NativeTarget.C, "floor", Header = "<math.h>")]
		public static extern double Floor(double d);

		[NativeExtern(NativeTarget.C, "ceil", Header = "<math.h>")]
		public static extern double Ceiling(double a);

		[NativeExtern(NativeTarget.C, "sin", Header = "<math.h>")]
		public static extern double Sin(double a);

		[NativeExtern(NativeTarget.C, "cos", Header = "<math.h>")]
		public static extern double Cos(double d);

		[NativeExtern(NativeTarget.C, "tan", Header = "<math.h>")]
		public static extern double Tan(double a);

		[NativeExtern(NativeTarget.C, "atan2", Header = "<math.h>")]
		public static extern double Atan2(double y, double x);

		[NativeExtern(NativeTarget.C, "pow", Header = "<math.h>")]
		public static extern double Pow(double x, double y);

		[NativeExtern(NativeTarget.C, "exp", Header = "<math.h>")]
		public static extern double Exp(double d);

		[NativeExtern(NativeTarget.C, "log", Header = "<math.h>")]
		public static extern double Log(double d);
	}
}
