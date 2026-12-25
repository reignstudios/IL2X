using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.ArmFcma)]
	public abstract class Fcma : AdvSimd
	{
		internal Fcma() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<float> AddRotate90(Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> AddRotate270(Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyAdd(Vector128<float> addend, Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyAddRotate90(Vector128<float> addend, Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyAddRotate180(Vector128<float> addend, Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyAddRotate270(Vector128<float> addend, Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> AddRotate90(Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> AddRotate270(Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> MultiplyAdd(Vector128<double> addend, Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> MultiplyAddRotate90(Vector128<double> addend, Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> MultiplyAddRotate180(Vector128<double> addend, Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> MultiplyAddRotate270(Vector128<double> addend, Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> AddRotate90(Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> AddRotate270(Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> MultiplyAdd(Vector64<float> addend, Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> MultiplyAddRotate90(Vector64<float> addend, Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> MultiplyAddRotate180(Vector64<float> addend, Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();
		public static Vector64<float> MultiplyAddRotate270(Vector64<float> addend, Vector64<float> left, Vector64<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyAddBySelectedComplex(Vector128<float> addend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyAddRotate90BySelectedComplex(Vector128<float> addend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyAddRotate180BySelectedComplex(Vector128<float> addend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex) => throw new PlatformNotSupportedException();
		public static Vector128<float> MultiplyAddRotate270BySelectedComplex(Vector128<float> addend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmFcma, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
