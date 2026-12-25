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
	public abstract class F16c
	{
		internal F16c() { }

		public static bool IsSupported => false;

		public static Vector128<float> ConvertToVector128Single(Vector128<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertToVector256Single(Vector128<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToVector128Half(Vector128<float> value, [ConstantExpected(Max = (byte)4)] byte mode) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToVector128Half(Vector256<float> value, [ConstantExpected(Max = (byte)4)] byte mode) => throw new PlatformNotSupportedException();

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
