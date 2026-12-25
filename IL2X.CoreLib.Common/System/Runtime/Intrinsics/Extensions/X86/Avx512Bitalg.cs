using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// AVX-512 BITALG: the number of bits set in every byte and every 16 bit number, and the bit shuffle.
	/// .NET has no class for it. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension avx512bitalg, and without it the methods throw PlatformNotSupportedException.
	///
	/// Tested on x64 (Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.Avx512Bitalg)]
	public abstract class Avx512Bitalg : Avx512BW
	{
		internal Avx512Bitalg() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm512_popcnt_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> PopCount(Vector512<byte> value);

		[NativeExtern(NativeTarget.C, "_mm512_popcnt_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> PopCount(Vector512<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm512_popcnt_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> PopCount(Vector512<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_popcnt_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> PopCount(Vector512<ushort> value);

		/// <summary>VPSHUFBITQMB: for every byte of the indices, the bit of the 64 bit number at its place that the low six bits of the byte name. The result is a mask: all bits of a byte whose bit was 1.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm512_bitshuffle_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<byte> ShuffleBits(Vector512<ulong> value, Vector512<byte> indices);

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512Bitalg)]
		public new abstract class VL : Avx512BW.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm_popcnt_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> PopCount(Vector128<byte> value);

			[NativeExtern(NativeTarget.C, "_mm_popcnt_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> PopCount(Vector128<sbyte> value);

			[NativeExtern(NativeTarget.C, "_mm_popcnt_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> PopCount(Vector128<short> value);

			[NativeExtern(NativeTarget.C, "_mm_popcnt_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> PopCount(Vector128<ushort> value);

			/// <summary>VPSHUFBITQMB: for every byte of the indices, the bit of the 64 bit number at its place that the low six bits of the byte name. The result is a mask: all bits of a byte whose bit was 1.</summary>
			[NativeExtern(NativeTarget.C, "il2x_mm_bitshuffle_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ShuffleBits(Vector128<ulong> value, Vector128<byte> indices);

			[NativeExtern(NativeTarget.C, "_mm256_popcnt_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> PopCount(Vector256<byte> value);

			[NativeExtern(NativeTarget.C, "_mm256_popcnt_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> PopCount(Vector256<sbyte> value);

			[NativeExtern(NativeTarget.C, "_mm256_popcnt_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> PopCount(Vector256<short> value);

			[NativeExtern(NativeTarget.C, "_mm256_popcnt_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> PopCount(Vector256<ushort> value);

			/// <summary>VPSHUFBITQMB: for every byte of the indices, the bit of the 64 bit number at its place that the low six bits of the byte name. The result is a mask: all bits of a byte whose bit was 1.</summary>
			[NativeExtern(NativeTarget.C, "il2x_mm256_bitshuffle_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<byte> ShuffleBits(Vector256<ulong> value, Vector256<byte> indices);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512Bitalg, Is64Bit = true)]
		public new abstract class X64 : Avx512BW.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
