using System;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The class of this name of IL2X, for a program that runs on .NET: <c>IsSupported</c> is false, here and
	/// in the classes inside, and every method throws PlatformNotSupportedException, as the methods of the
	/// intrinsics classes of .NET do on a processor without the instructions. A program compiled with IL2X gets
	/// the class of its core library. (Written by a generator from that class.)
	/// </summary>
	public abstract class SveAes
	{
		internal SveAes() { }

		public static bool IsSupported => false;

		public static Vector<byte> Decrypt(Vector<byte> value, Vector<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector<byte> Encrypt(Vector<byte> value, Vector<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector<byte> InverseMixColumns(Vector<byte> value) => throw new PlatformNotSupportedException();
		public static Vector<byte> MixColumns(Vector<byte> value) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
