using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>SSE4.2.</summary>
	[InstructionSet(InstructionSet.Sse42)]
	public abstract unsafe class Sse42 : Sse41
	{
		internal Sse42() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_cmpgt_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> CompareGreaterThan(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_crc32_u8", Header = "il2x_simd.h")]
		public static extern uint Crc32(uint crc, byte data);

		[NativeExtern(NativeTarget.C, "_mm_crc32_u16", Header = "il2x_simd.h")]
		public static extern uint Crc32(uint crc, ushort data);

		[NativeExtern(NativeTarget.C, "_mm_crc32_u32", Header = "il2x_simd.h")]
		public static extern uint Crc32(uint crc, uint data);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Sse42, Is64Bit = true)]
		public new abstract class X64 : Sse41.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm_crc32_u64", Header = "il2x_simd.h")]
			public static extern ulong Crc32(ulong crc, ulong data);
		}
	}
}
