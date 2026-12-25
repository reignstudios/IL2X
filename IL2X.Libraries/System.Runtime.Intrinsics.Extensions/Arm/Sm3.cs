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
	public abstract class Sm3
	{
		internal Sm3() { }

		public static bool IsSupported => false;

		public static Vector128<uint> Ss1(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Tt1A(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Tt1B(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Tt2A(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Tt2B(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<uint> ScheduleUpdate0(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c) => throw new PlatformNotSupportedException();
		public static Vector128<uint> ScheduleUpdate1(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
