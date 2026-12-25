using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// The SM3 instructions of x86. .NET has no class for them. An extension: <see cref="IsSupported"/> is true
	/// in a build with --simd-extension sm3, and without it the methods throw PlatformNotSupportedException.
	///
	/// Tested on x64 (Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.X86Sm3)]
	public abstract class Sm3 : Avx
	{
		internal Sm3() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>VSM3MSG1: the first step of the next four words of the message.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm_sm3msg1_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MessageSchedule1(Vector128<uint> first, Vector128<uint> second, Vector128<uint> third);

		/// <summary>VSM3MSG2: the last step of the next four words of the message.</summary>
		[NativeExtern(NativeTarget.C, "il2x_mm_sm3msg2_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MessageSchedule2(Vector128<uint> first, Vector128<uint> second, Vector128<uint> third);

		/// <summary>VSM3RNDS2: two rounds, beginning with the round of that number (an even number from 0 to 62).</summary>
		[NativeExtern(NativeTarget.C, "_mm_sm3rnds2_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> TwoRounds(Vector128<uint> state, Vector128<uint> other, Vector128<uint> message, [ConstantExpected(Max = (byte)62)] byte round);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.X86Sm3, Is64Bit = true)]
		public new abstract class X64 : Avx.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
