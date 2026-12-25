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
	[InstructionSet(InstructionSet.ArmI8mm)]
	public abstract class I8mm : AdvSimd
	{
		internal I8mm() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<int> DotProduct(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProduct(Vector64<int> addend, Vector64<byte> left, Vector64<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<byte> left, Vector64<sbyte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<byte> left, Vector128<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<byte> left, Vector64<sbyte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<sbyte> left, Vector128<byte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<sbyte> left, Vector64<byte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<sbyte> left, Vector128<byte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<sbyte> left, Vector64<byte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector128<int> MatrixMultiplyAdd(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> MatrixMultiplyAdd(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right) => throw new PlatformNotSupportedException();
		public static Vector128<int> MatrixMultiplyAdd(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmI8mm, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
