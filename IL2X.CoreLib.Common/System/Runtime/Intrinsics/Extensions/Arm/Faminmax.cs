using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The minimum and maximum of absolute values of ARMv9.5 (an option from ARMv9.2 on): FAMIN and FAMAX.
	/// .NET has no class for them. Each element of the result is the smaller or the larger of the two numbers
	/// without their signs, so it is never negative. An extension: <see cref="IsSupported"/> is true in a build
	/// with --simd-extension faminmax, and without it the methods throw. Clang has them from version 20 on,
	/// GCC from version 15 on.
	///
	/// Tested on ARM64 (macOS, on an Apple M6): each method against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmFaminmax)]
	public abstract class Faminmax : AdvSimd
	{
		internal Faminmax() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>FAMAX: the larger of the two absolute values; NaN where one of the two is NaN.</summary>
		[NativeExtern(NativeTarget.C, "vamaxq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> AbsoluteMax(Vector128<float> left, Vector128<float> right);

		/// <summary>FAMIN: the smaller of the two absolute values; NaN where one of the two is NaN.</summary>
		[NativeExtern(NativeTarget.C, "vaminq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> AbsoluteMin(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vamaxq_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> AbsoluteMax(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vaminq_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> AbsoluteMin(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vamax_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AbsoluteMax(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vamin_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AbsoluteMin(Vector64<float> left, Vector64<float> right);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmFaminmax, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
