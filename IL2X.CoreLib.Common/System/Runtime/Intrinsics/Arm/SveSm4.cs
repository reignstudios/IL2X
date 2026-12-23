using System.Numerics;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The SM4 instructions of SVE2: four rounds of the cipher (SM4E) and four round keys (SM4EKEY). An
	/// extension: <see cref="IsSupported"/> is true in a build with --simd-extension svesm4, which is a build
	/// with SVE2 too, and without it the methods throw.
	///
	/// The vectors are Vector&lt;T&gt; of 128 bits, as in the class Sve, and the functions are those of
	/// il2x_simd.h.
	///
	/// Tested on Linux ARM64 (Cortex-A720) and Windows ARM64 (Nvidia N1X) against what .NET 11 computes
	/// (Tests/Sve2).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSveSm4)]
	public abstract class SveSm4 : ArmBase
	{
		internal SveSm4() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector<uint> Encode(Vector<uint> value, Vector<uint> roundKeys) => Encode128(value.AsVector128(), roundKeys.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_sm4e_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Encode128(Vector128<uint> value, Vector128<uint> roundKeys);

		public static Vector<uint> KeyUpdate(Vector<uint> value, Vector<uint> constant) => KeyUpdate128(value.AsVector128(), constant.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_sm4ekey_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> KeyUpdate128(Vector128<uint> value, Vector128<uint> constant);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSveSm4, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
