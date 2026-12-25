using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// GFNI: arithmetic on bytes as elements of the field of 256 elements that AES uses, and a product of each
	/// byte with a matrix of bits. It is part of no level of --simd-level: IsSupported is true in a build with
	/// --simd-extension gfni, and without it the methods throw PlatformNotSupportedException. The classes V256
	/// and V512 are the same instructions on wider vectors: a build with the extension has V256 when it is for
	/// x86-64-v3 and V512 when it is for x86-64-v4.
	/// </summary>
	[InstructionSet(InstructionSet.Gfni)]
	public abstract unsafe class Gfni : Sse41
	{
		internal Gfni() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>Each byte of <paramref name="x"/> as a vector of 8 bits, multiplied by the matrix of 8 by 8 bits that the 64 bit element of <paramref name="a"/> it lies in holds, and then XORed with <paramref name="b"/>.</summary>
		[NativeExtern(NativeTarget.C, "_mm_gf2p8affine_epi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> GaloisFieldAffineTransform(Vector128<byte> x, Vector128<byte> a, [ConstantExpected] byte b);

		/// <summary>As <see cref="GaloisFieldAffineTransform"/>, of the inverse of each byte in the field of AES (0 stays 0).</summary>
		[NativeExtern(NativeTarget.C, "_mm_gf2p8affineinv_epi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> GaloisFieldAffineTransformInverse(Vector128<byte> x, Vector128<byte> a, [ConstantExpected] byte b);

		/// <summary>The product of the bytes as polynomials modulo the polynomial of AES (x^8 + x^4 + x^3 + x + 1).</summary>
		[NativeExtern(NativeTarget.C, "_mm_gf2p8mul_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> GaloisFieldMultiply(Vector128<byte> left, Vector128<byte> right);

		/// <summary>The instructions on 256 bit vectors.</summary>
		[InstructionSet(InstructionSet.GfniV256)]
		public abstract class V256
		{
			internal V256() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			/// <summary>Each byte of <paramref name="x"/> as a vector of 8 bits, multiplied by the matrix of 8 by 8 bits that the 64 bit element of <paramref name="a"/> it lies in holds, and then XORed with <paramref name="b"/>.</summary>
			[NativeExtern(NativeTarget.C, "_mm256_gf2p8affine_epi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> GaloisFieldAffineTransform(Vector256<byte> x, Vector256<byte> a, [ConstantExpected] byte b);

			/// <summary>As <see cref="GaloisFieldAffineTransform"/>, of the inverse of each byte in the field of AES (0 stays 0).</summary>
			[NativeExtern(NativeTarget.C, "_mm256_gf2p8affineinv_epi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> GaloisFieldAffineTransformInverse(Vector256<byte> x, Vector256<byte> a, [ConstantExpected] byte b);

			/// <summary>The product of the bytes as polynomials modulo the polynomial of AES (x^8 + x^4 + x^3 + x + 1).</summary>
			[NativeExtern(NativeTarget.C, "_mm256_gf2p8mul_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> GaloisFieldMultiply(Vector256<byte> left, Vector256<byte> right);
		}

		/// <summary>The instructions on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.GfniV512)]
		public abstract class V512
		{
			internal V512() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			/// <summary>Each byte of <paramref name="x"/> as a vector of 8 bits, multiplied by the matrix of 8 by 8 bits that the 64 bit element of <paramref name="a"/> it lies in holds, and then XORed with <paramref name="b"/>.</summary>
			[NativeExtern(NativeTarget.C, "_mm512_gf2p8affine_epi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector512<byte> GaloisFieldAffineTransform(Vector512<byte> x, Vector512<byte> a, [ConstantExpected] byte b);

			/// <summary>As <see cref="GaloisFieldAffineTransform"/>, of the inverse of each byte in the field of AES (0 stays 0).</summary>
			[NativeExtern(NativeTarget.C, "_mm512_gf2p8affineinv_epi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector512<byte> GaloisFieldAffineTransformInverse(Vector512<byte> x, Vector512<byte> a, [ConstantExpected] byte b);

			/// <summary>The product of the bytes as polynomials modulo the polynomial of AES (x^8 + x^4 + x^3 + x + 1).</summary>
			[NativeExtern(NativeTarget.C, "_mm512_gf2p8mul_epi8", Header = "il2x_simd.h")]
			public static extern Vector512<byte> GaloisFieldMultiply(Vector512<byte> left, Vector512<byte> right);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Gfni, Is64Bit = true)]
		public new abstract class X64 : Sse41.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
