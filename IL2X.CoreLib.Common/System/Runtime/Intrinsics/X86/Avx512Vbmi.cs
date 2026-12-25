using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>AVX-512 VBMI: permutations of bytes. It is part of no level of --simd-level (x86-64-v4 does not have it): IsSupported is true in a build with --simd-extension avx512vbmi, and without it the methods throw.</summary>
	[InstructionSet(InstructionSet.Avx512Vbmi)]
	public abstract unsafe class Avx512Vbmi : Avx512BW
	{
		internal Avx512Vbmi() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> PermuteVar64x8(Vector512<sbyte> left, Vector512<sbyte> control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> PermuteVar64x8(Vector512<byte> left, Vector512<byte> control);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> PermuteVar64x8x2(Vector512<sbyte> lower, Vector512<sbyte> indices, Vector512<sbyte> upper);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> PermuteVar64x8x2(Vector512<byte> lower, Vector512<byte> indices, Vector512<byte> upper);

		[NativeExtern(NativeTarget.C, "_mm512_multishift_epi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> MultiShift(Vector512<byte> control, Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_multishift_epi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> MultiShift(Vector512<sbyte> control, Vector512<long> value);

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512Vbmi)]
		public new abstract class VL : Avx512BW.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "il2x_mm256_permutexvar_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> PermuteVar32x8(Vector256<sbyte> left, Vector256<sbyte> control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_permutexvar_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> PermuteVar32x8(Vector256<byte> left, Vector256<byte> control);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> PermuteVar32x8x2(Vector256<sbyte> lower, Vector256<sbyte> indices, Vector256<sbyte> upper);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> PermuteVar32x8x2(Vector256<byte> lower, Vector256<byte> indices, Vector256<byte> upper);

			[NativeExtern(NativeTarget.C, "il2x_mm_permutexvar_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> PermuteVar16x8(Vector128<sbyte> left, Vector128<sbyte> control);

			[NativeExtern(NativeTarget.C, "il2x_mm_permutexvar_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> PermuteVar16x8(Vector128<byte> left, Vector128<byte> control);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> PermuteVar16x8x2(Vector128<sbyte> lower, Vector128<sbyte> indices, Vector128<sbyte> upper);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> PermuteVar16x8x2(Vector128<byte> lower, Vector128<byte> indices, Vector128<byte> upper);

			[NativeExtern(NativeTarget.C, "_mm_multishift_epi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> MultiShift(Vector128<byte> control, Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_multishift_epi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> MultiShift(Vector128<sbyte> control, Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_multishift_epi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> MultiShift(Vector256<byte> control, Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_multishift_epi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> MultiShift(Vector256<sbyte> control, Vector256<long> value);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512Vbmi, Is64Bit = true)]
		public new abstract class X64 : Avx512BW.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
