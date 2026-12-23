using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// Instructions every ARM CPU has. As all hardware intrinsic classes, <see cref="IsSupported"/> is a constant
	/// of the SIMD level a program is compiled for, and code behind a false check is not compiled.
	///
	/// The ARM classes are tested on ARM64 (Linux, Windows and macOS). On 32 bit ARM they have not run yet: no test
	/// machine has such a processor.
	/// </summary>
	[InstructionSet(InstructionSet.ArmBase)]
	public abstract unsafe class ArmBase
	{
		internal ArmBase() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "il2x_arm_clz32", Header = "il2x_simd.h")]
		public static extern int LeadingZeroCount(int value);

		[NativeExtern(NativeTarget.C, "il2x_arm_clz32", Header = "il2x_simd.h")]
		public static extern int LeadingZeroCount(uint value);

		[NativeExtern(NativeTarget.C, "il2x_arm_yield", Header = "il2x_simd.h")]
		public static extern void Yield();

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmBase, Is64Bit = true)]
		public abstract class Arm64
		{
			internal Arm64() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "il2x_arm_clz64", Header = "il2x_simd.h")]
			public static extern int LeadingZeroCount(long value);

			[NativeExtern(NativeTarget.C, "il2x_arm_clz64", Header = "il2x_simd.h")]
			public static extern int LeadingZeroCount(ulong value);

			[NativeExtern(NativeTarget.C, "il2x_arm_cls32", Header = "il2x_simd.h")]
			public static extern int LeadingSignCount(int value);

			[NativeExtern(NativeTarget.C, "il2x_arm_cls64", Header = "il2x_simd.h")]
			public static extern int LeadingSignCount(long value);

			[NativeExtern(NativeTarget.C, "il2x_arm_mulh", Header = "il2x_simd.h")]
			public static extern long MultiplyHigh(long left, long right);

			[NativeExtern(NativeTarget.C, "il2x_arm_umulh", Header = "il2x_simd.h")]
			public static extern ulong MultiplyHigh(ulong left, ulong right);
		}
	}
}
