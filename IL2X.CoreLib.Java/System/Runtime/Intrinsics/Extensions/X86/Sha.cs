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
	[InstructionSet(InstructionSet.X86Sha)]
	public abstract class Sha : Sse2
	{
		internal Sha() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<uint> Sha1MessageSchedule1(Vector128<uint> left, Vector128<uint> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha1MessageSchedule2(Vector128<uint> left, Vector128<uint> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha1NextE(Vector128<uint> state, Vector128<uint> message) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha1FourRounds(Vector128<uint> state, Vector128<uint> message, [ConstantExpected(Max = (byte)3)] byte function) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha256MessageSchedule1(Vector128<uint> left, Vector128<uint> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha256MessageSchedule2(Vector128<uint> left, Vector128<uint> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha256TwoRounds(Vector128<uint> state, Vector128<uint> other, Vector128<uint> messageAndConstants) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.X86Sha, Is64Bit = true)]
		public new abstract class X64 : Sse2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
