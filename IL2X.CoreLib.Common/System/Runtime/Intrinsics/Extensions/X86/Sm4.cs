using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// The SM4 instructions of x86. .NET has no class for them. An extension: <see cref="IsSupported"/> is true
	/// in a build with --simd-extension sm4, and without it the methods throw PlatformNotSupportedException.
	///
	/// Tested on x64 (Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.X86Sm4)]
	public abstract class Sm4 : Avx2
	{
		internal Sm4() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>VSM4KEY4: the next four round keys from the last four and four constants.</summary>
		[NativeExtern(NativeTarget.C, "_mm_sm4key4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> KeyExpansion(Vector128<uint> keys, Vector128<uint> constants);

		/// <summary>VSM4KEY4 on every 128 bits.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_sm4key4_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> KeyExpansion(Vector256<uint> keys, Vector256<uint> constants);

		/// <summary>VSM4RNDS4: four rounds with four round keys.</summary>
		[NativeExtern(NativeTarget.C, "_mm_sm4rnds4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> FourRounds(Vector128<uint> state, Vector128<uint> roundKeys);

		/// <summary>VSM4RNDS4 on every 128 bits.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_sm4rnds4_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> FourRounds(Vector256<uint> state, Vector256<uint> roundKeys);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.X86Sm4, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
