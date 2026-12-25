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
	public abstract class Sha
	{
		internal Sha() { }

		public static bool IsSupported => false;

		public static Vector128<uint> Sha1MessageSchedule1(Vector128<uint> left, Vector128<uint> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha1MessageSchedule2(Vector128<uint> left, Vector128<uint> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha1NextE(Vector128<uint> state, Vector128<uint> message) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha1FourRounds(Vector128<uint> state, Vector128<uint> message, [ConstantExpected(Max = (byte)3)] byte function) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha256MessageSchedule1(Vector128<uint> left, Vector128<uint> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha256MessageSchedule2(Vector128<uint> left, Vector128<uint> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Sha256TwoRounds(Vector128<uint> state, Vector128<uint> other, Vector128<uint> messageAndConstants) => throw new PlatformNotSupportedException();

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
