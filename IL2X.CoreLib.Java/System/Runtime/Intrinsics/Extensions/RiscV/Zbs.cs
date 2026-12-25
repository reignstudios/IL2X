using System;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.RiscV
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.RiscVZbs)]
	public abstract class Zbs
	{
		internal Zbs() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static ulong BitClear(ulong value, int index) => throw new PlatformNotSupportedException();
		public static ulong BitExtract(ulong value, int index) => throw new PlatformNotSupportedException();
		public static ulong BitInvert(ulong value, int index) => throw new PlatformNotSupportedException();
		public static ulong BitSet(ulong value, int index) => throw new PlatformNotSupportedException();
	}
}
