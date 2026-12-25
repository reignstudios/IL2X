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
	public abstract class Avx512Vpopcntdq
	{
		internal Avx512Vpopcntdq() { }

		public static bool IsSupported => false;

		public static Vector512<int> PopCount(Vector512<int> value) => throw new PlatformNotSupportedException();
		public static Vector512<uint> PopCount(Vector512<uint> value) => throw new PlatformNotSupportedException();
		public static Vector512<long> PopCount(Vector512<long> value) => throw new PlatformNotSupportedException();
		public static Vector512<ulong> PopCount(Vector512<ulong> value) => throw new PlatformNotSupportedException();

		public abstract class VL
		{
			internal VL() { }

			public static bool IsSupported => false;

			public static Vector128<int> PopCount(Vector128<int> value) => throw new PlatformNotSupportedException();
			public static Vector128<uint> PopCount(Vector128<uint> value) => throw new PlatformNotSupportedException();
			public static Vector128<long> PopCount(Vector128<long> value) => throw new PlatformNotSupportedException();
			public static Vector128<ulong> PopCount(Vector128<ulong> value) => throw new PlatformNotSupportedException();
			public static Vector256<int> PopCount(Vector256<int> value) => throw new PlatformNotSupportedException();
			public static Vector256<uint> PopCount(Vector256<uint> value) => throw new PlatformNotSupportedException();
			public static Vector256<long> PopCount(Vector256<long> value) => throw new PlatformNotSupportedException();
			public static Vector256<ulong> PopCount(Vector256<ulong> value) => throw new PlatformNotSupportedException();
		}

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
