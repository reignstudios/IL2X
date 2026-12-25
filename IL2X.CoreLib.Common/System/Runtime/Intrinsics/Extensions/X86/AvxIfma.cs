using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// AVX-IFMA: the instructions of AVX-512 IFMA on 128 and 256 bit vectors, for CPUs without AVX-512.
	/// .NET has no class for it. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension avxifma, and without it the methods throw PlatformNotSupportedException.
	///
	/// Tested on x64 (Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.AvxIfma)]
	public abstract class AvxIfma : Avx2
	{
		internal AvxIfma() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>VPMADD52LUQ: the low 52 bits of the product of the low 52 bits of two numbers, added to a number of 64 bits.</summary>
		[NativeExtern(NativeTarget.C, "_mm_madd52lo_avx_epu64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyAdd52Low(Vector128<ulong> addend, Vector128<ulong> left, Vector128<ulong> right);

		/// <summary>VPMADD52HUQ: the high 52 bits of that product of 104 bits, added to a number of 64 bits.</summary>
		[NativeExtern(NativeTarget.C, "_mm_madd52hi_avx_epu64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyAdd52High(Vector128<ulong> addend, Vector128<ulong> left, Vector128<ulong> right);

		/// <summary>VPMADD52LUQ: the low 52 bits of the product of the low 52 bits of two numbers, added to a number of 64 bits.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_madd52lo_avx_epu64", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> MultiplyAdd52Low(Vector256<ulong> addend, Vector256<ulong> left, Vector256<ulong> right);

		/// <summary>VPMADD52HUQ: the high 52 bits of that product of 104 bits, added to a number of 64 bits.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_madd52hi_avx_epu64", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> MultiplyAdd52High(Vector256<ulong> addend, Vector256<ulong> left, Vector256<ulong> right);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.AvxIfma, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
