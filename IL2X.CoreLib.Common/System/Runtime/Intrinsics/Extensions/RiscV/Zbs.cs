using IL2X;

namespace System.Runtime.Intrinsics.Extensions.RiscV
{
	/// <summary>
	/// Zbs of RISC-V: one bit of a number, named by its index modulo 64.
	/// .NET has no intrinsics classes for RISC-V. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension zbs, and without it the methods throw PlatformNotSupportedException. The methods are for
	/// RV64: a register has 64 bits, and the forms on 32 bits are the instructions that end in "w" or ".uw".
	///
	/// Tested on RISC-V (Linux, a SpacemiT X60, built with GCC 16 and Clang 23): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.RiscVZbs)]
	public abstract class Zbs
	{
		internal Zbs() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>bclr: the number with the bit cleared.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_bclr", Header = "il2x_simd.h")]
		public static extern ulong BitClear(ulong value, int index);

		/// <summary>bext: the bit, as 0 or 1.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_bext", Header = "il2x_simd.h")]
		public static extern ulong BitExtract(ulong value, int index);

		/// <summary>binv: the number with the bit inverted.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_binv", Header = "il2x_simd.h")]
		public static extern ulong BitInvert(ulong value, int index);

		/// <summary>bset: the number with the bit set.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_bset", Header = "il2x_simd.h")]
		public static extern ulong BitSet(ulong value, int index);
	}
}
