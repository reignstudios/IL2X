using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>LZCNT: count of leading zero bits.</summary>
	[InstructionSet(InstructionSet.Lzcnt)]
	public abstract unsafe class Lzcnt : X86Base
	{
		internal Lzcnt() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_lzcnt_u32", Header = "il2x_simd.h")]
		public static extern uint LeadingZeroCount(uint value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Lzcnt, Is64Bit = true)]
		public new abstract class X64 : X86Base.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_lzcnt_u64", Header = "il2x_simd.h")]
			public static extern ulong LeadingZeroCount(ulong value);
		}
	}
}
