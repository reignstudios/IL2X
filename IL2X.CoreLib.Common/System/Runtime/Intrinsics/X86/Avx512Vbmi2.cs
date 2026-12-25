using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// AVX-512 VBMI2: the bytes and the 16 bit numbers of a vector that a mask picks, moved together to its low
	/// end (compress) or spread from there to the places the mask picks (expand). It is part of no level of
	/// --simd-level: IsSupported is true in a build with --simd-extension avx512vbmi2, and without it the methods
	/// throw PlatformNotSupportedException.
	///
	/// A mask is a vector, as in .NET, and an element of it counts by its top bit: the instruction takes the
	/// mask in a mask register, which is made of those bits (il2x_simd.h).
	/// </summary>
	[InstructionSet(InstructionSet.Avx512Vbmi2)]
	public abstract unsafe class Avx512Vbmi2 : Avx512Vbmi
	{
		internal Avx512Vbmi2() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Compress(Vector512<byte> merge, Vector512<byte> mask, Vector512<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> Compress(Vector512<short> merge, Vector512<short> mask, Vector512<short> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> Compress(Vector512<sbyte> merge, Vector512<sbyte> mask, Vector512<sbyte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Compress(Vector512<ushort> merge, Vector512<ushort> mask, Vector512<ushort> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_epi8", Header = "il2x_simd.h")]
		public static extern void CompressStore(byte* address, Vector512<byte> mask, Vector512<byte> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_epi16", Header = "il2x_simd.h")]
		public static extern void CompressStore(short* address, Vector512<short> mask, Vector512<short> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_epi8", Header = "il2x_simd.h")]
		public static extern void CompressStore(sbyte* address, Vector512<sbyte> mask, Vector512<sbyte> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_epi16", Header = "il2x_simd.h")]
		public static extern void CompressStore(ushort* address, Vector512<ushort> mask, Vector512<ushort> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Expand(Vector512<byte> merge, Vector512<byte> mask, Vector512<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> Expand(Vector512<short> merge, Vector512<short> mask, Vector512<short> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> Expand(Vector512<sbyte> merge, Vector512<sbyte> mask, Vector512<sbyte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Expand(Vector512<ushort> merge, Vector512<ushort> mask, Vector512<ushort> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> ExpandLoad(byte* address, Vector512<byte> mask, Vector512<byte> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ExpandLoad(short* address, Vector512<short> mask, Vector512<short> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> ExpandLoad(sbyte* address, Vector512<sbyte> mask, Vector512<sbyte> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ExpandLoad(ushort* address, Vector512<ushort> mask, Vector512<ushort> merge);

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512Vbmi2)]
		public new abstract class VL : Avx512Vbmi.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> Compress(Vector128<byte> merge, Vector128<byte> mask, Vector128<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> Compress(Vector128<short> merge, Vector128<short> mask, Vector128<short> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> Compress(Vector128<sbyte> merge, Vector128<sbyte> mask, Vector128<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> Compress(Vector128<ushort> merge, Vector128<ushort> mask, Vector128<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_epi8", Header = "il2x_simd.h")]
			public static extern void CompressStore(byte* address, Vector128<byte> mask, Vector128<byte> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_epi16", Header = "il2x_simd.h")]
			public static extern void CompressStore(short* address, Vector128<short> mask, Vector128<short> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_epi8", Header = "il2x_simd.h")]
			public static extern void CompressStore(sbyte* address, Vector128<sbyte> mask, Vector128<sbyte> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_epi16", Header = "il2x_simd.h")]
			public static extern void CompressStore(ushort* address, Vector128<ushort> mask, Vector128<ushort> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> Expand(Vector128<byte> merge, Vector128<byte> mask, Vector128<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> Expand(Vector128<short> merge, Vector128<short> mask, Vector128<short> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> Expand(Vector128<sbyte> merge, Vector128<sbyte> mask, Vector128<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> Expand(Vector128<ushort> merge, Vector128<ushort> mask, Vector128<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ExpandLoad(byte* address, Vector128<byte> mask, Vector128<byte> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ExpandLoad(short* address, Vector128<short> mask, Vector128<short> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ExpandLoad(sbyte* address, Vector128<sbyte> mask, Vector128<sbyte> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ExpandLoad(ushort* address, Vector128<ushort> mask, Vector128<ushort> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> Compress(Vector256<byte> merge, Vector256<byte> mask, Vector256<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> Compress(Vector256<short> merge, Vector256<short> mask, Vector256<short> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> Compress(Vector256<sbyte> merge, Vector256<sbyte> mask, Vector256<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> Compress(Vector256<ushort> merge, Vector256<ushort> mask, Vector256<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_epi8", Header = "il2x_simd.h")]
			public static extern void CompressStore(byte* address, Vector256<byte> mask, Vector256<byte> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_epi16", Header = "il2x_simd.h")]
			public static extern void CompressStore(short* address, Vector256<short> mask, Vector256<short> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_epi8", Header = "il2x_simd.h")]
			public static extern void CompressStore(sbyte* address, Vector256<sbyte> mask, Vector256<sbyte> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_epi16", Header = "il2x_simd.h")]
			public static extern void CompressStore(ushort* address, Vector256<ushort> mask, Vector256<ushort> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> Expand(Vector256<byte> merge, Vector256<byte> mask, Vector256<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> Expand(Vector256<short> merge, Vector256<short> mask, Vector256<short> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> Expand(Vector256<sbyte> merge, Vector256<sbyte> mask, Vector256<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> Expand(Vector256<ushort> merge, Vector256<ushort> mask, Vector256<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> ExpandLoad(byte* address, Vector256<byte> mask, Vector256<byte> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> ExpandLoad(short* address, Vector256<short> mask, Vector256<short> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> ExpandLoad(sbyte* address, Vector256<sbyte> mask, Vector256<sbyte> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> ExpandLoad(ushort* address, Vector256<ushort> mask, Vector256<ushort> merge);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512Vbmi2, Is64Bit = true)]
		public new abstract class X64 : Avx512Vbmi.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
