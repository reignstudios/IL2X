using System.Runtime.CompilerServices;
using IL2X;

namespace System
{
	/// <summary>
	/// Single precision math.
	///
	/// Deviation from .NET: C89 only has the double precision math functions (sqrtf and friends came with C99),
	/// so every function computes in double precision and rounds the result to float. That is exact for Abs,
	/// Sqrt, Floor and Ceiling. The transcendental functions can differ from .NET in the last bit, as they
	/// already do between the platforms .NET runs on.
	/// </summary>
	public static class MathF
	{
		public const float PI = 3.14159265f;
		public const float E = 2.71828183f;

		[NativeExtern(NativeTarget.C, "fabs", Header = "<math.h>")]
		public static extern float Abs(float x);

		[NativeExtern(NativeTarget.C, "sqrt", Header = "<math.h>")]
		public static extern float Sqrt(float x);

		[NativeExtern(NativeTarget.C, "floor", Header = "<math.h>")]
		public static extern float Floor(float x);

		[NativeExtern(NativeTarget.C, "ceil", Header = "<math.h>")]
		public static extern float Ceiling(float x);

		[NativeExtern(NativeTarget.C, "sin", Header = "<math.h>")]
		public static extern float Sin(float x);

		[NativeExtern(NativeTarget.C, "cos", Header = "<math.h>")]
		public static extern float Cos(float x);

		[NativeExtern(NativeTarget.C, "tan", Header = "<math.h>")]
		public static extern float Tan(float x);

		[NativeExtern(NativeTarget.C, "atan2", Header = "<math.h>")]
		public static extern float Atan2(float y, float x);

		[NativeExtern(NativeTarget.C, "pow", Header = "<math.h>")]
		public static extern float Pow(float x, float y);

		[NativeExtern(NativeTarget.C, "exp", Header = "<math.h>")]
		public static extern float Exp(float x);

		[NativeExtern(NativeTarget.C, "log", Header = "<math.h>")]
		public static extern float Log(float x);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Min(float x, float y) => Math.Min(x, y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Max(float x, float y) => Math.Max(x, y);
	}
}
