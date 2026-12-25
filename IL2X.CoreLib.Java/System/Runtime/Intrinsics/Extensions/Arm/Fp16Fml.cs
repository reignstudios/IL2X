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
	[InstructionSet(InstructionSet.ArmFp16Fml)]
	public abstract class Fp16Fml : ArmBase
	{
		internal Fp16Fml() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<float> MultiplyWideningLowerAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningLowerAndSubtract(Vector128<float> minuend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningUpperAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningUpperAndSubtract(Vector128<float> minuend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> MultiplyWideningLowerAndAdd(Vector64<float> addend, Vector64<ushort> left, Vector64<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> MultiplyWideningLowerAndSubtract(Vector64<float> minuend, Vector64<ushort> left, Vector64<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> MultiplyWideningUpperAndAdd(Vector64<float> addend, Vector64<ushort> left, Vector64<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> MultiplyWideningUpperAndSubtract(Vector64<float> minuend, Vector64<ushort> left, Vector64<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningLowerBySelectedScalarAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningLowerBySelectedScalarAndSubtract(Vector128<float> minuend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningUpperBySelectedScalarAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyWideningUpperBySelectedScalarAndSubtract(Vector128<float> minuend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmFp16Fml, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
