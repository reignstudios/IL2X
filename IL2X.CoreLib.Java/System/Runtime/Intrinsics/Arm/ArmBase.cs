using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.ArmBase)]
	public abstract unsafe class ArmBase
	{
		internal ArmBase() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static int LeadingZeroCount(int value) => throw new PlatformNotSupportedException();
		public static int LeadingZeroCount(uint value) => throw new PlatformNotSupportedException();
		public static int LeadingZeroCount(nint value) => throw new PlatformNotSupportedException();
		public static int LeadingZeroCount(nuint value) => throw new PlatformNotSupportedException();
		public static int ReverseElementBits(int value) => throw new PlatformNotSupportedException();
		public static uint ReverseElementBits(uint value) => throw new PlatformNotSupportedException();
		public static nint ReverseElementBits(nint value) => throw new PlatformNotSupportedException();
		public static nuint ReverseElementBits(nuint value) => throw new PlatformNotSupportedException();
		public static void Yield() => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmBase, Is64Bit = true)]
		public abstract class Arm64
		{
			internal Arm64() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static int LeadingZeroCount(long value) => throw new PlatformNotSupportedException();
			public static int LeadingZeroCount(ulong value) => throw new PlatformNotSupportedException();
			public static int LeadingSignCount(int value) => throw new PlatformNotSupportedException();
			public static int LeadingSignCount(long value) => throw new PlatformNotSupportedException();
			public static int LeadingSignCount(nint value) => throw new PlatformNotSupportedException();
			public static long ReverseElementBits(long value) => throw new PlatformNotSupportedException();
			public static ulong ReverseElementBits(ulong value) => throw new PlatformNotSupportedException();
			public static long MultiplyHigh(long left, long right) => throw new PlatformNotSupportedException();
			public static ulong MultiplyHigh(ulong left, ulong right) => throw new PlatformNotSupportedException();
		}
	}
}
