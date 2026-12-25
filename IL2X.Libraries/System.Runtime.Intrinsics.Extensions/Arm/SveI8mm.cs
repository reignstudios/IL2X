using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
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
	public abstract class SveI8mm
	{
		internal SveI8mm() { }

		public static bool IsSupported => false;

		public static Vector<int> DotProduct(Vector<int> addend, Vector<byte> left, Vector<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector<int> DotProduct(Vector<int> addend, Vector<sbyte> left, Vector<byte> right) => throw new PlatformNotSupportedException();
		public static Vector<int> DotProductBySelectedQuadruplet(Vector<int> addend, Vector<byte> left, Vector<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<int> DotProductBySelectedQuadruplet(Vector<int> addend, Vector<sbyte> left, Vector<byte> right, [ConstantExpected(Max = (byte)3)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<int> MatrixMultiplyAdd(Vector<int> addend, Vector<sbyte> left, Vector<sbyte> right) => throw new PlatformNotSupportedException();
		public static Vector<uint> MatrixMultiplyAdd(Vector<uint> addend, Vector<byte> left, Vector<byte> right) => throw new PlatformNotSupportedException();
		public static Vector<int> MatrixMultiplyAdd(Vector<int> addend, Vector<byte> left, Vector<sbyte> right) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
