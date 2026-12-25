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
	public abstract class SveBitperm
	{
		internal SveBitperm() { }

		public static bool IsSupported => false;

		public static Vector<byte> BitDeposit(Vector<byte> value, Vector<byte> mask) => throw new PlatformNotSupportedException();
		public static Vector<ushort> BitDeposit(Vector<ushort> value, Vector<ushort> mask) => throw new PlatformNotSupportedException();
		public static Vector<uint> BitDeposit(Vector<uint> value, Vector<uint> mask) => throw new PlatformNotSupportedException();
		public static Vector<ulong> BitDeposit(Vector<ulong> value, Vector<ulong> mask) => throw new PlatformNotSupportedException();
		public static Vector<byte> BitExtract(Vector<byte> value, Vector<byte> mask) => throw new PlatformNotSupportedException();
		public static Vector<ushort> BitExtract(Vector<ushort> value, Vector<ushort> mask) => throw new PlatformNotSupportedException();
		public static Vector<uint> BitExtract(Vector<uint> value, Vector<uint> mask) => throw new PlatformNotSupportedException();
		public static Vector<ulong> BitExtract(Vector<ulong> value, Vector<ulong> mask) => throw new PlatformNotSupportedException();
		public static Vector<byte> BitGroup(Vector<byte> value, Vector<byte> mask) => throw new PlatformNotSupportedException();
		public static Vector<ushort> BitGroup(Vector<ushort> value, Vector<ushort> mask) => throw new PlatformNotSupportedException();
		public static Vector<uint> BitGroup(Vector<uint> value, Vector<uint> mask) => throw new PlatformNotSupportedException();
		public static Vector<ulong> BitGroup(Vector<ulong> value, Vector<ulong> mask) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
