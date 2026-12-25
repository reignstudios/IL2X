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
	[InstructionSet(InstructionSet.ArmSveBitperm)]
	public abstract class SveBitperm : ArmBase
	{
		internal SveBitperm() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector<byte> BitDeposit(Vector<byte> value, Vector<byte> mask) => throw new PlatformNotSupportedException();
		public static Vector<ushort> BitDeposit(Vector<ushort> value, Vector<ushort> mask) => throw new PlatformNotSupportedException();
		public static Vector<uint> BitDeposit(Vector<uint> value, Vector<uint> mask) => throw new PlatformNotSupportedException();
		public static Vector<ulong> BitDeposit(Vector<ulong> value, Vector<ulong> mask) => throw new PlatformNotSupportedException();
		public static Vector<byte> BitExtract(Vector<byte> value, Vector<byte> mask) => throw new PlatformNotSupportedException();
		public static Vector<ushort> BitExtract(Vector<ushort> value, Vector<ushort> mask) => throw new PlatformNotSupportedException();
		public static Vector<uint> BitExtract(Vector<uint> value, Vector<uint> mask) => throw new PlatformNotSupportedException();
		public static Vector<ulong> BitExtract(Vector<ulong> value, Vector<ulong> mask) => throw new PlatformNotSupportedException();
		public static Vector<byte> BitGroup(Vector<byte> value, Vector<byte> mask) => throw new PlatformNotSupportedException();
		public static Vector<ushort> BitGroup(Vector<ushort> value, Vector<ushort> mask) => throw new PlatformNotSupportedException();
		public static Vector<uint> BitGroup(Vector<uint> value, Vector<uint> mask) => throw new PlatformNotSupportedException();
		public static Vector<ulong> BitGroup(Vector<ulong> value, Vector<ulong> mask) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSveBitperm, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
