using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// The class of this name of IL2X, for a program that runs on .NET: <c>IsSupported</c> is false, here and
	/// in the classes inside, and every method throws PlatformNotSupportedException, as the methods of the
	/// intrinsics classes of .NET do on a processor without the instructions. A program compiled with IL2X gets
	/// the class of its core library. (Written by a generator from that class.)
	/// </summary>
	public abstract class Vaes
	{
		internal Vaes() { }

		public static bool IsSupported => false;

		public static Vector256<byte> Decrypt(Vector256<byte> value, Vector256<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector256<byte> DecryptLast(Vector256<byte> value, Vector256<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector256<byte> Encrypt(Vector256<byte> value, Vector256<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector256<byte> EncryptLast(Vector256<byte> value, Vector256<byte> roundKey) => throw new PlatformNotSupportedException();

		public abstract class V512
		{
			internal V512() { }

			public static bool IsSupported => false;

			public static Vector512<byte> Decrypt(Vector512<byte> value, Vector512<byte> roundKey) => throw new PlatformNotSupportedException();
			public static Vector512<byte> DecryptLast(Vector512<byte> value, Vector512<byte> roundKey) => throw new PlatformNotSupportedException();
			public static Vector512<byte> Encrypt(Vector512<byte> value, Vector512<byte> roundKey) => throw new PlatformNotSupportedException();
			public static Vector512<byte> EncryptLast(Vector512<byte> value, Vector512<byte> roundKey) => throw new PlatformNotSupportedException();
		}

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
