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
	public abstract class Sm3
	{
		internal Sm3() { }

		public static bool IsSupported => false;

		public static Vector128<uint> MessageSchedule1(Vector128<uint> first, Vector128<uint> second, Vector128<uint> third) => throw new PlatformNotSupportedException();
		public static Vector128<uint> MessageSchedule2(Vector128<uint> first, Vector128<uint> second, Vector128<uint> third) => throw new PlatformNotSupportedException();
		public static Vector128<uint> TwoRounds(Vector128<uint> state, Vector128<uint> other, Vector128<uint> message, [ConstantExpected(Max = (byte)62)] byte round) => throw new PlatformNotSupportedException();

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
