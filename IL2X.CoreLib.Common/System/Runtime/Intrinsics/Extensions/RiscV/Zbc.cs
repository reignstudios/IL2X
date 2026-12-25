using IL2X;

namespace System.Runtime.Intrinsics.Extensions.RiscV
{
	/// <summary>
	/// Zbc of RISC-V: the product of two polynomials over the field of two elements, each 64 bits (a multiplication
	/// without carries), of which the three instructions give three parts.
	/// .NET has no intrinsics classes for RISC-V. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension zbc, and without it the methods throw PlatformNotSupportedException. The methods are for
	/// RV64: a register has 64 bits, and the forms on 32 bits are the instructions that end in "w" or ".uw".
	///
	/// Tested on RISC-V (Linux, a SpacemiT X60, built with GCC 16 and Clang 23): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.RiscVZbc)]
	public abstract class Zbc
	{
		internal Zbc() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>clmul: the lower 64 bits of the product of 127 bits.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_clmul", Header = "il2x_simd.h")]
		public static extern ulong CarrylessMultiplyLow(ulong left, ulong right);

		/// <summary>clmulh: the upper 64 bits of the product (bits 64 to 127; the highest is 0).</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_clmulh", Header = "il2x_simd.h")]
		public static extern ulong CarrylessMultiplyHigh(ulong left, ulong right);

		/// <summary>clmulr: bits 63 to 126 of the product, which is the product of the two numbers with their bits reversed, reversed.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_clmulr", Header = "il2x_simd.h")]
		public static extern ulong CarrylessMultiplyReversed(ulong left, ulong right);
	}
}
