using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>POPCNT: count of set bits.</summary>
	[InstructionSet(InstructionSet.Popcnt)]
	public abstract unsafe class Popcnt : Sse42
	{
		internal Popcnt() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_popcnt_u32", Header = "il2x_simd.h")]
		public static extern uint PopCount(uint value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Popcnt, Is64Bit = true)]
		public new abstract class X64 : Sse42.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm_popcnt_u64", Header = "il2x_simd.h")]
			public static extern ulong PopCount(ulong value);
		}
	}
}
