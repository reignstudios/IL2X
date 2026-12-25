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
	public abstract class Avx512Ifma
	{
		internal Avx512Ifma() { }

		public static bool IsSupported => false;

		public static Vector512<ulong> MultiplyAdd52Low(Vector512<ulong> addend, Vector512<ulong> left, Vector512<ulong> right) => throw new PlatformNotSupportedException();
		public static Vector512<ulong> MultiplyAdd52High(Vector512<ulong> addend, Vector512<ulong> left, Vector512<ulong> right) => throw new PlatformNotSupportedException();

		public abstract class VL
		{
			internal VL() { }

			public static bool IsSupported => false;

			public static Vector128<ulong> MultiplyAdd52Low(Vector128<ulong> addend, Vector128<ulong> left, Vector128<ulong> right) => throw new PlatformNotSupportedException();
			public static Vector128<ulong> MultiplyAdd52High(Vector128<ulong> addend, Vector128<ulong> left, Vector128<ulong> right) => throw new PlatformNotSupportedException();
			public static Vector256<ulong> MultiplyAdd52Low(Vector256<ulong> addend, Vector256<ulong> left, Vector256<ulong> right) => throw new PlatformNotSupportedException();
			public static Vector256<ulong> MultiplyAdd52High(Vector256<ulong> addend, Vector256<ulong> left, Vector256<ulong> right) => throw new PlatformNotSupportedException();
		}

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
