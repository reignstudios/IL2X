using System.Numerics;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The SHA-3 instruction of SVE2: RAX1, each element of the second vector rotated left by one bit and
	/// combined with the first by exclusive or. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension svesha3, which is a build with SVE2 too, and without it the methods throw.
	///
	/// The vectors are Vector&lt;T&gt; of 128 bits, as in the class Sve, and the functions are those of
	/// il2x_simd.h.
	///
	/// Tested on Linux ARM64 (Cortex-A720) and Windows ARM64 (Nvidia N1X) against what .NET 11 computes
	/// (Tests/Sve2).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSveSha3)]
	public abstract class SveSha3 : ArmBase
	{
		internal SveSha3() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector<long> BitwiseRotateLeftBy1AndXor(Vector<long> xor, Vector<long> rol1) => BitwiseRotateLeftBy1AndXor128(xor.AsVector128(), rol1.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_rax1_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> BitwiseRotateLeftBy1AndXor128(Vector128<long> xor, Vector128<long> rol1);

		public static Vector<ulong> BitwiseRotateLeftBy1AndXor(Vector<ulong> xor, Vector<ulong> rol1) => BitwiseRotateLeftBy1AndXor128(xor.AsVector128(), rol1.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_rax1_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BitwiseRotateLeftBy1AndXor128(Vector128<ulong> xor, Vector128<ulong> rol1);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSveSha3, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
