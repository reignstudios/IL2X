using System;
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
	[InstructionSet(InstructionSet.ArmFaminmax)]
	public abstract class Faminmax : AdvSimd
	{
		internal Faminmax() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<float> AbsoluteMax(Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> AbsoluteMin(Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> AbsoluteMax(Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> AbsoluteMin(Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> AbsoluteMax(Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> AbsoluteMin(Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmFaminmax, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
