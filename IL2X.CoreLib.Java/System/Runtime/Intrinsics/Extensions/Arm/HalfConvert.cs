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
	[InstructionSet(InstructionSet.ArmHalfConvert)]
	public abstract class HalfConvert : ArmBase
	{
		internal HalfConvert() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<float> ConvertToSingle(Vector64<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertToSingleUpper(Vector128<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector64<ushort> ConvertToHalf(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToHalfUpper(Vector64<ushort> lower, Vector128<float> value) => throw new PlatformNotSupportedException();
		public static float ConvertToSingle(ushort value) => throw new PlatformNotSupportedException();
		public static ushort ConvertToHalf(float value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmHalfConvert, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
