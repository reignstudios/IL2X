using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// AVX-NE-CONVERT: conversions of half precision and BFloat16 numbers in memory to floats, and of floats
	/// to BFloat16, for CPUs without AVX-512. .NET has no class for it. An extension: <see cref="IsSupported"/> is
	/// true in a build with --simd-extension avxneconvert, and without it the methods throw
	/// PlatformNotSupportedException.
	///
	/// A half precision or BFloat16 number is its 16 bits. The conversions raise no exception flags and go by
	/// their own rules, not by the mode of the thread.
	///
	/// Tested on x64 (Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.AvxNeConvert)]
	public abstract unsafe class AvxNeConvert : Avx2
	{
		internal AvxNeConvert() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>VBCSTNEBF162PS: one BFloat16 number in memory as a float in every element.</summary>
		[NativeExtern(NativeTarget.C, "_mm_bcstnebf16_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> BroadcastBFloat16ToVector128Single(ushort* address);

		/// <summary>VBCSTNESH2PS: one half precision number in memory as a float in every element.</summary>
		[NativeExtern(NativeTarget.C, "_mm_bcstnesh_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> BroadcastHalfToVector128Single(ushort* address);

		/// <summary>VCVTNEEBF162PS: of 8 BFloat16 numbers in memory those at even places, as floats.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm_cvtneebf16_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertEvenBFloat16ToVector128Single(ushort* address);

		/// <summary>VCVTNEOBF162PS: of 8 BFloat16 numbers in memory those at odd places, as floats.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm_cvtneobf16_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertOddBFloat16ToVector128Single(ushort* address);

		/// <summary>VCVTNEEPH2PS: of 8 half precision numbers in memory those at even places, as floats.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm_cvtneeph_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertEvenHalfToVector128Single(ushort* address);

		/// <summary>VCVTNEOPH2PS: of 8 half precision numbers in memory those at odd places, as floats.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm_cvtneoph_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertOddHalfToVector128Single(ushort* address);

		/// <summary>VCVTNEPS2BF16: the floats as BFloat16 numbers, rounded to the nearest in the low half, zeros above.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm_cvtneps_avx_pbh", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToBFloat16(Vector128<float> value);

		/// <summary>VBCSTNEBF162PS: one BFloat16 number in memory as a float in every element.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_bcstnebf16_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> BroadcastBFloat16ToVector256Single(ushort* address);

		/// <summary>VBCSTNESH2PS: one half precision number in memory as a float in every element.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_bcstnesh_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> BroadcastHalfToVector256Single(ushort* address);

		/// <summary>VCVTNEEBF162PS: of 16 BFloat16 numbers in memory those at even places, as floats.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm256_cvtneebf16_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertEvenBFloat16ToVector256Single(ushort* address);

		/// <summary>VCVTNEOBF162PS: of 16 BFloat16 numbers in memory those at odd places, as floats.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm256_cvtneobf16_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertOddBFloat16ToVector256Single(ushort* address);

		/// <summary>VCVTNEEPH2PS: of 16 half precision numbers in memory those at even places, as floats.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm256_cvtneeph_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertEvenHalfToVector256Single(ushort* address);

		/// <summary>VCVTNEOPH2PS: of 16 half precision numbers in memory those at odd places, as floats.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm256_cvtneoph_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertOddHalfToVector256Single(ushort* address);

		/// <summary>VCVTNEPS2BF16: the floats as BFloat16 numbers, rounded to the nearest.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm256_cvtneps_avx_pbh", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToBFloat16(Vector256<float> value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.AvxNeConvert, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
