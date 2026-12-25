using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The table lookups with small indices of ARMv9.5 (an option from ARMv9.2 on): LUTI2 and LUTI4. .NET has
	/// no class for them. Each element of the result is an element of a table, chosen by an index of 2 or of 4
	/// bits; the indices of all elements lie packed in one part of <c>indices</c>, the lowest bits for element
	/// 0, and <c>index</c> says which part: for a result of 16 bytes 32 bits of 2 bit indices (part 0 to 3) or
	/// 64 bits of 4 bit indices (part 0 or 1), for a result of 8 numbers of 16 bits 16 bits of 2 bit indices
	/// (part 0 to 7) or 32 bits of 4 bit indices (part 0 to 3). A table for indices of 2 bits is the lowest 4
	/// elements of <c>table</c>; one for indices of 4 bits is 16 elements: all of a vector of bytes, or two
	/// vectors of numbers of 16 bits. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension lut, and without it the methods throw. Clang has them from version 20 on, GCC from
	/// version 15 on.
	///
	/// Tested on ARM64 (macOS, on an Apple M6): each method against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmLut)]
	public abstract class Lut : AdvSimd
	{
		internal Lut() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>LUTI2 on bytes.</summary>
		[NativeExtern(NativeTarget.C, "vluti2q_laneq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Lookup2Bit(Vector128<byte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vluti2q_laneq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Lookup2Bit(Vector128<sbyte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index);

		/// <summary>LUTI2 on numbers of 16 bits.</summary>
		[NativeExtern(NativeTarget.C, "vluti2q_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Lookup2Bit(Vector128<ushort> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vluti2q_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Lookup2Bit(Vector128<short> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)7)] byte index);

		/// <summary>LUTI4 on bytes.</summary>
		[NativeExtern(NativeTarget.C, "vluti4q_laneq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Lookup4Bit(Vector128<byte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vluti4q_laneq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Lookup4Bit(Vector128<sbyte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)1)] byte index);

		/// <summary>LUTI4 on numbers of 16 bits: the table is the 8 numbers of <paramref name="table0"/> and then the 8 of <paramref name="table1"/>.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vluti4q_laneq_u16_x2", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Lookup4Bit(Vector128<ushort> table0, Vector128<ushort> table1, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "il2x_vluti4q_laneq_s16_x2", Header = "il2x_simd.h")]
		public static extern Vector128<short> Lookup4Bit(Vector128<short> table0, Vector128<short> table1, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmLut, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
