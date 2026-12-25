using IL2X;

namespace System.Runtime.Intrinsics.Extensions.RiscV
{
	/// <summary>
	/// Zbb of RISC-V, the basic bit manipulation: logic with an inverted operand, counts of bits, minimum and
	/// maximum, sign and zero extension, rotations, and the bytes of a number.
	/// .NET has no intrinsics classes for RISC-V. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension zbb, and without it the methods throw PlatformNotSupportedException. The methods are for
	/// RV64: a register has 64 bits, and the forms on 32 bits are the instructions that end in "w" or ".uw".
	///
	/// Tested on RISC-V (Linux, a SpacemiT X60, built with GCC 16 and Clang 23): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.RiscVZbb)]
	public abstract class Zbb
	{
		internal Zbb() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>andn: value &amp; ~mask.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_andn", Header = "il2x_simd.h")]
		public static extern ulong AndNot(ulong value, ulong mask);

		/// <summary>orn: value | ~mask.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_orn", Header = "il2x_simd.h")]
		public static extern ulong OrNot(ulong value, ulong mask);

		/// <summary>xnor: ~(left ^ right).</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_xnor", Header = "il2x_simd.h")]
		public static extern ulong XorNot(ulong left, ulong right);

		/// <summary>clz: the number of zero bits above the highest set bit; 64 for 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_clz", Header = "il2x_simd.h")]
		public static extern int LeadingZeroCount(ulong value);

		/// <summary>clzw: the same of 32 bits; 32 for 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_clzw", Header = "il2x_simd.h")]
		public static extern int LeadingZeroCount(uint value);

		/// <summary>ctz: the number of zero bits below the lowest set bit; 64 for 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_ctz", Header = "il2x_simd.h")]
		public static extern int TrailingZeroCount(ulong value);

		/// <summary>ctzw: the same of 32 bits; 32 for 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_ctzw", Header = "il2x_simd.h")]
		public static extern int TrailingZeroCount(uint value);

		/// <summary>cpop: the number of set bits.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_cpop", Header = "il2x_simd.h")]
		public static extern int PopCount(ulong value);

		/// <summary>cpopw: the number of set bits of 32 bits.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_cpopw", Header = "il2x_simd.h")]
		public static extern int PopCount(uint value);

		/// <summary>max: the larger of two signed numbers.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_max", Header = "il2x_simd.h")]
		public static extern long Max(long left, long right);

		/// <summary>maxu: the larger of two unsigned numbers.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_maxu", Header = "il2x_simd.h")]
		public static extern ulong Max(ulong left, ulong right);

		/// <summary>min: the smaller of two signed numbers.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_min", Header = "il2x_simd.h")]
		public static extern long Min(long left, long right);

		/// <summary>minu: the smaller of two unsigned numbers.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_minu", Header = "il2x_simd.h")]
		public static extern ulong Min(ulong left, ulong right);

		/// <summary>sext.b: the lowest byte as a signed number.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_sext_b", Header = "il2x_simd.h")]
		public static extern long SignExtendByte(ulong value);

		/// <summary>sext.h: the lowest 16 bits as a signed number.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_sext_h", Header = "il2x_simd.h")]
		public static extern long SignExtendHalfword(ulong value);

		/// <summary>zext.h: the lowest 16 bits as an unsigned number.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_zext_h", Header = "il2x_simd.h")]
		public static extern ulong ZeroExtendHalfword(ulong value);

		/// <summary>rol: rotated left by count modulo 64.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_rol", Header = "il2x_simd.h")]
		public static extern ulong RotateLeft(ulong value, int count);

		/// <summary>rolw: 32 bits rotated left by count modulo 32.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_rolw", Header = "il2x_simd.h")]
		public static extern uint RotateLeft(uint value, int count);

		/// <summary>ror: rotated right by count modulo 64.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_ror", Header = "il2x_simd.h")]
		public static extern ulong RotateRight(ulong value, int count);

		/// <summary>rorw: 32 bits rotated right by count modulo 32.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_rorw", Header = "il2x_simd.h")]
		public static extern uint RotateRight(uint value, int count);

		/// <summary>orc.b: each byte becomes 0xFF where it has a set bit and stays 0 otherwise.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_orc_b", Header = "il2x_simd.h")]
		public static extern ulong OrCombineBytes(ulong value);

		/// <summary>rev8: the eight bytes in the opposite order.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rv_rev8", Header = "il2x_simd.h")]
		public static extern ulong ReverseBytes(ulong value);
	}
}
