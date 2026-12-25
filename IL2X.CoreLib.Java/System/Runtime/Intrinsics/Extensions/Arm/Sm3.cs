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
	[InstructionSet(InstructionSet.ArmSm4)]
	public abstract class Sm3 : ArmBase
	{
		internal Sm3() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<uint> Ss1(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Tt1A(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Tt1B(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Tt2A(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Tt2B(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<uint> ScheduleUpdate0(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c) => throw new PlatformNotSupportedException();
		public static Vector128<uint> ScheduleUpdate1(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSm4, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
