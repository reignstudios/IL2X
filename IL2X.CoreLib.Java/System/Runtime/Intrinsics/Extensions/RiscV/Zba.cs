using System;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.RiscV
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.RiscVZba)]
	public abstract class Zba
	{
		internal Zba() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static ulong ShiftLeft1Add(ulong value, ulong addend) => throw new PlatformNotSupportedException();
		public static ulong ShiftLeft2Add(ulong value, ulong addend) => throw new PlatformNotSupportedException();
		public static ulong ShiftLeft3Add(ulong value, ulong addend) => throw new PlatformNotSupportedException();
		public static ulong AddUnsignedWord(uint value, ulong addend) => throw new PlatformNotSupportedException();
		public static ulong ShiftLeft1AddUnsignedWord(uint value, ulong addend) => throw new PlatformNotSupportedException();
		public static ulong ShiftLeft2AddUnsignedWord(uint value, ulong addend) => throw new PlatformNotSupportedException();
		public static ulong ShiftLeft3AddUnsignedWord(uint value, ulong addend) => throw new PlatformNotSupportedException();
		public static ulong ShiftLeftUnsignedWord(uint value, int count) => throw new PlatformNotSupportedException();
	}
}
