using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// PCLMULQDQ: the product of two polynomials of 64 bits. It is part of no level of --simd-level: IsSupported is
	/// true in a build with --simd-extension pclmulqdq, and without it the methods throw
	/// PlatformNotSupportedException. The forms on 256 and 512 bit vectors (VPCLMULQDQ, the classes V256 and
	/// V512) are an extension of their own, --simd-extension vpclmulqdq: a build with it has this class and
	/// V256, and V512 when it is for x86-64-v4.
	/// </summary>
	[InstructionSet(InstructionSet.Pclmulqdq)]
	public abstract unsafe class Pclmulqdq : Sse2
	{
		internal Pclmulqdq() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>Bit 0 of <paramref name="control"/> picks the half of <paramref name="left"/>, bit 4 the half of <paramref name="right"/>.</summary>
		[NativeExtern(NativeTarget.C, "_mm_clmulepi64_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> CarrylessMultiply(Vector128<long> left, Vector128<long> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_clmulepi64_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> CarrylessMultiply(Vector128<ulong> left, Vector128<ulong> right, [ConstantExpected] byte control);

		/// <summary>The instruction on 256 bit vectors (VPCLMULQDQ): one product for each 128 bits, of the halves <paramref name="control"/> picks there.</summary>
		[InstructionSet(InstructionSet.PclmulqdqV256)]
		public abstract class V256
		{
			internal V256() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm256_clmulepi64_epi128", Header = "il2x_simd.h")]
			public static extern Vector256<long> CarrylessMultiply(Vector256<long> left, Vector256<long> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_clmulepi64_epi128", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> CarrylessMultiply(Vector256<ulong> left, Vector256<ulong> right, [ConstantExpected] byte control);
		}

		/// <summary>The instruction on 512 bit vectors (VPCLMULQDQ): one product for each 128 bits, of the halves <paramref name="control"/> picks there.</summary>
		[InstructionSet(InstructionSet.PclmulqdqV512)]
		public abstract class V512
		{
			internal V512() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm512_clmulepi64_epi128", Header = "il2x_simd.h")]
			public static extern Vector512<long> CarrylessMultiply(Vector512<long> left, Vector512<long> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm512_clmulepi64_epi128", Header = "il2x_simd.h")]
			public static extern Vector512<ulong> CarrylessMultiply(Vector512<ulong> left, Vector512<ulong> right, [ConstantExpected] byte control);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Pclmulqdq, Is64Bit = true)]
		public new abstract class X64 : Sse2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
