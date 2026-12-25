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
	[InstructionSet(InstructionSet.ArmSha3)]
	public abstract class Sha512 : ArmBase
	{
		internal Sha512() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<ulong> HashUpdate1(Vector128<ulong> hash_ed, Vector128<ulong> hash_gf, Vector128<ulong> kwh_kwh2) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> HashUpdate2(Vector128<ulong> sum_ab, Vector128<ulong> hash_c_, Vector128<ulong> hash_ab) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> ScheduleUpdate0(Vector128<ulong> w0_1, Vector128<ulong> w2_) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> ScheduleUpdate1(Vector128<ulong> s01_s02, Vector128<ulong> w14_15, Vector128<ulong> w9_10) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSha3, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
