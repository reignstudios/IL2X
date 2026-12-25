using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The conversions between half precision numbers (16 bits) and floats in the vector registers (FCVTL and
	/// FCVTN), which every ARM64 CPU with NEON has. .NET has no class for them. No extension:
	/// <see cref="IsSupported"/> is true in every build for the level armv8-a or more, and below it the methods
	/// throw PlatformNotSupportedException. (The class of x64 for the same is F16c of
	/// System.Runtime.Intrinsics.Extensions.X86.)
	///
	/// A half precision number is its 16 bits in a vector of ushort.
	///
	/// Tested on ARM64 (Linux, macOS and Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmHalfConvert)]
	public abstract class HalfConvert : ArmBase
	{
		internal HalfConvert() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>FCVTL: the four half precision numbers as floats, which have every such number.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_f32_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToSingle(Vector64<ushort> value);

		/// <summary>FCVTL2: the four upper half precision numbers as floats.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_high_f32_f16", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToSingleUpper(Vector128<ushort> value);

		/// <summary>FCVTN: the four floats as half precision numbers, each rounded to the nearest one and to the even one of two.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_f16_f32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ConvertToHalf(Vector128<float> value);

		/// <summary>FCVTN2: lower as the four lower numbers and the four floats as half precision numbers above them.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_high_f16_f32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToHalfUpper(Vector64<ushort> lower, Vector128<float> value);

		/// <summary>One half precision number as a float.</summary>
		public static float ConvertToSingle(ushort value) => ConvertToSingle(Vector64.CreateScalar(value)).ToScalar();

		/// <summary>One float as a half precision number, rounded to the nearest one and to the even one of two.</summary>
		public static ushort ConvertToHalf(float value) => ConvertToHalf(Vector128.CreateScalar(value)).ToScalar();

		/// <summary>The class for 64 bit processes: this extension is for ARM64 only, so it says what the outer class says.</summary>
		[InstructionSet(InstructionSet.ArmHalfConvert, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
