using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// AVX-VNNI: products of bytes or of 16 bit numbers, added up into 32 bit numbers in one instruction. It is
	/// part of no level of --simd-level (x86-64-v3 does not have it): IsSupported is true in a build with
	/// --simd-extension avxvnni, and without it the methods throw PlatformNotSupportedException.
	/// </summary>
	[InstructionSet(InstructionSet.AvxVnni)]
	public abstract unsafe class AvxVnni : Avx2
	{
		internal AvxVnni() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_dpbusd_avx_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAdd(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_dpwssd_avx_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAdd(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpbusd_avx_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAdd(Vector256<int> addend, Vector256<byte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpwssd_avx_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAdd(Vector256<int> addend, Vector256<short> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "_mm_dpbusds_avx_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAddSaturate(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_dpwssds_avx_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAddSaturate(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpbusds_avx_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAddSaturate(Vector256<int> addend, Vector256<byte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpwssds_avx_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAddSaturate(Vector256<int> addend, Vector256<short> left, Vector256<short> right);

		/// <summary>
		/// The instructions on 512 bit vectors, which are AVX-512 VNNI: an extension of its own
		/// (--simd-extension avx512vnni, on top of x86-64-v4) that a CPU can have without AVX-VNNI and the
		/// reverse, so this class and the one around it are supported each on its own.
		/// </summary>
		[InstructionSet(InstructionSet.Avx512Vnni)]
		public abstract class V512
		{
			internal V512() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm512_dpbusd_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAdd(Vector512<int> addend, Vector512<byte> left, Vector512<sbyte> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpwssd_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAdd(Vector512<int> addend, Vector512<short> left, Vector512<short> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpbusds_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAddSaturate(Vector512<int> addend, Vector512<byte> left, Vector512<sbyte> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpwssds_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAddSaturate(Vector512<int> addend, Vector512<short> left, Vector512<short> right);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.AvxVnni, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
