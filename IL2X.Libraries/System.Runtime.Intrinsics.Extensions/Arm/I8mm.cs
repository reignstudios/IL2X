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
	public abstract class I8mm
	{
		internal I8mm() { }

		public static bool IsSupported => false;

		public static Vector128<int> DotProduct(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProduct(Vector64<int> addend, Vector64<byte> left, Vector64<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<byte> left, Vector64<sbyte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<byte> left, Vector128<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<byte> left, Vector64<sbyte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<sbyte> left, Vector128<byte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<sbyte> left, Vector64<byte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<sbyte> left, Vector128<byte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<sbyte> left, Vector64<byte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex) => throw new PlatformNotSupportedException();
		public static Vector128<int> MatrixMultiplyAdd(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector128<uint> MatrixMultiplyAdd(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right) => throw new PlatformNotSupportedException();
		public static Vector128<int> MatrixMultiplyAdd(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
