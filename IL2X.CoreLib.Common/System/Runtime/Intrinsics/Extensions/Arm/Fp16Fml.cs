using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// FEAT_FHM (ARMv8.4, an option from ARMv8.2 on; the compilers call it fp16fml): the product of two half
	/// precision numbers added to or subtracted from a float, rounded once (FMLAL and FMLSL). .NET has no class for
	/// it. An extension: <see cref="IsSupported"/> is true in a build with --simd-extension fp16fml, which also
	/// turns <see cref="Fp16"/> on, and without it the methods throw PlatformNotSupportedException.
	///
	/// A half precision number is its 16 bits in a vector of ushort. The product of two such numbers is exact as
	/// a float, so each result is the float nearest to the exact sum.
	///
	/// Tested on ARM64 (Linux, macOS and Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmFp16Fml)]
	public abstract class Fp16Fml : ArmBase
	{
		internal Fp16Fml() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>FMLAL: addend + left * right for the 4 lower half precision numbers of each, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlalq_low_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningLowerAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMLSL: minuend - left * right for the 4 lower half precision numbers of each, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlslq_low_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningLowerAndSubtract(Vector128<float> minuend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMLAL2: addend + left * right for the 4 upper half precision numbers of each, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlalq_high_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningUpperAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMLSL2: minuend - left * right for the 4 upper half precision numbers of each, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlslq_high_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningUpperAndSubtract(Vector128<float> minuend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>FMLAL: addend + left * right for the 2 lower half precision numbers of each, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlal_low_f16", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyWideningLowerAndAdd(Vector64<float> addend, Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMLSL: minuend - left * right for the 2 lower half precision numbers of each, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlsl_low_f16", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyWideningLowerAndSubtract(Vector64<float> minuend, Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMLAL2: addend + left * right for the 2 upper half precision numbers of each, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlal_high_f16", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyWideningUpperAndAdd(Vector64<float> addend, Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMLSL2: minuend - left * right for the 2 upper half precision numbers of each, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlsl_high_f16", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyWideningUpperAndSubtract(Vector64<float> minuend, Vector64<ushort> left, Vector64<ushort> right);

		/// <summary>FMLAL by element: addend + left * right[rightIndex] for the 4 lower half precision numbers of left, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlalq_laneq_low_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningLowerBySelectedScalarAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		/// <summary>FMLSL by element: minuend - left * right[rightIndex] for the 4 lower half precision numbers of left, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlslq_laneq_low_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningLowerBySelectedScalarAndSubtract(Vector128<float> minuend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		/// <summary>FMLAL2 by element: addend + left * right[rightIndex] for the 4 upper half precision numbers of left, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlalq_laneq_high_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningUpperBySelectedScalarAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		/// <summary>FMLSL2 by element: minuend - left * right[rightIndex] for the 4 upper half precision numbers of left, as floats, each rounded once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vfmlslq_laneq_high_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningUpperBySelectedScalarAndSubtract(Vector128<float> minuend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		/// <summary>The class for 64 bit processes: this extension is for ARM64 only, so it says what the outer class says.</summary>
		[InstructionSet(InstructionSet.ArmFp16Fml, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
