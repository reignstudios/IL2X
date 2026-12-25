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
	[InstructionSet(InstructionSet.X86Sha512)]
	public abstract class Sha512 : Avx2
	{
		internal Sha512() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector256<ulong> MessageSchedule1(Vector256<ulong> left, Vector128<ulong> right) => throw new PlatformNotSupportedException();
		public static Vector256<ulong> MessageSchedule2(Vector256<ulong> left, Vector256<ulong> right) => throw new PlatformNotSupportedException();
		public static Vector256<ulong> TwoRounds(Vector256<ulong> state, Vector256<ulong> other, Vector128<ulong> messageAndConstants) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.X86Sha512, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
