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
	[InstructionSet(InstructionSet.ArmFrintts)]
	public abstract class Frintts : AdvSimd
	{
		internal Frintts() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<float> RoundToInt32(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<double> RoundToInt32(Vector128<double> value) => throw new PlatformNotSupportedException();
		public static Vector64<float> RoundToInt32(Vector64<float> value) => throw new PlatformNotSupportedException();
		public static float RoundToInt32(float value) => throw new PlatformNotSupportedException();
		public static double RoundToInt32(double value) => throw new PlatformNotSupportedException();
		public static Vector128<float> RoundToInt32TowardZero(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<double> RoundToInt32TowardZero(Vector128<double> value) => throw new PlatformNotSupportedException();
		public static Vector64<float> RoundToInt32TowardZero(Vector64<float> value) => throw new PlatformNotSupportedException();
		public static float RoundToInt32TowardZero(float value) => throw new PlatformNotSupportedException();
		public static double RoundToInt32TowardZero(double value) => throw new PlatformNotSupportedException();
		public static Vector128<float> RoundToInt64(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<double> RoundToInt64(Vector128<double> value) => throw new PlatformNotSupportedException();
		public static Vector64<float> RoundToInt64(Vector64<float> value) => throw new PlatformNotSupportedException();
		public static float RoundToInt64(float value) => throw new PlatformNotSupportedException();
		public static double RoundToInt64(double value) => throw new PlatformNotSupportedException();
		public static Vector128<float> RoundToInt64TowardZero(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<double> RoundToInt64TowardZero(Vector128<double> value) => throw new PlatformNotSupportedException();
		public static Vector64<float> RoundToInt64TowardZero(Vector64<float> value) => throw new PlatformNotSupportedException();
		public static float RoundToInt64TowardZero(float value) => throw new PlatformNotSupportedException();
		public static double RoundToInt64TowardZero(double value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmFrintts, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
