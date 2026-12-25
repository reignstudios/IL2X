using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.ArmSme2)]
	public abstract class Sme : ArmBase
	{
		internal Sme() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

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

		[InstructionSet(InstructionSet.ArmSme2, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
