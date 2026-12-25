using System;
using System.Diagnostics.CodeAnalysis;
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
	public abstract class HalfConvert
	{
		internal HalfConvert() { }

		public static bool IsSupported => false;

		public static Vector128<float> ConvertToSingle(Vector64<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector128<float> ConvertToSingleUpper(Vector128<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector64<ushort> ConvertToHalf(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToHalfUpper(Vector64<ushort> lower, Vector128<float> value) => throw new PlatformNotSupportedException();
		public static float ConvertToSingle(ushort value) => throw new PlatformNotSupportedException();
		public static ushort ConvertToHalf(float value) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
