using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The complex number instructions of ARMv8.3 (FCADD, FCMLA). .NET has no class for them. A vector holds
	/// complex numbers as pairs of elements, the real part in the lower one: two numbers in a
	/// <c>Vector128&lt;float&gt;</c>, one in a <c>Vector128&lt;double&gt;</c> or a <c>Vector64&lt;float&gt;</c>.
	/// An extension: <see cref="IsSupported"/> is true in a build with --simd-extension fcma, which is a build
	/// for ARMv8.3, and without it the methods throw.
	///
	/// An addition turns <c>right</c> by 90 or 270 degrees (a product with i or with -i) before it adds. A
	/// multiplication does half of a product of complex numbers and adds it: without a rotation and by 180
	/// degrees it takes the real part of <c>left</c> (plus or minus <c>left.re * right</c>), by 90 and by 270
	/// degrees its imaginary part (plus or minus <c>left.im * i * right</c>). So the whole product
	/// <c>addend + left * right</c> is <c>MultiplyAddRotate90(MultiplyAdd(addend, left, right), left, right)</c>,
	/// and with 180 and 270 it is subtracted. Each product is added without being rounded first, as
	/// <c>MathF.FusedMultiplyAdd</c> does.
	///
	/// Tested on ARM64 (Linux, Windows and macOS): each method against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmFcma)]
	public abstract class Fcma : AdvSimd
	{
		internal Fcma() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>FCADD: (left.re - right.im, left.im + right.re) for each complex number.</summary>
		[NativeExtern(NativeTarget.C, "vcaddq_rot90_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> AddRotate90(Vector128<float> left, Vector128<float> right);

		/// <summary>FCADD: (left.re + right.im, left.im - right.re).</summary>
		[NativeExtern(NativeTarget.C, "vcaddq_rot270_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> AddRotate270(Vector128<float> left, Vector128<float> right);

		/// <summary>FCMLA: (addend.re + left.re * right.re, addend.im + left.re * right.im).</summary>
		[NativeExtern(NativeTarget.C, "vcmlaq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAdd(Vector128<float> addend, Vector128<float> left, Vector128<float> right);

		/// <summary>FCMLA: (addend.re - left.im * right.im, addend.im + left.im * right.re).</summary>
		[NativeExtern(NativeTarget.C, "vcmlaq_rot90_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddRotate90(Vector128<float> addend, Vector128<float> left, Vector128<float> right);

		/// <summary>FCMLA: (addend.re - left.re * right.re, addend.im - left.re * right.im).</summary>
		[NativeExtern(NativeTarget.C, "vcmlaq_rot180_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddRotate180(Vector128<float> addend, Vector128<float> left, Vector128<float> right);

		/// <summary>FCMLA: (addend.re + left.im * right.im, addend.im - left.im * right.re).</summary>
		[NativeExtern(NativeTarget.C, "vcmlaq_rot270_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddRotate270(Vector128<float> addend, Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vcaddq_rot90_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> AddRotate90(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vcaddq_rot270_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> AddRotate270(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vcmlaq_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyAdd(Vector128<double> addend, Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vcmlaq_rot90_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyAddRotate90(Vector128<double> addend, Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vcmlaq_rot180_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyAddRotate180(Vector128<double> addend, Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vcmlaq_rot270_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyAddRotate270(Vector128<double> addend, Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vcadd_rot90_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AddRotate90(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vcadd_rot270_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AddRotate270(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vcmla_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyAdd(Vector64<float> addend, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vcmla_rot90_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyAddRotate90(Vector64<float> addend, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vcmla_rot180_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyAddRotate180(Vector64<float> addend, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vcmla_rot270_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyAddRotate270(Vector64<float> addend, Vector64<float> left, Vector64<float> right);

		/// <summary>The same with one complex number of <paramref name="right"/> for both of <paramref name="left"/>: number <paramref name="rightIndex"/>.</summary>
		[NativeExtern(NativeTarget.C, "vcmlaq_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddBySelectedComplex(Vector128<float> addend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vcmlaq_rot90_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddRotate90BySelectedComplex(Vector128<float> addend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vcmlaq_rot180_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddRotate180BySelectedComplex(Vector128<float> addend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vcmlaq_rot270_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyAddRotate270BySelectedComplex(Vector128<float> addend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmFcma, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
