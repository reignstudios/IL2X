using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Sse42)]
	public abstract unsafe class Sse42 : Sse41
	{
		internal Sse42() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<long> CompareGreaterThan(Vector128<long> left, Vector128<long> right) => throw new PlatformNotSupportedException();
		public static uint Crc32(uint crc, byte data) => throw new PlatformNotSupportedException();
		public static uint Crc32(uint crc, ushort data) => throw new PlatformNotSupportedException();
		public static uint Crc32(uint crc, uint data) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Sse42, Is64Bit = true)]
		public new abstract class X64 : Sse41.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static ulong Crc32(ulong crc, ulong data) => throw new PlatformNotSupportedException();
		}
	}
}
