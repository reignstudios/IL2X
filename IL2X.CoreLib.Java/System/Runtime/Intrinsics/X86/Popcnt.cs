using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Popcnt)]
	public abstract unsafe class Popcnt : Sse42
	{
		internal Popcnt() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static uint PopCount(uint value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Popcnt, Is64Bit = true)]
		public new abstract class X64 : Sse42.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static ulong PopCount(ulong value) => throw new PlatformNotSupportedException();
		}
	}
}
