using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// PCLMULQDQ: the product of two polynomials of 64 bits. It is part of no level of --simd: IsSupported is
	/// true in a build with --simd-extension pclmulqdq, and without it the methods throw
	/// PlatformNotSupportedException. The forms on 256 and 512 bit vectors (VPCLMULQDQ, the classes V256 and
	/// V512 of .NET) are instructions of their own, which IL2X does not have.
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

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Pclmulqdq, Is64Bit = true)]
		public new abstract class X64 : Sse2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
