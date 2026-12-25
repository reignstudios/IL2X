using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The outer products of double precision numbers of SME (FEAT_SME_F64F64), an option of a CPU with SME:
	/// the matrix methods of <see cref="Sme"/> on spans of double. .NET has no class for it. An extension:
	/// <see cref="IsSupported"/> is true in a build with --simd-extension smef64f64, which also has the class
	/// Sme, and without it the methods throw PlatformNotSupportedException.
	///
	/// Tested on ARM64 (macOS, an Apple M6): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSmeF64f64)]
	public abstract unsafe class SmeF64f64 : Sme
	{
		internal SmeF64f64() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "il2x_sme_multiply_f64", Header = "il2x_simd.h")]
		private static extern void Multiply(double* left, double* right, double* destination, int rows, int inner, int columns, int add);

		/// <summary>
		/// The product of two matrices: destination (rows x columns) = left (rows x inner) * right (inner x columns),
		/// each matrix row by row in its span. An element is the sum of its products in their order, each product
		/// added with one rounding (FMOPA).
		/// </summary>
		public static void MatrixMultiply(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination, int rows, int inner, int columns)
		{
			CheckMatrices(left.Length, right.Length, destination.Length, rows, inner, columns);
			fixed (double* leftStart = left, rightStart = right, destinationStart = destination) Multiply(leftStart, rightStart, destinationStart, rows, inner, columns, 0);
		}

		/// <summary>The product of two matrices added to the destination: as <c>MatrixMultiply</c>, with each sum beginning at the element of the destination.</summary>
		public static void MatrixMultiplyAdd(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination, int rows, int inner, int columns)
		{
			CheckMatrices(left.Length, right.Length, destination.Length, rows, inner, columns);
			fixed (double* leftStart = left, rightStart = right, destinationStart = destination) Multiply(leftStart, rightStart, destinationStart, rows, inner, columns, 1);
		}

		[NativeExtern(NativeTarget.C, "il2x_sme_outer_f64", Header = "il2x_simd.h")]
		private static extern void Outer(double* left, int rows, double* right, int columns, double* destination, int subtract);

		/// <summary>
		/// FMOPA: the outer product of two vectors added to a matrix. The destination has left.Length rows of
		/// right.Length elements, and destination[row, column] becomes left[row] * right[column] + destination[row, column]
		/// with one rounding.
		/// </summary>
		public static void AddOuterProduct(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination)
		{
			CheckOuter(left.Length, right.Length, destination.Length);
			fixed (double* leftStart = left, rightStart = right, destinationStart = destination) Outer(leftStart, left.Length, rightStart, right.Length, destinationStart, 0);
		}

		/// <summary>FMOPS: the outer product of two vectors subtracted from a matrix: destination[row, column] becomes destination[row, column] - left[row] * right[column] with one rounding.</summary>
		public static void SubtractOuterProduct(ReadOnlySpan<double> left, ReadOnlySpan<double> right, Span<double> destination)
		{
			CheckOuter(left.Length, right.Length, destination.Length);
			fixed (double* leftStart = left, rightStart = right, destinationStart = destination) Outer(leftStart, left.Length, rightStart, right.Length, destinationStart, 1);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSmeF64f64, Is64Bit = true)]
		public new abstract class Arm64 : Sme.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
