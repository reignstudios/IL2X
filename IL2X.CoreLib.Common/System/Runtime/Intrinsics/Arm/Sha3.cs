using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The SHA-3 instructions of ARMv8.2: the exclusive or of three vectors (EOR3), of a vector with what a mask
	/// leaves of another (BCAX), of a vector with another one rotated left by one bit (RAX1), and of two vectors
	/// rotated right (XAR). An extension: <see cref="IsSupported"/> is true in a build with --simd-extension sha3,
	/// and without it the methods throw.
	///
	/// Tested on ARM64 (Linux and macOS): every method is compared with what .NET 11 computes (Tests/Neon).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSha3)]
	public abstract class Sha3 : ArmBase
	{
		internal Sha3() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "vbcaxq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> BitwiseClearXor(Vector128<byte> xor, Vector128<byte> value, Vector128<byte> mask);

		[NativeExtern(NativeTarget.C, "vbcaxq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> BitwiseClearXor(Vector128<short> xor, Vector128<short> value, Vector128<short> mask);

		[NativeExtern(NativeTarget.C, "vbcaxq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> BitwiseClearXor(Vector128<int> xor, Vector128<int> value, Vector128<int> mask);

		[NativeExtern(NativeTarget.C, "vbcaxq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> BitwiseClearXor(Vector128<long> xor, Vector128<long> value, Vector128<long> mask);

		[NativeExtern(NativeTarget.C, "vbcaxq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> BitwiseClearXor(Vector128<sbyte> xor, Vector128<sbyte> value, Vector128<sbyte> mask);

		[NativeExtern(NativeTarget.C, "vbcaxq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> BitwiseClearXor(Vector128<ushort> xor, Vector128<ushort> value, Vector128<ushort> mask);

		[NativeExtern(NativeTarget.C, "vbcaxq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> BitwiseClearXor(Vector128<uint> xor, Vector128<uint> value, Vector128<uint> mask);

		[NativeExtern(NativeTarget.C, "vbcaxq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> BitwiseClearXor(Vector128<ulong> xor, Vector128<ulong> value, Vector128<ulong> mask);

		[NativeExtern(NativeTarget.C, "vrax1q_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> BitwiseRotateLeftBy1AndXor(Vector128<ulong> xor, Vector128<ulong> rol1);

		[NativeExtern(NativeTarget.C, "veor3q_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Xor(Vector128<byte> value1, Vector128<byte> value2, Vector128<byte> value3);

		[NativeExtern(NativeTarget.C, "veor3q_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Xor(Vector128<short> value1, Vector128<short> value2, Vector128<short> value3);

		[NativeExtern(NativeTarget.C, "veor3q_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Xor(Vector128<int> value1, Vector128<int> value2, Vector128<int> value3);

		[NativeExtern(NativeTarget.C, "veor3q_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> Xor(Vector128<long> value1, Vector128<long> value2, Vector128<long> value3);

		[NativeExtern(NativeTarget.C, "veor3q_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Xor(Vector128<sbyte> value1, Vector128<sbyte> value2, Vector128<sbyte> value3);

		[NativeExtern(NativeTarget.C, "veor3q_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Xor(Vector128<ushort> value1, Vector128<ushort> value2, Vector128<ushort> value3);

		[NativeExtern(NativeTarget.C, "veor3q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Xor(Vector128<uint> value1, Vector128<uint> value2, Vector128<uint> value3);

		[NativeExtern(NativeTarget.C, "veor3q_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Xor(Vector128<ulong> value1, Vector128<ulong> value2, Vector128<ulong> value3);

		[NativeExtern(NativeTarget.C, "vxarq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> XorRotateRight(Vector128<ulong> left, Vector128<ulong> right, [ConstantExpected(Max = (byte)63)] byte count);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSha3, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
