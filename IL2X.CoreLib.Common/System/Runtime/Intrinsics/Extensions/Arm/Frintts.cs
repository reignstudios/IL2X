using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The rounding instructions of ARMv8.5 (FRINT32X, FRINT32Z, FRINT64X, FRINT64Z): a floating point number is
	/// rounded to a whole number that fits a signed integer of 32 or 64 bits, and stays a floating point
	/// number. .NET has no class for them. A number that does not fit, an infinity and a NaN give the lowest
	/// number of the integer type (-2147483648 or -9223372036854775808), which is what a conversion to that
	/// type gives on x64. An extension: <see cref="IsSupported"/> is true in a build with --simd-extension
	/// frintts, which is a build for ARMv8.5, and without it the methods throw.
	///
	/// The methods without TowardZero round as the processor is set to, which in a program of IL2X is to the
	/// nearest whole number, and to the even one of two that are as near.
	///
	/// Tested on ARM64 (Linux and macOS): each method against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmFrintts)]
	public abstract class Frintts : AdvSimd
	{
		internal Frintts() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>FRINT32X on each element.</summary>
		[NativeExtern(NativeTarget.C, "vrnd32xq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundToInt32(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vrnd32xq_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> RoundToInt32(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "vrnd32x_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToInt32(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rint32xf", Header = "il2x_simd.h")]
		public static extern float RoundToInt32(float value);

		[NativeExtern(NativeTarget.C, "il2x_rint32x", Header = "il2x_simd.h")]
		public static extern double RoundToInt32(double value);

		/// <summary>FRINT32Z on each element.</summary>
		[NativeExtern(NativeTarget.C, "vrnd32zq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundToInt32TowardZero(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vrnd32zq_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> RoundToInt32TowardZero(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "vrnd32z_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToInt32TowardZero(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rint32zf", Header = "il2x_simd.h")]
		public static extern float RoundToInt32TowardZero(float value);

		[NativeExtern(NativeTarget.C, "il2x_rint32z", Header = "il2x_simd.h")]
		public static extern double RoundToInt32TowardZero(double value);

		/// <summary>FRINT64X on each element.</summary>
		[NativeExtern(NativeTarget.C, "vrnd64xq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundToInt64(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vrnd64xq_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> RoundToInt64(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "vrnd64x_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToInt64(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rint64xf", Header = "il2x_simd.h")]
		public static extern float RoundToInt64(float value);

		[NativeExtern(NativeTarget.C, "il2x_rint64x", Header = "il2x_simd.h")]
		public static extern double RoundToInt64(double value);

		/// <summary>FRINT64Z on each element.</summary>
		[NativeExtern(NativeTarget.C, "vrnd64zq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundToInt64TowardZero(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vrnd64zq_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> RoundToInt64TowardZero(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "vrnd64z_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToInt64TowardZero(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rint64zf", Header = "il2x_simd.h")]
		public static extern float RoundToInt64TowardZero(float value);

		[NativeExtern(NativeTarget.C, "il2x_rint64z", Header = "il2x_simd.h")]
		public static extern double RoundToInt64TowardZero(double value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmFrintts, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
