using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The bit permutation instructions of SVE2 (BDEP, BEXT, BGRP): the bits of a number moved by a mask,
	/// as PDEP and PEXT of x86 do it. .NET has no class for them. An extension: <see cref="IsSupported"/> is
	/// true in a build with --simd-extension svebitperm, which is a build with SVE2 too, and without it the
	/// methods throw.
	///
	/// The vectors are Vector&lt;T&gt; of 128 bits, as in the class Sve, and the functions are those of
	/// il2x_simd.h.
	///
	/// Tested on Linux ARM64 (Cortex-A720) and Windows ARM64 (Nvidia N1X): each method against plain code
	/// (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSveBitperm)]
	public abstract class SveBitperm : ArmBase
	{
		internal SveBitperm() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>BDEP: the lowest bits of each number, moved to the places where the mask has a 1; every other bit is 0.</summary>
		public static Vector<byte> BitDeposit(Vector<byte> value, Vector<byte> mask) => BitDeposit128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bdep_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> BitDeposit128(Vector128<byte> value, Vector128<byte> mask);

		public static Vector<ushort> BitDeposit(Vector<ushort> value, Vector<ushort> mask) => BitDeposit128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bdep_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> BitDeposit128(Vector128<ushort> value, Vector128<ushort> mask);

		public static Vector<uint> BitDeposit(Vector<uint> value, Vector<uint> mask) => BitDeposit128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bdep_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> BitDeposit128(Vector128<uint> value, Vector128<uint> mask);

		public static Vector<ulong> BitDeposit(Vector<ulong> value, Vector<ulong> mask) => BitDeposit128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bdep_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BitDeposit128(Vector128<ulong> value, Vector128<ulong> mask);

		/// <summary>BEXT: the bits of each number at the places where the mask has a 1, moved together to the lowest places; every other bit is 0.</summary>
		public static Vector<byte> BitExtract(Vector<byte> value, Vector<byte> mask) => BitExtract128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bext_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> BitExtract128(Vector128<byte> value, Vector128<byte> mask);

		public static Vector<ushort> BitExtract(Vector<ushort> value, Vector<ushort> mask) => BitExtract128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bext_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> BitExtract128(Vector128<ushort> value, Vector128<ushort> mask);

		public static Vector<uint> BitExtract(Vector<uint> value, Vector<uint> mask) => BitExtract128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bext_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> BitExtract128(Vector128<uint> value, Vector128<uint> mask);

		public static Vector<ulong> BitExtract(Vector<ulong> value, Vector<ulong> mask) => BitExtract128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bext_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BitExtract128(Vector128<ulong> value, Vector128<ulong> mask);

		/// <summary>BGRP: the bits of each number at the places where the mask has a 1, moved together to the lowest places, and the other bits, in their order, above them.</summary>
		public static Vector<byte> BitGroup(Vector<byte> value, Vector<byte> mask) => BitGroup128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bgrp_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> BitGroup128(Vector128<byte> value, Vector128<byte> mask);

		public static Vector<ushort> BitGroup(Vector<ushort> value, Vector<ushort> mask) => BitGroup128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bgrp_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> BitGroup128(Vector128<ushort> value, Vector128<ushort> mask);

		public static Vector<uint> BitGroup(Vector<uint> value, Vector<uint> mask) => BitGroup128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bgrp_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> BitGroup128(Vector128<uint> value, Vector128<uint> mask);

		public static Vector<ulong> BitGroup(Vector<ulong> value, Vector<ulong> mask) => BitGroup128(value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bgrp_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BitGroup128(Vector128<ulong> value, Vector128<ulong> mask);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSveBitperm, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
