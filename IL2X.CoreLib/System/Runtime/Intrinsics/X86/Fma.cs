using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>FMA: multiplication and addition with a single rounding.</summary>
	[InstructionSet(InstructionSet.Fma)]
	public abstract unsafe class Fma : Avx
	{
		internal Fma() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_fmadd_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAdd(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm256_fmadd_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> MultiplyAdd(Vector256<float> a, Vector256<float> b, Vector256<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fmadd_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyAdd(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm256_fmadd_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> MultiplyAdd(Vector256<double> a, Vector256<double> b, Vector256<double> c);

		[NativeExtern(NativeTarget.C, "_mm_fmadd_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddScalar(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fmadd_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyAddScalar(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm_fmsub_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplySubtract(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm256_fmsub_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> MultiplySubtract(Vector256<float> a, Vector256<float> b, Vector256<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fmsub_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplySubtract(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm256_fmsub_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> MultiplySubtract(Vector256<double> a, Vector256<double> b, Vector256<double> c);

		[NativeExtern(NativeTarget.C, "_mm_fmsub_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplySubtractScalar(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fmsub_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplySubtractScalar(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm_fnmadd_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddNegated(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm256_fnmadd_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> MultiplyAddNegated(Vector256<float> a, Vector256<float> b, Vector256<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fnmadd_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyAddNegated(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm256_fnmadd_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> MultiplyAddNegated(Vector256<double> a, Vector256<double> b, Vector256<double> c);

		[NativeExtern(NativeTarget.C, "_mm_fnmadd_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddNegatedScalar(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fnmadd_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyAddNegatedScalar(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm_fnmsub_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplySubtractNegated(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm256_fnmsub_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> MultiplySubtractNegated(Vector256<float> a, Vector256<float> b, Vector256<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fnmsub_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplySubtractNegated(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm256_fnmsub_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> MultiplySubtractNegated(Vector256<double> a, Vector256<double> b, Vector256<double> c);

		[NativeExtern(NativeTarget.C, "_mm_fnmsub_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplySubtractNegatedScalar(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fnmsub_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplySubtractNegatedScalar(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm_fmaddsub_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddSubtract(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm256_fmaddsub_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> MultiplyAddSubtract(Vector256<float> a, Vector256<float> b, Vector256<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fmaddsub_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyAddSubtract(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm256_fmaddsub_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> MultiplyAddSubtract(Vector256<double> a, Vector256<double> b, Vector256<double> c);

		[NativeExtern(NativeTarget.C, "_mm_fmsubadd_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplySubtractAdd(Vector128<float> a, Vector128<float> b, Vector128<float> c);

		[NativeExtern(NativeTarget.C, "_mm256_fmsubadd_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> MultiplySubtractAdd(Vector256<float> a, Vector256<float> b, Vector256<float> c);

		[NativeExtern(NativeTarget.C, "_mm_fmsubadd_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplySubtractAdd(Vector128<double> a, Vector128<double> b, Vector128<double> c);

		[NativeExtern(NativeTarget.C, "_mm256_fmsubadd_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> MultiplySubtractAdd(Vector256<double> a, Vector256<double> b, Vector256<double> c);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Fma, Is64Bit = true)]
		public new abstract class X64 : Avx.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
