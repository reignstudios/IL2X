using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>SSE3.</summary>
	[InstructionSet(InstructionSet.Sse3)]
	public abstract unsafe class Sse3 : Sse2
	{
		internal Sse3() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_addsub_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> AddSubtract(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_addsub_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> AddSubtract(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_hadd_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> HorizontalAdd(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_hadd_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> HorizontalAdd(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_hsub_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> HorizontalSubtract(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_hsub_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> HorizontalSubtract(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_movedup_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MoveAndDuplicate(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_movehdup_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MoveHighAndDuplicate(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_moveldup_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MoveLowAndDuplicate(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_loaddup_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> LoadAndDuplicateToVector128(double* address);

		[NativeExtern(NativeTarget.C, "_mm_lddqu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> LoadDquVector128(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm_lddqu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> LoadDquVector128(byte* address);

		[NativeExtern(NativeTarget.C, "_mm_lddqu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> LoadDquVector128(short* address);

		[NativeExtern(NativeTarget.C, "_mm_lddqu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> LoadDquVector128(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm_lddqu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> LoadDquVector128(int* address);

		[NativeExtern(NativeTarget.C, "_mm_lddqu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> LoadDquVector128(uint* address);

		[NativeExtern(NativeTarget.C, "_mm_lddqu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> LoadDquVector128(long* address);

		[NativeExtern(NativeTarget.C, "_mm_lddqu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> LoadDquVector128(ulong* address);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Sse3, Is64Bit = true)]
		public new abstract class X64 : Sse2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
