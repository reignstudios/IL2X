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
	public abstract class Sha512
	{
		internal Sha512() { }

		public static bool IsSupported => false;

		public static Vector128<ulong> HashUpdate1(Vector128<ulong> hash_ed, Vector128<ulong> hash_gf, Vector128<ulong> kwh_kwh2) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> HashUpdate2(Vector128<ulong> sum_ab, Vector128<ulong> hash_c_, Vector128<ulong> hash_ab) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> ScheduleUpdate0(Vector128<ulong> w0_1, Vector128<ulong> w2_) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> ScheduleUpdate1(Vector128<ulong> s01_s02, Vector128<ulong> w14_15, Vector128<ulong> w9_10) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
