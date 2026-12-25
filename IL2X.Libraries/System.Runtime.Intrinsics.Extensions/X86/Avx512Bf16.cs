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
	public abstract class Avx512Bf16
	{
		internal Avx512Bf16() { }

		public static bool IsSupported => false;

		public static Vector256<ushort> ConvertToBFloat16(Vector512<float> value) => throw new PlatformNotSupportedException();
		public static Vector512<ushort> ConvertToBFloat16(Vector512<float> lower, Vector512<float> upper) => throw new PlatformNotSupportedException();
		public static Vector512<float> DotProduct(Vector512<float> addend, Vector512<ushort> left, Vector512<ushort> right) => throw new PlatformNotSupportedException();

		public abstract class VL
		{
			internal VL() { }

			public static bool IsSupported => false;

			public static Vector128<ushort> ConvertToBFloat16(Vector128<float> value) => throw new PlatformNotSupportedException();
			public static Vector128<ushort> ConvertToBFloat16(Vector128<float> lower, Vector128<float> upper) => throw new PlatformNotSupportedException();
			public static Vector128<float> DotProduct(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right) => throw new PlatformNotSupportedException();
			public static Vector128<ushort> ConvertToBFloat16(Vector256<float> value) => throw new PlatformNotSupportedException();
			public static Vector256<ushort> ConvertToBFloat16(Vector256<float> lower, Vector256<float> upper) => throw new PlatformNotSupportedException();
			public static Vector256<float> DotProduct(Vector256<float> addend, Vector256<ushort> left, Vector256<ushort> right) => throw new PlatformNotSupportedException();
		}

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
