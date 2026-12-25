using IL2X;

namespace System.Runtime.Intrinsics.Extensions.RiscV
{
	/// <summary>
	/// Zba of RISC-V: a number shifted left by 1, 2 or 3 bits and added to another, which is the address of an
	/// element of 2, 4 or 8 bytes.
	/// .NET has no intrinsics classes for RISC-V. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension zba, and without it the methods throw PlatformNotSupportedException. The methods are for
	/// RV64: a register has 64 bits, and the forms on 32 bits are the instructions that end in "w" or ".uw".
	///
	/// Tested on RISC-V (Linux, a SpacemiT X60, built with GCC 16 and Clang 23): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.RiscVZba)]
	public abstract class Zba
	{
		internal Zba() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>sh1add: addend + (value &lt;&lt; 1).</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_sh1add", Header = "il2x_simd.h")]
		public static extern ulong ShiftLeft1Add(ulong value, ulong addend);

		/// <summary>sh2add: addend + (value &lt;&lt; 2).</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_sh2add", Header = "il2x_simd.h")]
		public static extern ulong ShiftLeft2Add(ulong value, ulong addend);

		/// <summary>sh3add: addend + (value &lt;&lt; 3).</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_sh3add", Header = "il2x_simd.h")]
		public static extern ulong ShiftLeft3Add(ulong value, ulong addend);

		/// <summary>add.uw: addend + value, where value is the lower 32 bits of its register without a sign.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_add_uw", Header = "il2x_simd.h")]
		public static extern ulong AddUnsignedWord(uint value, ulong addend);

		/// <summary>sh1add.uw: addend + (value &lt;&lt; 1), with value widened without a sign first.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_sh1add_uw", Header = "il2x_simd.h")]
		public static extern ulong ShiftLeft1AddUnsignedWord(uint value, ulong addend);

		/// <summary>sh2add.uw: addend + (value &lt;&lt; 2), with value widened without a sign first.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_sh2add_uw", Header = "il2x_simd.h")]
		public static extern ulong ShiftLeft2AddUnsignedWord(uint value, ulong addend);

		/// <summary>sh3add.uw: addend + (value &lt;&lt; 3), with value widened without a sign first.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_sh3add_uw", Header = "il2x_simd.h")]
		public static extern ulong ShiftLeft3AddUnsignedWord(uint value, ulong addend);

		/// <summary>slli.uw: value widened without a sign and shifted left by count modulo 64.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_slli_uw", Header = "il2x_simd.h")]
		public static extern ulong ShiftLeftUnsignedWord(uint value, int count);
	}
}
