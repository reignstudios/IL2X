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
	[InstructionSet(InstructionSet.ArmSveAes)]
	public abstract class SveAes : ArmBase
	{
		internal SveAes() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector<byte> Decrypt(Vector<byte> value, Vector<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector<byte> Encrypt(Vector<byte> value, Vector<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector<byte> InverseMixColumns(Vector<byte> value) => throw new PlatformNotSupportedException();
		public static Vector<byte> MixColumns(Vector<byte> value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSveAes, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
