using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Bmi2)]
	public abstract unsafe class Bmi2 : X86Base
	{
		internal Bmi2() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static uint ZeroHighBits(uint value, uint index) => throw new PlatformNotSupportedException();
		public static uint ParallelBitDeposit(uint value, uint mask) => throw new PlatformNotSupportedException();
		public static uint ParallelBitExtract(uint value, uint mask) => throw new PlatformNotSupportedException();
		public static uint MultiplyNoFlags(uint left, uint right) => throw new PlatformNotSupportedException();
		public static uint MultiplyNoFlags(uint left, uint right, uint* low) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Bmi2, Is64Bit = true)]
		public new abstract class X64 : X86Base.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static ulong ZeroHighBits(ulong value, ulong index) => throw new PlatformNotSupportedException();
			public static ulong ParallelBitDeposit(ulong value, ulong mask) => throw new PlatformNotSupportedException();
			public static ulong ParallelBitExtract(ulong value, ulong mask) => throw new PlatformNotSupportedException();
			public static ulong MultiplyNoFlags(ulong left, ulong right) => throw new PlatformNotSupportedException();
			public static ulong MultiplyNoFlags(ulong left, ulong right, ulong* low) => throw new PlatformNotSupportedException();
		}
	}
}
