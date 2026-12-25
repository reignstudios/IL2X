using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// FEAT_FP16 (ARMv8.2, an option): arithmetic on half precision numbers (16 bits: 1 for the sign, 5 for the
	/// exponent, 10 for the fraction) in the vector registers, without a conversion to float in between. .NET has
	/// no class for it. An extension: <see cref="IsSupported"/> is true in a build with --simd-extension fp16 (or
	/// fp16fml, which brings it), and without it the methods throw PlatformNotSupportedException.
	///
	/// A half precision number is its 16 bits in a vector of ushort, as in <see cref="HalfConvert"/>, which has the
	/// conversions to and from float. Every method rounds to the nearest number and to the even one of two (the
	/// mode a thread of IL2X runs in), and a comparison sets all 16 bits of an element where it holds.
	///
	/// Tested on ARM64 (Linux, macOS and Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmFp16)]
	public abstract class Fp16 : ArmBase
	{
		internal Fp16() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>FADD: left + right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vaddq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Add(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FSUB: left - right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vsubq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Subtract(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMUL: left * right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vmulq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Multiply(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FDIV: left / right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vdivq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Divide(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMAX: the larger of the two; NaN where one of them is NaN, and +0 is larger than -0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vmaxq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Max(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMIN: the smaller of the two; NaN where one of them is NaN, and -0 is smaller than +0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vminq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Min(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMAXNM: the larger of the two, and the number where one of them is a quiet NaN.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vmaxnmq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MaxNumber(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMINNM: the smaller of the two, and the number where one of them is a quiet NaN.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vminnmq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MinNumber(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FABD: |left - right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vabdq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifference(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMULX: left * right, but 2 with the sign of the product where one is zero and the other infinite.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vmulxq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyExtended(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FADDP: the sums of the pairs of neighbours of left, then of right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpaddq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddPairwise(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMAXP: the larger of each pair of neighbours of left, then of right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpmaxq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MaxPairwise(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMINP: the smaller of each pair of neighbours of left, then of right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpminq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MinPairwise(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMAXNMP: as MaxPairwise, with the rule of MaxNumber for a NaN.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpmaxnmq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MaxNumberPairwise(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMINNMP: as MinPairwise, with the rule of MinNumber for a NaN.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpminnmq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MinNumberPairwise(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FABS: the number without its sign.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vabsq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Abs(Vector128<ushort> value);

		/// <summary>FNEG: the number with the opposite sign.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vnegq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Negate(Vector128<ushort> value);

		/// <summary>FSQRT: the square root.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vsqrtq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Sqrt(Vector128<ushort> value);

		/// <summary>FRINTN: the nearest whole number, the even one of two.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrndnq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> RoundToNearest(Vector128<ushort> value);

		/// <summary>FRINTA: the nearest whole number, the one further from zero of two.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrndaq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> RoundAwayFromZero(Vector128<ushort> value);

		/// <summary>FRINTM: the next whole number down.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrndmq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> RoundToNegativeInfinity(Vector128<ushort> value);

		/// <summary>FRINTP: the next whole number up.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrndpq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> RoundToPositiveInfinity(Vector128<ushort> value);

		/// <summary>FRINTZ: the next whole number toward zero.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrndq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> RoundToZero(Vector128<ushort> value);

		/// <summary>FMLA: addend + left * right, rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmaq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> FusedMultiplyAdd(Vector128<ushort> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMLS: minuend - left * right, rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmsq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> FusedMultiplySubtract(Vector128<ushort> minuend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FCMEQ: all bits of an element where left == right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vceqq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareEqual(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FCMGT: all bits of an element where left &gt; right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcgtq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareGreaterThan(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FCMGE: all bits of an element where left &gt;= right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcgeq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareGreaterThanOrEqual(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FCMGT with the operands exchanged: all bits of an element where left &lt; right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcltq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareLessThan(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FCMGE with the operands exchanged: all bits of an element where left &lt;= right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcleq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareLessThanOrEqual(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FACGT: all bits of an element where |left| &gt; |right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcagtq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteCompareGreaterThan(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FACGE: all bits of an element where |left| &gt;= |right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcageq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteCompareGreaterThanOrEqual(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FACGT with the operands exchanged: all bits of an element where |left| &lt; |right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcaltq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteCompareLessThan(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FACGE with the operands exchanged: all bits of an element where |left| &lt;= |right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcaleq_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteCompareLessThanOrEqual(Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FCVTZS: each number as a whole number, rounded toward zero; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtq_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToInt16RoundToZero(Vector128<ushort> value);

		/// <summary>FCVTZU: each number as a whole number, rounded toward zero; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtq_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToUInt16RoundToZero(Vector128<ushort> value);

		/// <summary>FCVTNS: each number as a whole number, rounded to the nearest, the even one of two; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtnq_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToInt16RoundToEven(Vector128<ushort> value);

		/// <summary>FCVTNU: each number as a whole number, rounded to the nearest, the even one of two; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtnq_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToUInt16RoundToEven(Vector128<ushort> value);

		/// <summary>FCVTAS: each number as a whole number, rounded to the nearest, the one further from zero of two; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtaq_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToInt16RoundAwayFromZero(Vector128<ushort> value);

		/// <summary>FCVTAU: each number as a whole number, rounded to the nearest, the one further from zero of two; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtaq_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToUInt16RoundAwayFromZero(Vector128<ushort> value);

		/// <summary>FCVTMS: each number as a whole number, rounded down; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtmq_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToInt16RoundToNegativeInfinity(Vector128<ushort> value);

		/// <summary>FCVTMU: each number as a whole number, rounded down; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtmq_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToUInt16RoundToNegativeInfinity(Vector128<ushort> value);

		/// <summary>FCVTPS: each number as a whole number, rounded up; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtpq_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToInt16RoundToPositiveInfinity(Vector128<ushort> value);

		/// <summary>FCVTPU: each number as a whole number, rounded up; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtpq_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToUInt16RoundToPositiveInfinity(Vector128<ushort> value);

		/// <summary>SCVTF: each whole number as a half precision number, rounded to the nearest one and to the even one of two.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtq_f16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToHalf(Vector128<short> value);

		/// <summary>UCVTF: each whole number as a half precision number, rounded to the nearest one and to the even one of two; from 65520 on that is infinity.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtq_f16_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToHalfUnsigned(Vector128<ushort> value);


		/// <summary>FADD: left + right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vadd_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Add(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FSUB: left - right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vsub_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Subtract(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMUL: left * right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vmul_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Multiply(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FDIV: left / right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vdiv_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Divide(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMAX: the larger of the two; NaN where one of them is NaN, and +0 is larger than -0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vmax_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Max(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMIN: the smaller of the two; NaN where one of them is NaN, and -0 is smaller than +0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vmin_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Min(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMAXNM: the larger of the two, and the number where one of them is a quiet NaN.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vmaxnm_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MaxNumber(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMINNM: the smaller of the two, and the number where one of them is a quiet NaN.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vminnm_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MinNumber(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FABD: |left - right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vabd_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AbsoluteDifference(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMULX: left * right, but 2 with the sign of the product where one is zero and the other infinite.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vmulx_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplyExtended(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FADDP: the sums of the pairs of neighbours of left, then of right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpadd_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AddPairwise(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMAXP: the larger of each pair of neighbours of left, then of right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpmax_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MaxPairwise(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMINP: the smaller of each pair of neighbours of left, then of right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpmin_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MinPairwise(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMAXNMP: as MaxPairwise, with the rule of MaxNumber for a NaN.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpmaxnm_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MaxNumberPairwise(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMINNMP: as MinPairwise, with the rule of MinNumber for a NaN.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vpminnm_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MinNumberPairwise(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FABS: the number without its sign.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vabs_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Abs(Vector64<ushort> value);

		/// <summary>FNEG: the number with the opposite sign.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vneg_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Negate(Vector64<ushort> value);

		/// <summary>FSQRT: the square root.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vsqrt_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Sqrt(Vector64<ushort> value);

		/// <summary>FRINTN: the nearest whole number, the even one of two.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrndn_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> RoundToNearest(Vector64<ushort> value);

		/// <summary>FRINTA: the nearest whole number, the one further from zero of two.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrnda_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> RoundAwayFromZero(Vector64<ushort> value);

		/// <summary>FRINTM: the next whole number down.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrndm_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> RoundToNegativeInfinity(Vector64<ushort> value);

		/// <summary>FRINTP: the next whole number up.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrndp_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> RoundToPositiveInfinity(Vector64<ushort> value);

		/// <summary>FRINTZ: the next whole number toward zero.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vrnd_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> RoundToZero(Vector64<ushort> value);

		/// <summary>FMLA: addend + left * right, rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfma_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> FusedMultiplyAdd(Vector64<ushort> addend, Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMLS: minuend - left * right, rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfms_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> FusedMultiplySubtract(Vector64<ushort> minuend, Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FCMEQ: all bits of an element where left == right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vceq_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareEqual(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FCMGT: all bits of an element where left &gt; right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcgt_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareGreaterThan(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FCMGE: all bits of an element where left &gt;= right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcge_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareGreaterThanOrEqual(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FCMGT with the operands exchanged: all bits of an element where left &lt; right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vclt_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareLessThan(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FCMGE with the operands exchanged: all bits of an element where left &lt;= right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcle_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareLessThanOrEqual(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FACGT: all bits of an element where |left| &gt; |right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcagt_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AbsoluteCompareGreaterThan(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FACGE: all bits of an element where |left| &gt;= |right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcage_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AbsoluteCompareGreaterThanOrEqual(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FACGT with the operands exchanged: all bits of an element where |left| &lt; |right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcalt_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AbsoluteCompareLessThan(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FACGE with the operands exchanged: all bits of an element where |left| &lt;= |right|.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcale_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AbsoluteCompareLessThanOrEqual(Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FCVTZS: each number as a whole number, rounded toward zero; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ConvertToInt16RoundToZero(Vector64<ushort> value);

		/// <summary>FCVTZU: each number as a whole number, rounded toward zero; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ConvertToUInt16RoundToZero(Vector64<ushort> value);

		/// <summary>FCVTNS: each number as a whole number, rounded to the nearest, the even one of two; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtn_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ConvertToInt16RoundToEven(Vector64<ushort> value);

		/// <summary>FCVTNU: each number as a whole number, rounded to the nearest, the even one of two; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtn_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ConvertToUInt16RoundToEven(Vector64<ushort> value);

		/// <summary>FCVTAS: each number as a whole number, rounded to the nearest, the one further from zero of two; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvta_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ConvertToInt16RoundAwayFromZero(Vector64<ushort> value);

		/// <summary>FCVTAU: each number as a whole number, rounded to the nearest, the one further from zero of two; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvta_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ConvertToUInt16RoundAwayFromZero(Vector64<ushort> value);

		/// <summary>FCVTMS: each number as a whole number, rounded down; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtm_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ConvertToInt16RoundToNegativeInfinity(Vector64<ushort> value);

		/// <summary>FCVTMU: each number as a whole number, rounded down; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtm_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ConvertToUInt16RoundToNegativeInfinity(Vector64<ushort> value);

		/// <summary>FCVTPS: each number as a whole number, rounded up; a number outside the range from -32768 to 32767 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtp_s16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ConvertToInt16RoundToPositiveInfinity(Vector64<ushort> value);

		/// <summary>FCVTPU: each number as a whole number, rounded up; a number outside the range from 0 to 65535 becomes its nearest limit, and a NaN 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtp_u16_f16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ConvertToUInt16RoundToPositiveInfinity(Vector64<ushort> value);

		/// <summary>SCVTF: each whole number as a half precision number, rounded to the nearest one and to the even one of two.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_f16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ConvertToHalf(Vector64<short> value);

		/// <summary>UCVTF: each whole number as a half precision number, rounded to the nearest one and to the even one of two; from 65520 on that is infinity.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_f16_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ConvertToHalfUnsigned(Vector64<ushort> value);

		/// <summary>The class for 64 bit processes: this extension is for ARM64 only, so it says what the outer class says.</summary>
		[InstructionSet(InstructionSet.ArmFp16, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
