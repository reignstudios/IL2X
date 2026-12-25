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
	[InstructionSet(InstructionSet.ArmSveI8mm)]
	public abstract class SveI8mm : ArmBase
	{
		internal SveI8mm() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector<int> DotProduct(Vector<int> addend, Vector<byte> left, Vector<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector<int> DotProduct(Vector<int> addend, Vector<sbyte> left, Vector<byte> right) => throw new PlatformNotSupportedException();
		public static Vector<int> DotProductBySelectedQuadruplet(Vector<int> addend, Vector<byte> left, Vector<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<int> DotProductBySelectedQuadruplet(Vector<int> addend, Vector<sbyte> left, Vector<byte> right, [ConstantExpected(Max = (byte)3)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<int> MatrixMultiplyAdd(Vector<int> addend, Vector<sbyte> left, Vector<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector<uint> MatrixMultiplyAdd(Vector<uint> addend, Vector<byte> left, Vector<byte> right) => throw new PlatformNotSupportedException();
		public static Vector<int> MatrixMultiplyAdd(Vector<int> addend, Vector<byte> left, Vector<sbyte> right) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSveI8mm, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
