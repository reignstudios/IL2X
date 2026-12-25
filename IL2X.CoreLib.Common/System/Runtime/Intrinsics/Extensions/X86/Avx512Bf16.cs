using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// AVX-512 BF16: BFloat16 numbers, which are the upper 16 bits of a float. .NET has no class for it.
	/// An extension: <see cref="IsSupported"/> is true in a build with --simd-extension avx512bf16, and without
	/// it the methods throw PlatformNotSupportedException.
	///
	/// A BFloat16 number is its 16 bits in a vector of ushort. The instructions go by their own rules and not by
	/// the mode of the thread: they round to the nearest, take a number below the smallest normal one for zero and
	/// give zero for a result that small.
	///
	/// Tested on x64 (Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.Avx512Bf16)]
	public abstract class Avx512Bf16 : Avx512BW
	{
		internal Avx512Bf16() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>VCVTNEPS2BF16: the floats as BFloat16 numbers, rounded to the nearest.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm512_cvtneps_pbh", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> ConvertToBFloat16(Vector512<float> value);

		/// <summary>VCVTNE2PS2BF16: the floats of two vectors as BFloat16 numbers of one.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm512_cvtne2ps_pbh", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ConvertToBFloat16(Vector512<float> lower, Vector512<float> upper);

		/// <summary>VDPBF16PS: the products of two pairs of BFloat16 numbers, added to a float.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm512_dpbf16_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> DotProduct(Vector512<float> addend, Vector512<ushort> left, Vector512<ushort> right);

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512Bf16)]
		public new abstract class VL : Avx512BW.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			/// <summary>VCVTNEPS2BF16: the floats as BFloat16 numbers, rounded to the nearest, in the low half, zeros above.</summary>
			[NativeExtern(NativeTarget.C, "il2x_mm_cvtneps_pbh", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToBFloat16(Vector128<float> value);

			/// <summary>VCVTNE2PS2BF16: the floats of two vectors as BFloat16 numbers of one.</summary>
			[NativeExtern(NativeTarget.C, "il2x_mm_cvtne2ps_pbh", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToBFloat16(Vector128<float> lower, Vector128<float> upper);

			/// <summary>VDPBF16PS: the products of two pairs of BFloat16 numbers, added to a float.</summary>
			[NativeExtern(NativeTarget.C, "il2x_mm_dpbf16_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> DotProduct(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

			/// <summary>VCVTNEPS2BF16: the floats as BFloat16 numbers, rounded to the nearest.</summary>
			[NativeExtern(NativeTarget.C, "il2x_mm256_cvtneps_pbh", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToBFloat16(Vector256<float> value);

			/// <summary>VCVTNE2PS2BF16: the floats of two vectors as BFloat16 numbers of one.</summary>
			[NativeExtern(NativeTarget.C, "il2x_mm256_cvtne2ps_pbh", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> ConvertToBFloat16(Vector256<float> lower, Vector256<float> upper);

			/// <summary>VDPBF16PS: the products of two pairs of BFloat16 numbers, added to a float.</summary>
			[NativeExtern(NativeTarget.C, "il2x_mm256_dpbf16_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> DotProduct(Vector256<float> addend, Vector256<ushort> left, Vector256<ushort> right);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512Bf16, Is64Bit = true)]
		public new abstract class X64 : Avx512BW.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
