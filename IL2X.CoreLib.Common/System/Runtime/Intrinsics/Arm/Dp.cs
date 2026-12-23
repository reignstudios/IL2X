using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The dot product instructions of ARMv8.2 (SDOT and UDOT): each element of 32 bits gets the sum of the four
	/// products of the bytes that lie in it. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension dp, and without it the methods throw.
	///
	/// Deviation from .NET: the forms on Vector64&lt;T&gt; are missing (see <see cref="AdvSimd"/>).
	///
	/// Tested on ARM64 (Linux, Windows and macOS).
	/// </summary>
	[InstructionSet(InstructionSet.ArmDp)]
	public abstract class Dp : AdvSimd
	{
		internal Dp() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "vdotq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DotProduct(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vdotq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> DotProduct(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right);

		/// <summary>The dot product of every four bytes of <paramref name="left"/> with the same four bytes of <paramref name="right"/>: the ones of its element <paramref name="rightScaledIndex"/>.</summary>
		[NativeExtern(NativeTarget.C, "vdotq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex);

		[NativeExtern(NativeTarget.C, "vdotq_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> DotProductBySelectedQuadruplet(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmDp, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
