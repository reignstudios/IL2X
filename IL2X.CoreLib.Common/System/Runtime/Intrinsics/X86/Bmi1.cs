using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>BMI1: bit manipulation.</summary>
	[InstructionSet(InstructionSet.Bmi1)]
	public abstract unsafe class Bmi1 : X86Base
	{
		internal Bmi1() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_andn_u32", Header = "il2x_simd.h")]
		public static extern uint AndNot(uint left, uint right);

		[NativeExtern(NativeTarget.C, "_bextr_u32", Header = "il2x_simd.h")]
		public static extern uint BitFieldExtract(uint value, byte start, byte length);

		/// <summary>The same with both numbers in one: the first bit in the low byte of <paramref name="control"/>, the count in the next.</summary>
		public static uint BitFieldExtract(uint value, ushort control) => BitFieldExtract(value, (byte)control, (byte)(control >> 8));

		[NativeExtern(NativeTarget.C, "_blsi_u32", Header = "il2x_simd.h")]
		public static extern uint ExtractLowestSetBit(uint value);

		[NativeExtern(NativeTarget.C, "_blsmsk_u32", Header = "il2x_simd.h")]
		public static extern uint GetMaskUpToLowestSetBit(uint value);

		[NativeExtern(NativeTarget.C, "_blsr_u32", Header = "il2x_simd.h")]
		public static extern uint ResetLowestSetBit(uint value);

		[NativeExtern(NativeTarget.C, "_tzcnt_u32", Header = "il2x_simd.h")]
		public static extern uint TrailingZeroCount(uint value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Bmi1, Is64Bit = true)]
		public new abstract class X64 : X86Base.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_andn_u64", Header = "il2x_simd.h")]
			public static extern ulong AndNot(ulong left, ulong right);

			[NativeExtern(NativeTarget.C, "_bextr_u64", Header = "il2x_simd.h")]
			public static extern ulong BitFieldExtract(ulong value, byte start, byte length);

			/// <summary>The same with both numbers in one: the first bit in the low byte of <paramref name="control"/>, the count in the next.</summary>
			public static ulong BitFieldExtract(ulong value, ushort control) => BitFieldExtract(value, (byte)control, (byte)(control >> 8));

			[NativeExtern(NativeTarget.C, "_blsi_u64", Header = "il2x_simd.h")]
			public static extern ulong ExtractLowestSetBit(ulong value);

			[NativeExtern(NativeTarget.C, "_blsmsk_u64", Header = "il2x_simd.h")]
			public static extern ulong GetMaskUpToLowestSetBit(ulong value);

			[NativeExtern(NativeTarget.C, "_blsr_u64", Header = "il2x_simd.h")]
			public static extern ulong ResetLowestSetBit(ulong value);

			[NativeExtern(NativeTarget.C, "_tzcnt_u64", Header = "il2x_simd.h")]
			public static extern ulong TrailingZeroCount(ulong value);
		}
	}
}
