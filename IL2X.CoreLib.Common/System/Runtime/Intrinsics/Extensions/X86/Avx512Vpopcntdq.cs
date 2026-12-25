using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// AVX-512 VPOPCNTDQ: the number of bits set in every 32 and every 64 bit number. .NET has no class for it.
	/// An extension: <see cref="IsSupported"/> is true in a build with --simd-extension avx512vpopcntdq, and
	/// without it the methods throw PlatformNotSupportedException.
	///
	/// Tested on x64 (Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.Avx512Vpopcntdq)]
	public abstract class Avx512Vpopcntdq : Avx512F
	{
		internal Avx512Vpopcntdq() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm512_popcnt_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> PopCount(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_popcnt_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> PopCount(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_popcnt_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> PopCount(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_popcnt_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> PopCount(Vector512<ulong> value);

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512Vpopcntdq)]
		public new abstract class VL : Avx512F.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm_popcnt_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> PopCount(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_popcnt_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> PopCount(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_popcnt_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> PopCount(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_popcnt_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> PopCount(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_popcnt_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> PopCount(Vector256<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_popcnt_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> PopCount(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_popcnt_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> PopCount(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_popcnt_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> PopCount(Vector256<ulong> value);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512Vpopcntdq, Is64Bit = true)]
		public new abstract class X64 : Avx512F.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
