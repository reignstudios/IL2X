using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>SSSE3.</summary>
	[InstructionSet(InstructionSet.Ssse3)]
	public abstract unsafe class Ssse3 : Sse3
	{
		internal Ssse3() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_abs_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Abs(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm_abs_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Abs(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "_mm_abs_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Abs(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "_mm_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> AlignRight(Vector128<sbyte> left, Vector128<sbyte> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> AlignRight(Vector128<byte> left, Vector128<byte> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<short> AlignRight(Vector128<short> left, Vector128<short> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AlignRight(Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<int> AlignRight(Vector128<int> left, Vector128<int> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AlignRight(Vector128<uint> left, Vector128<uint> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<long> AlignRight(Vector128<long> left, Vector128<long> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AlignRight(Vector128<ulong> left, Vector128<ulong> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm_hadd_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> HorizontalAdd(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_hadd_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> HorizontalAdd(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_hadds_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> HorizontalAddSaturate(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_hsub_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> HorizontalSubtract(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_hsub_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> HorizontalSubtract(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_hsubs_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> HorizontalSubtractSaturate(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_maddubs_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyAddAdjacent(Vector128<byte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_mulhrs_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyHighRoundScale(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_shuffle_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Shuffle(Vector128<sbyte> value, Vector128<sbyte> mask);

		[NativeExtern(NativeTarget.C, "_mm_shuffle_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Shuffle(Vector128<byte> value, Vector128<byte> mask);

		[NativeExtern(NativeTarget.C, "_mm_sign_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Sign(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_sign_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Sign(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_sign_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Sign(Vector128<int> left, Vector128<int> right);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Ssse3, Is64Bit = true)]
		public new abstract class X64 : Sse3.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
