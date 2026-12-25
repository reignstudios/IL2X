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
	[InstructionSet(InstructionSet.ArmSmeF64f64)]
	public abstract class SmeF64f64 : Sme
	{
		internal SmeF64f64() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static void MatrixMultiply(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination, int rows, int inner, int columns) => throw new PlatformNotSupportedException();
		public static void MatrixMultiplyAdd(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination, int rows, int inner, int columns) => throw new PlatformNotSupportedException();
		public static void AddOuterProduct(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination) => throw new PlatformNotSupportedException();
		public static void SubtractOuterProduct(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSmeF64f64, Is64Bit = true)]
		public new abstract class Arm64 : Sme.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
