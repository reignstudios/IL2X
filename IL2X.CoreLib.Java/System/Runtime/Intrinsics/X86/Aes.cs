using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.X86Aes)]
	public abstract unsafe class Aes : Sse2
	{
		internal Aes() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<byte> Decrypt(Vector128<byte> value, Vector128<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector128<byte> DecryptLast(Vector128<byte> value, Vector128<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector128<byte> Encrypt(Vector128<byte> value, Vector128<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector128<byte> EncryptLast(Vector128<byte> value, Vector128<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector128<byte> InverseMixColumns(Vector128<byte> value) => throw new PlatformNotSupportedException();
		public static Vector128<byte> KeygenAssist(Vector128<byte> value, [ConstantExpected] byte control) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.X86Aes, Is64Bit = true)]
		public new abstract class X64 : Sse2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
