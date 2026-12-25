using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.AvxNeConvert)]
	public abstract unsafe class AvxNeConvert : Avx2
	{
		internal AvxNeConvert() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<float> BroadcastBFloat16ToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> BroadcastHalfToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertEvenBFloat16ToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertOddBFloat16ToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertEvenHalfToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertOddHalfToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToBFloat16(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector256<float> BroadcastBFloat16ToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> BroadcastHalfToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertEvenBFloat16ToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertOddBFloat16ToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertEvenHalfToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertOddHalfToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToBFloat16(Vector256<float> value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.AvxNeConvert, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
