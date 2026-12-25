using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// SME2, the matrix extension of ARMv9.2 in its second version. .NET has no class for it. An extension:
	/// <see cref="IsSupported"/> is true in a build with --simd-extension sme2, and without it the methods
	/// throw PlatformNotSupportedException.
	///
	/// Unlike every other intrinsics class, a method here is no instruction but a whole operation over spans.
	/// The instructions of SME run in the streaming mode of the CPU, which has registers of its own width
	/// (<see cref="StreamingVectorBits"/>) and, on the CPUs of Apple, none of the NEON instructions the rest of
	/// a program is made of: no code of a program can run between two of them. So each method enters the mode,
	/// does all of its work and leaves it. The results do not depend on the width of the registers. A
	/// destination must not overlap what the method reads.
	///
	/// The forms of the matrix methods on double precision numbers are an option of the CPU and in the class
	/// <see cref="SmeF64f64"/>.
	///
	/// Tested on ARM64 (macOS, an Apple M6): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSme2)]
	public abstract unsafe class Sme : ArmBase
	{
		internal Sme() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "il2x_sme_vector_bits", Header = "il2x_simd.h")]
		private static extern int VectorBits();

		/// <summary>RDSVL: the width of the registers in streaming mode, in bits (512 on the CPUs of Apple). A property of the CPU the program runs on.</summary>
		public static int StreamingVectorBits => VectorBits();

		private protected static void CheckMatrices(int left, int right, int destination, int rows, int inner, int columns)
		{
			if (rows < 0) throw new ArgumentOutOfRangeException(nameof(rows));
			if (inner < 0) throw new ArgumentOutOfRangeException(nameof(inner));
			if (columns < 0) throw new ArgumentOutOfRangeException(nameof(columns));
			if (left < (long)rows * inner) throw new ArgumentException("The span is shorter than rows * inner.", nameof(left));
			if (right < (long)inner * columns) throw new ArgumentException("The span is shorter than inner * columns.", nameof(right));
			if (destination < (long)rows * columns) throw new ArgumentException("The span is shorter than rows * columns.", nameof(destination));
		}

		private protected static void CheckOuter(int left, int right, int destination)
		{
			if (destination < (long)left * right) throw new ArgumentException("The span is shorter than left.Length * right.Length.", nameof(destination));
		}

		private static void CheckSameLength(int left, int right)
		{
			if (left != right) throw new ArgumentException("The spans do not have the same length.", nameof(right));
		}

		[NativeExtern(NativeTarget.C, "il2x_sme_multiply_f32", Header = "il2x_simd.h")]
		private static extern void Multiply(float* left, float* right, float* destination, int rows, int inner, int columns, int add);

		/// <summary>
		/// The product of two matrices: destination (rows x columns) = left (rows x inner) * right (inner x columns),
		/// each matrix row by row in its span. An element is the sum of its products in their order, each product
		/// added with one rounding (FMOPA).
		/// </summary>
		public static void MatrixMultiply(ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> destination, int rows, int inner, int columns)
		{
			CheckMatrices(left.Length, right.Length, destination.Length, rows, inner, columns);
			fixed (float* leftStart = left, rightStart = right, destinationStart = destination) Multiply(leftStart, rightStart, destinationStart, rows, inner, columns, 0);
		}

		/// <summary>The product of two matrices added to the destination: as <c>MatrixMultiply</c>, with each sum beginning at the element of the destination.</summary>
		public static void MatrixMultiplyAdd(ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> destination, int rows, int inner, int columns)
		{
			CheckMatrices(left.Length, right.Length, destination.Length, rows, inner, columns);
			fixed (float* leftStart = left, rightStart = right, destinationStart = destination) Multiply(leftStart, rightStart, destinationStart, rows, inner, columns, 1);
		}

		[NativeExtern(NativeTarget.C, "il2x_sme_outer_f32", Header = "il2x_simd.h")]
		private static extern void Outer(float* left, int rows, float* right, int columns, float* destination, int subtract);

		/// <summary>
		/// FMOPA: the outer product of two vectors added to a matrix. The destination has left.Length rows of
		/// right.Length elements, and destination[row, column] becomes left[row] * right[column] + destination[row, column]
		/// with one rounding.
		/// </summary>
		public static void AddOuterProduct(ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> destination)
		{
			CheckOuter(left.Length, right.Length, destination.Length);
			fixed (float* leftStart = left, rightStart = right, destinationStart = destination) Outer(leftStart, left.Length, rightStart, right.Length, destinationStart, 0);
		}

		/// <summary>FMOPS: the outer product of two vectors subtracted from a matrix: destination[row, column] becomes destination[row, column] - left[row] * right[column] with one rounding.</summary>
		public static void SubtractOuterProduct(ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> destination)
		{
			CheckOuter(left.Length, right.Length, destination.Length);
			fixed (float* leftStart = left, rightStart = right, destinationStart = destination) Outer(leftStart, left.Length, rightStart, right.Length, destinationStart, 1);
		}

		[NativeExtern(NativeTarget.C, "il2x_sme_dot_f32", Header = "il2x_simd.h")]
		private static extern void Dot(float* left, float* right, long length, float* result);

		/// <summary>
		/// The dot product of two spans of the same length, with 16 running sums: left[i] * right[i] is added to
		/// sum i modulo 16 with one rounding (FMLA), and the sums are added in pairs at the end (0 + 1, 2 + 3, ...,
		/// then those in pairs, and so on). The result is the same for every width of the registers.
		/// </summary>
		public static float DotProduct(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
		{
			CheckSameLength(left.Length, right.Length);
			float result;
			fixed (float* leftStart = left, rightStart = right) Dot(leftStart, rightStart, left.Length, &result);
			return result;
		}

		[NativeExtern(NativeTarget.C, "il2x_sme_dot_f64", Header = "il2x_simd.h")]
		private static extern void Dot(double* left, double* right, long length, double* result);

		/// <summary>
		/// The dot product of two spans of the same length, with 8 running sums: left[i] * right[i] is added to
		/// sum i modulo 8 with one rounding (FMLA), and the sums are added in pairs at the end (0 + 1, 2 + 3, ...,
		/// then those in pairs, and so on). The result is the same for every width of the registers.
		/// </summary>
		public static double DotProduct(ReadOnlySpan<double> left, ReadOnlySpan<double> right)
		{
			CheckSameLength(left.Length, right.Length);
			double result;
			fixed (double* leftStart = left, rightStart = right) Dot(leftStart, rightStart, left.Length, &result);
			return result;
		}

		[NativeExtern(NativeTarget.C, "il2x_sme_dot_s8", Header = "il2x_simd.h")]
		private static extern long Dot(sbyte* left, sbyte* right, long length);

		/// <summary>The dot product of two spans of the same length as a 64 bit number: the sum of left[i] * right[i] (SME2: SDOT into the ZA array, four vectors at once).</summary>
		public static long DotProduct(ReadOnlySpan<sbyte> left, ReadOnlySpan<sbyte> right)
		{
			CheckSameLength(left.Length, right.Length);
			fixed (sbyte* leftStart = left, rightStart = right) return Dot(leftStart, rightStart, left.Length);
		}

		[NativeExtern(NativeTarget.C, "il2x_sme_dot_u8", Header = "il2x_simd.h")]
		private static extern ulong Dot(byte* left, byte* right, long length);

		/// <summary>The dot product of two spans of the same length as a 64 bit number: the sum of left[i] * right[i] (SME2: UDOT into the ZA array, four vectors at once).</summary>
		public static ulong DotProduct(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right)
		{
			CheckSameLength(left.Length, right.Length);
			fixed (byte* leftStart = left, rightStart = right) return Dot(leftStart, rightStart, left.Length);
		}

		[NativeExtern(NativeTarget.C, "il2x_sme_dot_s16", Header = "il2x_simd.h")]
		private static extern long Dot(short* left, short* right, long length);

		/// <summary>The dot product of two spans of the same length as a 64 bit number: the sum of left[i] * right[i] (SDOT).</summary>
		public static long DotProduct(ReadOnlySpan<short> left, ReadOnlySpan<short> right)
		{
			CheckSameLength(left.Length, right.Length);
			fixed (short* leftStart = left, rightStart = right) return Dot(leftStart, rightStart, left.Length);
		}

		[NativeExtern(NativeTarget.C, "il2x_sme_dot_u16", Header = "il2x_simd.h")]
		private static extern ulong Dot(ushort* left, ushort* right, long length);

		/// <summary>The dot product of two spans of the same length as a 64 bit number: the sum of left[i] * right[i] (UDOT).</summary>
		public static ulong DotProduct(ReadOnlySpan<ushort> left, ReadOnlySpan<ushort> right)
		{
			CheckSameLength(left.Length, right.Length);
			fixed (ushort* leftStart = left, rightStart = right) return Dot(leftStart, rightStart, left.Length);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSme2, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
