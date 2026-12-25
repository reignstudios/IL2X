using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// AVX-512 VP2INTERSECT: which elements of two vectors are also in the other one, in one instruction.
	/// .NET has no class for it. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension avx512vp2intersect, and without it the methods throw PlatformNotSupportedException.
	///
	/// A method returns two masks as vectors: the elements of the left vector that the right one has, and the
	/// elements of the right vector that the left one has.
	///
	/// Tested on x64 (Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.Avx512Vp2intersect)]
	public abstract unsafe class Avx512Vp2intersect : Avx512F
	{
		internal Avx512Vp2intersect() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "il2x_mm512_2intersect_epi32", Header = "il2x_simd.h")]
		private static extern void Intersect(Vector512<int> left, Vector512<int> right, Vector512<int>* leftFound, Vector512<int>* rightFound);

		/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
		public static (Vector512<int> Left, Vector512<int> Right) Intersect(Vector512<int> left, Vector512<int> right)
		{
			Vector512<int> leftFound, rightFound;
			Intersect(left, right, &leftFound, &rightFound);
			return (leftFound, rightFound);
		}

		[NativeExtern(NativeTarget.C, "il2x_mm512_2intersect_epi32", Header = "il2x_simd.h")]
		private static extern void Intersect(Vector512<uint> left, Vector512<uint> right, Vector512<uint>* leftFound, Vector512<uint>* rightFound);

		/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
		public static (Vector512<uint> Left, Vector512<uint> Right) Intersect(Vector512<uint> left, Vector512<uint> right)
		{
			Vector512<uint> leftFound, rightFound;
			Intersect(left, right, &leftFound, &rightFound);
			return (leftFound, rightFound);
		}

		[NativeExtern(NativeTarget.C, "il2x_mm512_2intersect_epi64", Header = "il2x_simd.h")]
		private static extern void Intersect(Vector512<long> left, Vector512<long> right, Vector512<long>* leftFound, Vector512<long>* rightFound);

		/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
		public static (Vector512<long> Left, Vector512<long> Right) Intersect(Vector512<long> left, Vector512<long> right)
		{
			Vector512<long> leftFound, rightFound;
			Intersect(left, right, &leftFound, &rightFound);
			return (leftFound, rightFound);
		}

		[NativeExtern(NativeTarget.C, "il2x_mm512_2intersect_epi64", Header = "il2x_simd.h")]
		private static extern void Intersect(Vector512<ulong> left, Vector512<ulong> right, Vector512<ulong>* leftFound, Vector512<ulong>* rightFound);

		/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
		public static (Vector512<ulong> Left, Vector512<ulong> Right) Intersect(Vector512<ulong> left, Vector512<ulong> right)
		{
			Vector512<ulong> leftFound, rightFound;
			Intersect(left, right, &leftFound, &rightFound);
			return (leftFound, rightFound);
		}

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512Vp2intersect)]
		public new abstract class VL : Avx512F.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "il2x_mm_2intersect_epi32", Header = "il2x_simd.h")]
			private static extern void Intersect(Vector128<int> left, Vector128<int> right, Vector128<int>* leftFound, Vector128<int>* rightFound);

			/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
			public static (Vector128<int> Left, Vector128<int> Right) Intersect(Vector128<int> left, Vector128<int> right)
			{
				Vector128<int> leftFound, rightFound;
				Intersect(left, right, &leftFound, &rightFound);
				return (leftFound, rightFound);
			}

			[NativeExtern(NativeTarget.C, "il2x_mm_2intersect_epi32", Header = "il2x_simd.h")]
			private static extern void Intersect(Vector128<uint> left, Vector128<uint> right, Vector128<uint>* leftFound, Vector128<uint>* rightFound);

			/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
			public static (Vector128<uint> Left, Vector128<uint> Right) Intersect(Vector128<uint> left, Vector128<uint> right)
			{
				Vector128<uint> leftFound, rightFound;
				Intersect(left, right, &leftFound, &rightFound);
				return (leftFound, rightFound);
			}

			[NativeExtern(NativeTarget.C, "il2x_mm_2intersect_epi64", Header = "il2x_simd.h")]
			private static extern void Intersect(Vector128<long> left, Vector128<long> right, Vector128<long>* leftFound, Vector128<long>* rightFound);

			/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
			public static (Vector128<long> Left, Vector128<long> Right) Intersect(Vector128<long> left, Vector128<long> right)
			{
				Vector128<long> leftFound, rightFound;
				Intersect(left, right, &leftFound, &rightFound);
				return (leftFound, rightFound);
			}

			[NativeExtern(NativeTarget.C, "il2x_mm_2intersect_epi64", Header = "il2x_simd.h")]
			private static extern void Intersect(Vector128<ulong> left, Vector128<ulong> right, Vector128<ulong>* leftFound, Vector128<ulong>* rightFound);

			/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
			public static (Vector128<ulong> Left, Vector128<ulong> Right) Intersect(Vector128<ulong> left, Vector128<ulong> right)
			{
				Vector128<ulong> leftFound, rightFound;
				Intersect(left, right, &leftFound, &rightFound);
				return (leftFound, rightFound);
			}

			[NativeExtern(NativeTarget.C, "il2x_mm256_2intersect_epi32", Header = "il2x_simd.h")]
			private static extern void Intersect(Vector256<int> left, Vector256<int> right, Vector256<int>* leftFound, Vector256<int>* rightFound);

			/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
			public static (Vector256<int> Left, Vector256<int> Right) Intersect(Vector256<int> left, Vector256<int> right)
			{
				Vector256<int> leftFound, rightFound;
				Intersect(left, right, &leftFound, &rightFound);
				return (leftFound, rightFound);
			}

			[NativeExtern(NativeTarget.C, "il2x_mm256_2intersect_epi32", Header = "il2x_simd.h")]
			private static extern void Intersect(Vector256<uint> left, Vector256<uint> right, Vector256<uint>* leftFound, Vector256<uint>* rightFound);

			/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
			public static (Vector256<uint> Left, Vector256<uint> Right) Intersect(Vector256<uint> left, Vector256<uint> right)
			{
				Vector256<uint> leftFound, rightFound;
				Intersect(left, right, &leftFound, &rightFound);
				return (leftFound, rightFound);
			}

			[NativeExtern(NativeTarget.C, "il2x_mm256_2intersect_epi64", Header = "il2x_simd.h")]
			private static extern void Intersect(Vector256<long> left, Vector256<long> right, Vector256<long>* leftFound, Vector256<long>* rightFound);

			/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
			public static (Vector256<long> Left, Vector256<long> Right) Intersect(Vector256<long> left, Vector256<long> right)
			{
				Vector256<long> leftFound, rightFound;
				Intersect(left, right, &leftFound, &rightFound);
				return (leftFound, rightFound);
			}

			[NativeExtern(NativeTarget.C, "il2x_mm256_2intersect_epi64", Header = "il2x_simd.h")]
			private static extern void Intersect(Vector256<ulong> left, Vector256<ulong> right, Vector256<ulong>* leftFound, Vector256<ulong>* rightFound);

			/// <summary>VP2INTERSECT: which elements of each vector are equal to an element of the other one. Both results are masks: all bits of such an element.</summary>
			public static (Vector256<ulong> Left, Vector256<ulong> Right) Intersect(Vector256<ulong> left, Vector256<ulong> right)
			{
				Vector256<ulong> leftFound, rightFound;
				Intersect(left, right, &leftFound, &rightFound);
				return (leftFound, rightFound);
			}
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512Vp2intersect, Is64Bit = true)]
		public new abstract class X64 : Avx512F.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
