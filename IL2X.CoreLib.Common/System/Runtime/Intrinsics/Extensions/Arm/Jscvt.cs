using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The conversion of JavaScript of ARMv8.3 (FJCVTZS): a double as the 32 bit integer the operator
	/// <c>| 0</c> of JavaScript makes of it. .NET has no class for it. An extension: <see cref="IsSupported"/>
	/// is true in a build with --simd-extension jscvt, which is a build for ARMv8.3, and without it the method
	/// throws.
	///
	/// Tested on ARM64 (Linux and macOS): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmJscvt)]
	public abstract class Jscvt : ArmBase
	{
		internal Jscvt() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>FJCVTZS: the number without its fraction, and of that the lowest 32 bits; 0 for an infinity and for NaN.</summary>
		[NativeExtern(NativeTarget.C, "__jcvt", Header = "il2x_simd.h")]
		public static extern int ConvertToInt32JavaScript(double value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmJscvt, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
