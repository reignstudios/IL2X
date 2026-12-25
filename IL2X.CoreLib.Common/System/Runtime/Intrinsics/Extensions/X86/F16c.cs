using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// F16C: the conversions between half precision numbers (16 bits) and floats. .NET has no class for it. It is
	/// part of the level x86-64-v3, as the psABI defines that level, so <see cref="IsSupported"/> is true in every
	/// build for x86-64-v3 or more, and below it the methods throw PlatformNotSupportedException.
	///
	/// A half precision number is its 16 bits in a vector of ushort. The mode of a conversion to half precision is
	/// 0 (to the nearest, ties to even), 1 (down), 2 (up), 3 (toward zero) or 4 (the mode of the thread).
	///
	/// Tested on x64 (Windows, Linux and macOS): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.F16c)]
	public abstract class F16c : Avx
	{
		internal F16c() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>VCVTPH2PS: the four low numbers as floats.</summary>
		[NativeExtern(NativeTarget.C, "_mm_cvtph_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToVector128Single(Vector128<ushort> value);

		/// <summary>VCVTPH2PS: the eight numbers as floats.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_cvtph_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertToVector256Single(Vector128<ushort> value);

		/// <summary>VCVTPS2PH: the four floats as half precision numbers in the low half, zeros above.</summary>
		[NativeExtern(NativeTarget.C, "_mm_cvtps_ph", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToVector128Half(Vector128<float> value, [ConstantExpected(Max = (byte)4)] byte mode);

		/// <summary>VCVTPS2PH: the eight floats as half precision numbers.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_cvtps_ph", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToVector128Half(Vector256<float> value, [ConstantExpected(Max = (byte)4)] byte mode);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.F16c, Is64Bit = true)]
		public new abstract class X64 : Avx.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
