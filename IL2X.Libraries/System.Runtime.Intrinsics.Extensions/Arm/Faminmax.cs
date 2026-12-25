using System;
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
	public abstract class Faminmax
	{
		internal Faminmax() { }

		public static bool IsSupported => false;

		public static Vector128<float> AbsoluteMax(Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> AbsoluteMin(Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> AbsoluteMax(Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> AbsoluteMin(Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> AbsoluteMax(Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> AbsoluteMin(Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
