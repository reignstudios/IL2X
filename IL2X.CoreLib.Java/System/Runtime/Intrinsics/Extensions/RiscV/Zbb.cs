using System;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.RiscV
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.RiscVZbb)]
	public abstract class Zbb
	{
		internal Zbb() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static ulong AndNot(ulong value, ulong mask) => throw new PlatformNotSupportedException();
		public static ulong OrNot(ulong value, ulong mask) => throw new PlatformNotSupportedException();
		public static ulong XorNot(ulong left, ulong right) => throw new PlatformNotSupportedException();
		public static int LeadingZeroCount(ulong value) => throw new PlatformNotSupportedException();
		public static int LeadingZeroCount(uint value) => throw new PlatformNotSupportedException();
		public static int TrailingZeroCount(ulong value) => throw new PlatformNotSupportedException();
		public static int TrailingZeroCount(uint value) => throw new PlatformNotSupportedException();
		public static int PopCount(ulong value) => throw new PlatformNotSupportedException();
		public static int PopCount(uint value) => throw new PlatformNotSupportedException();
		public static long Max(long left, long right) => throw new PlatformNotSupportedException();
		public static ulong Max(ulong left, ulong right) => throw new PlatformNotSupportedException();
		public static long Min(long left, long right) => throw new PlatformNotSupportedException();
		public static ulong Min(ulong left, ulong right) => throw new PlatformNotSupportedException();
		public static long SignExtendByte(ulong value) => throw new PlatformNotSupportedException();
		public static long SignExtendHalfword(ulong value) => throw new PlatformNotSupportedException();
		public static ulong ZeroExtendHalfword(ulong value) => throw new PlatformNotSupportedException();
		public static ulong RotateLeft(ulong value, int count) => throw new PlatformNotSupportedException();
		public static uint RotateLeft(uint value, int count) => throw new PlatformNotSupportedException();
		public static ulong RotateRight(ulong value, int count) => throw new PlatformNotSupportedException();
		public static uint RotateRight(uint value, int count) => throw new PlatformNotSupportedException();
		public static ulong OrCombineBytes(ulong value) => throw new PlatformNotSupportedException();
		public static ulong ReverseBytes(ulong value) => throw new PlatformNotSupportedException();
	}
}
