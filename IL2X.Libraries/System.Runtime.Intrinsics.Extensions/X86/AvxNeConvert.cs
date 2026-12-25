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
	public abstract unsafe class AvxNeConvert
	{
		internal AvxNeConvert() { }

		public static bool IsSupported => false;

		public static Vector128<float> BroadcastBFloat16ToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> BroadcastHalfToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertEvenBFloat16ToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertOddBFloat16ToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertEvenHalfToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertOddHalfToVector128Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToBFloat16(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector256<float> BroadcastBFloat16ToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> BroadcastHalfToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertEvenBFloat16ToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertOddBFloat16ToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertEvenHalfToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertOddHalfToVector256Single(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToBFloat16(Vector256<float> value) => throw new PlatformNotSupportedException();

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
