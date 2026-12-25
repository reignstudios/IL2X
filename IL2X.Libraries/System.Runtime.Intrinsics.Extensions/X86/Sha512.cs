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
	public abstract class Sha512
	{
		internal Sha512() { }

		public static bool IsSupported => false;

		public static Vector256<ulong> MessageSchedule1(Vector256<ulong> left, Vector128<ulong> right) => throw new PlatformNotSupportedException();
		public static Vector256<ulong> MessageSchedule2(Vector256<ulong> left, Vector256<ulong> right) => throw new PlatformNotSupportedException();
		public static Vector256<ulong> TwoRounds(Vector256<ulong> state, Vector256<ulong> other, Vector128<ulong> messageAndConstants) => throw new PlatformNotSupportedException();

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
