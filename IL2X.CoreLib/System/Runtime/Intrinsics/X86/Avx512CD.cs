using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>AVX-512 CD: conflict detection and counts of leading zero bits.</summary>
	[InstructionSet(InstructionSet.Avx512CD)]
	public abstract unsafe class Avx512CD : Avx512F
	{
		internal Avx512CD() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm512_lzcnt_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> LeadingZeroCount(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_lzcnt_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> LeadingZeroCount(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_lzcnt_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> LeadingZeroCount(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_lzcnt_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> LeadingZeroCount(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_conflict_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> DetectConflicts(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_conflict_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> DetectConflicts(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_conflict_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> DetectConflicts(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_conflict_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> DetectConflicts(Vector512<ulong> value);

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512CD)]
		public new abstract class VL : Avx512F.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm256_lzcnt_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> LeadingZeroCount(Vector256<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_lzcnt_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> LeadingZeroCount(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_lzcnt_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> LeadingZeroCount(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_lzcnt_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> LeadingZeroCount(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_conflict_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> DetectConflicts(Vector256<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_conflict_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> DetectConflicts(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_conflict_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> DetectConflicts(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_conflict_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> DetectConflicts(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_lzcnt_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> LeadingZeroCount(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_lzcnt_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> LeadingZeroCount(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_lzcnt_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> LeadingZeroCount(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_lzcnt_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> LeadingZeroCount(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_conflict_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> DetectConflicts(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_conflict_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> DetectConflicts(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_conflict_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> DetectConflicts(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_conflict_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> DetectConflicts(Vector128<ulong> value);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512CD, Is64Bit = true)]
		public new abstract class X64 : Avx512F.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
