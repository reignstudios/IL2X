using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Bmi1)]
	public abstract unsafe class Bmi1 : X86Base
	{
		internal Bmi1() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static uint AndNot(uint left, uint right) => throw new PlatformNotSupportedException();
		public static uint BitFieldExtract(uint value, byte start, byte length) => throw new PlatformNotSupportedException();
		public static uint BitFieldExtract(uint value, ushort control) => throw new PlatformNotSupportedException();
		public static uint ExtractLowestSetBit(uint value) => throw new PlatformNotSupportedException();
		public static uint GetMaskUpToLowestSetBit(uint value) => throw new PlatformNotSupportedException();
		public static uint ResetLowestSetBit(uint value) => throw new PlatformNotSupportedException();
		public static uint TrailingZeroCount(uint value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Bmi1, Is64Bit = true)]
		public new abstract class X64 : X86Base.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static ulong AndNot(ulong left, ulong right) => throw new PlatformNotSupportedException();
			public static ulong BitFieldExtract(ulong value, byte start, byte length) => throw new PlatformNotSupportedException();
			public static ulong BitFieldExtract(ulong value, ushort control) => throw new PlatformNotSupportedException();
			public static ulong ExtractLowestSetBit(ulong value) => throw new PlatformNotSupportedException();
			public static ulong GetMaskUpToLowestSetBit(ulong value) => throw new PlatformNotSupportedException();
			public static ulong ResetLowestSetBit(ulong value) => throw new PlatformNotSupportedException();
			public static ulong TrailingZeroCount(ulong value) => throw new PlatformNotSupportedException();
		}
	}
}
