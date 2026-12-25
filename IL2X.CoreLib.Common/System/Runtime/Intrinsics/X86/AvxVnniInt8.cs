using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// AVX-VNNI-INT8: products of bytes added up into 32 bit numbers in one instruction, for the signs AVX-VNNI
	/// does not have (signed times signed, signed times unsigned, unsigned times unsigned).
	/// It is part of no level of --simd-level: IsSupported is true in a build with --simd-extension avxvnniint8, and
	/// without it the methods throw PlatformNotSupportedException.
	/// </summary>
	[InstructionSet(InstructionSet.AvxVnniInt8)]
	public abstract unsafe class AvxVnniInt8 : Avx2
	{
		internal AvxVnniInt8() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_dpbsud_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAdd(Vector128<int> addend, Vector128<sbyte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_dpbssd_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAdd(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_dpbuud_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningAndAdd(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_dpbsuds_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAddSaturate(Vector128<int> addend, Vector128<sbyte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_dpbssds_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningAndAddSaturate(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_dpbuuds_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningAndAddSaturate(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpbsud_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAdd(Vector256<int> addend, Vector256<sbyte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpbssd_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAdd(Vector256<int> addend, Vector256<sbyte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpbuud_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> MultiplyWideningAndAdd(Vector256<uint> addend, Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpbsuds_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAddSaturate(Vector256<int> addend, Vector256<sbyte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpbssds_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> MultiplyWideningAndAddSaturate(Vector256<int> addend, Vector256<sbyte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm256_dpbuuds_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> MultiplyWideningAndAddSaturate(Vector256<uint> addend, Vector256<byte> left, Vector256<byte> right);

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

			[NativeExtern(NativeTarget.C, "_mm512_dpbsud_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAdd(Vector512<int> addend, Vector512<sbyte> left, Vector512<byte> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpbssd_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAdd(Vector512<int> addend, Vector512<sbyte> left, Vector512<sbyte> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpbuud_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<uint> MultiplyWideningAndAdd(Vector512<uint> addend, Vector512<byte> left, Vector512<byte> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpbsuds_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAddSaturate(Vector512<int> addend, Vector512<sbyte> left, Vector512<byte> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpbssds_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<int> MultiplyWideningAndAddSaturate(Vector512<int> addend, Vector512<sbyte> left, Vector512<sbyte> right);

			[NativeExtern(NativeTarget.C, "_mm512_dpbuuds_epi32", Header = "il2x_simd.h")]
			public static extern Vector512<uint> MultiplyWideningAndAddSaturate(Vector512<uint> addend, Vector512<byte> left, Vector512<byte> right);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.AvxVnniInt8, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
