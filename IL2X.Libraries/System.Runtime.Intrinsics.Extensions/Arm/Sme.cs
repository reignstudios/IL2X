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
	public abstract class Sme
	{
		internal Sme() { }

		public static bool IsSupported => false;

		public static int StreamingVectorBits => throw new PlatformNotSupportedException();
		public static void MatrixMultiply(ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> destination, int rows, int inner, int columns) => throw new PlatformNotSupportedException();
		public static void MatrixMultiplyAdd(ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> destination, int rows, int inner, int columns) => throw new PlatformNotSupportedException();
		public static void AddOuterProduct(ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> destination) => throw new PlatformNotSupportedException();
		public static void SubtractOuterProduct(ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> destination) => throw new PlatformNotSupportedException();
		public static float DotProduct(ReadOnlySpan<float> left, ReadOnlySpan<float> right) => throw new PlatformNotSupportedException();
		public static double DotProduct(ReadOnlySpan<double> left, ReadOnlySpan<double> right) => throw new PlatformNotSupportedException();
		public static long DotProduct(ReadOnlySpan<sbyte> left, ReadOnlySpan<sbyte> right) => throw new PlatformNotSupportedException();
		public static ulong DotProduct(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right) => throw new PlatformNotSupportedException();
		public static long DotProduct(ReadOnlySpan<short> left, ReadOnlySpan<short> right) => throw new PlatformNotSupportedException();
		public static ulong DotProduct(ReadOnlySpan<ushort> left, ReadOnlySpan<ushort> right) => throw new PlatformNotSupportedException();

		public abstract class Arm64
		{
			internal Arm64() { }

			public static bool IsSupported => false;
		}
	}
}
