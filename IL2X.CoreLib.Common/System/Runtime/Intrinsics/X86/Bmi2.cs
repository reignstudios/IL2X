using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>BMI2: bit manipulation.</summary>
	[InstructionSet(InstructionSet.Bmi2)]
	public abstract unsafe class Bmi2 : X86Base
	{
		internal Bmi2() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_bzhi_u32", Header = "il2x_simd.h")]
		public static extern uint ZeroHighBits(uint value, uint index);

		[NativeExtern(NativeTarget.C, "_pdep_u32", Header = "il2x_simd.h")]
		public static extern uint ParallelBitDeposit(uint value, uint mask);

		[NativeExtern(NativeTarget.C, "_pext_u32", Header = "il2x_simd.h")]
		public static extern uint ParallelBitExtract(uint value, uint mask);

		/// <summary>The upper half of the product of two numbers.</summary>
		public static uint MultiplyNoFlags(uint left, uint right)
		{
			uint high;
			MultiplyLow(left, right, &high);
			return high;
		}

		/// <summary>The upper half of the product of two numbers; the lower half is written to <paramref name="low"/>.</summary>
		public static uint MultiplyNoFlags(uint left, uint right, uint* low)
		{
			uint high;
			*low = MultiplyLow(left, right, &high);
			return high;
		}

		[NativeExtern(NativeTarget.C, "il2x_mulx_u32", Header = "il2x_simd.h")]
		private static extern uint MultiplyLow(uint left, uint right, uint* high);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Bmi2, Is64Bit = true)]
		public new abstract class X64 : X86Base.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_bzhi_u64", Header = "il2x_simd.h")]
			public static extern ulong ZeroHighBits(ulong value, ulong index);

			[NativeExtern(NativeTarget.C, "_pdep_u64", Header = "il2x_simd.h")]
			public static extern ulong ParallelBitDeposit(ulong value, ulong mask);

			[NativeExtern(NativeTarget.C, "_pext_u64", Header = "il2x_simd.h")]
			public static extern ulong ParallelBitExtract(ulong value, ulong mask);

			/// <summary>The upper half of the product of two numbers.</summary>
			public static ulong MultiplyNoFlags(ulong left, ulong right)
			{
				ulong high;
				MultiplyLow(left, right, &high);
				return high;
			}

			/// <summary>The upper half of the product of two numbers; the lower half is written to <paramref name="low"/>.</summary>
			public static ulong MultiplyNoFlags(ulong left, ulong right, ulong* low)
			{
				ulong high;
				*low = MultiplyLow(left, right, &high);
				return high;
			}

			[NativeExtern(NativeTarget.C, "il2x_mulx_u64", Header = "il2x_simd.h")]
			private static extern ulong MultiplyLow(ulong left, ulong right, ulong* high);
		}
	}
}
