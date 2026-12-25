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
	public abstract class Avx512Bitalg
	{
		internal Avx512Bitalg() { }

		public static bool IsSupported => false;

		public static Vector512<byte> PopCount(Vector512<byte> value) => throw new PlatformNotSupportedException();
		public static Vector512<sbyte> PopCount(Vector512<sbyte> value) => throw new PlatformNotSupportedException();
		public static Vector512<short> PopCount(Vector512<short> value) => throw new PlatformNotSupportedException();
		public static Vector512<ushort> PopCount(Vector512<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector512<byte> ShuffleBits(Vector512<ulong> value, Vector512<byte> indices) => throw new PlatformNotSupportedException();

		public abstract class VL
		{
			internal VL() { }

			public static bool IsSupported => false;

			public static Vector128<byte> PopCount(Vector128<byte> value) => throw new PlatformNotSupportedException();
			public static Vector128<sbyte> PopCount(Vector128<sbyte> value) => throw new PlatformNotSupportedException();
			public static Vector128<short> PopCount(Vector128<short> value) => throw new PlatformNotSupportedException();
			public static Vector128<ushort> PopCount(Vector128<ushort> value) => throw new PlatformNotSupportedException();
			public static Vector128<byte> ShuffleBits(Vector128<ulong> value, Vector128<byte> indices) => throw new PlatformNotSupportedException();
			public static Vector256<byte> PopCount(Vector256<byte> value) => throw new PlatformNotSupportedException();
			public static Vector256<sbyte> PopCount(Vector256<sbyte> value) => throw new PlatformNotSupportedException();
			public static Vector256<short> PopCount(Vector256<short> value) => throw new PlatformNotSupportedException();
			public static Vector256<ushort> PopCount(Vector256<ushort> value) => throw new PlatformNotSupportedException();
			public static Vector256<byte> ShuffleBits(Vector256<ulong> value, Vector256<byte> indices) => throw new PlatformNotSupportedException();
		}

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
