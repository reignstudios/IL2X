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
	public abstract class Lut
	{
		internal Lut() { }

		public static bool IsSupported => false;

		public static Vector128<byte> Lookup2Bit(Vector128<byte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<sbyte> Lookup2Bit(Vector128<sbyte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> Lookup2Bit(Vector128<ushort> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)7)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<short> Lookup2Bit(Vector128<short> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)7)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<byte> Lookup4Bit(Vector128<byte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)1)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<sbyte> Lookup4Bit(Vector128<sbyte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)1)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> Lookup4Bit(Vector128<ushort> table0, Vector128<ushort> table1, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<short> Lookup4Bit(Vector128<short> table0, Vector128<short> table1, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
