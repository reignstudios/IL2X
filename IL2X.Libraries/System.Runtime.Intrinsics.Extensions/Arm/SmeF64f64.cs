using System;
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
	public abstract class SmeF64f64
	{
		internal SmeF64f64() { }

		public static bool IsSupported => false;

		public static void MatrixMultiply(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination, int rows, int inner, int columns) => throw new PlatformNotSupportedException();
		public static void MatrixMultiplyAdd(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination, int rows, int inner, int columns) => throw new PlatformNotSupportedException();
		public static void AddOuterProduct(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination) => throw new PlatformNotSupportedException();
		public static void SubtractOuterProduct(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
