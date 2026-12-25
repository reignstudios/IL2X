using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// AVX-VNNI-INT16: products of 16 bit numbers added up into 32 bit numbers in one instruction, for the signs
	/// AVX-VNNI does not have (signed times unsigned, unsigned times signed, unsigned times unsigned).
	/// It is part of no level of --simd-level: IsSupported is true in a build with --simd-extension avxvnniint16, and
	/// without it the methods throw PlatformNotSupportedException.
	/// </summary>
	[InstructionSet(InstructionSet.AvxVnniInt16)]
	public abstract unsafe class AvxVnniInt16 : Avx2
	{
		internal AvxVnniInt16() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_dpwsud_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAdd(Vector128<int> addend, Vector128<short> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_dpwusd_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAdd(Vector128<int> addend, Vector128<ushort> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_dpwuud_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningAndAdd(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_dpwsuds_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAddSaturate(Vector128<int> addend, Vector128<short> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_dpwusds_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAddSaturate(Vector128<int> addend, Vector128<ushort> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_dpwuuds_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningAndAddSaturate(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpwsud_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAdd(Vector256<int> addend, Vector256<short> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpwusd_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAdd(Vector256<int> addend, Vector256<ushort> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpwuud_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> MultiplyWideningAndAdd(Vector256<uint> addend, Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpwsuds_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAddSaturate(Vector256<int> addend, Vector256<short> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpwusds_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAddSaturate(Vector256<int> addend, Vector256<ushort> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpwuuds_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> MultiplyWideningAndAddSaturate(Vector256<uint> addend, Vector256<ushort> left, Vector256<ushort> right);

		/// <summary>
		/// The instructions on 512 bit vectors. They are part of AVX10.2 and exist in no other form, and IL2X
		/// has no build with AVX10.2 (no test machine has such a CPU): IsSupported is false in every build and
		/// the methods throw PlatformNotSupportedException.
		/// </summary>
		[InstructionSet(InstructionSet.Avx10v2)]
		public abstract class V512
		{
			internal V512() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm512_dpwsud_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAdd(Vector512<int> addend, Vector512<short> left, Vector512<ushort> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpwusd_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAdd(Vector512<int> addend, Vector512<ushort> left, Vector512<short> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpwuud_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<uint> MultiplyWideningAndAdd(Vector512<uint> addend, Vector512<ushort> left, Vector512<ushort> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpwsuds_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAddSaturate(Vector512<int> addend, Vector512<short> left, Vector512<ushort> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpwusds_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAddSaturate(Vector512<int> addend, Vector512<ushort> left, Vector512<short> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpwuuds_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<uint> MultiplyWideningAndAddSaturate(Vector512<uint> addend, Vector512<ushort> left, Vector512<ushort> right);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.AvxVnniInt16, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
