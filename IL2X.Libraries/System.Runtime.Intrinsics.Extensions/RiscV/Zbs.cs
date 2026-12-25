using System;

namespace System.Runtime.Intrinsics.Extensions.RiscV
{
	/// <summary>
	/// The class of this name of IL2X, for a program that runs on .NET: <c>IsSupported</c> is false, here and
	/// in the classes inside, and every method throws PlatformNotSupportedException, as the methods of the
	/// intrinsics classes of .NET do on a processor without the instructions. A program compiled with IL2X gets
	/// the class of its core library. (Written by a generator from that class.)
	/// </summary>
	public abstract class Zbs
	{
		internal Zbs() { }

		public static bool IsSupported => false;

		public static ulong BitClear(ulong value, int index) => throw new PlatformNotSupportedException();
		public static ulong BitExtract(ulong value, int index) => throw new PlatformNotSupportedException();
		public static ulong BitInvert(ulong value, int index) => throw new PlatformNotSupportedException();
		public static ulong BitSet(ulong value, int index) => throw new PlatformNotSupportedException();
	}
}
