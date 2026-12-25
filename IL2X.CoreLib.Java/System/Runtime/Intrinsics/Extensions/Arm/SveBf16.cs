using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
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
	[InstructionSet(InstructionSet.ArmSveBf16)]
	public abstract class SveBf16 : ArmBase
	{
		internal SveBf16() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector<float> DotProduct(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector<float> DotProductBySelectedPair(Vector<float> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<float> MatrixMultiplyAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector<float> MultiplyWideningEvenAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector<float> MultiplyWideningOddAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector<float> MultiplyWideningEvenBySelectedScalarAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<float> MultiplyWideningOddBySelectedScalarAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<ushort> ConvertToBFloat16Even(Vector<float> value) => throw new PlatformNotSupportedException();
		public static Vector<ushort> ConvertToBFloat16Odd(Vector<ushort> even, Vector<float> value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSveBf16, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
