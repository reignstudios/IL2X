using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The Scalable Vector Extension (SVE). An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension sve, and without it the methods throw.
	///
	/// The vectors are Vector&lt;T&gt;, which has 128 bits: a program is built for SVE registers of that width and
	/// asks the system for it when it starts, on a CPU with wider registers too. A mask is a vector as well, as
	/// in .NET: an element with any bit set is true (for float and double too, so -0.0 and NaN are true), and a
	/// method that returns a mask sets all bits of its true elements. An instruction that has no mask in .NET
	/// runs on all elements; ConditionalSelect is how a mask is applied to its result.
	///
	/// Each method is a function of il2x_simd.h, which takes the vectors as vectors of NEON.
	///
	/// Deviation from .NET: this is a part of the class. Here are the masks, the element counts, the loads and
	/// stores of one vector, arithmetic, bits and shifts, comparisons, the reductions and Compact. Missing are
	/// the gathers and scatters, the loads that widen, fault first or do not fault, the stores that narrow, the
	/// forms on tuples of vectors, the conversions, the saturating counts, the break masks and everything else
	/// (SPEC.md), and the class Sve2.
	///
	/// Tested on Linux ARM64 (Cortex-A720, registers of 128 bits) against what .NET prints there.
	/// </summary>
	[InstructionSet(InstructionSet.ArmSve)]
	public abstract unsafe partial class Sve : AdvSimd
	{
		internal Sve() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		// ---- Arithmetic ----
		/// <summary>The absolute value of each element.</summary>
		public static Vector<sbyte> Abs(Vector<sbyte> value) => Abs128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abs_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Abs128(Vector128<sbyte> value);

		public static Vector<short> Abs(Vector<short> value) => Abs128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abs_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Abs128(Vector128<short> value);

		public static Vector<int> Abs(Vector<int> value) => Abs128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abs_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Abs128(Vector128<int> value);

		public static Vector<long> Abs(Vector<long> value) => Abs128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abs_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Abs128(Vector128<long> value);

		public static Vector<float> Abs(Vector<float> value) => Abs128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abs_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Abs128(Vector128<float> value);

		public static Vector<double> Abs(Vector<double> value) => Abs128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abs_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Abs128(Vector128<double> value);

		/// <summary>The absolute value of the difference of each pair of elements.</summary>
		public static Vector<sbyte> AbsoluteDifference(Vector<sbyte> left, Vector<sbyte> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AbsoluteDifference128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> AbsoluteDifference(Vector<byte> left, Vector<byte> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AbsoluteDifference128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> AbsoluteDifference(Vector<short> left, Vector<short> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AbsoluteDifference128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> AbsoluteDifference(Vector<ushort> left, Vector<ushort> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AbsoluteDifference128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> AbsoluteDifference(Vector<int> left, Vector<int> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AbsoluteDifference128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> AbsoluteDifference(Vector<uint> left, Vector<uint> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AbsoluteDifference128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> AbsoluteDifference(Vector<long> left, Vector<long> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AbsoluteDifference128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> AbsoluteDifference(Vector<ulong> left, Vector<ulong> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AbsoluteDifference128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> AbsoluteDifference(Vector<float> left, Vector<float> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> AbsoluteDifference128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> AbsoluteDifference(Vector<double> left, Vector<double> right) => AbsoluteDifference128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_abd_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> AbsoluteDifference128(Vector128<double> left, Vector128<double> right);

		public static Vector<sbyte> Add(Vector<sbyte> left, Vector<sbyte> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Add128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> Add(Vector<byte> left, Vector<byte> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Add128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> Add(Vector<short> left, Vector<short> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Add128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> Add(Vector<ushort> left, Vector<ushort> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Add128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> Add(Vector<int> left, Vector<int> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Add128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> Add(Vector<uint> left, Vector<uint> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Add128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> Add(Vector<long> left, Vector<long> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Add128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> Add(Vector<ulong> left, Vector<ulong> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Add128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> Add(Vector<float> left, Vector<float> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Add128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> Add(Vector<double> left, Vector<double> right) => Add128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_add_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Add128(Vector128<double> left, Vector128<double> right);

		/// <summary>The sum of each pair of elements, held at the largest and the smallest number of the type.</summary>
		public static Vector<sbyte> AddSaturate(Vector<sbyte> left, Vector<sbyte> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qadd_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddSaturate128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> AddSaturate(Vector<byte> left, Vector<byte> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qadd_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AddSaturate128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> AddSaturate(Vector<short> left, Vector<short> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qadd_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddSaturate128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> AddSaturate(Vector<ushort> left, Vector<ushort> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qadd_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddSaturate128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> AddSaturate(Vector<int> left, Vector<int> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qadd_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddSaturate128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> AddSaturate(Vector<uint> left, Vector<uint> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qadd_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddSaturate128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> AddSaturate(Vector<long> left, Vector<long> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qadd_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddSaturate128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> AddSaturate(Vector<ulong> left, Vector<ulong> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qadd_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddSaturate128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> Divide(Vector<float> left, Vector<float> right) => Divide128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_div_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Divide128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> Divide(Vector<double> left, Vector<double> right) => Divide128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_div_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Divide128(Vector128<double> left, Vector128<double> right);

		/// <summary><paramref name="addend"/> + <paramref name="left"/> * <paramref name="right"/>, rounded once.</summary>
		public static Vector<float> FusedMultiplyAdd(Vector<float> addend, Vector<float> left, Vector<float> right) => FusedMultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> FusedMultiplyAdd128(Vector128<float> addend, Vector128<float> left, Vector128<float> right);

		public static Vector<double> FusedMultiplyAdd(Vector<double> addend, Vector<double> left, Vector<double> right) => FusedMultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> FusedMultiplyAdd128(Vector128<double> addend, Vector128<double> left, Vector128<double> right);

		/// <summary><paramref name="minuend"/> - <paramref name="left"/> * <paramref name="right"/>, rounded once.</summary>
		public static Vector<float> FusedMultiplySubtract(Vector<float> minuend, Vector<float> left, Vector<float> right) => FusedMultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> FusedMultiplySubtract128(Vector128<float> minuend, Vector128<float> left, Vector128<float> right);

		public static Vector<double> FusedMultiplySubtract(Vector<double> minuend, Vector<double> left, Vector<double> right) => FusedMultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> FusedMultiplySubtract128(Vector128<double> minuend, Vector128<double> left, Vector128<double> right);

		/// <summary>The larger element of each pair; NaN when one of the two is NaN.</summary>
		public static Vector<sbyte> Max(Vector<sbyte> left, Vector<sbyte> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Max128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> Max(Vector<byte> left, Vector<byte> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Max128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> Max(Vector<short> left, Vector<short> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Max128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> Max(Vector<ushort> left, Vector<ushort> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Max128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> Max(Vector<int> left, Vector<int> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Max128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> Max(Vector<uint> left, Vector<uint> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Max128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> Max(Vector<long> left, Vector<long> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Max128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> Max(Vector<ulong> left, Vector<ulong> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Max128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> Max(Vector<float> left, Vector<float> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Max128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> Max(Vector<double> left, Vector<double> right) => Max128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_max_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Max128(Vector128<double> left, Vector128<double> right);

		/// <summary>The larger element of each pair; the number when one of the two is NaN.</summary>
		public static Vector<float> MaxNumber(Vector<float> left, Vector<float> right) => MaxNumber128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxnm_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MaxNumber128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> MaxNumber(Vector<double> left, Vector<double> right) => MaxNumber128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxnm_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MaxNumber128(Vector128<double> left, Vector128<double> right);

		/// <summary>The smaller element of each pair; NaN when one of the two is NaN.</summary>
		public static Vector<sbyte> Min(Vector<sbyte> left, Vector<sbyte> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Min128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> Min(Vector<byte> left, Vector<byte> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Min128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> Min(Vector<short> left, Vector<short> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Min128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> Min(Vector<ushort> left, Vector<ushort> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Min128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> Min(Vector<int> left, Vector<int> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Min128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> Min(Vector<uint> left, Vector<uint> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Min128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> Min(Vector<long> left, Vector<long> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Min128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> Min(Vector<ulong> left, Vector<ulong> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Min128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> Min(Vector<float> left, Vector<float> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Min128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> Min(Vector<double> left, Vector<double> right) => Min128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_min_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Min128(Vector128<double> left, Vector128<double> right);

		/// <summary>The smaller element of each pair; the number when one of the two is NaN.</summary>
		public static Vector<float> MinNumber(Vector<float> left, Vector<float> right) => MinNumber128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minnm_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MinNumber128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> MinNumber(Vector<double> left, Vector<double> right) => MinNumber128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minnm_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MinNumber128(Vector128<double> left, Vector128<double> right);

		public static Vector<sbyte> Multiply(Vector<sbyte> left, Vector<sbyte> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Multiply128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> Multiply(Vector<byte> left, Vector<byte> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Multiply128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> Multiply(Vector<short> left, Vector<short> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Multiply128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> Multiply(Vector<ushort> left, Vector<ushort> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Multiply128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> Multiply(Vector<int> left, Vector<int> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Multiply128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> Multiply(Vector<uint> left, Vector<uint> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Multiply128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> Multiply(Vector<long> left, Vector<long> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Multiply128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> Multiply(Vector<ulong> left, Vector<ulong> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Multiply128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> Multiply(Vector<float> left, Vector<float> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Multiply128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> Multiply(Vector<double> left, Vector<double> right) => Multiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mul_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Multiply128(Vector128<double> left, Vector128<double> right);

		/// <summary><paramref name="addend"/> + <paramref name="left"/> * <paramref name="right"/>.</summary>
		public static Vector<sbyte> MultiplyAdd(Vector<sbyte> addend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MultiplyAdd128(Vector128<sbyte> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> MultiplyAdd(Vector<byte> addend, Vector<byte> left, Vector<byte> right) => MultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> MultiplyAdd128(Vector128<byte> addend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> MultiplyAdd(Vector<short> addend, Vector<short> left, Vector<short> right) => MultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyAdd128(Vector128<short> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> MultiplyAdd(Vector<ushort> addend, Vector<ushort> left, Vector<ushort> right) => MultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyAdd128(Vector128<ushort> addend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> MultiplyAdd(Vector<int> addend, Vector<int> left, Vector<int> right) => MultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyAdd128(Vector128<int> addend, Vector128<int> left, Vector128<int> right);

		public static Vector<uint> MultiplyAdd(Vector<uint> addend, Vector<uint> left, Vector<uint> right) => MultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyAdd128(Vector128<uint> addend, Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> MultiplyAdd(Vector<long> addend, Vector<long> left, Vector<long> right) => MultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyAdd128(Vector128<long> addend, Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> MultiplyAdd(Vector<ulong> addend, Vector<ulong> left, Vector<ulong> right) => MultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mla_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyAdd128(Vector128<ulong> addend, Vector128<ulong> left, Vector128<ulong> right);

		/// <summary><paramref name="minuend"/> - <paramref name="left"/> * <paramref name="right"/>.</summary>
		public static Vector<sbyte> MultiplySubtract(Vector<sbyte> minuend, Vector<sbyte> left, Vector<sbyte> right) => MultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MultiplySubtract128(Vector128<sbyte> minuend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> MultiplySubtract(Vector<byte> minuend, Vector<byte> left, Vector<byte> right) => MultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> MultiplySubtract128(Vector128<byte> minuend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> MultiplySubtract(Vector<short> minuend, Vector<short> left, Vector<short> right) => MultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplySubtract128(Vector128<short> minuend, Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> MultiplySubtract(Vector<ushort> minuend, Vector<ushort> left, Vector<ushort> right) => MultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplySubtract128(Vector128<ushort> minuend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> MultiplySubtract(Vector<int> minuend, Vector<int> left, Vector<int> right) => MultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplySubtract128(Vector128<int> minuend, Vector128<int> left, Vector128<int> right);

		public static Vector<uint> MultiplySubtract(Vector<uint> minuend, Vector<uint> left, Vector<uint> right) => MultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplySubtract128(Vector128<uint> minuend, Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> MultiplySubtract(Vector<long> minuend, Vector<long> left, Vector<long> right) => MultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplySubtract128(Vector128<long> minuend, Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> MultiplySubtract(Vector<ulong> minuend, Vector<ulong> left, Vector<ulong> right) => MultiplySubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_mls_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplySubtract128(Vector128<ulong> minuend, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<sbyte> Negate(Vector<sbyte> value) => Negate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_neg_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Negate128(Vector128<sbyte> value);

		public static Vector<short> Negate(Vector<short> value) => Negate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_neg_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Negate128(Vector128<short> value);

		public static Vector<int> Negate(Vector<int> value) => Negate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_neg_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Negate128(Vector128<int> value);

		public static Vector<long> Negate(Vector<long> value) => Negate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_neg_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Negate128(Vector128<long> value);

		public static Vector<float> Negate(Vector<float> value) => Negate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_neg_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Negate128(Vector128<float> value);

		public static Vector<double> Negate(Vector<double> value) => Negate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_neg_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Negate128(Vector128<double> value);

		public static Vector<float> Sqrt(Vector<float> value) => Sqrt128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sqrt_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Sqrt128(Vector128<float> value);

		public static Vector<double> Sqrt(Vector<double> value) => Sqrt128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sqrt_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Sqrt128(Vector128<double> value);

		public static Vector<sbyte> Subtract(Vector<sbyte> left, Vector<sbyte> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Subtract128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> Subtract(Vector<byte> left, Vector<byte> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Subtract128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> Subtract(Vector<short> left, Vector<short> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Subtract128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> Subtract(Vector<ushort> left, Vector<ushort> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Subtract128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> Subtract(Vector<int> left, Vector<int> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Subtract128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> Subtract(Vector<uint> left, Vector<uint> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Subtract128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> Subtract(Vector<long> left, Vector<long> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Subtract128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> Subtract(Vector<ulong> left, Vector<ulong> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Subtract128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> Subtract(Vector<float> left, Vector<float> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Subtract128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> Subtract(Vector<double> left, Vector<double> right) => Subtract128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sub_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Subtract128(Vector128<double> left, Vector128<double> right);

		/// <summary>The difference of each pair of elements, held at the largest and the smallest number of the type.</summary>
		public static Vector<sbyte> SubtractSaturate(Vector<sbyte> left, Vector<sbyte> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qsub_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> SubtractSaturate128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> SubtractSaturate(Vector<byte> left, Vector<byte> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qsub_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SubtractSaturate128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> SubtractSaturate(Vector<short> left, Vector<short> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qsub_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractSaturate128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> SubtractSaturate(Vector<ushort> left, Vector<ushort> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qsub_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractSaturate128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> SubtractSaturate(Vector<int> left, Vector<int> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qsub_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractSaturate128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> SubtractSaturate(Vector<uint> left, Vector<uint> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qsub_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractSaturate128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> SubtractSaturate(Vector<long> left, Vector<long> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qsub_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SubtractSaturate128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> SubtractSaturate(Vector<ulong> left, Vector<ulong> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_qsub_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SubtractSaturate128(Vector128<ulong> left, Vector128<ulong> right);

		// ---- Bits and shifts ----
		public static Vector<sbyte> And(Vector<sbyte> left, Vector<sbyte> right) => And128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_and_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> And128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> And(Vector<byte> left, Vector<byte> right) => And128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_and_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> And128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> And(Vector<short> left, Vector<short> right) => And128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_and_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> And128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> And(Vector<ushort> left, Vector<ushort> right) => And128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_and_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> And128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> And(Vector<int> left, Vector<int> right) => And128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_and_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> And128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> And(Vector<uint> left, Vector<uint> right) => And128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_and_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> And128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> And(Vector<long> left, Vector<long> right) => And128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_and_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> And128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> And(Vector<ulong> left, Vector<ulong> right) => And128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_and_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> And128(Vector128<ulong> left, Vector128<ulong> right);

		/// <summary><paramref name="left"/> without the bits that are set in <paramref name="right"/>.</summary>
		public static Vector<sbyte> BitwiseClear(Vector<sbyte> left, Vector<sbyte> right) => BitwiseClear128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_bic_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> BitwiseClear128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> BitwiseClear(Vector<byte> left, Vector<byte> right) => BitwiseClear128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_bic_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> BitwiseClear128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> BitwiseClear(Vector<short> left, Vector<short> right) => BitwiseClear128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_bic_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> BitwiseClear128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> BitwiseClear(Vector<ushort> left, Vector<ushort> right) => BitwiseClear128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_bic_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> BitwiseClear128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> BitwiseClear(Vector<int> left, Vector<int> right) => BitwiseClear128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_bic_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> BitwiseClear128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> BitwiseClear(Vector<uint> left, Vector<uint> right) => BitwiseClear128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_bic_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> BitwiseClear128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> BitwiseClear(Vector<long> left, Vector<long> right) => BitwiseClear128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_bic_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> BitwiseClear128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> BitwiseClear(Vector<ulong> left, Vector<ulong> right) => BitwiseClear128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_bic_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BitwiseClear128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<sbyte> Not(Vector<sbyte> value) => Not128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_not_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Not128(Vector128<sbyte> value);

		public static Vector<byte> Not(Vector<byte> value) => Not128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_not_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Not128(Vector128<byte> value);

		public static Vector<short> Not(Vector<short> value) => Not128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_not_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Not128(Vector128<short> value);

		public static Vector<ushort> Not(Vector<ushort> value) => Not128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_not_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Not128(Vector128<ushort> value);

		public static Vector<int> Not(Vector<int> value) => Not128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_not_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Not128(Vector128<int> value);

		public static Vector<uint> Not(Vector<uint> value) => Not128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_not_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Not128(Vector128<uint> value);

		public static Vector<long> Not(Vector<long> value) => Not128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_not_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Not128(Vector128<long> value);

		public static Vector<ulong> Not(Vector<ulong> value) => Not128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_not_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Not128(Vector128<ulong> value);

		public static Vector<sbyte> Or(Vector<sbyte> left, Vector<sbyte> right) => Or128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orr_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Or128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> Or(Vector<byte> left, Vector<byte> right) => Or128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orr_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Or128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> Or(Vector<short> left, Vector<short> right) => Or128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orr_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Or128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> Or(Vector<ushort> left, Vector<ushort> right) => Or128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orr_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Or128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> Or(Vector<int> left, Vector<int> right) => Or128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orr_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Or128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> Or(Vector<uint> left, Vector<uint> right) => Or128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orr_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Or128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> Or(Vector<long> left, Vector<long> right) => Or128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orr_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Or128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> Or(Vector<ulong> left, Vector<ulong> right) => Or128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orr_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Or128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<sbyte> Xor(Vector<sbyte> left, Vector<sbyte> right) => Xor128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eor_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Xor128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> Xor(Vector<byte> left, Vector<byte> right) => Xor128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eor_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Xor128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> Xor(Vector<short> left, Vector<short> right) => Xor128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eor_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Xor128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> Xor(Vector<ushort> left, Vector<ushort> right) => Xor128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eor_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Xor128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> Xor(Vector<int> left, Vector<int> right) => Xor128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eor_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Xor128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> Xor(Vector<uint> left, Vector<uint> right) => Xor128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eor_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Xor128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> Xor(Vector<long> left, Vector<long> right) => Xor128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eor_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Xor128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> Xor(Vector<ulong> left, Vector<ulong> right) => Xor128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eor_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Xor128(Vector128<ulong> left, Vector128<ulong> right);

		/// <summary>Each element shifted left by the count in <paramref name="right"/>: the one of its own element, or, where the counts have 64 bits, the one of the 64 bits it lies in.</summary>
		public static Vector<sbyte> ShiftLeftLogical(Vector<sbyte> left, Vector<byte> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftLeftLogical128(Vector128<sbyte> left, Vector128<byte> right);

		public static Vector<byte> ShiftLeftLogical(Vector<byte> left, Vector<byte> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftLeftLogical128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> ShiftLeftLogical(Vector<short> left, Vector<ushort> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftLeftLogical128(Vector128<short> left, Vector128<ushort> right);

		public static Vector<ushort> ShiftLeftLogical(Vector<ushort> left, Vector<ushort> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftLeftLogical128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> ShiftLeftLogical(Vector<int> left, Vector<uint> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftLeftLogical128(Vector128<int> left, Vector128<uint> right);

		public static Vector<uint> ShiftLeftLogical(Vector<uint> left, Vector<uint> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftLeftLogical128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> ShiftLeftLogical(Vector<long> left, Vector<ulong> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftLeftLogical128(Vector128<long> left, Vector128<ulong> right);

		public static Vector<ulong> ShiftLeftLogical(Vector<ulong> left, Vector<ulong> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftLeftLogical128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<sbyte> ShiftLeftLogical(Vector<sbyte> left, Vector<ulong> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_wide_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftLeftLogical128(Vector128<sbyte> left, Vector128<ulong> right);

		public static Vector<byte> ShiftLeftLogical(Vector<byte> left, Vector<ulong> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_wide_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftLeftLogical128(Vector128<byte> left, Vector128<ulong> right);

		public static Vector<short> ShiftLeftLogical(Vector<short> left, Vector<ulong> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_wide_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftLeftLogical128(Vector128<short> left, Vector128<ulong> right);

		public static Vector<ushort> ShiftLeftLogical(Vector<ushort> left, Vector<ulong> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_wide_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftLeftLogical128(Vector128<ushort> left, Vector128<ulong> right);

		public static Vector<int> ShiftLeftLogical(Vector<int> left, Vector<ulong> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_wide_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftLeftLogical128(Vector128<int> left, Vector128<ulong> right);

		public static Vector<uint> ShiftLeftLogical(Vector<uint> left, Vector<ulong> right) => ShiftLeftLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsl_wide_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftLeftLogical128(Vector128<uint> left, Vector128<ulong> right);

		/// <summary>Each element shifted right by the count in <paramref name="right"/>, with copies of its sign coming in.</summary>
		public static Vector<sbyte> ShiftRightArithmetic(Vector<sbyte> left, Vector<byte> right) => ShiftRightArithmetic128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_asr_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmetic128(Vector128<sbyte> left, Vector128<byte> right);

		public static Vector<short> ShiftRightArithmetic(Vector<short> left, Vector<ushort> right) => ShiftRightArithmetic128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_asr_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmetic128(Vector128<short> left, Vector128<ushort> right);

		public static Vector<int> ShiftRightArithmetic(Vector<int> left, Vector<uint> right) => ShiftRightArithmetic128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_asr_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmetic128(Vector128<int> left, Vector128<uint> right);

		public static Vector<long> ShiftRightArithmetic(Vector<long> left, Vector<ulong> right) => ShiftRightArithmetic128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_asr_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftRightArithmetic128(Vector128<long> left, Vector128<ulong> right);

		public static Vector<sbyte> ShiftRightArithmetic(Vector<sbyte> left, Vector<ulong> right) => ShiftRightArithmetic128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_asr_wide_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmetic128(Vector128<sbyte> left, Vector128<ulong> right);

		public static Vector<short> ShiftRightArithmetic(Vector<short> left, Vector<ulong> right) => ShiftRightArithmetic128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_asr_wide_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmetic128(Vector128<short> left, Vector128<ulong> right);

		public static Vector<int> ShiftRightArithmetic(Vector<int> left, Vector<ulong> right) => ShiftRightArithmetic128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_asr_wide_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmetic128(Vector128<int> left, Vector128<ulong> right);

		/// <summary>Each element shifted right by the count in <paramref name="right"/>, with zeros coming in.</summary>
		public static Vector<byte> ShiftRightLogical(Vector<byte> left, Vector<byte> right) => ShiftRightLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsr_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogical128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<ushort> ShiftRightLogical(Vector<ushort> left, Vector<ushort> right) => ShiftRightLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsr_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogical128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<uint> ShiftRightLogical(Vector<uint> left, Vector<uint> right) => ShiftRightLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsr_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogical128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> ShiftRightLogical(Vector<ulong> left, Vector<ulong> right) => ShiftRightLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsr_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftRightLogical128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<byte> ShiftRightLogical(Vector<byte> left, Vector<ulong> right) => ShiftRightLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsr_wide_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogical128(Vector128<byte> left, Vector128<ulong> right);

		public static Vector<ushort> ShiftRightLogical(Vector<ushort> left, Vector<ulong> right) => ShiftRightLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsr_wide_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogical128(Vector128<ushort> left, Vector128<ulong> right);

		public static Vector<uint> ShiftRightLogical(Vector<uint> left, Vector<ulong> right) => ShiftRightLogical128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_lsr_wide_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogical128(Vector128<uint> left, Vector128<ulong> right);

		// ---- Comparisons, which return masks ----
		/// <summary>A mask of the elements that are equal. Where <paramref name="right"/> has elements of 64 bits, each element is compared with the one of the 64 bits it lies in.</summary>
		public static Vector<sbyte> CompareEqual(Vector<sbyte> left, Vector<sbyte> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareEqual128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> CompareEqual(Vector<byte> left, Vector<byte> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareEqual128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> CompareEqual(Vector<short> left, Vector<short> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareEqual128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> CompareEqual(Vector<ushort> left, Vector<ushort> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareEqual128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> CompareEqual(Vector<int> left, Vector<int> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareEqual128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> CompareEqual(Vector<uint> left, Vector<uint> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareEqual128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> CompareEqual(Vector<long> left, Vector<long> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CompareEqual128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> CompareEqual(Vector<ulong> left, Vector<ulong> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CompareEqual128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> CompareEqual(Vector<float> left, Vector<float> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CompareEqual128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> CompareEqual(Vector<double> left, Vector<double> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CompareEqual128(Vector128<double> left, Vector128<double> right);

		public static Vector<sbyte> CompareEqual(Vector<sbyte> left, Vector<long> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_wide_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareEqual128(Vector128<sbyte> left, Vector128<long> right);

		public static Vector<short> CompareEqual(Vector<short> left, Vector<long> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_wide_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareEqual128(Vector128<short> left, Vector128<long> right);

		public static Vector<int> CompareEqual(Vector<int> left, Vector<long> right) => CompareEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpeq_wide_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareEqual128(Vector128<int> left, Vector128<long> right);

		public static Vector<sbyte> CompareGreaterThan(Vector<sbyte> left, Vector<sbyte> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareGreaterThan128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> CompareGreaterThan(Vector<byte> left, Vector<byte> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareGreaterThan128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> CompareGreaterThan(Vector<short> left, Vector<short> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareGreaterThan128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> CompareGreaterThan(Vector<ushort> left, Vector<ushort> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareGreaterThan128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> CompareGreaterThan(Vector<int> left, Vector<int> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareGreaterThan128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> CompareGreaterThan(Vector<uint> left, Vector<uint> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareGreaterThan128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> CompareGreaterThan(Vector<long> left, Vector<long> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CompareGreaterThan128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> CompareGreaterThan(Vector<ulong> left, Vector<ulong> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CompareGreaterThan128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> CompareGreaterThan(Vector<float> left, Vector<float> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CompareGreaterThan128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> CompareGreaterThan(Vector<double> left, Vector<double> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CompareGreaterThan128(Vector128<double> left, Vector128<double> right);

		public static Vector<sbyte> CompareGreaterThan(Vector<sbyte> left, Vector<long> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_wide_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareGreaterThan128(Vector128<sbyte> left, Vector128<long> right);

		public static Vector<byte> CompareGreaterThan(Vector<byte> left, Vector<ulong> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_wide_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareGreaterThan128(Vector128<byte> left, Vector128<ulong> right);

		public static Vector<short> CompareGreaterThan(Vector<short> left, Vector<long> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_wide_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareGreaterThan128(Vector128<short> left, Vector128<long> right);

		public static Vector<ushort> CompareGreaterThan(Vector<ushort> left, Vector<ulong> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_wide_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareGreaterThan128(Vector128<ushort> left, Vector128<ulong> right);

		public static Vector<int> CompareGreaterThan(Vector<int> left, Vector<long> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_wide_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareGreaterThan128(Vector128<int> left, Vector128<long> right);

		public static Vector<uint> CompareGreaterThan(Vector<uint> left, Vector<ulong> right) => CompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpgt_wide_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareGreaterThan128(Vector128<uint> left, Vector128<ulong> right);

		public static Vector<sbyte> CompareGreaterThanOrEqual(Vector<sbyte> left, Vector<sbyte> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareGreaterThanOrEqual128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> CompareGreaterThanOrEqual(Vector<byte> left, Vector<byte> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareGreaterThanOrEqual128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> CompareGreaterThanOrEqual(Vector<short> left, Vector<short> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareGreaterThanOrEqual128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> CompareGreaterThanOrEqual(Vector<ushort> left, Vector<ushort> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareGreaterThanOrEqual128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> CompareGreaterThanOrEqual(Vector<int> left, Vector<int> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareGreaterThanOrEqual128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> CompareGreaterThanOrEqual(Vector<uint> left, Vector<uint> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareGreaterThanOrEqual128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> CompareGreaterThanOrEqual(Vector<long> left, Vector<long> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CompareGreaterThanOrEqual128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> CompareGreaterThanOrEqual(Vector<ulong> left, Vector<ulong> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CompareGreaterThanOrEqual128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> CompareGreaterThanOrEqual(Vector<float> left, Vector<float> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CompareGreaterThanOrEqual128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> CompareGreaterThanOrEqual(Vector<double> left, Vector<double> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CompareGreaterThanOrEqual128(Vector128<double> left, Vector128<double> right);

		public static Vector<sbyte> CompareGreaterThanOrEqual(Vector<sbyte> left, Vector<long> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_wide_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareGreaterThanOrEqual128(Vector128<sbyte> left, Vector128<long> right);

		public static Vector<byte> CompareGreaterThanOrEqual(Vector<byte> left, Vector<ulong> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_wide_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareGreaterThanOrEqual128(Vector128<byte> left, Vector128<ulong> right);

		public static Vector<short> CompareGreaterThanOrEqual(Vector<short> left, Vector<long> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_wide_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareGreaterThanOrEqual128(Vector128<short> left, Vector128<long> right);

		public static Vector<ushort> CompareGreaterThanOrEqual(Vector<ushort> left, Vector<ulong> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_wide_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareGreaterThanOrEqual128(Vector128<ushort> left, Vector128<ulong> right);

		public static Vector<int> CompareGreaterThanOrEqual(Vector<int> left, Vector<long> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_wide_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareGreaterThanOrEqual128(Vector128<int> left, Vector128<long> right);

		public static Vector<uint> CompareGreaterThanOrEqual(Vector<uint> left, Vector<ulong> right) => CompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpge_wide_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareGreaterThanOrEqual128(Vector128<uint> left, Vector128<ulong> right);

		public static Vector<sbyte> CompareLessThan(Vector<sbyte> left, Vector<sbyte> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareLessThan128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> CompareLessThan(Vector<byte> left, Vector<byte> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareLessThan128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> CompareLessThan(Vector<short> left, Vector<short> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareLessThan128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> CompareLessThan(Vector<ushort> left, Vector<ushort> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareLessThan128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> CompareLessThan(Vector<int> left, Vector<int> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareLessThan128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> CompareLessThan(Vector<uint> left, Vector<uint> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareLessThan128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> CompareLessThan(Vector<long> left, Vector<long> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CompareLessThan128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> CompareLessThan(Vector<ulong> left, Vector<ulong> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CompareLessThan128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> CompareLessThan(Vector<float> left, Vector<float> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CompareLessThan128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> CompareLessThan(Vector<double> left, Vector<double> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CompareLessThan128(Vector128<double> left, Vector128<double> right);

		public static Vector<sbyte> CompareLessThan(Vector<sbyte> left, Vector<long> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_wide_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareLessThan128(Vector128<sbyte> left, Vector128<long> right);

		public static Vector<byte> CompareLessThan(Vector<byte> left, Vector<ulong> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_wide_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareLessThan128(Vector128<byte> left, Vector128<ulong> right);

		public static Vector<short> CompareLessThan(Vector<short> left, Vector<long> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_wide_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareLessThan128(Vector128<short> left, Vector128<long> right);

		public static Vector<ushort> CompareLessThan(Vector<ushort> left, Vector<ulong> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_wide_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareLessThan128(Vector128<ushort> left, Vector128<ulong> right);

		public static Vector<int> CompareLessThan(Vector<int> left, Vector<long> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_wide_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareLessThan128(Vector128<int> left, Vector128<long> right);

		public static Vector<uint> CompareLessThan(Vector<uint> left, Vector<ulong> right) => CompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmplt_wide_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareLessThan128(Vector128<uint> left, Vector128<ulong> right);

		public static Vector<sbyte> CompareLessThanOrEqual(Vector<sbyte> left, Vector<sbyte> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareLessThanOrEqual128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> CompareLessThanOrEqual(Vector<byte> left, Vector<byte> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareLessThanOrEqual128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> CompareLessThanOrEqual(Vector<short> left, Vector<short> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareLessThanOrEqual128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> CompareLessThanOrEqual(Vector<ushort> left, Vector<ushort> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareLessThanOrEqual128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> CompareLessThanOrEqual(Vector<int> left, Vector<int> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareLessThanOrEqual128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> CompareLessThanOrEqual(Vector<uint> left, Vector<uint> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareLessThanOrEqual128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> CompareLessThanOrEqual(Vector<long> left, Vector<long> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CompareLessThanOrEqual128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> CompareLessThanOrEqual(Vector<ulong> left, Vector<ulong> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CompareLessThanOrEqual128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> CompareLessThanOrEqual(Vector<float> left, Vector<float> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CompareLessThanOrEqual128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> CompareLessThanOrEqual(Vector<double> left, Vector<double> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CompareLessThanOrEqual128(Vector128<double> left, Vector128<double> right);

		public static Vector<sbyte> CompareLessThanOrEqual(Vector<sbyte> left, Vector<long> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_wide_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareLessThanOrEqual128(Vector128<sbyte> left, Vector128<long> right);

		public static Vector<byte> CompareLessThanOrEqual(Vector<byte> left, Vector<ulong> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_wide_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareLessThanOrEqual128(Vector128<byte> left, Vector128<ulong> right);

		public static Vector<short> CompareLessThanOrEqual(Vector<short> left, Vector<long> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_wide_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareLessThanOrEqual128(Vector128<short> left, Vector128<long> right);

		public static Vector<ushort> CompareLessThanOrEqual(Vector<ushort> left, Vector<ulong> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_wide_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareLessThanOrEqual128(Vector128<ushort> left, Vector128<ulong> right);

		public static Vector<int> CompareLessThanOrEqual(Vector<int> left, Vector<long> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_wide_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareLessThanOrEqual128(Vector128<int> left, Vector128<long> right);

		public static Vector<uint> CompareLessThanOrEqual(Vector<uint> left, Vector<ulong> right) => CompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmple_wide_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareLessThanOrEqual128(Vector128<uint> left, Vector128<ulong> right);

		public static Vector<sbyte> CompareNotEqualTo(Vector<sbyte> left, Vector<sbyte> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareNotEqualTo128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> CompareNotEqualTo(Vector<byte> left, Vector<byte> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CompareNotEqualTo128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> CompareNotEqualTo(Vector<short> left, Vector<short> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareNotEqualTo128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> CompareNotEqualTo(Vector<ushort> left, Vector<ushort> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CompareNotEqualTo128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> CompareNotEqualTo(Vector<int> left, Vector<int> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareNotEqualTo128(Vector128<int> left, Vector128<int> right);

		public static Vector<uint> CompareNotEqualTo(Vector<uint> left, Vector<uint> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CompareNotEqualTo128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> CompareNotEqualTo(Vector<long> left, Vector<long> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CompareNotEqualTo128(Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> CompareNotEqualTo(Vector<ulong> left, Vector<ulong> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CompareNotEqualTo128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> CompareNotEqualTo(Vector<float> left, Vector<float> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CompareNotEqualTo128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> CompareNotEqualTo(Vector<double> left, Vector<double> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CompareNotEqualTo128(Vector128<double> left, Vector128<double> right);

		public static Vector<sbyte> CompareNotEqualTo(Vector<sbyte> left, Vector<long> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_wide_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CompareNotEqualTo128(Vector128<sbyte> left, Vector128<long> right);

		public static Vector<short> CompareNotEqualTo(Vector<short> left, Vector<long> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_wide_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CompareNotEqualTo128(Vector128<short> left, Vector128<long> right);

		public static Vector<int> CompareNotEqualTo(Vector<int> left, Vector<long> right) => CompareNotEqualTo128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpne_wide_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CompareNotEqualTo128(Vector128<int> left, Vector128<long> right);

		/// <summary>A mask of the elements of which one of the two is NaN.</summary>
		public static Vector<float> CompareUnordered(Vector<float> left, Vector<float> right) => CompareUnordered128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpuo_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CompareUnordered128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> CompareUnordered(Vector<double> left, Vector<double> right) => CompareUnordered128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_cmpuo_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CompareUnordered128(Vector128<double> left, Vector128<double> right);

		// ---- Masks ----
		/// <summary>
		/// The number of elements a pattern names in a register that holds <paramref name="count"/> elements, which
		/// is 16, 8, 4 or 2: the registers of a program have 128 bits. A pattern that names more elements than
		/// there are names none, as does a value that is no pattern.
		/// </summary>
		private static int ElementsOf(SveMaskPattern pattern, int count)
		{
			switch (pattern)
			{
				case SveMaskPattern.All:
				case SveMaskPattern.LargestPowerOf2: return count;
				case SveMaskPattern.LargestMultipleOf4: return count & ~3;
				case SveMaskPattern.LargestMultipleOf3: return count - count % 3;
				case SveMaskPattern.VectorCount16: return count >= 16 ? 16 : 0;
			}
			int named = (int)pattern;
			return named >= 1 && named <= 8 && named <= count ? named : 0;
		}

		/// <summary>The number of elements of the size a register holds that <paramref name="pattern"/> names.</summary>
		public static ulong Count8BitElements([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => (ulong)ElementsOf(pattern, 16);
		public static ulong Count16BitElements([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => (ulong)ElementsOf(pattern, 8);
		public static ulong Count32BitElements([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => (ulong)ElementsOf(pattern, 4);
		public static ulong Count64BitElements([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => (ulong)ElementsOf(pattern, 2);

		/// <summary>A mask in which no element is true.</summary>
		public static Vector<sbyte> CreateFalseMaskSByte() => default;
		public static Vector<byte> CreateFalseMaskByte() => default;
		public static Vector<short> CreateFalseMaskInt16() => default;
		public static Vector<ushort> CreateFalseMaskUInt16() => default;
		public static Vector<int> CreateFalseMaskInt32() => default;
		public static Vector<uint> CreateFalseMaskUInt32() => default;
		public static Vector<long> CreateFalseMaskInt64() => default;
		public static Vector<ulong> CreateFalseMaskUInt64() => default;
		public static Vector<float> CreateFalseMaskSingle() => default;
		public static Vector<double> CreateFalseMaskDouble() => default;

		/// <summary>A mask in which the first elements are true, as many as <paramref name="pattern"/> names.</summary>
		public static Vector<sbyte> CreateTrueMaskSByte([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskSByte(0, ElementsOf(pattern, 16));
		public static Vector<byte> CreateTrueMaskByte([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskByte(0, ElementsOf(pattern, 16));
		public static Vector<short> CreateTrueMaskInt16([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskInt16(0, ElementsOf(pattern, 8));
		public static Vector<ushort> CreateTrueMaskUInt16([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskUInt16(0, ElementsOf(pattern, 8));
		public static Vector<int> CreateTrueMaskInt32([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskInt32(0, ElementsOf(pattern, 4));
		public static Vector<uint> CreateTrueMaskUInt32([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskUInt32(0, ElementsOf(pattern, 4));
		public static Vector<long> CreateTrueMaskInt64([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskInt64(0, ElementsOf(pattern, 2));
		public static Vector<ulong> CreateTrueMaskUInt64([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskUInt64(0, ElementsOf(pattern, 2));
		public static Vector<float> CreateTrueMaskSingle([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskSingle(0, ElementsOf(pattern, 4));
		public static Vector<double> CreateTrueMaskDouble([ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All) => CreateWhileLessThanMaskDouble(0, ElementsOf(pattern, 2));

		/// <summary>A mask of the elements for which a counter that starts at <paramref name="left"/> and goes up by one for each element is below <paramref name="right"/>: the first right - left elements, when that is not more than there are.</summary>
		public static Vector<sbyte> CreateWhileLessThanMaskSByte(int left, int right) => CreateWhileLessThanMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s8_s32", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileLessThanMaskSByte128(int left, int right);

		public static Vector<sbyte> CreateWhileLessThanMaskSByte(uint left, uint right) => CreateWhileLessThanMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s8_u32", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileLessThanMaskSByte128(uint left, uint right);

		public static Vector<sbyte> CreateWhileLessThanMaskSByte(long left, long right) => CreateWhileLessThanMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s8_s64", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileLessThanMaskSByte128(long left, long right);

		public static Vector<sbyte> CreateWhileLessThanMaskSByte(ulong left, ulong right) => CreateWhileLessThanMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s8_u64", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileLessThanMaskSByte128(ulong left, ulong right);

		public static Vector<byte> CreateWhileLessThanMaskByte(int left, int right) => CreateWhileLessThanMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u8_s32", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileLessThanMaskByte128(int left, int right);

		public static Vector<byte> CreateWhileLessThanMaskByte(uint left, uint right) => CreateWhileLessThanMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u8_u32", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileLessThanMaskByte128(uint left, uint right);

		public static Vector<byte> CreateWhileLessThanMaskByte(long left, long right) => CreateWhileLessThanMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u8_s64", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileLessThanMaskByte128(long left, long right);

		public static Vector<byte> CreateWhileLessThanMaskByte(ulong left, ulong right) => CreateWhileLessThanMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u8_u64", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileLessThanMaskByte128(ulong left, ulong right);

		public static Vector<short> CreateWhileLessThanMaskInt16(int left, int right) => CreateWhileLessThanMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s16_s32", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileLessThanMaskInt16128(int left, int right);

		public static Vector<short> CreateWhileLessThanMaskInt16(uint left, uint right) => CreateWhileLessThanMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s16_u32", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileLessThanMaskInt16128(uint left, uint right);

		public static Vector<short> CreateWhileLessThanMaskInt16(long left, long right) => CreateWhileLessThanMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s16_s64", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileLessThanMaskInt16128(long left, long right);

		public static Vector<short> CreateWhileLessThanMaskInt16(ulong left, ulong right) => CreateWhileLessThanMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s16_u64", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileLessThanMaskInt16128(ulong left, ulong right);

		public static Vector<ushort> CreateWhileLessThanMaskUInt16(int left, int right) => CreateWhileLessThanMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u16_s32", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileLessThanMaskUInt16128(int left, int right);

		public static Vector<ushort> CreateWhileLessThanMaskUInt16(uint left, uint right) => CreateWhileLessThanMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u16_u32", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileLessThanMaskUInt16128(uint left, uint right);

		public static Vector<ushort> CreateWhileLessThanMaskUInt16(long left, long right) => CreateWhileLessThanMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u16_s64", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileLessThanMaskUInt16128(long left, long right);

		public static Vector<ushort> CreateWhileLessThanMaskUInt16(ulong left, ulong right) => CreateWhileLessThanMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u16_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileLessThanMaskUInt16128(ulong left, ulong right);

		public static Vector<int> CreateWhileLessThanMaskInt32(int left, int right) => CreateWhileLessThanMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s32_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileLessThanMaskInt32128(int left, int right);

		public static Vector<int> CreateWhileLessThanMaskInt32(uint left, uint right) => CreateWhileLessThanMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s32_u32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileLessThanMaskInt32128(uint left, uint right);

		public static Vector<int> CreateWhileLessThanMaskInt32(long left, long right) => CreateWhileLessThanMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s32_s64", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileLessThanMaskInt32128(long left, long right);

		public static Vector<int> CreateWhileLessThanMaskInt32(ulong left, ulong right) => CreateWhileLessThanMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s32_u64", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileLessThanMaskInt32128(ulong left, ulong right);

		public static Vector<uint> CreateWhileLessThanMaskUInt32(int left, int right) => CreateWhileLessThanMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u32_s32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileLessThanMaskUInt32128(int left, int right);

		public static Vector<uint> CreateWhileLessThanMaskUInt32(uint left, uint right) => CreateWhileLessThanMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u32_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileLessThanMaskUInt32128(uint left, uint right);

		public static Vector<uint> CreateWhileLessThanMaskUInt32(long left, long right) => CreateWhileLessThanMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u32_s64", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileLessThanMaskUInt32128(long left, long right);

		public static Vector<uint> CreateWhileLessThanMaskUInt32(ulong left, ulong right) => CreateWhileLessThanMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u32_u64", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileLessThanMaskUInt32128(ulong left, ulong right);

		public static Vector<long> CreateWhileLessThanMaskInt64(int left, int right) => CreateWhileLessThanMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s64_s32", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileLessThanMaskInt64128(int left, int right);

		public static Vector<long> CreateWhileLessThanMaskInt64(uint left, uint right) => CreateWhileLessThanMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s64_u32", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileLessThanMaskInt64128(uint left, uint right);

		public static Vector<long> CreateWhileLessThanMaskInt64(long left, long right) => CreateWhileLessThanMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s64_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileLessThanMaskInt64128(long left, long right);

		public static Vector<long> CreateWhileLessThanMaskInt64(ulong left, ulong right) => CreateWhileLessThanMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_s64_u64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileLessThanMaskInt64128(ulong left, ulong right);

		public static Vector<ulong> CreateWhileLessThanMaskUInt64(int left, int right) => CreateWhileLessThanMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u64_s32", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileLessThanMaskUInt64128(int left, int right);

		public static Vector<ulong> CreateWhileLessThanMaskUInt64(uint left, uint right) => CreateWhileLessThanMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u64_u32", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileLessThanMaskUInt64128(uint left, uint right);

		public static Vector<ulong> CreateWhileLessThanMaskUInt64(long left, long right) => CreateWhileLessThanMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u64_s64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileLessThanMaskUInt64128(long left, long right);

		public static Vector<ulong> CreateWhileLessThanMaskUInt64(ulong left, ulong right) => CreateWhileLessThanMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_u64_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileLessThanMaskUInt64128(ulong left, ulong right);

		public static Vector<float> CreateWhileLessThanMaskSingle(int left, int right) => CreateWhileLessThanMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_f32_s32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileLessThanMaskSingle128(int left, int right);

		public static Vector<float> CreateWhileLessThanMaskSingle(uint left, uint right) => CreateWhileLessThanMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_f32_u32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileLessThanMaskSingle128(uint left, uint right);

		public static Vector<float> CreateWhileLessThanMaskSingle(long left, long right) => CreateWhileLessThanMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_f32_s64", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileLessThanMaskSingle128(long left, long right);

		public static Vector<float> CreateWhileLessThanMaskSingle(ulong left, ulong right) => CreateWhileLessThanMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_f32_u64", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileLessThanMaskSingle128(ulong left, ulong right);

		public static Vector<double> CreateWhileLessThanMaskDouble(int left, int right) => CreateWhileLessThanMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_f64_s32", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileLessThanMaskDouble128(int left, int right);

		public static Vector<double> CreateWhileLessThanMaskDouble(uint left, uint right) => CreateWhileLessThanMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_f64_u32", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileLessThanMaskDouble128(uint left, uint right);

		public static Vector<double> CreateWhileLessThanMaskDouble(long left, long right) => CreateWhileLessThanMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_f64_s64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileLessThanMaskDouble128(long left, long right);

		public static Vector<double> CreateWhileLessThanMaskDouble(ulong left, ulong right) => CreateWhileLessThanMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilelt_f64_u64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileLessThanMaskDouble128(ulong left, ulong right);

		/// <summary>As the mask of <c>CreateWhileLessThanMask</c>, for a counter that is not above <paramref name="right"/>.</summary>
		public static Vector<sbyte> CreateWhileLessThanOrEqualMaskSByte(int left, int right) => CreateWhileLessThanOrEqualMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s8_s32", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileLessThanOrEqualMaskSByte128(int left, int right);

		public static Vector<sbyte> CreateWhileLessThanOrEqualMaskSByte(uint left, uint right) => CreateWhileLessThanOrEqualMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s8_u32", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileLessThanOrEqualMaskSByte128(uint left, uint right);

		public static Vector<sbyte> CreateWhileLessThanOrEqualMaskSByte(long left, long right) => CreateWhileLessThanOrEqualMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s8_s64", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileLessThanOrEqualMaskSByte128(long left, long right);

		public static Vector<sbyte> CreateWhileLessThanOrEqualMaskSByte(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s8_u64", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileLessThanOrEqualMaskSByte128(ulong left, ulong right);

		public static Vector<byte> CreateWhileLessThanOrEqualMaskByte(int left, int right) => CreateWhileLessThanOrEqualMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u8_s32", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileLessThanOrEqualMaskByte128(int left, int right);

		public static Vector<byte> CreateWhileLessThanOrEqualMaskByte(uint left, uint right) => CreateWhileLessThanOrEqualMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u8_u32", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileLessThanOrEqualMaskByte128(uint left, uint right);

		public static Vector<byte> CreateWhileLessThanOrEqualMaskByte(long left, long right) => CreateWhileLessThanOrEqualMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u8_s64", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileLessThanOrEqualMaskByte128(long left, long right);

		public static Vector<byte> CreateWhileLessThanOrEqualMaskByte(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u8_u64", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileLessThanOrEqualMaskByte128(ulong left, ulong right);

		public static Vector<short> CreateWhileLessThanOrEqualMaskInt16(int left, int right) => CreateWhileLessThanOrEqualMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s16_s32", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileLessThanOrEqualMaskInt16128(int left, int right);

		public static Vector<short> CreateWhileLessThanOrEqualMaskInt16(uint left, uint right) => CreateWhileLessThanOrEqualMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s16_u32", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileLessThanOrEqualMaskInt16128(uint left, uint right);

		public static Vector<short> CreateWhileLessThanOrEqualMaskInt16(long left, long right) => CreateWhileLessThanOrEqualMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s16_s64", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileLessThanOrEqualMaskInt16128(long left, long right);

		public static Vector<short> CreateWhileLessThanOrEqualMaskInt16(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s16_u64", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileLessThanOrEqualMaskInt16128(ulong left, ulong right);

		public static Vector<ushort> CreateWhileLessThanOrEqualMaskUInt16(int left, int right) => CreateWhileLessThanOrEqualMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u16_s32", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileLessThanOrEqualMaskUInt16128(int left, int right);

		public static Vector<ushort> CreateWhileLessThanOrEqualMaskUInt16(uint left, uint right) => CreateWhileLessThanOrEqualMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u16_u32", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileLessThanOrEqualMaskUInt16128(uint left, uint right);

		public static Vector<ushort> CreateWhileLessThanOrEqualMaskUInt16(long left, long right) => CreateWhileLessThanOrEqualMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u16_s64", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileLessThanOrEqualMaskUInt16128(long left, long right);

		public static Vector<ushort> CreateWhileLessThanOrEqualMaskUInt16(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u16_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileLessThanOrEqualMaskUInt16128(ulong left, ulong right);

		public static Vector<int> CreateWhileLessThanOrEqualMaskInt32(int left, int right) => CreateWhileLessThanOrEqualMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s32_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileLessThanOrEqualMaskInt32128(int left, int right);

		public static Vector<int> CreateWhileLessThanOrEqualMaskInt32(uint left, uint right) => CreateWhileLessThanOrEqualMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s32_u32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileLessThanOrEqualMaskInt32128(uint left, uint right);

		public static Vector<int> CreateWhileLessThanOrEqualMaskInt32(long left, long right) => CreateWhileLessThanOrEqualMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s32_s64", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileLessThanOrEqualMaskInt32128(long left, long right);

		public static Vector<int> CreateWhileLessThanOrEqualMaskInt32(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s32_u64", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileLessThanOrEqualMaskInt32128(ulong left, ulong right);

		public static Vector<uint> CreateWhileLessThanOrEqualMaskUInt32(int left, int right) => CreateWhileLessThanOrEqualMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u32_s32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileLessThanOrEqualMaskUInt32128(int left, int right);

		public static Vector<uint> CreateWhileLessThanOrEqualMaskUInt32(uint left, uint right) => CreateWhileLessThanOrEqualMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u32_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileLessThanOrEqualMaskUInt32128(uint left, uint right);

		public static Vector<uint> CreateWhileLessThanOrEqualMaskUInt32(long left, long right) => CreateWhileLessThanOrEqualMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u32_s64", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileLessThanOrEqualMaskUInt32128(long left, long right);

		public static Vector<uint> CreateWhileLessThanOrEqualMaskUInt32(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u32_u64", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileLessThanOrEqualMaskUInt32128(ulong left, ulong right);

		public static Vector<long> CreateWhileLessThanOrEqualMaskInt64(int left, int right) => CreateWhileLessThanOrEqualMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s64_s32", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileLessThanOrEqualMaskInt64128(int left, int right);

		public static Vector<long> CreateWhileLessThanOrEqualMaskInt64(uint left, uint right) => CreateWhileLessThanOrEqualMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s64_u32", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileLessThanOrEqualMaskInt64128(uint left, uint right);

		public static Vector<long> CreateWhileLessThanOrEqualMaskInt64(long left, long right) => CreateWhileLessThanOrEqualMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s64_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileLessThanOrEqualMaskInt64128(long left, long right);

		public static Vector<long> CreateWhileLessThanOrEqualMaskInt64(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_s64_u64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileLessThanOrEqualMaskInt64128(ulong left, ulong right);

		public static Vector<ulong> CreateWhileLessThanOrEqualMaskUInt64(int left, int right) => CreateWhileLessThanOrEqualMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u64_s32", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileLessThanOrEqualMaskUInt64128(int left, int right);

		public static Vector<ulong> CreateWhileLessThanOrEqualMaskUInt64(uint left, uint right) => CreateWhileLessThanOrEqualMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u64_u32", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileLessThanOrEqualMaskUInt64128(uint left, uint right);

		public static Vector<ulong> CreateWhileLessThanOrEqualMaskUInt64(long left, long right) => CreateWhileLessThanOrEqualMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u64_s64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileLessThanOrEqualMaskUInt64128(long left, long right);

		public static Vector<ulong> CreateWhileLessThanOrEqualMaskUInt64(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_u64_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileLessThanOrEqualMaskUInt64128(ulong left, ulong right);

		public static Vector<float> CreateWhileLessThanOrEqualMaskSingle(int left, int right) => CreateWhileLessThanOrEqualMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_f32_s32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileLessThanOrEqualMaskSingle128(int left, int right);

		public static Vector<float> CreateWhileLessThanOrEqualMaskSingle(uint left, uint right) => CreateWhileLessThanOrEqualMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_f32_u32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileLessThanOrEqualMaskSingle128(uint left, uint right);

		public static Vector<float> CreateWhileLessThanOrEqualMaskSingle(long left, long right) => CreateWhileLessThanOrEqualMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_f32_s64", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileLessThanOrEqualMaskSingle128(long left, long right);

		public static Vector<float> CreateWhileLessThanOrEqualMaskSingle(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_f32_u64", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileLessThanOrEqualMaskSingle128(ulong left, ulong right);

		public static Vector<double> CreateWhileLessThanOrEqualMaskDouble(int left, int right) => CreateWhileLessThanOrEqualMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_f64_s32", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileLessThanOrEqualMaskDouble128(int left, int right);

		public static Vector<double> CreateWhileLessThanOrEqualMaskDouble(uint left, uint right) => CreateWhileLessThanOrEqualMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_f64_u32", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileLessThanOrEqualMaskDouble128(uint left, uint right);

		public static Vector<double> CreateWhileLessThanOrEqualMaskDouble(long left, long right) => CreateWhileLessThanOrEqualMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_f64_s64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileLessThanOrEqualMaskDouble128(long left, long right);

		public static Vector<double> CreateWhileLessThanOrEqualMaskDouble(ulong left, ulong right) => CreateWhileLessThanOrEqualMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_whilele_f64_u64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileLessThanOrEqualMaskDouble128(ulong left, ulong right);

		/// <summary>The elements of <paramref name="left"/> where <paramref name="mask"/> is true and those of <paramref name="right"/> where it is false.</summary>
		public static Vector<sbyte> ConditionalSelect(Vector<sbyte> mask, Vector<sbyte> left, Vector<sbyte> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ConditionalSelect128(Vector128<sbyte> mask, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> ConditionalSelect(Vector<byte> mask, Vector<byte> left, Vector<byte> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ConditionalSelect128(Vector128<byte> mask, Vector128<byte> left, Vector128<byte> right);

		public static Vector<short> ConditionalSelect(Vector<short> mask, Vector<short> left, Vector<short> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ConditionalSelect128(Vector128<short> mask, Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> ConditionalSelect(Vector<ushort> mask, Vector<ushort> left, Vector<ushort> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ConditionalSelect128(Vector128<ushort> mask, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> ConditionalSelect(Vector<int> mask, Vector<int> left, Vector<int> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ConditionalSelect128(Vector128<int> mask, Vector128<int> left, Vector128<int> right);

		public static Vector<uint> ConditionalSelect(Vector<uint> mask, Vector<uint> left, Vector<uint> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ConditionalSelect128(Vector128<uint> mask, Vector128<uint> left, Vector128<uint> right);

		public static Vector<long> ConditionalSelect(Vector<long> mask, Vector<long> left, Vector<long> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ConditionalSelect128(Vector128<long> mask, Vector128<long> left, Vector128<long> right);

		public static Vector<ulong> ConditionalSelect(Vector<ulong> mask, Vector<ulong> left, Vector<ulong> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ConditionalSelect128(Vector128<ulong> mask, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<float> ConditionalSelect(Vector<float> mask, Vector<float> left, Vector<float> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConditionalSelect128(Vector128<float> mask, Vector128<float> left, Vector128<float> right);

		public static Vector<double> ConditionalSelect(Vector<double> mask, Vector<double> left, Vector<double> right) => ConditionalSelect128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_sel_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConditionalSelect128(Vector128<double> mask, Vector128<double> left, Vector128<double> right);

		/// <summary>The elements of <paramref name="value"/> whose mask is true, moved to the front in their order; the rest is 0.</summary>
		public static Vector<int> Compact(Vector<int> mask, Vector<int> value) => Compact128(mask.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_compact_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Compact128(Vector128<int> mask, Vector128<int> value);

		public static Vector<uint> Compact(Vector<uint> mask, Vector<uint> value) => Compact128(mask.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_compact_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Compact128(Vector128<uint> mask, Vector128<uint> value);

		public static Vector<long> Compact(Vector<long> mask, Vector<long> value) => Compact128(mask.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_compact_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Compact128(Vector128<long> mask, Vector128<long> value);

		public static Vector<ulong> Compact(Vector<ulong> mask, Vector<ulong> value) => Compact128(mask.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_compact_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Compact128(Vector128<ulong> mask, Vector128<ulong> value);

		public static Vector<float> Compact(Vector<float> mask, Vector<float> value) => Compact128(mask.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_compact_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Compact128(Vector128<float> mask, Vector128<float> value);

		public static Vector<double> Compact(Vector<double> mask, Vector<double> value) => Compact128(mask.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_compact_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Compact128(Vector128<double> mask, Vector128<double> value);

		/// <summary>The number of elements that are true in both masks.</summary>
		public static ulong GetActiveElementCount(Vector<sbyte> mask, Vector<sbyte> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_s8", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<sbyte> mask, Vector128<sbyte> from);

		public static ulong GetActiveElementCount(Vector<byte> mask, Vector<byte> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_u8", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<byte> mask, Vector128<byte> from);

		public static ulong GetActiveElementCount(Vector<short> mask, Vector<short> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_s16", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<short> mask, Vector128<short> from);

		public static ulong GetActiveElementCount(Vector<ushort> mask, Vector<ushort> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_u16", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<ushort> mask, Vector128<ushort> from);

		public static ulong GetActiveElementCount(Vector<int> mask, Vector<int> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_s32", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<int> mask, Vector128<int> from);

		public static ulong GetActiveElementCount(Vector<uint> mask, Vector<uint> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_u32", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<uint> mask, Vector128<uint> from);

		public static ulong GetActiveElementCount(Vector<long> mask, Vector<long> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_s64", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<long> mask, Vector128<long> from);

		public static ulong GetActiveElementCount(Vector<ulong> mask, Vector<ulong> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_u64", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<ulong> mask, Vector128<ulong> from);

		public static ulong GetActiveElementCount(Vector<float> mask, Vector<float> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_f32", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<float> mask, Vector128<float> from);

		public static ulong GetActiveElementCount(Vector<double> mask, Vector<double> from) => GetActiveElementCount128(mask.AsVector128(), from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_cntp_f64", Header = "il2x_simd.h")]
		private static extern ulong GetActiveElementCount128(Vector128<double> mask, Vector128<double> from);

		/// <summary>Whether an element is true in both masks.</summary>
		public static bool TestAnyTrue(Vector<sbyte> mask, Vector<sbyte> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_s8", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<sbyte> mask, Vector128<sbyte> rightMask);

		public static bool TestAnyTrue(Vector<byte> mask, Vector<byte> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_u8", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<byte> mask, Vector128<byte> rightMask);

		public static bool TestAnyTrue(Vector<short> mask, Vector<short> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_s16", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<short> mask, Vector128<short> rightMask);

		public static bool TestAnyTrue(Vector<ushort> mask, Vector<ushort> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_u16", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<ushort> mask, Vector128<ushort> rightMask);

		public static bool TestAnyTrue(Vector<int> mask, Vector<int> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_s32", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<int> mask, Vector128<int> rightMask);

		public static bool TestAnyTrue(Vector<uint> mask, Vector<uint> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_u32", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<uint> mask, Vector128<uint> rightMask);

		public static bool TestAnyTrue(Vector<long> mask, Vector<long> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_s64", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<long> mask, Vector128<long> rightMask);

		public static bool TestAnyTrue(Vector<ulong> mask, Vector<ulong> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_u64", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<ulong> mask, Vector128<ulong> rightMask);

		public static bool TestAnyTrue(Vector<float> mask, Vector<float> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_f32", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<float> mask, Vector128<float> rightMask);

		public static bool TestAnyTrue(Vector<double> mask, Vector<double> rightMask) => TestAnyTrue128(mask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_any_f64", Header = "il2x_simd.h")]
		private static extern bool TestAnyTrue128(Vector128<double> mask, Vector128<double> rightMask);

		/// <summary>Whether the first element that is true in the left mask is true in the right one.</summary>
		public static bool TestFirstTrue(Vector<sbyte> leftMask, Vector<sbyte> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_s8", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<sbyte> leftMask, Vector128<sbyte> rightMask);

		public static bool TestFirstTrue(Vector<byte> leftMask, Vector<byte> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_u8", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<byte> leftMask, Vector128<byte> rightMask);

		public static bool TestFirstTrue(Vector<short> leftMask, Vector<short> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_s16", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<short> leftMask, Vector128<short> rightMask);

		public static bool TestFirstTrue(Vector<ushort> leftMask, Vector<ushort> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_u16", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<ushort> leftMask, Vector128<ushort> rightMask);

		public static bool TestFirstTrue(Vector<int> leftMask, Vector<int> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_s32", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<int> leftMask, Vector128<int> rightMask);

		public static bool TestFirstTrue(Vector<uint> leftMask, Vector<uint> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_u32", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<uint> leftMask, Vector128<uint> rightMask);

		public static bool TestFirstTrue(Vector<long> leftMask, Vector<long> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_s64", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<long> leftMask, Vector128<long> rightMask);

		public static bool TestFirstTrue(Vector<ulong> leftMask, Vector<ulong> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_u64", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<ulong> leftMask, Vector128<ulong> rightMask);

		public static bool TestFirstTrue(Vector<float> leftMask, Vector<float> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_f32", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<float> leftMask, Vector128<float> rightMask);

		public static bool TestFirstTrue(Vector<double> leftMask, Vector<double> rightMask) => TestFirstTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_first_f64", Header = "il2x_simd.h")]
		private static extern bool TestFirstTrue128(Vector128<double> leftMask, Vector128<double> rightMask);

		/// <summary>Whether the last element that is true in the left mask is true in the right one.</summary>
		public static bool TestLastTrue(Vector<sbyte> leftMask, Vector<sbyte> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_s8", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<sbyte> leftMask, Vector128<sbyte> rightMask);

		public static bool TestLastTrue(Vector<byte> leftMask, Vector<byte> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_u8", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<byte> leftMask, Vector128<byte> rightMask);

		public static bool TestLastTrue(Vector<short> leftMask, Vector<short> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_s16", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<short> leftMask, Vector128<short> rightMask);

		public static bool TestLastTrue(Vector<ushort> leftMask, Vector<ushort> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_u16", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<ushort> leftMask, Vector128<ushort> rightMask);

		public static bool TestLastTrue(Vector<int> leftMask, Vector<int> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_s32", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<int> leftMask, Vector128<int> rightMask);

		public static bool TestLastTrue(Vector<uint> leftMask, Vector<uint> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_u32", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<uint> leftMask, Vector128<uint> rightMask);

		public static bool TestLastTrue(Vector<long> leftMask, Vector<long> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_s64", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<long> leftMask, Vector128<long> rightMask);

		public static bool TestLastTrue(Vector<ulong> leftMask, Vector<ulong> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_u64", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<ulong> leftMask, Vector128<ulong> rightMask);

		public static bool TestLastTrue(Vector<float> leftMask, Vector<float> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_f32", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<float> leftMask, Vector128<float> rightMask);

		public static bool TestLastTrue(Vector<double> leftMask, Vector<double> rightMask) => TestLastTrue128(leftMask.AsVector128(), rightMask.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_ptest_last_f64", Header = "il2x_simd.h")]
		private static extern bool TestLastTrue128(Vector128<double> leftMask, Vector128<double> rightMask);

		// ---- Memory ----
		/// <summary>Reads the elements whose mask is true; the others are 0, and their memory is not touched.</summary>
		public static Vector<sbyte> LoadVector(Vector<sbyte> mask, sbyte* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> LoadVector128(Vector128<sbyte> mask, sbyte* address);

		public static Vector<byte> LoadVector(Vector<byte> mask, byte* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> LoadVector128(Vector128<byte> mask, byte* address);

		public static Vector<short> LoadVector(Vector<short> mask, short* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVector128(Vector128<short> mask, short* address);

		public static Vector<ushort> LoadVector(Vector<ushort> mask, ushort* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVector128(Vector128<ushort> mask, ushort* address);

		public static Vector<int> LoadVector(Vector<int> mask, int* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVector128(Vector128<int> mask, int* address);

		public static Vector<uint> LoadVector(Vector<uint> mask, uint* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVector128(Vector128<uint> mask, uint* address);

		public static Vector<long> LoadVector(Vector<long> mask, long* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVector128(Vector128<long> mask, long* address);

		public static Vector<ulong> LoadVector(Vector<ulong> mask, ulong* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVector128(Vector128<ulong> mask, ulong* address);

		public static Vector<float> LoadVector(Vector<float> mask, float* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> LoadVector128(Vector128<float> mask, float* address);

		public static Vector<double> LoadVector(Vector<double> mask, double* address) => LoadVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ld1_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> LoadVector128(Vector128<double> mask, double* address);

		/// <summary>As <c>LoadVector</c>, for memory that is not read again soon.</summary>
		public static Vector<sbyte> LoadVectorNonTemporal(Vector<sbyte> mask, sbyte* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> LoadVectorNonTemporal128(Vector128<sbyte> mask, sbyte* address);

		public static Vector<byte> LoadVectorNonTemporal(Vector<byte> mask, byte* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> LoadVectorNonTemporal128(Vector128<byte> mask, byte* address);

		public static Vector<short> LoadVectorNonTemporal(Vector<short> mask, short* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVectorNonTemporal128(Vector128<short> mask, short* address);

		public static Vector<ushort> LoadVectorNonTemporal(Vector<ushort> mask, ushort* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVectorNonTemporal128(Vector128<ushort> mask, ushort* address);

		public static Vector<int> LoadVectorNonTemporal(Vector<int> mask, int* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorNonTemporal128(Vector128<int> mask, int* address);

		public static Vector<uint> LoadVectorNonTemporal(Vector<uint> mask, uint* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorNonTemporal128(Vector128<uint> mask, uint* address);

		public static Vector<long> LoadVectorNonTemporal(Vector<long> mask, long* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorNonTemporal128(Vector128<long> mask, long* address);

		public static Vector<ulong> LoadVectorNonTemporal(Vector<ulong> mask, ulong* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorNonTemporal128(Vector128<ulong> mask, ulong* address);

		public static Vector<float> LoadVectorNonTemporal(Vector<float> mask, float* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> LoadVectorNonTemporal128(Vector128<float> mask, float* address);

		public static Vector<double> LoadVectorNonTemporal(Vector<double> mask, double* address) => LoadVectorNonTemporal128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_ldnt1_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> LoadVectorNonTemporal128(Vector128<double> mask, double* address);

		/// <summary>Writes the elements whose mask is true; the memory of the others is not touched.</summary>
		public static void StoreAndZip(Vector<sbyte> mask, sbyte* address, Vector<sbyte> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_s8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<sbyte> mask, sbyte* address, Vector128<sbyte> data);

		public static void StoreAndZip(Vector<byte> mask, byte* address, Vector<byte> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_u8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<byte> mask, byte* address, Vector128<byte> data);

		public static void StoreAndZip(Vector<short> mask, short* address, Vector<short> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_s16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<short> mask, short* address, Vector128<short> data);

		public static void StoreAndZip(Vector<ushort> mask, ushort* address, Vector<ushort> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_u16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<ushort> mask, ushort* address, Vector128<ushort> data);

		public static void StoreAndZip(Vector<int> mask, int* address, Vector<int> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_s32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<int> mask, int* address, Vector128<int> data);

		public static void StoreAndZip(Vector<uint> mask, uint* address, Vector<uint> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_u32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<uint> mask, uint* address, Vector128<uint> data);

		public static void StoreAndZip(Vector<long> mask, long* address, Vector<long> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_s64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<long> mask, long* address, Vector128<long> data);

		public static void StoreAndZip(Vector<ulong> mask, ulong* address, Vector<ulong> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_u64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<ulong> mask, ulong* address, Vector128<ulong> data);

		public static void StoreAndZip(Vector<float> mask, float* address, Vector<float> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_f32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<float> mask, float* address, Vector128<float> data);

		public static void StoreAndZip(Vector<double> mask, double* address, Vector<double> data) => StoreAndZip128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_st1_f64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<double> mask, double* address, Vector128<double> data);

		/// <summary>As <c>StoreAndZip</c>, for memory that is not read again soon.</summary>
		public static void StoreNonTemporal(Vector<sbyte> mask, sbyte* address, Vector<sbyte> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_s8", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<sbyte> mask, sbyte* address, Vector128<sbyte> data);

		public static void StoreNonTemporal(Vector<byte> mask, byte* address, Vector<byte> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_u8", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<byte> mask, byte* address, Vector128<byte> data);

		public static void StoreNonTemporal(Vector<short> mask, short* address, Vector<short> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_s16", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<short> mask, short* address, Vector128<short> data);

		public static void StoreNonTemporal(Vector<ushort> mask, ushort* address, Vector<ushort> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_u16", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<ushort> mask, ushort* address, Vector128<ushort> data);

		public static void StoreNonTemporal(Vector<int> mask, int* address, Vector<int> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_s32", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<int> mask, int* address, Vector128<int> data);

		public static void StoreNonTemporal(Vector<uint> mask, uint* address, Vector<uint> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_u32", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<uint> mask, uint* address, Vector128<uint> data);

		public static void StoreNonTemporal(Vector<long> mask, long* address, Vector<long> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_s64", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<long> mask, long* address, Vector128<long> data);

		public static void StoreNonTemporal(Vector<ulong> mask, ulong* address, Vector<ulong> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_u64", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<ulong> mask, ulong* address, Vector128<ulong> data);

		public static void StoreNonTemporal(Vector<float> mask, float* address, Vector<float> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_f32", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<float> mask, float* address, Vector128<float> data);

		public static void StoreNonTemporal(Vector<double> mask, double* address, Vector<double> data) => StoreNonTemporal128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sve_stnt1_f64", Header = "il2x_simd.h")]
		private static extern void StoreNonTemporal128(Vector128<double> mask, double* address, Vector128<double> data);

		// ---- All elements to one number ----
		/// <summary>The sum of all elements, as the first element of the result (of 64 bits for integers); the others are 0.</summary>
		public static Vector<long> AddAcross(Vector<sbyte> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_s8", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddAcross128(Vector128<sbyte> value);

		public static Vector<ulong> AddAcross(Vector<byte> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_u8", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddAcross128(Vector128<byte> value);

		public static Vector<long> AddAcross(Vector<short> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_s16", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddAcross128(Vector128<short> value);

		public static Vector<ulong> AddAcross(Vector<ushort> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddAcross128(Vector128<ushort> value);

		public static Vector<long> AddAcross(Vector<int> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_s32", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddAcross128(Vector128<int> value);

		public static Vector<ulong> AddAcross(Vector<uint> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_u32", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddAcross128(Vector128<uint> value);

		public static Vector<long> AddAcross(Vector<long> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddAcross128(Vector128<long> value);

		public static Vector<ulong> AddAcross(Vector<ulong> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddAcross128(Vector128<ulong> value);

		public static Vector<float> AddAcross(Vector<float> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> AddAcross128(Vector128<float> value);

		public static Vector<double> AddAcross(Vector<double> value) => AddAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_addv_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> AddAcross128(Vector128<double> value);

		/// <summary>The elements of <paramref name="value"/> added in their order, one after the other, to the first element of <paramref name="initial"/>.</summary>
		public static Vector<float> AddSequentialAcross(Vector<float> initial, Vector<float> value) => AddSequentialAcross128(initial.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_adda_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> AddSequentialAcross128(Vector128<float> initial, Vector128<float> value);

		public static Vector<double> AddSequentialAcross(Vector<double> initial, Vector<double> value) => AddSequentialAcross128(initial.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_adda_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> AddSequentialAcross128(Vector128<double> initial, Vector128<double> value);

		public static Vector<sbyte> AndAcross(Vector<sbyte> value) => AndAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_andv_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AndAcross128(Vector128<sbyte> value);

		public static Vector<byte> AndAcross(Vector<byte> value) => AndAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_andv_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AndAcross128(Vector128<byte> value);

		public static Vector<short> AndAcross(Vector<short> value) => AndAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_andv_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AndAcross128(Vector128<short> value);

		public static Vector<ushort> AndAcross(Vector<ushort> value) => AndAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_andv_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AndAcross128(Vector128<ushort> value);

		public static Vector<int> AndAcross(Vector<int> value) => AndAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_andv_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AndAcross128(Vector128<int> value);

		public static Vector<uint> AndAcross(Vector<uint> value) => AndAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_andv_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AndAcross128(Vector128<uint> value);

		public static Vector<long> AndAcross(Vector<long> value) => AndAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_andv_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AndAcross128(Vector128<long> value);

		public static Vector<ulong> AndAcross(Vector<ulong> value) => AndAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_andv_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AndAcross128(Vector128<ulong> value);

		/// <summary>The largest element, as the first element of the result; the others are 0.</summary>
		public static Vector<sbyte> MaxAcross(Vector<sbyte> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MaxAcross128(Vector128<sbyte> value);

		public static Vector<byte> MaxAcross(Vector<byte> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> MaxAcross128(Vector128<byte> value);

		public static Vector<short> MaxAcross(Vector<short> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MaxAcross128(Vector128<short> value);

		public static Vector<ushort> MaxAcross(Vector<ushort> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MaxAcross128(Vector128<ushort> value);

		public static Vector<int> MaxAcross(Vector<int> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MaxAcross128(Vector128<int> value);

		public static Vector<uint> MaxAcross(Vector<uint> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MaxAcross128(Vector128<uint> value);

		public static Vector<long> MaxAcross(Vector<long> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MaxAcross128(Vector128<long> value);

		public static Vector<ulong> MaxAcross(Vector<ulong> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MaxAcross128(Vector128<ulong> value);

		public static Vector<float> MaxAcross(Vector<float> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MaxAcross128(Vector128<float> value);

		public static Vector<double> MaxAcross(Vector<double> value) => MaxAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxv_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MaxAcross128(Vector128<double> value);

		public static Vector<float> MaxNumberAcross(Vector<float> value) => MaxNumberAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxnmv_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MaxNumberAcross128(Vector128<float> value);

		public static Vector<double> MaxNumberAcross(Vector<double> value) => MaxNumberAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_maxnmv_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MaxNumberAcross128(Vector128<double> value);

		/// <summary>The smallest element, as the first element of the result; the others are 0.</summary>
		public static Vector<sbyte> MinAcross(Vector<sbyte> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MinAcross128(Vector128<sbyte> value);

		public static Vector<byte> MinAcross(Vector<byte> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> MinAcross128(Vector128<byte> value);

		public static Vector<short> MinAcross(Vector<short> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MinAcross128(Vector128<short> value);

		public static Vector<ushort> MinAcross(Vector<ushort> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MinAcross128(Vector128<ushort> value);

		public static Vector<int> MinAcross(Vector<int> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MinAcross128(Vector128<int> value);

		public static Vector<uint> MinAcross(Vector<uint> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MinAcross128(Vector128<uint> value);

		public static Vector<long> MinAcross(Vector<long> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MinAcross128(Vector128<long> value);

		public static Vector<ulong> MinAcross(Vector<ulong> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MinAcross128(Vector128<ulong> value);

		public static Vector<float> MinAcross(Vector<float> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MinAcross128(Vector128<float> value);

		public static Vector<double> MinAcross(Vector<double> value) => MinAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minv_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MinAcross128(Vector128<double> value);

		public static Vector<float> MinNumberAcross(Vector<float> value) => MinNumberAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minnmv_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MinNumberAcross128(Vector128<float> value);

		public static Vector<double> MinNumberAcross(Vector<double> value) => MinNumberAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_minnmv_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MinNumberAcross128(Vector128<double> value);

		public static Vector<sbyte> OrAcross(Vector<sbyte> value) => OrAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orv_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> OrAcross128(Vector128<sbyte> value);

		public static Vector<byte> OrAcross(Vector<byte> value) => OrAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orv_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> OrAcross128(Vector128<byte> value);

		public static Vector<short> OrAcross(Vector<short> value) => OrAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orv_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> OrAcross128(Vector128<short> value);

		public static Vector<ushort> OrAcross(Vector<ushort> value) => OrAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orv_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> OrAcross128(Vector128<ushort> value);

		public static Vector<int> OrAcross(Vector<int> value) => OrAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orv_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> OrAcross128(Vector128<int> value);

		public static Vector<uint> OrAcross(Vector<uint> value) => OrAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orv_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> OrAcross128(Vector128<uint> value);

		public static Vector<long> OrAcross(Vector<long> value) => OrAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orv_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> OrAcross128(Vector128<long> value);

		public static Vector<ulong> OrAcross(Vector<ulong> value) => OrAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_orv_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> OrAcross128(Vector128<ulong> value);

		public static Vector<sbyte> XorAcross(Vector<sbyte> value) => XorAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eorv_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> XorAcross128(Vector128<sbyte> value);

		public static Vector<byte> XorAcross(Vector<byte> value) => XorAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eorv_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> XorAcross128(Vector128<byte> value);

		public static Vector<short> XorAcross(Vector<short> value) => XorAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eorv_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> XorAcross128(Vector128<short> value);

		public static Vector<ushort> XorAcross(Vector<ushort> value) => XorAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eorv_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> XorAcross128(Vector128<ushort> value);

		public static Vector<int> XorAcross(Vector<int> value) => XorAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eorv_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> XorAcross128(Vector128<int> value);

		public static Vector<uint> XorAcross(Vector<uint> value) => XorAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eorv_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> XorAcross128(Vector128<uint> value);

		public static Vector<long> XorAcross(Vector<long> value) => XorAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eorv_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> XorAcross128(Vector128<long> value);

		public static Vector<ulong> XorAcross(Vector<ulong> value) => XorAcross128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sve_eorv_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> XorAcross128(Vector128<ulong> value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSve, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
