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
	public abstract class Sm4
	{
		internal Sm4() { }

		public static bool IsSupported => false;

		public static Vector128<uint> KeyExpansion(Vector128<uint> keys, Vector128<uint> constants) => throw new PlatformNotSupportedException();
		public static Vector256<uint> KeyExpansion(Vector256<uint> keys, Vector256<uint> constants) => throw new PlatformNotSupportedException();
		public static Vector128<uint> FourRounds(Vector128<uint> state, Vector128<uint> roundKeys) => throw new PlatformNotSupportedException();
		public static Vector256<uint> FourRounds(Vector256<uint> state, Vector256<uint> roundKeys) => throw new PlatformNotSupportedException();

		public abstract class X64
		{
			internal X64() { }

			public static bool IsSupported => false;
		}
	}
}
