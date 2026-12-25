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
	[InstructionSet(InstructionSet.Vaes)]
	public abstract class Vaes : Avx2
	{
		internal Vaes() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector256<byte> Decrypt(Vector256<byte> value, Vector256<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector256<byte> DecryptLast(Vector256<byte> value, Vector256<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector256<byte> Encrypt(Vector256<byte> value, Vector256<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector256<byte> EncryptLast(Vector256<byte> value, Vector256<byte> roundKey) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.VaesV512)]
		public abstract class V512
		{
			internal V512() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static Vector512<byte> Decrypt(Vector512<byte> value, Vector512<byte> roundKey) => throw new PlatformNotSupportedException();
			public static Vector512<byte> DecryptLast(Vector512<byte> value, Vector512<byte> roundKey) => throw new PlatformNotSupportedException();
			public static Vector512<byte> Encrypt(Vector512<byte> value, Vector512<byte> roundKey) => throw new PlatformNotSupportedException();
			public static Vector512<byte> EncryptLast(Vector512<byte> value, Vector512<byte> roundKey) => throw new PlatformNotSupportedException();
		}

		[InstructionSet(InstructionSet.Vaes, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
