using System;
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
	[InstructionSet(InstructionSet.ArmSvePmull128)]
	public abstract class SvePmull128 : ArmBase
	{
		internal SvePmull128() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector<ulong> PolynomialMultiplyWideningEven(Vector<ulong> left, Vector<ulong> right) => throw new PlatformNotSupportedException();
		public static Vector<ulong> PolynomialMultiplyWideningOdd(Vector<ulong> left, Vector<ulong> right) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSvePmull128, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
