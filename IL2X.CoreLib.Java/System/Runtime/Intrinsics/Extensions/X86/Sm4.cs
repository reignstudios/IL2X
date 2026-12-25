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
	[InstructionSet(InstructionSet.X86Sm4)]
	public abstract class Sm4 : Avx2
	{
		internal Sm4() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<uint> KeyExpansion(Vector128<uint> keys, Vector128<uint> constants) => throw new PlatformNotSupportedException();
		public static Vector256<uint> KeyExpansion(Vector256<uint> keys, Vector256<uint> constants) => throw new PlatformNotSupportedException();
		public static Vector128<uint> FourRounds(Vector128<uint> state, Vector128<uint> roundKeys) => throw new PlatformNotSupportedException();
		public static Vector256<uint> FourRounds(Vector256<uint> state, Vector256<uint> roundKeys) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.X86Sm4, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
