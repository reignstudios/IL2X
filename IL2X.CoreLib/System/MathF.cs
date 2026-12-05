using System.Runtime.CompilerServices;
using IL2X;

namespace System
{
	/// <summary>
	/// Single precision math. Like in .NET the functions are the single precision functions of the C library
	/// (sinf, powf, ...), so programs produce the same values as on .NET with the same C library.
	///
	/// Deviation from .NET: C89 does not have these functions. For compilers that are not known to provide them
	/// anyway (see il2x_math.h) the double precision function is used and its result rounded, which is exact for
	/// Abs, Sqrt, Floor and Ceiling and can differ in the last bit for the others.
	/// </summary>
	public static class MathF
	{
		public const float PI = 3.14159265f;
		public const float E = 2.71828183f;

		[NativeExtern(NativeTarget.C, "il2x_f32_abs", Header = "il2x_math.h")]
		public static extern float Abs(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_sqrt", Header = "il2x_math.h")]
		public static extern float Sqrt(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_floor", Header = "il2x_math.h")]
		public static extern float Floor(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_ceil", Header = "il2x_math.h")]
		public static extern float Ceiling(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_sin", Header = "il2x_math.h")]
		public static extern float Sin(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_cos", Header = "il2x_math.h")]
		public static extern float Cos(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_tan", Header = "il2x_math.h")]
		public static extern float Tan(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_atan2", Header = "il2x_math.h")]
		public static extern float Atan2(float y, float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_pow", Header = "il2x_math.h")]
		public static extern float Pow(float x, float y);

		[NativeExtern(NativeTarget.C, "il2x_f32_exp", Header = "il2x_math.h")]
		public static extern float Exp(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_log", Header = "il2x_math.h")]
		public static extern float Log(float x);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Min(float x, float y) => Math.Min(x, y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Max(float x, float y) => Math.Max(x, y);

		/// <summary>Rounds towards zero.</summary>
		public static float Truncate(float x) => x < 0 ? Ceiling(x) : Floor(x);

		/// <summary>Rounds to the nearest integer; values halfway between two integers go to the even one.</summary>
		public static float Round(float x) => (float)Math.Round((double)x);
	}
}
