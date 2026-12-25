using System;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.RiscV
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.RiscVZbc)]
	public abstract class Zbc
	{
		internal Zbc() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static ulong CarrylessMultiplyLow(ulong left, ulong right) => throw new PlatformNotSupportedException();
		public static ulong CarrylessMultiplyHigh(ulong left, ulong right) => throw new PlatformNotSupportedException();
		public static ulong CarrylessMultiplyReversed(ulong left, ulong right) => throw new PlatformNotSupportedException();
	}
}
