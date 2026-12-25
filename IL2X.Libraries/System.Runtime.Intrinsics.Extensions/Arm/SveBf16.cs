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
	public abstract class SveBf16
	{
		internal SveBf16() { }

		public static bool IsSupported => false;

		public static Vector<float> DotProduct(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector<float> DotProductBySelectedPair(Vector<float> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<float> MatrixMultiplyAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector<float> MultiplyWideningEvenAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector<float> MultiplyWideningOddAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => throw new PlatformNotSupportedException();
		public static Vector<float> MultiplyWideningEvenBySelectedScalarAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<float> MultiplyWideningOddBySelectedScalarAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector<ushort> ConvertToBFloat16Even(Vector<float> value) => throw new PlatformNotSupportedException();
		public static Vector<ushort> ConvertToBFloat16Odd(Vector<ushort> even, Vector<float> value) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
