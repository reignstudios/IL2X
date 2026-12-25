using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.ArmBf16)]
	public abstract class Bf16 : AdvSimd
	{
		internal Bf16() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<float> DotProduct(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> DotProductBySelectedPair(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector128<float> MatrixMultiplyAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningEvenAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningOddAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningEvenBySelectedScalarAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningOddBySelectedScalarAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector64<ushort> ConvertToBFloat16(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToBFloat16Lower(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToBFloat16Upper(Vector128<ushort> lower, Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertToSingle(Vector64<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertToSingleLower(Vector128<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertToSingleUpper(Vector128<ushort> value) => throw new PlatformNotSupportedException();
		public static ushort ConvertToBFloat16(float value) => throw new PlatformNotSupportedException();
		public static float ConvertToSingle(ushort value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmBf16, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
