using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Avx512Bf16)]
	public abstract class Avx512Bf16 : Avx512BW
	{
		internal Avx512Bf16() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector256<ushort> ConvertToBFloat16(Vector512<float> value) => throw new PlatformNotSupportedException();
		public static Vector512<ushort> ConvertToBFloat16(Vector512<float> lower, Vector512<float> upper) => throw new PlatformNotSupportedException();
		public static Vector512<float> DotProduct(Vector512<float> addend, Vector512<ushort> left, Vector512<ushort> right) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Avx512Bf16)]
		public new abstract class VL : Avx512BW.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static Vector128<ushort> ConvertToBFloat16(Vector128<float> value) => throw new PlatformNotSupportedException();
			public static Vector128<ushort> ConvertToBFloat16(Vector128<float> lower, Vector128<float> upper) => throw new PlatformNotSupportedException();
			public static Vector128<float> DotProduct(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
			public static Vector128<ushort> ConvertToBFloat16(Vector256<float> value) => throw new PlatformNotSupportedException();
			public static Vector256<ushort> ConvertToBFloat16(Vector256<float> lower, Vector256<float> upper) => throw new PlatformNotSupportedException();
			public static Vector256<float> DotProduct(Vector256<float> addend, Vector256<ushort> left, Vector256<ushort> right) => throw new PlatformNotSupportedException();
		}

		[InstructionSet(InstructionSet.Avx512Bf16, Is64Bit = true)]
		public new abstract class X64 : Avx512BW.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
