using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// SVE2. An extension: <see cref="IsSupported"/> is true in a build with --simd-extension sve2, which is a
	/// build with SVE too, and without it the methods throw.
	///
	/// The class has every method of .NET 11 and is written by a generator from the declarations of .NET. Each
	/// method is a function of il2x_simd.h (il2x_sv2_&lt;method&gt;_&lt;types&gt;), under the rules of the class
	/// Sve: the vectors are Vector&lt;T&gt; of 128 bits and reach the function as vectors of NEON, a mask is a
	/// vector that is compared with zero on its way in and written as all bits of its true elements on its way
	/// out, and an instruction that has no mask in .NET runs on all elements. An immediate operand is a number
	/// like any other: the function has one case for each value the instruction takes, the C compiler keeps the
	/// one of a constant, and a value outside the range throws ArgumentOutOfRangeException, as in .NET.
	///
	/// Tested on Linux ARM64 (Cortex-A720) and Windows ARM64 (Nvidia N1X), both with registers of 128 bits,
	/// against what .NET 11 prints on the first (Tests/Sve2).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSve2)]
	public abstract unsafe class Sve2 : Sve
	{
		internal Sve2() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector<int> AbsSaturate(Vector<int> value) => AbsSaturate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsSaturate_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AbsSaturate128(Vector128<int> value);

		public static Vector<long> AbsSaturate(Vector<long> value) => AbsSaturate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsSaturate_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AbsSaturate128(Vector128<long> value);

		public static Vector<sbyte> AbsSaturate(Vector<sbyte> value) => AbsSaturate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsSaturate_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AbsSaturate128(Vector128<sbyte> value);

		public static Vector<short> AbsSaturate(Vector<short> value) => AbsSaturate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsSaturate_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AbsSaturate128(Vector128<short> value);

		public static Vector<byte> AbsoluteDifferenceAdd(Vector<byte> addend, Vector<byte> left, Vector<byte> right) => AbsoluteDifferenceAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceAdd_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AbsoluteDifferenceAdd128(Vector128<byte> addend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> AbsoluteDifferenceAdd(Vector<int> addend, Vector<int> left, Vector<int> right) => AbsoluteDifferenceAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceAdd_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AbsoluteDifferenceAdd128(Vector128<int> addend, Vector128<int> left, Vector128<int> right);

		public static Vector<long> AbsoluteDifferenceAdd(Vector<long> addend, Vector<long> left, Vector<long> right) => AbsoluteDifferenceAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceAdd_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AbsoluteDifferenceAdd128(Vector128<long> addend, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> AbsoluteDifferenceAdd(Vector<sbyte> addend, Vector<sbyte> left, Vector<sbyte> right) => AbsoluteDifferenceAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceAdd_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AbsoluteDifferenceAdd128(Vector128<sbyte> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> AbsoluteDifferenceAdd(Vector<short> addend, Vector<short> left, Vector<short> right) => AbsoluteDifferenceAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceAdd_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AbsoluteDifferenceAdd128(Vector128<short> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<uint> AbsoluteDifferenceAdd(Vector<uint> addend, Vector<uint> left, Vector<uint> right) => AbsoluteDifferenceAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceAdd_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AbsoluteDifferenceAdd128(Vector128<uint> addend, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> AbsoluteDifferenceAdd(Vector<ulong> addend, Vector<ulong> left, Vector<ulong> right) => AbsoluteDifferenceAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceAdd_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AbsoluteDifferenceAdd128(Vector128<ulong> addend, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> AbsoluteDifferenceAdd(Vector<ushort> addend, Vector<ushort> left, Vector<ushort> right) => AbsoluteDifferenceAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceAdd_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AbsoluteDifferenceAdd128(Vector128<ushort> addend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<ushort> AbsoluteDifferenceWideningEven(Vector<byte> left, Vector<byte> right) => AbsoluteDifferenceWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningEven_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AbsoluteDifferenceWideningEven128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<long> AbsoluteDifferenceWideningEven(Vector<int> left, Vector<int> right) => AbsoluteDifferenceWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningEven_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AbsoluteDifferenceWideningEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<short> AbsoluteDifferenceWideningEven(Vector<sbyte> left, Vector<sbyte> right) => AbsoluteDifferenceWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningEven_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AbsoluteDifferenceWideningEven128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> AbsoluteDifferenceWideningEven(Vector<short> left, Vector<short> right) => AbsoluteDifferenceWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningEven_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AbsoluteDifferenceWideningEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<ulong> AbsoluteDifferenceWideningEven(Vector<uint> left, Vector<uint> right) => AbsoluteDifferenceWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningEven_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AbsoluteDifferenceWideningEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> AbsoluteDifferenceWideningEven(Vector<ushort> left, Vector<ushort> right) => AbsoluteDifferenceWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningEven_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AbsoluteDifferenceWideningEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> AbsoluteDifferenceWideningLowerAndAddEven(Vector<int> addend, Vector<short> left, Vector<short> right) => AbsoluteDifferenceWideningLowerAndAddEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AbsoluteDifferenceWideningLowerAndAddEven128(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> AbsoluteDifferenceWideningLowerAndAddEven(Vector<long> addend, Vector<int> left, Vector<int> right) => AbsoluteDifferenceWideningLowerAndAddEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AbsoluteDifferenceWideningLowerAndAddEven128(Vector128<long> addend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> AbsoluteDifferenceWideningLowerAndAddEven(Vector<short> addend, Vector<sbyte> left, Vector<sbyte> right) => AbsoluteDifferenceWideningLowerAndAddEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AbsoluteDifferenceWideningLowerAndAddEven128(Vector128<short> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<uint> AbsoluteDifferenceWideningLowerAndAddEven(Vector<uint> addend, Vector<ushort> left, Vector<ushort> right) => AbsoluteDifferenceWideningLowerAndAddEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_u32_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AbsoluteDifferenceWideningLowerAndAddEven128(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<ulong> AbsoluteDifferenceWideningLowerAndAddEven(Vector<ulong> addend, Vector<uint> left, Vector<uint> right) => AbsoluteDifferenceWideningLowerAndAddEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_u64_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AbsoluteDifferenceWideningLowerAndAddEven128(Vector128<ulong> addend, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ushort> AbsoluteDifferenceWideningLowerAndAddEven(Vector<ushort> addend, Vector<byte> left, Vector<byte> right) => AbsoluteDifferenceWideningLowerAndAddEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_u16_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AbsoluteDifferenceWideningLowerAndAddEven128(Vector128<ushort> addend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> AbsoluteDifferenceWideningLowerAndAddOdd(Vector<int> addend, Vector<short> left, Vector<short> right) => AbsoluteDifferenceWideningLowerAndAddOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AbsoluteDifferenceWideningLowerAndAddOdd128(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> AbsoluteDifferenceWideningLowerAndAddOdd(Vector<long> addend, Vector<int> left, Vector<int> right) => AbsoluteDifferenceWideningLowerAndAddOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AbsoluteDifferenceWideningLowerAndAddOdd128(Vector128<long> addend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> AbsoluteDifferenceWideningLowerAndAddOdd(Vector<short> addend, Vector<sbyte> left, Vector<sbyte> right) => AbsoluteDifferenceWideningLowerAndAddOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AbsoluteDifferenceWideningLowerAndAddOdd128(Vector128<short> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<uint> AbsoluteDifferenceWideningLowerAndAddOdd(Vector<uint> addend, Vector<ushort> left, Vector<ushort> right) => AbsoluteDifferenceWideningLowerAndAddOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_u32_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AbsoluteDifferenceWideningLowerAndAddOdd128(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<ulong> AbsoluteDifferenceWideningLowerAndAddOdd(Vector<ulong> addend, Vector<uint> left, Vector<uint> right) => AbsoluteDifferenceWideningLowerAndAddOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_u64_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AbsoluteDifferenceWideningLowerAndAddOdd128(Vector128<ulong> addend, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ushort> AbsoluteDifferenceWideningLowerAndAddOdd(Vector<ushort> addend, Vector<byte> left, Vector<byte> right) => AbsoluteDifferenceWideningLowerAndAddOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_u16_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AbsoluteDifferenceWideningLowerAndAddOdd128(Vector128<ushort> addend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<ushort> AbsoluteDifferenceWideningOdd(Vector<byte> left, Vector<byte> right) => AbsoluteDifferenceWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningOdd_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AbsoluteDifferenceWideningOdd128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<long> AbsoluteDifferenceWideningOdd(Vector<int> left, Vector<int> right) => AbsoluteDifferenceWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningOdd_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AbsoluteDifferenceWideningOdd128(Vector128<int> left, Vector128<int> right);

		public static Vector<short> AbsoluteDifferenceWideningOdd(Vector<sbyte> left, Vector<sbyte> right) => AbsoluteDifferenceWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningOdd_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AbsoluteDifferenceWideningOdd128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> AbsoluteDifferenceWideningOdd(Vector<short> left, Vector<short> right) => AbsoluteDifferenceWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningOdd_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AbsoluteDifferenceWideningOdd128(Vector128<short> left, Vector128<short> right);

		public static Vector<ulong> AbsoluteDifferenceWideningOdd(Vector<uint> left, Vector<uint> right) => AbsoluteDifferenceWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningOdd_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AbsoluteDifferenceWideningOdd128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> AbsoluteDifferenceWideningOdd(Vector<ushort> left, Vector<ushort> right) => AbsoluteDifferenceWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AbsoluteDifferenceWideningOdd_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AbsoluteDifferenceWideningOdd128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<uint> AddCarryWideningEven(Vector<uint> left, Vector<uint> right, Vector<uint> carry) => AddCarryWideningEven128(left.AsVector128(), right.AsVector128(), carry.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddCarryWideningEven_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddCarryWideningEven128(Vector128<uint> left, Vector128<uint> right, Vector128<uint> carry);

		public static Vector<ulong> AddCarryWideningEven(Vector<ulong> left, Vector<ulong> right, Vector<ulong> carry) => AddCarryWideningEven128(left.AsVector128(), right.AsVector128(), carry.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddCarryWideningEven_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddCarryWideningEven128(Vector128<ulong> left, Vector128<ulong> right, Vector128<ulong> carry);

		public static Vector<uint> AddCarryWideningOdd(Vector<uint> left, Vector<uint> right, Vector<uint> carry) => AddCarryWideningOdd128(left.AsVector128(), right.AsVector128(), carry.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddCarryWideningOdd_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddCarryWideningOdd128(Vector128<uint> left, Vector128<uint> right, Vector128<uint> carry);

		public static Vector<ulong> AddCarryWideningOdd(Vector<ulong> left, Vector<ulong> right, Vector<ulong> carry) => AddCarryWideningOdd128(left.AsVector128(), right.AsVector128(), carry.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddCarryWideningOdd_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddCarryWideningOdd128(Vector128<ulong> left, Vector128<ulong> right, Vector128<ulong> carry);

		public static Vector<short> AddHighNarrowingEven(Vector<int> left, Vector<int> right) => AddHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingEven_s32_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddHighNarrowingEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<int> AddHighNarrowingEven(Vector<long> left, Vector<long> right) => AddHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingEven_s64_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddHighNarrowingEven128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> AddHighNarrowingEven(Vector<short> left, Vector<short> right) => AddHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingEven_s16_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddHighNarrowingEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> AddHighNarrowingEven(Vector<uint> left, Vector<uint> right) => AddHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingEven_u32_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddHighNarrowingEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> AddHighNarrowingEven(Vector<ulong> left, Vector<ulong> right) => AddHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingEven_u64_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddHighNarrowingEven128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<byte> AddHighNarrowingEven(Vector<ushort> left, Vector<ushort> right) => AddHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingEven_u16_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AddHighNarrowingEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> AddHighNarrowingOdd(Vector<byte> even, Vector<ushort> left, Vector<ushort> right) => AddHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingOdd_u8_u16_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AddHighNarrowingOdd128(Vector128<byte> even, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> AddHighNarrowingOdd(Vector<int> even, Vector<long> left, Vector<long> right) => AddHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingOdd_s32_s64_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddHighNarrowingOdd128(Vector128<int> even, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> AddHighNarrowingOdd(Vector<sbyte> even, Vector<short> left, Vector<short> right) => AddHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingOdd_s8_s16_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddHighNarrowingOdd128(Vector128<sbyte> even, Vector128<short> left, Vector128<short> right);

		public static Vector<short> AddHighNarrowingOdd(Vector<short> even, Vector<int> left, Vector<int> right) => AddHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingOdd_s16_s32_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddHighNarrowingOdd128(Vector128<short> even, Vector128<int> left, Vector128<int> right);

		public static Vector<uint> AddHighNarrowingOdd(Vector<uint> even, Vector<ulong> left, Vector<ulong> right) => AddHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingOdd_u32_u64_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddHighNarrowingOdd128(Vector128<uint> even, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> AddHighNarrowingOdd(Vector<ushort> even, Vector<uint> left, Vector<uint> right) => AddHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddHighNarrowingOdd_u16_u32_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddHighNarrowingOdd128(Vector128<ushort> even, Vector128<uint> left, Vector128<uint> right);

		public static Vector<byte> AddPairwise(Vector<byte> left, Vector<byte> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AddPairwise128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> AddPairwise(Vector<double> left, Vector<double> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> AddPairwise128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> AddPairwise(Vector<float> left, Vector<float> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> AddPairwise128(Vector128<float> left, Vector128<float> right);

		public static Vector<int> AddPairwise(Vector<int> left, Vector<int> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddPairwise128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> AddPairwise(Vector<long> left, Vector<long> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddPairwise128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> AddPairwise(Vector<sbyte> left, Vector<sbyte> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddPairwise128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> AddPairwise(Vector<short> left, Vector<short> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddPairwise128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> AddPairwise(Vector<uint> left, Vector<uint> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddPairwise128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> AddPairwise(Vector<ulong> left, Vector<ulong> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddPairwise128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> AddPairwise(Vector<ushort> left, Vector<ushort> right) => AddPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwise_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddPairwise128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> AddPairwiseWideningAndAdd(Vector<int> left, Vector<short> right) => AddPairwiseWideningAndAdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwiseWideningAndAdd_s32_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddPairwiseWideningAndAdd128(Vector128<int> left, Vector128<short> right);

		public static Vector<long> AddPairwiseWideningAndAdd(Vector<long> left, Vector<int> right) => AddPairwiseWideningAndAdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwiseWideningAndAdd_s64_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddPairwiseWideningAndAdd128(Vector128<long> left, Vector128<int> right);

		public static Vector<short> AddPairwiseWideningAndAdd(Vector<short> left, Vector<sbyte> right) => AddPairwiseWideningAndAdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwiseWideningAndAdd_s16_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddPairwiseWideningAndAdd128(Vector128<short> left, Vector128<sbyte> right);

		public static Vector<uint> AddPairwiseWideningAndAdd(Vector<uint> left, Vector<ushort> right) => AddPairwiseWideningAndAdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwiseWideningAndAdd_u32_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddPairwiseWideningAndAdd128(Vector128<uint> left, Vector128<ushort> right);

		public static Vector<ulong> AddPairwiseWideningAndAdd(Vector<ulong> left, Vector<uint> right) => AddPairwiseWideningAndAdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwiseWideningAndAdd_u64_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddPairwiseWideningAndAdd128(Vector128<ulong> left, Vector128<uint> right);

		public static Vector<ushort> AddPairwiseWideningAndAdd(Vector<ushort> left, Vector<byte> right) => AddPairwiseWideningAndAdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddPairwiseWideningAndAdd_u16_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddPairwiseWideningAndAdd128(Vector128<ushort> left, Vector128<byte> right);

		public static Vector<byte> AddRotateComplex(Vector<byte> left, Vector<byte> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRotateComplex_u8_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AddRotateComplex128(Vector128<byte> left, Vector128<byte> right, int rotation);

		public static Vector<int> AddRotateComplex(Vector<int> left, Vector<int> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRotateComplex_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddRotateComplex128(Vector128<int> left, Vector128<int> right, int rotation);

		public static Vector<long> AddRotateComplex(Vector<long> left, Vector<long> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRotateComplex_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddRotateComplex128(Vector128<long> left, Vector128<long> right, int rotation);

		public static Vector<sbyte> AddRotateComplex(Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRotateComplex_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddRotateComplex128(Vector128<sbyte> left, Vector128<sbyte> right, int rotation);

		public static Vector<short> AddRotateComplex(Vector<short> left, Vector<short> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRotateComplex_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddRotateComplex128(Vector128<short> left, Vector128<short> right, int rotation);

		public static Vector<uint> AddRotateComplex(Vector<uint> left, Vector<uint> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRotateComplex_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddRotateComplex128(Vector128<uint> left, Vector128<uint> right, int rotation);

		public static Vector<ulong> AddRotateComplex(Vector<ulong> left, Vector<ulong> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRotateComplex_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddRotateComplex128(Vector128<ulong> left, Vector128<ulong> right, int rotation);

		public static Vector<ushort> AddRotateComplex(Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRotateComplex_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddRotateComplex128(Vector128<ushort> left, Vector128<ushort> right, int rotation);

		public static Vector<short> AddRoundedHighNarrowingEven(Vector<int> left, Vector<int> right) => AddRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingEven_s32_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddRoundedHighNarrowingEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<int> AddRoundedHighNarrowingEven(Vector<long> left, Vector<long> right) => AddRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingEven_s64_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddRoundedHighNarrowingEven128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> AddRoundedHighNarrowingEven(Vector<short> left, Vector<short> right) => AddRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingEven_s16_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddRoundedHighNarrowingEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> AddRoundedHighNarrowingEven(Vector<uint> left, Vector<uint> right) => AddRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingEven_u32_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddRoundedHighNarrowingEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> AddRoundedHighNarrowingEven(Vector<ulong> left, Vector<ulong> right) => AddRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingEven_u64_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddRoundedHighNarrowingEven128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<byte> AddRoundedHighNarrowingEven(Vector<ushort> left, Vector<ushort> right) => AddRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingEven_u16_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AddRoundedHighNarrowingEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> AddRoundedHighNarrowingOdd(Vector<byte> even, Vector<ushort> left, Vector<ushort> right) => AddRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingOdd_u8_u16_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AddRoundedHighNarrowingOdd128(Vector128<byte> even, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> AddRoundedHighNarrowingOdd(Vector<int> even, Vector<long> left, Vector<long> right) => AddRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingOdd_s32_s64_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddRoundedHighNarrowingOdd128(Vector128<int> even, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> AddRoundedHighNarrowingOdd(Vector<sbyte> even, Vector<short> left, Vector<short> right) => AddRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingOdd_s8_s16_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddRoundedHighNarrowingOdd128(Vector128<sbyte> even, Vector128<short> left, Vector128<short> right);

		public static Vector<short> AddRoundedHighNarrowingOdd(Vector<short> even, Vector<int> left, Vector<int> right) => AddRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingOdd_s16_s32_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddRoundedHighNarrowingOdd128(Vector128<short> even, Vector128<int> left, Vector128<int> right);

		public static Vector<uint> AddRoundedHighNarrowingOdd(Vector<uint> even, Vector<ulong> left, Vector<ulong> right) => AddRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingOdd_u32_u64_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddRoundedHighNarrowingOdd128(Vector128<uint> even, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> AddRoundedHighNarrowingOdd(Vector<ushort> even, Vector<uint> left, Vector<uint> right) => AddRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddRoundedHighNarrowingOdd_u16_u32_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddRoundedHighNarrowingOdd128(Vector128<ushort> even, Vector128<uint> left, Vector128<uint> right);

		public static new Vector<byte> AddSaturate(Vector<byte> left, Vector<byte> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AddSaturate128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<byte> AddSaturate(Vector<byte> left, Vector<sbyte> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_u8_s8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> AddSaturate128(Vector128<byte> left, Vector128<sbyte> right);

		public static new Vector<int> AddSaturate(Vector<int> left, Vector<int> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddSaturate128(Vector128<int> left, Vector128<int> right);

		public static Vector<int> AddSaturate(Vector<int> left, Vector<uint> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_s32_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddSaturate128(Vector128<int> left, Vector128<uint> right);

		public static new Vector<long> AddSaturate(Vector<long> left, Vector<long> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddSaturate128(Vector128<long> left, Vector128<long> right);

		public static Vector<long> AddSaturate(Vector<long> left, Vector<ulong> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddSaturate128(Vector128<long> left, Vector128<ulong> right);

		public static Vector<sbyte> AddSaturate(Vector<sbyte> left, Vector<byte> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_s8_u8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddSaturate128(Vector128<sbyte> left, Vector128<byte> right);

		public static new Vector<sbyte> AddSaturate(Vector<sbyte> left, Vector<sbyte> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddSaturate128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static new Vector<short> AddSaturate(Vector<short> left, Vector<short> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddSaturate128(Vector128<short> left, Vector128<short> right);

		public static Vector<short> AddSaturate(Vector<short> left, Vector<ushort> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_s16_u16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddSaturate128(Vector128<short> left, Vector128<ushort> right);

		public static Vector<uint> AddSaturate(Vector<uint> left, Vector<int> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_u32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddSaturate128(Vector128<uint> left, Vector128<int> right);

		public static new Vector<uint> AddSaturate(Vector<uint> left, Vector<uint> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddSaturate128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> AddSaturate(Vector<ulong> left, Vector<long> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_u64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddSaturate128(Vector128<ulong> left, Vector128<long> right);

		public static new Vector<ulong> AddSaturate(Vector<ulong> left, Vector<ulong> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddSaturate128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> AddSaturate(Vector<ushort> left, Vector<short> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_u16_s16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddSaturate128(Vector128<ushort> left, Vector128<short> right);

		public static new Vector<ushort> AddSaturate(Vector<ushort> left, Vector<ushort> right) => AddSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturate_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddSaturate128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> AddSaturateRotateComplex(Vector<int> left, Vector<int> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddSaturateRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturateRotateComplex_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddSaturateRotateComplex128(Vector128<int> left, Vector128<int> right, int rotation);

		public static Vector<long> AddSaturateRotateComplex(Vector<long> left, Vector<long> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddSaturateRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturateRotateComplex_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddSaturateRotateComplex128(Vector128<long> left, Vector128<long> right, int rotation);

		public static Vector<sbyte> AddSaturateRotateComplex(Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddSaturateRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturateRotateComplex_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> AddSaturateRotateComplex128(Vector128<sbyte> left, Vector128<sbyte> right, int rotation);

		public static Vector<short> AddSaturateRotateComplex(Vector<short> left, Vector<short> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddSaturateRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddSaturateRotateComplex_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddSaturateRotateComplex128(Vector128<short> left, Vector128<short> right, int rotation);

		public static Vector<ushort> AddWideningEven(Vector<byte> left, Vector<byte> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddWideningEven128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<long> AddWideningEven(Vector<int> left, Vector<int> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddWideningEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<int> AddWideningEven(Vector<int> left, Vector<short> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_s32_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddWideningEven128(Vector128<int> left, Vector128<short> right);

		public static Vector<long> AddWideningEven(Vector<long> left, Vector<int> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_s64_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddWideningEven128(Vector128<long> left, Vector128<int> right);

		public static Vector<short> AddWideningEven(Vector<sbyte> left, Vector<sbyte> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddWideningEven128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> AddWideningEven(Vector<short> left, Vector<sbyte> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_s16_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddWideningEven128(Vector128<short> left, Vector128<sbyte> right);

		public static Vector<int> AddWideningEven(Vector<short> left, Vector<short> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddWideningEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<ulong> AddWideningEven(Vector<uint> left, Vector<uint> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddWideningEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> AddWideningEven(Vector<uint> left, Vector<ushort> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_u32_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddWideningEven128(Vector128<uint> left, Vector128<ushort> right);

		public static Vector<ulong> AddWideningEven(Vector<ulong> left, Vector<uint> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_u64_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddWideningEven128(Vector128<ulong> left, Vector128<uint> right);

		public static Vector<ushort> AddWideningEven(Vector<ushort> left, Vector<byte> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_u16_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddWideningEven128(Vector128<ushort> left, Vector128<byte> right);

		public static Vector<uint> AddWideningEven(Vector<ushort> left, Vector<ushort> right) => AddWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEven_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddWideningEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<long> AddWideningEvenOdd(Vector<int> leftEven, Vector<int> rightOdd) => AddWideningEvenOdd128(leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEvenOdd_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddWideningEvenOdd128(Vector128<int> leftEven, Vector128<int> rightOdd);

		public static Vector<short> AddWideningEvenOdd(Vector<sbyte> leftEven, Vector<sbyte> rightOdd) => AddWideningEvenOdd128(leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEvenOdd_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddWideningEvenOdd128(Vector128<sbyte> leftEven, Vector128<sbyte> rightOdd);

		public static Vector<int> AddWideningEvenOdd(Vector<short> leftEven, Vector<short> rightOdd) => AddWideningEvenOdd128(leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningEvenOdd_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddWideningEvenOdd128(Vector128<short> leftEven, Vector128<short> rightOdd);

		public static Vector<ushort> AddWideningOdd(Vector<byte> left, Vector<byte> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddWideningOdd128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<long> AddWideningOdd(Vector<int> left, Vector<int> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddWideningOdd128(Vector128<int> left, Vector128<int> right);

		public static Vector<int> AddWideningOdd(Vector<int> left, Vector<short> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_s32_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddWideningOdd128(Vector128<int> left, Vector128<short> right);

		public static Vector<long> AddWideningOdd(Vector<long> left, Vector<int> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_s64_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> AddWideningOdd128(Vector128<long> left, Vector128<int> right);

		public static Vector<short> AddWideningOdd(Vector<sbyte> left, Vector<sbyte> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddWideningOdd128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> AddWideningOdd(Vector<short> left, Vector<sbyte> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_s16_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> AddWideningOdd128(Vector128<short> left, Vector128<sbyte> right);

		public static Vector<int> AddWideningOdd(Vector<short> left, Vector<short> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> AddWideningOdd128(Vector128<short> left, Vector128<short> right);

		public static Vector<ulong> AddWideningOdd(Vector<uint> left, Vector<uint> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddWideningOdd128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> AddWideningOdd(Vector<uint> left, Vector<ushort> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_u32_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddWideningOdd128(Vector128<uint> left, Vector128<ushort> right);

		public static Vector<ulong> AddWideningOdd(Vector<ulong> left, Vector<uint> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_u64_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> AddWideningOdd128(Vector128<ulong> left, Vector128<uint> right);

		public static Vector<ushort> AddWideningOdd(Vector<ushort> left, Vector<byte> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_u16_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> AddWideningOdd128(Vector128<ushort> left, Vector128<byte> right);

		public static Vector<uint> AddWideningOdd(Vector<ushort> left, Vector<ushort> right) => AddWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_AddWideningOdd_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> AddWideningOdd128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> BitwiseClearXor(Vector<byte> xor, Vector<byte> value, Vector<byte> mask) => BitwiseClearXor128(xor.AsVector128(), value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseClearXor_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> BitwiseClearXor128(Vector128<byte> xor, Vector128<byte> value, Vector128<byte> mask);

		public static Vector<int> BitwiseClearXor(Vector<int> xor, Vector<int> value, Vector<int> mask) => BitwiseClearXor128(xor.AsVector128(), value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseClearXor_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> BitwiseClearXor128(Vector128<int> xor, Vector128<int> value, Vector128<int> mask);

		public static Vector<long> BitwiseClearXor(Vector<long> xor, Vector<long> value, Vector<long> mask) => BitwiseClearXor128(xor.AsVector128(), value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseClearXor_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> BitwiseClearXor128(Vector128<long> xor, Vector128<long> value, Vector128<long> mask);

		public static Vector<sbyte> BitwiseClearXor(Vector<sbyte> xor, Vector<sbyte> value, Vector<sbyte> mask) => BitwiseClearXor128(xor.AsVector128(), value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseClearXor_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> BitwiseClearXor128(Vector128<sbyte> xor, Vector128<sbyte> value, Vector128<sbyte> mask);

		public static Vector<short> BitwiseClearXor(Vector<short> xor, Vector<short> value, Vector<short> mask) => BitwiseClearXor128(xor.AsVector128(), value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseClearXor_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> BitwiseClearXor128(Vector128<short> xor, Vector128<short> value, Vector128<short> mask);

		public static Vector<uint> BitwiseClearXor(Vector<uint> xor, Vector<uint> value, Vector<uint> mask) => BitwiseClearXor128(xor.AsVector128(), value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseClearXor_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> BitwiseClearXor128(Vector128<uint> xor, Vector128<uint> value, Vector128<uint> mask);

		public static Vector<ulong> BitwiseClearXor(Vector<ulong> xor, Vector<ulong> value, Vector<ulong> mask) => BitwiseClearXor128(xor.AsVector128(), value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseClearXor_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BitwiseClearXor128(Vector128<ulong> xor, Vector128<ulong> value, Vector128<ulong> mask);

		public static Vector<ushort> BitwiseClearXor(Vector<ushort> xor, Vector<ushort> value, Vector<ushort> mask) => BitwiseClearXor128(xor.AsVector128(), value.AsVector128(), mask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseClearXor_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> BitwiseClearXor128(Vector128<ushort> xor, Vector128<ushort> value, Vector128<ushort> mask);

		public static Vector<byte> BitwiseSelect(Vector<byte> select, Vector<byte> left, Vector<byte> right) => BitwiseSelect128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelect_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> BitwiseSelect128(Vector128<byte> select, Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> BitwiseSelect(Vector<int> select, Vector<int> left, Vector<int> right) => BitwiseSelect128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelect_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> BitwiseSelect128(Vector128<int> select, Vector128<int> left, Vector128<int> right);

		public static Vector<long> BitwiseSelect(Vector<long> select, Vector<long> left, Vector<long> right) => BitwiseSelect128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelect_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> BitwiseSelect128(Vector128<long> select, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> BitwiseSelect(Vector<sbyte> select, Vector<sbyte> left, Vector<sbyte> right) => BitwiseSelect128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelect_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> BitwiseSelect128(Vector128<sbyte> select, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> BitwiseSelect(Vector<short> select, Vector<short> left, Vector<short> right) => BitwiseSelect128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelect_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> BitwiseSelect128(Vector128<short> select, Vector128<short> left, Vector128<short> right);

		public static Vector<uint> BitwiseSelect(Vector<uint> select, Vector<uint> left, Vector<uint> right) => BitwiseSelect128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelect_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> BitwiseSelect128(Vector128<uint> select, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> BitwiseSelect(Vector<ulong> select, Vector<ulong> left, Vector<ulong> right) => BitwiseSelect128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelect_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BitwiseSelect128(Vector128<ulong> select, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> BitwiseSelect(Vector<ushort> select, Vector<ushort> left, Vector<ushort> right) => BitwiseSelect128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelect_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> BitwiseSelect128(Vector128<ushort> select, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> BitwiseSelectLeftInverted(Vector<byte> select, Vector<byte> left, Vector<byte> right) => BitwiseSelectLeftInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectLeftInverted_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> BitwiseSelectLeftInverted128(Vector128<byte> select, Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> BitwiseSelectLeftInverted(Vector<int> select, Vector<int> left, Vector<int> right) => BitwiseSelectLeftInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectLeftInverted_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> BitwiseSelectLeftInverted128(Vector128<int> select, Vector128<int> left, Vector128<int> right);

		public static Vector<long> BitwiseSelectLeftInverted(Vector<long> select, Vector<long> left, Vector<long> right) => BitwiseSelectLeftInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectLeftInverted_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> BitwiseSelectLeftInverted128(Vector128<long> select, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> BitwiseSelectLeftInverted(Vector<sbyte> select, Vector<sbyte> left, Vector<sbyte> right) => BitwiseSelectLeftInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectLeftInverted_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> BitwiseSelectLeftInverted128(Vector128<sbyte> select, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> BitwiseSelectLeftInverted(Vector<short> select, Vector<short> left, Vector<short> right) => BitwiseSelectLeftInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectLeftInverted_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> BitwiseSelectLeftInverted128(Vector128<short> select, Vector128<short> left, Vector128<short> right);

		public static Vector<uint> BitwiseSelectLeftInverted(Vector<uint> select, Vector<uint> left, Vector<uint> right) => BitwiseSelectLeftInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectLeftInverted_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> BitwiseSelectLeftInverted128(Vector128<uint> select, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> BitwiseSelectLeftInverted(Vector<ulong> select, Vector<ulong> left, Vector<ulong> right) => BitwiseSelectLeftInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectLeftInverted_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BitwiseSelectLeftInverted128(Vector128<ulong> select, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> BitwiseSelectLeftInverted(Vector<ushort> select, Vector<ushort> left, Vector<ushort> right) => BitwiseSelectLeftInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectLeftInverted_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> BitwiseSelectLeftInverted128(Vector128<ushort> select, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> BitwiseSelectRightInverted(Vector<byte> select, Vector<byte> left, Vector<byte> right) => BitwiseSelectRightInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectRightInverted_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> BitwiseSelectRightInverted128(Vector128<byte> select, Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> BitwiseSelectRightInverted(Vector<int> select, Vector<int> left, Vector<int> right) => BitwiseSelectRightInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectRightInverted_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> BitwiseSelectRightInverted128(Vector128<int> select, Vector128<int> left, Vector128<int> right);

		public static Vector<long> BitwiseSelectRightInverted(Vector<long> select, Vector<long> left, Vector<long> right) => BitwiseSelectRightInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectRightInverted_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> BitwiseSelectRightInverted128(Vector128<long> select, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> BitwiseSelectRightInverted(Vector<sbyte> select, Vector<sbyte> left, Vector<sbyte> right) => BitwiseSelectRightInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectRightInverted_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> BitwiseSelectRightInverted128(Vector128<sbyte> select, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> BitwiseSelectRightInverted(Vector<short> select, Vector<short> left, Vector<short> right) => BitwiseSelectRightInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectRightInverted_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> BitwiseSelectRightInverted128(Vector128<short> select, Vector128<short> left, Vector128<short> right);

		public static Vector<uint> BitwiseSelectRightInverted(Vector<uint> select, Vector<uint> left, Vector<uint> right) => BitwiseSelectRightInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectRightInverted_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> BitwiseSelectRightInverted128(Vector128<uint> select, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> BitwiseSelectRightInverted(Vector<ulong> select, Vector<ulong> left, Vector<ulong> right) => BitwiseSelectRightInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectRightInverted_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BitwiseSelectRightInverted128(Vector128<ulong> select, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> BitwiseSelectRightInverted(Vector<ushort> select, Vector<ushort> left, Vector<ushort> right) => BitwiseSelectRightInverted128(select.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_BitwiseSelectRightInverted_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> BitwiseSelectRightInverted128(Vector128<ushort> select, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<double> ConvertToDoubleOdd(Vector<float> value) => ConvertToDoubleOdd128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ConvertToDoubleOdd_f32_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConvertToDoubleOdd128(Vector128<float> value);

		public static Vector<float> ConvertToSingleEvenRoundToOdd(Vector<double> value) => ConvertToSingleEvenRoundToOdd128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ConvertToSingleEvenRoundToOdd_f64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConvertToSingleEvenRoundToOdd128(Vector128<double> value);

		public static Vector<float> ConvertToSingleOdd(Vector<float> even, Vector<double> value) => ConvertToSingleOdd128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ConvertToSingleOdd_f32_f64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConvertToSingleOdd128(Vector128<float> even, Vector128<double> value);

		public static Vector<float> ConvertToSingleOddRoundToOdd(Vector<float> even, Vector<double> value) => ConvertToSingleOddRoundToOdd128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ConvertToSingleOddRoundToOdd_f32_f64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConvertToSingleOddRoundToOdd128(Vector128<float> even, Vector128<double> value);

		public static Vector<uint> CountMatchingElements(Vector<int> mask, Vector<int> left, Vector<int> right) => CountMatchingElements128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CountMatchingElements_s32_s32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CountMatchingElements128(Vector128<int> mask, Vector128<int> left, Vector128<int> right);

		public static Vector<ulong> CountMatchingElements(Vector<long> mask, Vector<long> left, Vector<long> right) => CountMatchingElements128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CountMatchingElements_s64_s64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CountMatchingElements128(Vector128<long> mask, Vector128<long> left, Vector128<long> right);

		public static Vector<uint> CountMatchingElements(Vector<uint> mask, Vector<uint> left, Vector<uint> right) => CountMatchingElements128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CountMatchingElements_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CountMatchingElements128(Vector128<uint> mask, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> CountMatchingElements(Vector<ulong> mask, Vector<ulong> left, Vector<ulong> right) => CountMatchingElements128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CountMatchingElements_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CountMatchingElements128(Vector128<ulong> mask, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<byte> CountMatchingElementsIn128BitSegments(Vector<byte> left, Vector<byte> right) => CountMatchingElementsIn128BitSegments128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CountMatchingElementsIn128BitSegments_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CountMatchingElementsIn128BitSegments128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<byte> CountMatchingElementsIn128BitSegments(Vector<sbyte> left, Vector<sbyte> right) => CountMatchingElementsIn128BitSegments128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CountMatchingElementsIn128BitSegments_s8_s8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CountMatchingElementsIn128BitSegments128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<byte> CreateWhileGreaterThanMaskByte(int left, int right) => CreateWhileGreaterThanMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskByte_ns32_ns32_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileGreaterThanMaskByte128(int left, int right);

		public static Vector<byte> CreateWhileGreaterThanMaskByte(long left, long right) => CreateWhileGreaterThanMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskByte_ns64_ns64_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileGreaterThanMaskByte128(long left, long right);

		public static Vector<byte> CreateWhileGreaterThanMaskByte(uint left, uint right) => CreateWhileGreaterThanMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskByte_nu32_nu32_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileGreaterThanMaskByte128(uint left, uint right);

		public static Vector<byte> CreateWhileGreaterThanMaskByte(ulong left, ulong right) => CreateWhileGreaterThanMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskByte_nu64_nu64_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileGreaterThanMaskByte128(ulong left, ulong right);

		public static Vector<double> CreateWhileGreaterThanMaskDouble(int left, int right) => CreateWhileGreaterThanMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskDouble_ns32_ns32_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileGreaterThanMaskDouble128(int left, int right);

		public static Vector<double> CreateWhileGreaterThanMaskDouble(long left, long right) => CreateWhileGreaterThanMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskDouble_ns64_ns64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileGreaterThanMaskDouble128(long left, long right);

		public static Vector<double> CreateWhileGreaterThanMaskDouble(uint left, uint right) => CreateWhileGreaterThanMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskDouble_nu32_nu32_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileGreaterThanMaskDouble128(uint left, uint right);

		public static Vector<double> CreateWhileGreaterThanMaskDouble(ulong left, ulong right) => CreateWhileGreaterThanMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskDouble_nu64_nu64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileGreaterThanMaskDouble128(ulong left, ulong right);

		public static Vector<short> CreateWhileGreaterThanMaskInt16(int left, int right) => CreateWhileGreaterThanMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt16_ns32_ns32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileGreaterThanMaskInt16128(int left, int right);

		public static Vector<short> CreateWhileGreaterThanMaskInt16(long left, long right) => CreateWhileGreaterThanMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt16_ns64_ns64_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileGreaterThanMaskInt16128(long left, long right);

		public static Vector<short> CreateWhileGreaterThanMaskInt16(uint left, uint right) => CreateWhileGreaterThanMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt16_nu32_nu32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileGreaterThanMaskInt16128(uint left, uint right);

		public static Vector<short> CreateWhileGreaterThanMaskInt16(ulong left, ulong right) => CreateWhileGreaterThanMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt16_nu64_nu64_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileGreaterThanMaskInt16128(ulong left, ulong right);

		public static Vector<int> CreateWhileGreaterThanMaskInt32(int left, int right) => CreateWhileGreaterThanMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt32_ns32_ns32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileGreaterThanMaskInt32128(int left, int right);

		public static Vector<int> CreateWhileGreaterThanMaskInt32(long left, long right) => CreateWhileGreaterThanMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt32_ns64_ns64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileGreaterThanMaskInt32128(long left, long right);

		public static Vector<int> CreateWhileGreaterThanMaskInt32(uint left, uint right) => CreateWhileGreaterThanMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt32_nu32_nu32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileGreaterThanMaskInt32128(uint left, uint right);

		public static Vector<int> CreateWhileGreaterThanMaskInt32(ulong left, ulong right) => CreateWhileGreaterThanMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt32_nu64_nu64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileGreaterThanMaskInt32128(ulong left, ulong right);

		public static Vector<long> CreateWhileGreaterThanMaskInt64(int left, int right) => CreateWhileGreaterThanMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt64_ns32_ns32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileGreaterThanMaskInt64128(int left, int right);

		public static Vector<long> CreateWhileGreaterThanMaskInt64(long left, long right) => CreateWhileGreaterThanMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt64_ns64_ns64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileGreaterThanMaskInt64128(long left, long right);

		public static Vector<long> CreateWhileGreaterThanMaskInt64(uint left, uint right) => CreateWhileGreaterThanMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt64_nu32_nu32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileGreaterThanMaskInt64128(uint left, uint right);

		public static Vector<long> CreateWhileGreaterThanMaskInt64(ulong left, ulong right) => CreateWhileGreaterThanMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskInt64_nu64_nu64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileGreaterThanMaskInt64128(ulong left, ulong right);

		public static Vector<sbyte> CreateWhileGreaterThanMaskSByte(int left, int right) => CreateWhileGreaterThanMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskSByte_ns32_ns32_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileGreaterThanMaskSByte128(int left, int right);

		public static Vector<sbyte> CreateWhileGreaterThanMaskSByte(long left, long right) => CreateWhileGreaterThanMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskSByte_ns64_ns64_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileGreaterThanMaskSByte128(long left, long right);

		public static Vector<sbyte> CreateWhileGreaterThanMaskSByte(uint left, uint right) => CreateWhileGreaterThanMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskSByte_nu32_nu32_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileGreaterThanMaskSByte128(uint left, uint right);

		public static Vector<sbyte> CreateWhileGreaterThanMaskSByte(ulong left, ulong right) => CreateWhileGreaterThanMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskSByte_nu64_nu64_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileGreaterThanMaskSByte128(ulong left, ulong right);

		public static Vector<float> CreateWhileGreaterThanMaskSingle(int left, int right) => CreateWhileGreaterThanMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskSingle_ns32_ns32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileGreaterThanMaskSingle128(int left, int right);

		public static Vector<float> CreateWhileGreaterThanMaskSingle(long left, long right) => CreateWhileGreaterThanMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskSingle_ns64_ns64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileGreaterThanMaskSingle128(long left, long right);

		public static Vector<float> CreateWhileGreaterThanMaskSingle(uint left, uint right) => CreateWhileGreaterThanMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskSingle_nu32_nu32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileGreaterThanMaskSingle128(uint left, uint right);

		public static Vector<float> CreateWhileGreaterThanMaskSingle(ulong left, ulong right) => CreateWhileGreaterThanMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskSingle_nu64_nu64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileGreaterThanMaskSingle128(ulong left, ulong right);

		public static Vector<ushort> CreateWhileGreaterThanMaskUInt16(int left, int right) => CreateWhileGreaterThanMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt16_ns32_ns32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileGreaterThanMaskUInt16128(int left, int right);

		public static Vector<ushort> CreateWhileGreaterThanMaskUInt16(long left, long right) => CreateWhileGreaterThanMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt16_ns64_ns64_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileGreaterThanMaskUInt16128(long left, long right);

		public static Vector<ushort> CreateWhileGreaterThanMaskUInt16(uint left, uint right) => CreateWhileGreaterThanMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt16_nu32_nu32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileGreaterThanMaskUInt16128(uint left, uint right);

		public static Vector<ushort> CreateWhileGreaterThanMaskUInt16(ulong left, ulong right) => CreateWhileGreaterThanMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt16_nu64_nu64_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileGreaterThanMaskUInt16128(ulong left, ulong right);

		public static Vector<uint> CreateWhileGreaterThanMaskUInt32(int left, int right) => CreateWhileGreaterThanMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt32_ns32_ns32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileGreaterThanMaskUInt32128(int left, int right);

		public static Vector<uint> CreateWhileGreaterThanMaskUInt32(long left, long right) => CreateWhileGreaterThanMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt32_ns64_ns64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileGreaterThanMaskUInt32128(long left, long right);

		public static Vector<uint> CreateWhileGreaterThanMaskUInt32(uint left, uint right) => CreateWhileGreaterThanMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt32_nu32_nu32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileGreaterThanMaskUInt32128(uint left, uint right);

		public static Vector<uint> CreateWhileGreaterThanMaskUInt32(ulong left, ulong right) => CreateWhileGreaterThanMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt32_nu64_nu64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileGreaterThanMaskUInt32128(ulong left, ulong right);

		public static Vector<ulong> CreateWhileGreaterThanMaskUInt64(int left, int right) => CreateWhileGreaterThanMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt64_ns32_ns32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileGreaterThanMaskUInt64128(int left, int right);

		public static Vector<ulong> CreateWhileGreaterThanMaskUInt64(long left, long right) => CreateWhileGreaterThanMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt64_ns64_ns64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileGreaterThanMaskUInt64128(long left, long right);

		public static Vector<ulong> CreateWhileGreaterThanMaskUInt64(uint left, uint right) => CreateWhileGreaterThanMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt64_nu32_nu32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileGreaterThanMaskUInt64128(uint left, uint right);

		public static Vector<ulong> CreateWhileGreaterThanMaskUInt64(ulong left, ulong right) => CreateWhileGreaterThanMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanMaskUInt64_nu64_nu64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileGreaterThanMaskUInt64128(ulong left, ulong right);

		public static Vector<byte> CreateWhileGreaterThanOrEqualMaskByte(int left, int right) => CreateWhileGreaterThanOrEqualMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskByte_ns32_ns32_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileGreaterThanOrEqualMaskByte128(int left, int right);

		public static Vector<byte> CreateWhileGreaterThanOrEqualMaskByte(long left, long right) => CreateWhileGreaterThanOrEqualMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskByte_ns64_ns64_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileGreaterThanOrEqualMaskByte128(long left, long right);

		public static Vector<byte> CreateWhileGreaterThanOrEqualMaskByte(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskByte_nu32_nu32_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileGreaterThanOrEqualMaskByte128(uint left, uint right);

		public static Vector<byte> CreateWhileGreaterThanOrEqualMaskByte(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskByte_nu64_nu64_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileGreaterThanOrEqualMaskByte128(ulong left, ulong right);

		public static Vector<double> CreateWhileGreaterThanOrEqualMaskDouble(int left, int right) => CreateWhileGreaterThanOrEqualMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskDouble_ns32_ns32_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileGreaterThanOrEqualMaskDouble128(int left, int right);

		public static Vector<double> CreateWhileGreaterThanOrEqualMaskDouble(long left, long right) => CreateWhileGreaterThanOrEqualMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskDouble_ns64_ns64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileGreaterThanOrEqualMaskDouble128(long left, long right);

		public static Vector<double> CreateWhileGreaterThanOrEqualMaskDouble(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskDouble_nu32_nu32_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileGreaterThanOrEqualMaskDouble128(uint left, uint right);

		public static Vector<double> CreateWhileGreaterThanOrEqualMaskDouble(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskDouble_nu64_nu64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileGreaterThanOrEqualMaskDouble128(ulong left, ulong right);

		public static Vector<short> CreateWhileGreaterThanOrEqualMaskInt16(int left, int right) => CreateWhileGreaterThanOrEqualMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt16_ns32_ns32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileGreaterThanOrEqualMaskInt16128(int left, int right);

		public static Vector<short> CreateWhileGreaterThanOrEqualMaskInt16(long left, long right) => CreateWhileGreaterThanOrEqualMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt16_ns64_ns64_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileGreaterThanOrEqualMaskInt16128(long left, long right);

		public static Vector<short> CreateWhileGreaterThanOrEqualMaskInt16(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt16_nu32_nu32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileGreaterThanOrEqualMaskInt16128(uint left, uint right);

		public static Vector<short> CreateWhileGreaterThanOrEqualMaskInt16(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt16_nu64_nu64_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileGreaterThanOrEqualMaskInt16128(ulong left, ulong right);

		public static Vector<int> CreateWhileGreaterThanOrEqualMaskInt32(int left, int right) => CreateWhileGreaterThanOrEqualMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt32_ns32_ns32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileGreaterThanOrEqualMaskInt32128(int left, int right);

		public static Vector<int> CreateWhileGreaterThanOrEqualMaskInt32(long left, long right) => CreateWhileGreaterThanOrEqualMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt32_ns64_ns64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileGreaterThanOrEqualMaskInt32128(long left, long right);

		public static Vector<int> CreateWhileGreaterThanOrEqualMaskInt32(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt32_nu32_nu32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileGreaterThanOrEqualMaskInt32128(uint left, uint right);

		public static Vector<int> CreateWhileGreaterThanOrEqualMaskInt32(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt32_nu64_nu64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileGreaterThanOrEqualMaskInt32128(ulong left, ulong right);

		public static Vector<long> CreateWhileGreaterThanOrEqualMaskInt64(int left, int right) => CreateWhileGreaterThanOrEqualMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt64_ns32_ns32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileGreaterThanOrEqualMaskInt64128(int left, int right);

		public static Vector<long> CreateWhileGreaterThanOrEqualMaskInt64(long left, long right) => CreateWhileGreaterThanOrEqualMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt64_ns64_ns64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileGreaterThanOrEqualMaskInt64128(long left, long right);

		public static Vector<long> CreateWhileGreaterThanOrEqualMaskInt64(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt64_nu32_nu32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileGreaterThanOrEqualMaskInt64128(uint left, uint right);

		public static Vector<long> CreateWhileGreaterThanOrEqualMaskInt64(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt64_nu64_nu64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileGreaterThanOrEqualMaskInt64128(ulong left, ulong right);

		public static Vector<sbyte> CreateWhileGreaterThanOrEqualMaskSByte(int left, int right) => CreateWhileGreaterThanOrEqualMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskSByte_ns32_ns32_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileGreaterThanOrEqualMaskSByte128(int left, int right);

		public static Vector<sbyte> CreateWhileGreaterThanOrEqualMaskSByte(long left, long right) => CreateWhileGreaterThanOrEqualMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskSByte_ns64_ns64_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileGreaterThanOrEqualMaskSByte128(long left, long right);

		public static Vector<sbyte> CreateWhileGreaterThanOrEqualMaskSByte(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskSByte_nu32_nu32_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileGreaterThanOrEqualMaskSByte128(uint left, uint right);

		public static Vector<sbyte> CreateWhileGreaterThanOrEqualMaskSByte(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskSByte_nu64_nu64_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileGreaterThanOrEqualMaskSByte128(ulong left, ulong right);

		public static Vector<float> CreateWhileGreaterThanOrEqualMaskSingle(int left, int right) => CreateWhileGreaterThanOrEqualMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskSingle_ns32_ns32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileGreaterThanOrEqualMaskSingle128(int left, int right);

		public static Vector<float> CreateWhileGreaterThanOrEqualMaskSingle(long left, long right) => CreateWhileGreaterThanOrEqualMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskSingle_ns64_ns64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileGreaterThanOrEqualMaskSingle128(long left, long right);

		public static Vector<float> CreateWhileGreaterThanOrEqualMaskSingle(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskSingle_nu32_nu32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileGreaterThanOrEqualMaskSingle128(uint left, uint right);

		public static Vector<float> CreateWhileGreaterThanOrEqualMaskSingle(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskSingle_nu64_nu64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileGreaterThanOrEqualMaskSingle128(ulong left, ulong right);

		public static Vector<ushort> CreateWhileGreaterThanOrEqualMaskUInt16(int left, int right) => CreateWhileGreaterThanOrEqualMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt16_ns32_ns32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileGreaterThanOrEqualMaskUInt16128(int left, int right);

		public static Vector<ushort> CreateWhileGreaterThanOrEqualMaskUInt16(long left, long right) => CreateWhileGreaterThanOrEqualMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt16_ns64_ns64_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileGreaterThanOrEqualMaskUInt16128(long left, long right);

		public static Vector<ushort> CreateWhileGreaterThanOrEqualMaskUInt16(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt16_nu32_nu32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileGreaterThanOrEqualMaskUInt16128(uint left, uint right);

		public static Vector<ushort> CreateWhileGreaterThanOrEqualMaskUInt16(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt16_nu64_nu64_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileGreaterThanOrEqualMaskUInt16128(ulong left, ulong right);

		public static Vector<uint> CreateWhileGreaterThanOrEqualMaskUInt32(int left, int right) => CreateWhileGreaterThanOrEqualMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt32_ns32_ns32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileGreaterThanOrEqualMaskUInt32128(int left, int right);

		public static Vector<uint> CreateWhileGreaterThanOrEqualMaskUInt32(long left, long right) => CreateWhileGreaterThanOrEqualMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt32_ns64_ns64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileGreaterThanOrEqualMaskUInt32128(long left, long right);

		public static Vector<uint> CreateWhileGreaterThanOrEqualMaskUInt32(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt32_nu32_nu32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileGreaterThanOrEqualMaskUInt32128(uint left, uint right);

		public static Vector<uint> CreateWhileGreaterThanOrEqualMaskUInt32(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt32_nu64_nu64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileGreaterThanOrEqualMaskUInt32128(ulong left, ulong right);

		public static Vector<ulong> CreateWhileGreaterThanOrEqualMaskUInt64(int left, int right) => CreateWhileGreaterThanOrEqualMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt64_ns32_ns32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileGreaterThanOrEqualMaskUInt64128(int left, int right);

		public static Vector<ulong> CreateWhileGreaterThanOrEqualMaskUInt64(long left, long right) => CreateWhileGreaterThanOrEqualMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt64_ns64_ns64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileGreaterThanOrEqualMaskUInt64128(long left, long right);

		public static Vector<ulong> CreateWhileGreaterThanOrEqualMaskUInt64(uint left, uint right) => CreateWhileGreaterThanOrEqualMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt64_nu32_nu32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileGreaterThanOrEqualMaskUInt64128(uint left, uint right);

		public static Vector<ulong> CreateWhileGreaterThanOrEqualMaskUInt64(ulong left, ulong right) => CreateWhileGreaterThanOrEqualMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt64_nu64_nu64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileGreaterThanOrEqualMaskUInt64128(ulong left, ulong right);

		public static Vector<byte> CreateWhileReadAfterWriteMaskByte(byte* left, byte* right) => CreateWhileReadAfterWriteMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskByte_pu8_pu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileReadAfterWriteMaskByte128(byte* left, byte* right);

		public static Vector<double> CreateWhileReadAfterWriteMaskDouble(double* left, double* right) => CreateWhileReadAfterWriteMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskDouble_pf64_pf64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileReadAfterWriteMaskDouble128(double* left, double* right);

		public static Vector<short> CreateWhileReadAfterWriteMaskInt16(short* left, short* right) => CreateWhileReadAfterWriteMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskInt16_ps16_ps16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileReadAfterWriteMaskInt16128(short* left, short* right);

		public static Vector<int> CreateWhileReadAfterWriteMaskInt32(int* left, int* right) => CreateWhileReadAfterWriteMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskInt32_ps32_ps32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileReadAfterWriteMaskInt32128(int* left, int* right);

		public static Vector<long> CreateWhileReadAfterWriteMaskInt64(long* left, long* right) => CreateWhileReadAfterWriteMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskInt64_ps64_ps64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileReadAfterWriteMaskInt64128(long* left, long* right);

		public static Vector<sbyte> CreateWhileReadAfterWriteMaskSByte(sbyte* left, sbyte* right) => CreateWhileReadAfterWriteMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskSByte_ps8_ps8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileReadAfterWriteMaskSByte128(sbyte* left, sbyte* right);

		public static Vector<float> CreateWhileReadAfterWriteMaskSingle(float* left, float* right) => CreateWhileReadAfterWriteMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskSingle_pf32_pf32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileReadAfterWriteMaskSingle128(float* left, float* right);

		public static Vector<ushort> CreateWhileReadAfterWriteMaskUInt16(ushort* left, ushort* right) => CreateWhileReadAfterWriteMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskUInt16_pu16_pu16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileReadAfterWriteMaskUInt16128(ushort* left, ushort* right);

		public static Vector<uint> CreateWhileReadAfterWriteMaskUInt32(uint* left, uint* right) => CreateWhileReadAfterWriteMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskUInt32_pu32_pu32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileReadAfterWriteMaskUInt32128(uint* left, uint* right);

		public static Vector<ulong> CreateWhileReadAfterWriteMaskUInt64(ulong* left, ulong* right) => CreateWhileReadAfterWriteMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileReadAfterWriteMaskUInt64_pu64_pu64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileReadAfterWriteMaskUInt64128(ulong* left, ulong* right);

		public static Vector<byte> CreateWhileWriteAfterReadMaskByte(byte* left, byte* right) => CreateWhileWriteAfterReadMaskByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskByte_pu8_pu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateWhileWriteAfterReadMaskByte128(byte* left, byte* right);

		public static Vector<double> CreateWhileWriteAfterReadMaskDouble(double* left, double* right) => CreateWhileWriteAfterReadMaskDouble128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskDouble_pf64_pf64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateWhileWriteAfterReadMaskDouble128(double* left, double* right);

		public static Vector<short> CreateWhileWriteAfterReadMaskInt16(short* left, short* right) => CreateWhileWriteAfterReadMaskInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskInt16_ps16_ps16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateWhileWriteAfterReadMaskInt16128(short* left, short* right);

		public static Vector<int> CreateWhileWriteAfterReadMaskInt32(int* left, int* right) => CreateWhileWriteAfterReadMaskInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskInt32_ps32_ps32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateWhileWriteAfterReadMaskInt32128(int* left, int* right);

		public static Vector<long> CreateWhileWriteAfterReadMaskInt64(long* left, long* right) => CreateWhileWriteAfterReadMaskInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskInt64_ps64_ps64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateWhileWriteAfterReadMaskInt64128(long* left, long* right);

		public static Vector<sbyte> CreateWhileWriteAfterReadMaskSByte(sbyte* left, sbyte* right) => CreateWhileWriteAfterReadMaskSByte128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskSByte_ps8_ps8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateWhileWriteAfterReadMaskSByte128(sbyte* left, sbyte* right);

		public static Vector<float> CreateWhileWriteAfterReadMaskSingle(float* left, float* right) => CreateWhileWriteAfterReadMaskSingle128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskSingle_pf32_pf32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateWhileWriteAfterReadMaskSingle128(float* left, float* right);

		public static Vector<ushort> CreateWhileWriteAfterReadMaskUInt16(ushort* left, ushort* right) => CreateWhileWriteAfterReadMaskUInt16128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskUInt16_pu16_pu16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateWhileWriteAfterReadMaskUInt16128(ushort* left, ushort* right);

		public static Vector<uint> CreateWhileWriteAfterReadMaskUInt32(uint* left, uint* right) => CreateWhileWriteAfterReadMaskUInt32128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskUInt32_pu32_pu32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateWhileWriteAfterReadMaskUInt32128(uint* left, uint* right);

		public static Vector<ulong> CreateWhileWriteAfterReadMaskUInt64(ulong* left, ulong* right) => CreateWhileWriteAfterReadMaskUInt64128(left, right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_CreateWhileWriteAfterReadMaskUInt64_pu64_pu64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateWhileWriteAfterReadMaskUInt64128(ulong* left, ulong* right);

		public static Vector<int> DotProductRotateComplex(Vector<int> addend, Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return DotProductRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_DotProductRotateComplex_s32_s8_s8_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> DotProductRotateComplex128(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right, int rotation);

		public static Vector<long> DotProductRotateComplex(Vector<long> addend, Vector<short> left, Vector<short> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return DotProductRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_DotProductRotateComplex_s64_s16_s16_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> DotProductRotateComplex128(Vector128<long> addend, Vector128<short> left, Vector128<short> right, int rotation);

		public static Vector<int> DotProductRotateComplexBySelectedIndex(Vector<int> addend, Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rightIndex, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return DotProductRotateComplexBySelectedIndex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex, rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_DotProductRotateComplexBySelectedIndex_s32_s8_s8_nu8_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> DotProductRotateComplexBySelectedIndex128(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right, int rightIndex, int rotation);

		public static Vector<long> DotProductRotateComplexBySelectedIndex(Vector<long> addend, Vector<short> left, Vector<short> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rightIndex, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rightIndex > 0) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return DotProductRotateComplexBySelectedIndex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex, rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_DotProductRotateComplexBySelectedIndex_s64_s16_s16_nu8_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> DotProductRotateComplexBySelectedIndex128(Vector128<long> addend, Vector128<short> left, Vector128<short> right, int rightIndex, int rotation);

		public static Vector<byte> FusedAddHalving(Vector<byte> left, Vector<byte> right) => FusedAddHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddHalving_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> FusedAddHalving128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> FusedAddHalving(Vector<int> left, Vector<int> right) => FusedAddHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddHalving_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> FusedAddHalving128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> FusedAddHalving(Vector<long> left, Vector<long> right) => FusedAddHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddHalving_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> FusedAddHalving128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> FusedAddHalving(Vector<sbyte> left, Vector<sbyte> right) => FusedAddHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddHalving_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> FusedAddHalving128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> FusedAddHalving(Vector<short> left, Vector<short> right) => FusedAddHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddHalving_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> FusedAddHalving128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> FusedAddHalving(Vector<uint> left, Vector<uint> right) => FusedAddHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddHalving_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> FusedAddHalving128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> FusedAddHalving(Vector<ulong> left, Vector<ulong> right) => FusedAddHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddHalving_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> FusedAddHalving128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> FusedAddHalving(Vector<ushort> left, Vector<ushort> right) => FusedAddHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddHalving_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> FusedAddHalving128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> FusedAddRoundedHalving(Vector<byte> left, Vector<byte> right) => FusedAddRoundedHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddRoundedHalving_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> FusedAddRoundedHalving128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> FusedAddRoundedHalving(Vector<int> left, Vector<int> right) => FusedAddRoundedHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddRoundedHalving_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> FusedAddRoundedHalving128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> FusedAddRoundedHalving(Vector<long> left, Vector<long> right) => FusedAddRoundedHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddRoundedHalving_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> FusedAddRoundedHalving128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> FusedAddRoundedHalving(Vector<sbyte> left, Vector<sbyte> right) => FusedAddRoundedHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddRoundedHalving_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> FusedAddRoundedHalving128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> FusedAddRoundedHalving(Vector<short> left, Vector<short> right) => FusedAddRoundedHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddRoundedHalving_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> FusedAddRoundedHalving128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> FusedAddRoundedHalving(Vector<uint> left, Vector<uint> right) => FusedAddRoundedHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddRoundedHalving_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> FusedAddRoundedHalving128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> FusedAddRoundedHalving(Vector<ulong> left, Vector<ulong> right) => FusedAddRoundedHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddRoundedHalving_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> FusedAddRoundedHalving128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> FusedAddRoundedHalving(Vector<ushort> left, Vector<ushort> right) => FusedAddRoundedHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedAddRoundedHalving_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> FusedAddRoundedHalving128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> FusedSubtractHalving(Vector<byte> left, Vector<byte> right) => FusedSubtractHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedSubtractHalving_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> FusedSubtractHalving128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> FusedSubtractHalving(Vector<int> left, Vector<int> right) => FusedSubtractHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedSubtractHalving_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> FusedSubtractHalving128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> FusedSubtractHalving(Vector<long> left, Vector<long> right) => FusedSubtractHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedSubtractHalving_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> FusedSubtractHalving128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> FusedSubtractHalving(Vector<sbyte> left, Vector<sbyte> right) => FusedSubtractHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedSubtractHalving_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> FusedSubtractHalving128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> FusedSubtractHalving(Vector<short> left, Vector<short> right) => FusedSubtractHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedSubtractHalving_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> FusedSubtractHalving128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> FusedSubtractHalving(Vector<uint> left, Vector<uint> right) => FusedSubtractHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedSubtractHalving_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> FusedSubtractHalving128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> FusedSubtractHalving(Vector<ulong> left, Vector<ulong> right) => FusedSubtractHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedSubtractHalving_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> FusedSubtractHalving128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> FusedSubtractHalving(Vector<ushort> left, Vector<ushort> right) => FusedSubtractHalving128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_FusedSubtractHalving_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> FusedSubtractHalving128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> GatherVectorByteZeroExtendNonTemporal(Vector<int> mask, byte* address, Vector<uint> offsets) => GatherVectorByteZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorByteZeroExtendNonTemporal_s32_pu8_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorByteZeroExtendNonTemporal128(Vector128<int> mask, byte* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorByteZeroExtendNonTemporal(Vector<long> mask, Vector<ulong> addresses) => GatherVectorByteZeroExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorByteZeroExtendNonTemporal_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorByteZeroExtendNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorByteZeroExtendNonTemporal(Vector<long> mask, byte* address, Vector<long> offsets) => GatherVectorByteZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorByteZeroExtendNonTemporal_s64_pu8_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorByteZeroExtendNonTemporal128(Vector128<long> mask, byte* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorByteZeroExtendNonTemporal(Vector<long> mask, byte* address, Vector<ulong> offsets) => GatherVectorByteZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorByteZeroExtendNonTemporal_s64_pu8_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorByteZeroExtendNonTemporal128(Vector128<long> mask, byte* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorByteZeroExtendNonTemporal(Vector<uint> mask, byte* address, Vector<uint> offsets) => GatherVectorByteZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorByteZeroExtendNonTemporal_u32_pu8_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorByteZeroExtendNonTemporal128(Vector128<uint> mask, byte* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorByteZeroExtendNonTemporal(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorByteZeroExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorByteZeroExtendNonTemporal_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorByteZeroExtendNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorByteZeroExtendNonTemporal(Vector<ulong> mask, byte* address, Vector<long> offsets) => GatherVectorByteZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorByteZeroExtendNonTemporal_u64_pu8_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorByteZeroExtendNonTemporal128(Vector128<ulong> mask, byte* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorByteZeroExtendNonTemporal(Vector<ulong> mask, byte* address, Vector<ulong> offsets) => GatherVectorByteZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorByteZeroExtendNonTemporal_u64_pu8_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorByteZeroExtendNonTemporal128(Vector128<ulong> mask, byte* address, Vector128<ulong> offsets);

		public static Vector<long> GatherVectorInt16SignExtendNonTemporal(Vector<long> mask, Vector<ulong> addresses) => GatherVectorInt16SignExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16SignExtendNonTemporal_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16SignExtendNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorInt16SignExtendNonTemporal(Vector<long> mask, short* address, Vector<long> indices) => GatherVectorInt16SignExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16SignExtendNonTemporal_s64_ps16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16SignExtendNonTemporal128(Vector128<long> mask, short* address, Vector128<long> indices);

		public static Vector<long> GatherVectorInt16SignExtendNonTemporal(Vector<long> mask, short* address, Vector<ulong> indices) => GatherVectorInt16SignExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16SignExtendNonTemporal_s64_ps16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16SignExtendNonTemporal128(Vector128<long> mask, short* address, Vector128<ulong> indices);

		public static Vector<ulong> GatherVectorInt16SignExtendNonTemporal(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorInt16SignExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16SignExtendNonTemporal_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16SignExtendNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorInt16SignExtendNonTemporal(Vector<ulong> mask, short* address, Vector<long> indices) => GatherVectorInt16SignExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16SignExtendNonTemporal_u64_ps16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16SignExtendNonTemporal128(Vector128<ulong> mask, short* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorInt16SignExtendNonTemporal(Vector<ulong> mask, short* address, Vector<ulong> indices) => GatherVectorInt16SignExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16SignExtendNonTemporal_u64_ps16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16SignExtendNonTemporal128(Vector128<ulong> mask, short* address, Vector128<ulong> indices);

		public static Vector<int> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Vector<int> mask, short* address, Vector<uint> offsets) => GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_s32_ps16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(Vector128<int> mask, short* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Vector<long> mask, short* address, Vector<long> offsets) => GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_s64_ps16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(Vector128<long> mask, short* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Vector<long> mask, short* address, Vector<ulong> offsets) => GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_s64_ps16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(Vector128<long> mask, short* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Vector<uint> mask, short* address, Vector<uint> offsets) => GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_u32_ps16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(Vector128<uint> mask, short* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Vector<ulong> mask, short* address, Vector<long> offsets) => GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_u64_ps16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(Vector128<ulong> mask, short* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Vector<ulong> mask, short* address, Vector<ulong> offsets) => GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_u64_ps16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16WithByteOffsetsSignExtendNonTemporal128(Vector128<ulong> mask, short* address, Vector128<ulong> offsets);

		public static Vector<long> GatherVectorInt32SignExtendNonTemporal(Vector<long> mask, Vector<ulong> addresses) => GatherVectorInt32SignExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32SignExtendNonTemporal_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32SignExtendNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorInt32SignExtendNonTemporal(Vector<long> mask, int* address, Vector<long> indices) => GatherVectorInt32SignExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32SignExtendNonTemporal_s64_ps32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32SignExtendNonTemporal128(Vector128<long> mask, int* address, Vector128<long> indices);

		public static Vector<long> GatherVectorInt32SignExtendNonTemporal(Vector<long> mask, int* address, Vector<ulong> indices) => GatherVectorInt32SignExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32SignExtendNonTemporal_s64_ps32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32SignExtendNonTemporal128(Vector128<long> mask, int* address, Vector128<ulong> indices);

		public static Vector<ulong> GatherVectorInt32SignExtendNonTemporal(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorInt32SignExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32SignExtendNonTemporal_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32SignExtendNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorInt32SignExtendNonTemporal(Vector<ulong> mask, int* address, Vector<long> indices) => GatherVectorInt32SignExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32SignExtendNonTemporal_u64_ps32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32SignExtendNonTemporal128(Vector128<ulong> mask, int* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorInt32SignExtendNonTemporal(Vector<ulong> mask, int* address, Vector<ulong> indices) => GatherVectorInt32SignExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32SignExtendNonTemporal_u64_ps32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32SignExtendNonTemporal128(Vector128<ulong> mask, int* address, Vector128<ulong> indices);

		public static Vector<long> GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Vector<long> mask, int* address, Vector<long> offsets) => GatherVectorInt32WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32WithByteOffsetsSignExtendNonTemporal_s64_ps32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32WithByteOffsetsSignExtendNonTemporal128(Vector128<long> mask, int* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Vector<long> mask, int* address, Vector<ulong> offsets) => GatherVectorInt32WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32WithByteOffsetsSignExtendNonTemporal_s64_ps32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32WithByteOffsetsSignExtendNonTemporal128(Vector128<long> mask, int* address, Vector128<ulong> offsets);

		public static Vector<ulong> GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Vector<ulong> mask, int* address, Vector<long> offsets) => GatherVectorInt32WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32WithByteOffsetsSignExtendNonTemporal_u64_ps32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32WithByteOffsetsSignExtendNonTemporal128(Vector128<ulong> mask, int* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Vector<ulong> mask, int* address, Vector<ulong> offsets) => GatherVectorInt32WithByteOffsetsSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorInt32WithByteOffsetsSignExtendNonTemporal_u64_ps32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32WithByteOffsetsSignExtendNonTemporal128(Vector128<ulong> mask, int* address, Vector128<ulong> offsets);

		public static Vector<double> GatherVectorNonTemporal(Vector<double> mask, Vector<ulong> addresses) => GatherVectorNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorNonTemporal_f64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorNonTemporal128(Vector128<double> mask, Vector128<ulong> addresses);

		public static Vector<double> GatherVectorNonTemporal(Vector<double> mask, double* address, Vector<long> indices) => GatherVectorNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorNonTemporal_f64_pf64_s64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorNonTemporal128(Vector128<double> mask, double* address, Vector128<long> indices);

		public static Vector<double> GatherVectorNonTemporal(Vector<double> mask, double* address, Vector<ulong> indices) => GatherVectorNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorNonTemporal_f64_pf64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorNonTemporal128(Vector128<double> mask, double* address, Vector128<ulong> indices);

		public static Vector<long> GatherVectorNonTemporal(Vector<long> mask, Vector<ulong> addresses) => GatherVectorNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorNonTemporal_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorNonTemporal(Vector<long> mask, long* address, Vector<long> indices) => GatherVectorNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorNonTemporal_s64_ps64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorNonTemporal128(Vector128<long> mask, long* address, Vector128<long> indices);

		public static Vector<long> GatherVectorNonTemporal(Vector<long> mask, long* address, Vector<ulong> indices) => GatherVectorNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorNonTemporal_s64_ps64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorNonTemporal128(Vector128<long> mask, long* address, Vector128<ulong> indices);

		public static Vector<ulong> GatherVectorNonTemporal(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorNonTemporal_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorNonTemporal(Vector<ulong> mask, ulong* address, Vector<long> indices) => GatherVectorNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorNonTemporal_u64_pu64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorNonTemporal128(Vector128<ulong> mask, ulong* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorNonTemporal(Vector<ulong> mask, ulong* address, Vector<ulong> indices) => GatherVectorNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorNonTemporal_u64_pu64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorNonTemporal128(Vector128<ulong> mask, ulong* address, Vector128<ulong> indices);

		public static Vector<int> GatherVectorSByteSignExtendNonTemporal(Vector<int> mask, sbyte* address, Vector<uint> offsets) => GatherVectorSByteSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorSByteSignExtendNonTemporal_s32_ps8_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorSByteSignExtendNonTemporal128(Vector128<int> mask, sbyte* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorSByteSignExtendNonTemporal(Vector<long> mask, Vector<ulong> addresses) => GatherVectorSByteSignExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorSByteSignExtendNonTemporal_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorSByteSignExtendNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorSByteSignExtendNonTemporal(Vector<long> mask, sbyte* address, Vector<long> offsets) => GatherVectorSByteSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorSByteSignExtendNonTemporal_s64_ps8_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorSByteSignExtendNonTemporal128(Vector128<long> mask, sbyte* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorSByteSignExtendNonTemporal(Vector<long> mask, sbyte* address, Vector<ulong> offsets) => GatherVectorSByteSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorSByteSignExtendNonTemporal_s64_ps8_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorSByteSignExtendNonTemporal128(Vector128<long> mask, sbyte* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorSByteSignExtendNonTemporal(Vector<uint> mask, sbyte* address, Vector<uint> offsets) => GatherVectorSByteSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorSByteSignExtendNonTemporal_u32_ps8_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorSByteSignExtendNonTemporal128(Vector128<uint> mask, sbyte* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorSByteSignExtendNonTemporal(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorSByteSignExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorSByteSignExtendNonTemporal_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorSByteSignExtendNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorSByteSignExtendNonTemporal(Vector<ulong> mask, sbyte* address, Vector<long> offsets) => GatherVectorSByteSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorSByteSignExtendNonTemporal_u64_ps8_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorSByteSignExtendNonTemporal128(Vector128<ulong> mask, sbyte* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorSByteSignExtendNonTemporal(Vector<ulong> mask, sbyte* address, Vector<ulong> offsets) => GatherVectorSByteSignExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorSByteSignExtendNonTemporal_u64_ps8_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorSByteSignExtendNonTemporal128(Vector128<ulong> mask, sbyte* address, Vector128<ulong> offsets);

		public static Vector<int> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Vector<int> mask, ushort* address, Vector<uint> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_s32_pu16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(Vector128<int> mask, ushort* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Vector<long> mask, ushort* address, Vector<long> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_s64_pu16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(Vector128<long> mask, ushort* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Vector<long> mask, ushort* address, Vector<ulong> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_s64_pu16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(Vector128<long> mask, ushort* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Vector<uint> mask, ushort* address, Vector<uint> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_u32_pu16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(Vector128<uint> mask, ushort* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Vector<ulong> mask, ushort* address, Vector<long> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_u64_pu16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(Vector128<ulong> mask, ushort* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Vector<ulong> mask, ushort* address, Vector<ulong> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_u64_pu16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal128(Vector128<ulong> mask, ushort* address, Vector128<ulong> offsets);

		public static Vector<long> GatherVectorUInt16ZeroExtendNonTemporal(Vector<long> mask, Vector<ulong> addresses) => GatherVectorUInt16ZeroExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16ZeroExtendNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorUInt16ZeroExtendNonTemporal(Vector<long> mask, ushort* address, Vector<long> indices) => GatherVectorUInt16ZeroExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_s64_pu16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16ZeroExtendNonTemporal128(Vector128<long> mask, ushort* address, Vector128<long> indices);

		public static Vector<long> GatherVectorUInt16ZeroExtendNonTemporal(Vector<long> mask, ushort* address, Vector<ulong> indices) => GatherVectorUInt16ZeroExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_s64_pu16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16ZeroExtendNonTemporal128(Vector128<long> mask, ushort* address, Vector128<ulong> indices);

		public static Vector<ulong> GatherVectorUInt16ZeroExtendNonTemporal(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorUInt16ZeroExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16ZeroExtendNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorUInt16ZeroExtendNonTemporal(Vector<ulong> mask, ushort* address, Vector<long> indices) => GatherVectorUInt16ZeroExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_u64_pu16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16ZeroExtendNonTemporal128(Vector128<ulong> mask, ushort* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorUInt16ZeroExtendNonTemporal(Vector<ulong> mask, ushort* address, Vector<ulong> indices) => GatherVectorUInt16ZeroExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_u64_pu16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16ZeroExtendNonTemporal128(Vector128<ulong> mask, ushort* address, Vector128<ulong> indices);

		public static Vector<long> GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Vector<long> mask, uint* address, Vector<long> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal_s64_pu32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal128(Vector128<long> mask, uint* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Vector<long> mask, uint* address, Vector<ulong> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal_s64_pu32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal128(Vector128<long> mask, uint* address, Vector128<ulong> offsets);

		public static Vector<ulong> GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Vector<ulong> mask, uint* address, Vector<long> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal_u64_pu32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal128(Vector128<ulong> mask, uint* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Vector<ulong> mask, uint* address, Vector<ulong> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal_u64_pu32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal128(Vector128<ulong> mask, uint* address, Vector128<ulong> offsets);

		public static Vector<long> GatherVectorUInt32ZeroExtendNonTemporal(Vector<long> mask, Vector<ulong> addresses) => GatherVectorUInt32ZeroExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32ZeroExtendNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorUInt32ZeroExtendNonTemporal(Vector<long> mask, uint* address, Vector<long> indices) => GatherVectorUInt32ZeroExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_s64_pu32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32ZeroExtendNonTemporal128(Vector128<long> mask, uint* address, Vector128<long> indices);

		public static Vector<long> GatherVectorUInt32ZeroExtendNonTemporal(Vector<long> mask, uint* address, Vector<ulong> indices) => GatherVectorUInt32ZeroExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_s64_pu32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32ZeroExtendNonTemporal128(Vector128<long> mask, uint* address, Vector128<ulong> indices);

		public static Vector<ulong> GatherVectorUInt32ZeroExtendNonTemporal(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorUInt32ZeroExtendNonTemporal128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32ZeroExtendNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorUInt32ZeroExtendNonTemporal(Vector<ulong> mask, uint* address, Vector<long> indices) => GatherVectorUInt32ZeroExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_u64_pu32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32ZeroExtendNonTemporal128(Vector128<ulong> mask, uint* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorUInt32ZeroExtendNonTemporal(Vector<ulong> mask, uint* address, Vector<ulong> indices) => GatherVectorUInt32ZeroExtendNonTemporal128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_u64_pu32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32ZeroExtendNonTemporal128(Vector128<ulong> mask, uint* address, Vector128<ulong> indices);

		public static Vector<double> GatherVectorWithByteOffsetsNonTemporal(Vector<double> mask, double* address, Vector<long> offsets) => GatherVectorWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_f64_pf64_s64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorWithByteOffsetsNonTemporal128(Vector128<double> mask, double* address, Vector128<long> offsets);

		public static Vector<double> GatherVectorWithByteOffsetsNonTemporal(Vector<double> mask, double* address, Vector<ulong> offsets) => GatherVectorWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_f64_pf64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorWithByteOffsetsNonTemporal128(Vector128<double> mask, double* address, Vector128<ulong> offsets);

		public static Vector<float> GatherVectorWithByteOffsetsNonTemporal(Vector<float> mask, float* address, Vector<uint> offsets) => GatherVectorWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_f32_pf32_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GatherVectorWithByteOffsetsNonTemporal128(Vector128<float> mask, float* address, Vector128<uint> offsets);

		public static Vector<int> GatherVectorWithByteOffsetsNonTemporal(Vector<int> mask, int* address, Vector<uint> offsets) => GatherVectorWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_s32_ps32_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorWithByteOffsetsNonTemporal128(Vector128<int> mask, int* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorWithByteOffsetsNonTemporal(Vector<long> mask, long* address, Vector<long> offsets) => GatherVectorWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_s64_ps64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorWithByteOffsetsNonTemporal128(Vector128<long> mask, long* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorWithByteOffsetsNonTemporal(Vector<long> mask, long* address, Vector<ulong> offsets) => GatherVectorWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_s64_ps64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorWithByteOffsetsNonTemporal128(Vector128<long> mask, long* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorWithByteOffsetsNonTemporal(Vector<uint> mask, uint* address, Vector<uint> offsets) => GatherVectorWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_u32_pu32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorWithByteOffsetsNonTemporal128(Vector128<uint> mask, uint* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorWithByteOffsetsNonTemporal(Vector<ulong> mask, ulong* address, Vector<long> offsets) => GatherVectorWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_u64_pu64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorWithByteOffsetsNonTemporal128(Vector128<ulong> mask, ulong* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorWithByteOffsetsNonTemporal(Vector<ulong> mask, ulong* address, Vector<ulong> offsets) => GatherVectorWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_u64_pu64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorWithByteOffsetsNonTemporal128(Vector128<ulong> mask, ulong* address, Vector128<ulong> offsets);

		public static Vector<byte> InterleavingXorEvenOdd(Vector<byte> odd, Vector<byte> leftEven, Vector<byte> rightOdd) => InterleavingXorEvenOdd128(odd.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorEvenOdd_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> InterleavingXorEvenOdd128(Vector128<byte> odd, Vector128<byte> leftEven, Vector128<byte> rightOdd);

		public static Vector<int> InterleavingXorEvenOdd(Vector<int> odd, Vector<int> leftEven, Vector<int> rightOdd) => InterleavingXorEvenOdd128(odd.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorEvenOdd_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> InterleavingXorEvenOdd128(Vector128<int> odd, Vector128<int> leftEven, Vector128<int> rightOdd);

		public static Vector<long> InterleavingXorEvenOdd(Vector<long> odd, Vector<long> leftEven, Vector<long> rightOdd) => InterleavingXorEvenOdd128(odd.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorEvenOdd_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> InterleavingXorEvenOdd128(Vector128<long> odd, Vector128<long> leftEven, Vector128<long> rightOdd);

		public static Vector<sbyte> InterleavingXorEvenOdd(Vector<sbyte> odd, Vector<sbyte> leftEven, Vector<sbyte> rightOdd) => InterleavingXorEvenOdd128(odd.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorEvenOdd_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> InterleavingXorEvenOdd128(Vector128<sbyte> odd, Vector128<sbyte> leftEven, Vector128<sbyte> rightOdd);

		public static Vector<short> InterleavingXorEvenOdd(Vector<short> odd, Vector<short> leftEven, Vector<short> rightOdd) => InterleavingXorEvenOdd128(odd.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorEvenOdd_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> InterleavingXorEvenOdd128(Vector128<short> odd, Vector128<short> leftEven, Vector128<short> rightOdd);

		public static Vector<uint> InterleavingXorEvenOdd(Vector<uint> odd, Vector<uint> leftEven, Vector<uint> rightOdd) => InterleavingXorEvenOdd128(odd.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorEvenOdd_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> InterleavingXorEvenOdd128(Vector128<uint> odd, Vector128<uint> leftEven, Vector128<uint> rightOdd);

		public static Vector<ulong> InterleavingXorEvenOdd(Vector<ulong> odd, Vector<ulong> leftEven, Vector<ulong> rightOdd) => InterleavingXorEvenOdd128(odd.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorEvenOdd_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> InterleavingXorEvenOdd128(Vector128<ulong> odd, Vector128<ulong> leftEven, Vector128<ulong> rightOdd);

		public static Vector<ushort> InterleavingXorEvenOdd(Vector<ushort> odd, Vector<ushort> leftEven, Vector<ushort> rightOdd) => InterleavingXorEvenOdd128(odd.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorEvenOdd_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> InterleavingXorEvenOdd128(Vector128<ushort> odd, Vector128<ushort> leftEven, Vector128<ushort> rightOdd);

		public static Vector<byte> InterleavingXorOddEven(Vector<byte> even, Vector<byte> leftOdd, Vector<byte> rightEven) => InterleavingXorOddEven128(even.AsVector128(), leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorOddEven_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> InterleavingXorOddEven128(Vector128<byte> even, Vector128<byte> leftOdd, Vector128<byte> rightEven);

		public static Vector<int> InterleavingXorOddEven(Vector<int> even, Vector<int> leftOdd, Vector<int> rightEven) => InterleavingXorOddEven128(even.AsVector128(), leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorOddEven_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> InterleavingXorOddEven128(Vector128<int> even, Vector128<int> leftOdd, Vector128<int> rightEven);

		public static Vector<long> InterleavingXorOddEven(Vector<long> even, Vector<long> leftOdd, Vector<long> rightEven) => InterleavingXorOddEven128(even.AsVector128(), leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorOddEven_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> InterleavingXorOddEven128(Vector128<long> even, Vector128<long> leftOdd, Vector128<long> rightEven);

		public static Vector<sbyte> InterleavingXorOddEven(Vector<sbyte> even, Vector<sbyte> leftOdd, Vector<sbyte> rightEven) => InterleavingXorOddEven128(even.AsVector128(), leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorOddEven_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> InterleavingXorOddEven128(Vector128<sbyte> even, Vector128<sbyte> leftOdd, Vector128<sbyte> rightEven);

		public static Vector<short> InterleavingXorOddEven(Vector<short> even, Vector<short> leftOdd, Vector<short> rightEven) => InterleavingXorOddEven128(even.AsVector128(), leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorOddEven_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> InterleavingXorOddEven128(Vector128<short> even, Vector128<short> leftOdd, Vector128<short> rightEven);

		public static Vector<uint> InterleavingXorOddEven(Vector<uint> even, Vector<uint> leftOdd, Vector<uint> rightEven) => InterleavingXorOddEven128(even.AsVector128(), leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorOddEven_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> InterleavingXorOddEven128(Vector128<uint> even, Vector128<uint> leftOdd, Vector128<uint> rightEven);

		public static Vector<ulong> InterleavingXorOddEven(Vector<ulong> even, Vector<ulong> leftOdd, Vector<ulong> rightEven) => InterleavingXorOddEven128(even.AsVector128(), leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorOddEven_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> InterleavingXorOddEven128(Vector128<ulong> even, Vector128<ulong> leftOdd, Vector128<ulong> rightEven);

		public static Vector<ushort> InterleavingXorOddEven(Vector<ushort> even, Vector<ushort> leftOdd, Vector<ushort> rightEven) => InterleavingXorOddEven128(even.AsVector128(), leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_InterleavingXorOddEven_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> InterleavingXorOddEven128(Vector128<ushort> even, Vector128<ushort> leftOdd, Vector128<ushort> rightEven);

		public static Vector<long> Log2(Vector<double> value) => Log2128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Log2_f64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Log2128(Vector128<double> value);

		public static Vector<int> Log2(Vector<float> value) => Log2128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Log2_f32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Log2128(Vector128<float> value);

		public static Vector<byte> Match(Vector<byte> mask, Vector<byte> left, Vector<byte> right) => Match128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Match_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Match128(Vector128<byte> mask, Vector128<byte> left, Vector128<byte> right);

		public static Vector<sbyte> Match(Vector<sbyte> mask, Vector<sbyte> left, Vector<sbyte> right) => Match128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Match_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Match128(Vector128<sbyte> mask, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> Match(Vector<short> mask, Vector<short> left, Vector<short> right) => Match128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Match_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Match128(Vector128<short> mask, Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> Match(Vector<ushort> mask, Vector<ushort> left, Vector<ushort> right) => Match128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Match_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Match128(Vector128<ushort> mask, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<double> MaxNumberPairwise(Vector<double> left, Vector<double> right) => MaxNumberPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxNumberPairwise_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MaxNumberPairwise128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> MaxNumberPairwise(Vector<float> left, Vector<float> right) => MaxNumberPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxNumberPairwise_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MaxNumberPairwise128(Vector128<float> left, Vector128<float> right);

		public static Vector<byte> MaxPairwise(Vector<byte> left, Vector<byte> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> MaxPairwise128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> MaxPairwise(Vector<double> left, Vector<double> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MaxPairwise128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> MaxPairwise(Vector<float> left, Vector<float> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MaxPairwise128(Vector128<float> left, Vector128<float> right);

		public static Vector<int> MaxPairwise(Vector<int> left, Vector<int> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MaxPairwise128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> MaxPairwise(Vector<long> left, Vector<long> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MaxPairwise128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> MaxPairwise(Vector<sbyte> left, Vector<sbyte> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MaxPairwise128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> MaxPairwise(Vector<short> left, Vector<short> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MaxPairwise128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> MaxPairwise(Vector<uint> left, Vector<uint> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MaxPairwise128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> MaxPairwise(Vector<ulong> left, Vector<ulong> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MaxPairwise128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> MaxPairwise(Vector<ushort> left, Vector<ushort> right) => MaxPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MaxPairwise_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MaxPairwise128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<double> MinNumberPairwise(Vector<double> left, Vector<double> right) => MinNumberPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinNumberPairwise_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MinNumberPairwise128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> MinNumberPairwise(Vector<float> left, Vector<float> right) => MinNumberPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinNumberPairwise_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MinNumberPairwise128(Vector128<float> left, Vector128<float> right);

		public static Vector<byte> MinPairwise(Vector<byte> left, Vector<byte> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> MinPairwise128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> MinPairwise(Vector<double> left, Vector<double> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MinPairwise128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> MinPairwise(Vector<float> left, Vector<float> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MinPairwise128(Vector128<float> left, Vector128<float> right);

		public static Vector<int> MinPairwise(Vector<int> left, Vector<int> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MinPairwise128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> MinPairwise(Vector<long> left, Vector<long> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MinPairwise128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> MinPairwise(Vector<sbyte> left, Vector<sbyte> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MinPairwise128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> MinPairwise(Vector<short> left, Vector<short> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MinPairwise128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> MinPairwise(Vector<uint> left, Vector<uint> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MinPairwise128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> MinPairwise(Vector<ulong> left, Vector<ulong> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MinPairwise128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> MinPairwise(Vector<ushort> left, Vector<ushort> right) => MinPairwise128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MinPairwise_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MinPairwise128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> MultiplyAddBySelectedScalar(Vector<int> addend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyAddBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddBySelectedScalar_s32_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyAddBySelectedScalar128(Vector128<int> addend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<long> MultiplyAddBySelectedScalar(Vector<long> addend, Vector<long> left, Vector<long> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyAddBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddBySelectedScalar_s64_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyAddBySelectedScalar128(Vector128<long> addend, Vector128<long> left, Vector128<long> right, int rightIndex);

		public static Vector<short> MultiplyAddBySelectedScalar(Vector<short> addend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyAddBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddBySelectedScalar_s16_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyAddBySelectedScalar128(Vector128<short> addend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<uint> MultiplyAddBySelectedScalar(Vector<uint> addend, Vector<uint> left, Vector<uint> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyAddBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddBySelectedScalar_u32_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyAddBySelectedScalar128(Vector128<uint> addend, Vector128<uint> left, Vector128<uint> right, int rightIndex);

		public static Vector<ulong> MultiplyAddBySelectedScalar(Vector<ulong> addend, Vector<ulong> left, Vector<ulong> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyAddBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddBySelectedScalar_u64_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyAddBySelectedScalar128(Vector128<ulong> addend, Vector128<ulong> left, Vector128<ulong> right, int rightIndex);

		public static Vector<ushort> MultiplyAddBySelectedScalar(Vector<ushort> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyAddBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddBySelectedScalar_u16_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyAddBySelectedScalar128(Vector128<ushort> addend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<byte> MultiplyAddRotateComplex(Vector<byte> addend, Vector<byte> left, Vector<byte> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplex_u8_u8_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> MultiplyAddRotateComplex128(Vector128<byte> addend, Vector128<byte> left, Vector128<byte> right, int rotation);

		public static Vector<int> MultiplyAddRotateComplex(Vector<int> addend, Vector<int> left, Vector<int> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplex_s32_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyAddRotateComplex128(Vector128<int> addend, Vector128<int> left, Vector128<int> right, int rotation);

		public static Vector<long> MultiplyAddRotateComplex(Vector<long> addend, Vector<long> left, Vector<long> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplex_s64_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyAddRotateComplex128(Vector128<long> addend, Vector128<long> left, Vector128<long> right, int rotation);

		public static Vector<sbyte> MultiplyAddRotateComplex(Vector<sbyte> addend, Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplex_s8_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MultiplyAddRotateComplex128(Vector128<sbyte> addend, Vector128<sbyte> left, Vector128<sbyte> right, int rotation);

		public static Vector<short> MultiplyAddRotateComplex(Vector<short> addend, Vector<short> left, Vector<short> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplex_s16_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyAddRotateComplex128(Vector128<short> addend, Vector128<short> left, Vector128<short> right, int rotation);

		public static Vector<uint> MultiplyAddRotateComplex(Vector<uint> addend, Vector<uint> left, Vector<uint> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplex_u32_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyAddRotateComplex128(Vector128<uint> addend, Vector128<uint> left, Vector128<uint> right, int rotation);

		public static Vector<ulong> MultiplyAddRotateComplex(Vector<ulong> addend, Vector<ulong> left, Vector<ulong> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplex_u64_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyAddRotateComplex128(Vector128<ulong> addend, Vector128<ulong> left, Vector128<ulong> right, int rotation);

		public static Vector<ushort> MultiplyAddRotateComplex(Vector<ushort> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplex_u16_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyAddRotateComplex128(Vector128<ushort> addend, Vector128<ushort> left, Vector128<ushort> right, int rotation);

		public static Vector<int> MultiplyAddRotateComplexBySelectedScalar(Vector<int> addend, Vector<int> left, Vector<int> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rightIndex, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplexBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex, rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplexBySelectedScalar_s32_s32_s32_nu8_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyAddRotateComplexBySelectedScalar128(Vector128<int> addend, Vector128<int> left, Vector128<int> right, int rightIndex, int rotation);

		public static Vector<short> MultiplyAddRotateComplexBySelectedScalar(Vector<short> addend, Vector<short> left, Vector<short> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rightIndex, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplexBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex, rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplexBySelectedScalar_s16_s16_s16_nu8_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyAddRotateComplexBySelectedScalar128(Vector128<short> addend, Vector128<short> left, Vector128<short> right, int rightIndex, int rotation);

		public static Vector<uint> MultiplyAddRotateComplexBySelectedScalar(Vector<uint> addend, Vector<uint> left, Vector<uint> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rightIndex, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplexBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex, rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplexBySelectedScalar_u32_u32_u32_nu8_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyAddRotateComplexBySelectedScalar128(Vector128<uint> addend, Vector128<uint> left, Vector128<uint> right, int rightIndex, int rotation);

		public static Vector<ushort> MultiplyAddRotateComplexBySelectedScalar(Vector<ushort> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rightIndex, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplexBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex, rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRotateComplexBySelectedScalar_u16_u16_u16_nu8_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyAddRotateComplexBySelectedScalar128(Vector128<ushort> addend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex, int rotation);

		public static Vector<int> MultiplyAddRoundedDoublingSaturateHighRotateComplex(Vector<int> addend, Vector<int> left, Vector<int> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRoundedDoublingSaturateHighRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplex_s32_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyAddRoundedDoublingSaturateHighRotateComplex128(Vector128<int> addend, Vector128<int> left, Vector128<int> right, int rotation);

		public static Vector<long> MultiplyAddRoundedDoublingSaturateHighRotateComplex(Vector<long> addend, Vector<long> left, Vector<long> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRoundedDoublingSaturateHighRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplex_s64_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyAddRoundedDoublingSaturateHighRotateComplex128(Vector128<long> addend, Vector128<long> left, Vector128<long> right, int rotation);

		public static Vector<sbyte> MultiplyAddRoundedDoublingSaturateHighRotateComplex(Vector<sbyte> addend, Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRoundedDoublingSaturateHighRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplex_s8_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MultiplyAddRoundedDoublingSaturateHighRotateComplex128(Vector128<sbyte> addend, Vector128<sbyte> left, Vector128<sbyte> right, int rotation);

		public static Vector<short> MultiplyAddRoundedDoublingSaturateHighRotateComplex(Vector<short> addend, Vector<short> left, Vector<short> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRoundedDoublingSaturateHighRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplex_s16_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyAddRoundedDoublingSaturateHighRotateComplex128(Vector128<short> addend, Vector128<short> left, Vector128<short> right, int rotation);

		public static Vector<int> MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(Vector<int> addend, Vector<int> left, Vector<int> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rightIndex, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex, rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar_s32_s32_s32_nu8_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar128(Vector128<int> addend, Vector128<int> left, Vector128<int> right, int rightIndex, int rotation);

		public static Vector<short> MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(Vector<short> addend, Vector<short> left, Vector<short> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rightIndex, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex, rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar_s16_s16_s16_nu8_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar128(Vector128<short> addend, Vector128<short> left, Vector128<short> right, int rightIndex, int rotation);

		public static Vector<int> MultiplyBySelectedScalar(Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalar_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyBySelectedScalar128(Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<long> MultiplyBySelectedScalar(Vector<long> left, Vector<long> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalar_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyBySelectedScalar128(Vector128<long> left, Vector128<long> right, int rightIndex);

		public static Vector<short> MultiplyBySelectedScalar(Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalar_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyBySelectedScalar128(Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<uint> MultiplyBySelectedScalar(Vector<uint> left, Vector<uint> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalar_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyBySelectedScalar128(Vector128<uint> left, Vector128<uint> right, int rightIndex);

		public static Vector<ulong> MultiplyBySelectedScalar(Vector<ulong> left, Vector<ulong> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalar_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyBySelectedScalar128(Vector128<ulong> left, Vector128<ulong> right, int rightIndex);

		public static Vector<ushort> MultiplyBySelectedScalar(Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalar_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyBySelectedScalar128(Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<long> MultiplyBySelectedScalarWideningEven(Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEven128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEven_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyBySelectedScalarWideningEven128(Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<int> MultiplyBySelectedScalarWideningEven(Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEven128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEven_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyBySelectedScalarWideningEven128(Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<ulong> MultiplyBySelectedScalarWideningEven(Vector<uint> left, Vector<uint> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEven128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEven_u32_u32_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyBySelectedScalarWideningEven128(Vector128<uint> left, Vector128<uint> right, int rightIndex);

		public static Vector<uint> MultiplyBySelectedScalarWideningEven(Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEven128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEven_u16_u16_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyBySelectedScalarWideningEven128(Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<int> MultiplyBySelectedScalarWideningEvenAndAdd(Vector<int> addend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEvenAndAdd_s32_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyBySelectedScalarWideningEvenAndAdd128(Vector128<int> addend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<long> MultiplyBySelectedScalarWideningEvenAndAdd(Vector<long> addend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEvenAndAdd_s64_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyBySelectedScalarWideningEvenAndAdd128(Vector128<long> addend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<uint> MultiplyBySelectedScalarWideningEvenAndAdd(Vector<uint> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEvenAndAdd_u32_u16_u16_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyBySelectedScalarWideningEvenAndAdd128(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<ulong> MultiplyBySelectedScalarWideningEvenAndAdd(Vector<ulong> addend, Vector<uint> left, Vector<uint> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEvenAndAdd_u64_u32_u32_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyBySelectedScalarWideningEvenAndAdd128(Vector128<ulong> addend, Vector128<uint> left, Vector128<uint> right, int rightIndex);

		public static Vector<int> MultiplyBySelectedScalarWideningEvenAndSubtract(Vector<int> minuend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEvenAndSubtract_s32_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyBySelectedScalarWideningEvenAndSubtract128(Vector128<int> minuend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<long> MultiplyBySelectedScalarWideningEvenAndSubtract(Vector<long> minuend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEvenAndSubtract_s64_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyBySelectedScalarWideningEvenAndSubtract128(Vector128<long> minuend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<uint> MultiplyBySelectedScalarWideningEvenAndSubtract(Vector<uint> minuend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEvenAndSubtract_u32_u16_u16_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyBySelectedScalarWideningEvenAndSubtract128(Vector128<uint> minuend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<ulong> MultiplyBySelectedScalarWideningEvenAndSubtract(Vector<ulong> minuend, Vector<uint> left, Vector<uint> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningEvenAndSubtract_u64_u32_u32_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyBySelectedScalarWideningEvenAndSubtract128(Vector128<ulong> minuend, Vector128<uint> left, Vector128<uint> right, int rightIndex);

		public static Vector<long> MultiplyBySelectedScalarWideningOdd(Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOdd128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOdd_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyBySelectedScalarWideningOdd128(Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<int> MultiplyBySelectedScalarWideningOdd(Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOdd128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOdd_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyBySelectedScalarWideningOdd128(Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<ulong> MultiplyBySelectedScalarWideningOdd(Vector<uint> left, Vector<uint> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOdd128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOdd_u32_u32_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyBySelectedScalarWideningOdd128(Vector128<uint> left, Vector128<uint> right, int rightIndex);

		public static Vector<uint> MultiplyBySelectedScalarWideningOdd(Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOdd128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOdd_u16_u16_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyBySelectedScalarWideningOdd128(Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<int> MultiplyBySelectedScalarWideningOddAndAdd(Vector<int> addend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOddAndAdd_s32_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyBySelectedScalarWideningOddAndAdd128(Vector128<int> addend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<long> MultiplyBySelectedScalarWideningOddAndAdd(Vector<long> addend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOddAndAdd_s64_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyBySelectedScalarWideningOddAndAdd128(Vector128<long> addend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<uint> MultiplyBySelectedScalarWideningOddAndAdd(Vector<uint> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOddAndAdd_u32_u16_u16_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyBySelectedScalarWideningOddAndAdd128(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<ulong> MultiplyBySelectedScalarWideningOddAndAdd(Vector<ulong> addend, Vector<uint> left, Vector<uint> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOddAndAdd_u64_u32_u32_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyBySelectedScalarWideningOddAndAdd128(Vector128<ulong> addend, Vector128<uint> left, Vector128<uint> right, int rightIndex);

		public static Vector<int> MultiplyBySelectedScalarWideningOddAndSubtract(Vector<int> minuend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOddAndSubtract_s32_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyBySelectedScalarWideningOddAndSubtract128(Vector128<int> minuend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<long> MultiplyBySelectedScalarWideningOddAndSubtract(Vector<long> minuend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOddAndSubtract_s64_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyBySelectedScalarWideningOddAndSubtract128(Vector128<long> minuend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<uint> MultiplyBySelectedScalarWideningOddAndSubtract(Vector<uint> minuend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOddAndSubtract_u32_u16_u16_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyBySelectedScalarWideningOddAndSubtract128(Vector128<uint> minuend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<ulong> MultiplyBySelectedScalarWideningOddAndSubtract(Vector<ulong> minuend, Vector<uint> left, Vector<uint> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalarWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyBySelectedScalarWideningOddAndSubtract_u64_u32_u32_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyBySelectedScalarWideningOddAndSubtract128(Vector128<ulong> minuend, Vector128<uint> left, Vector128<uint> right, int rightIndex);

		public static Vector<int> MultiplyDoublingBySelectedScalarSaturateHigh(Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingBySelectedScalarSaturateHigh128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingBySelectedScalarSaturateHigh_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingBySelectedScalarSaturateHigh128(Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<long> MultiplyDoublingBySelectedScalarSaturateHigh(Vector<long> left, Vector<long> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingBySelectedScalarSaturateHigh128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingBySelectedScalarSaturateHigh_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingBySelectedScalarSaturateHigh128(Vector128<long> left, Vector128<long> right, int rightIndex);

		public static Vector<short> MultiplyDoublingBySelectedScalarSaturateHigh(Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingBySelectedScalarSaturateHigh128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingBySelectedScalarSaturateHigh_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingBySelectedScalarSaturateHigh128(Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<int> MultiplyDoublingSaturateHigh(Vector<int> left, Vector<int> right) => MultiplyDoublingSaturateHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingSaturateHigh_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingSaturateHigh128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> MultiplyDoublingSaturateHigh(Vector<long> left, Vector<long> right) => MultiplyDoublingSaturateHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingSaturateHigh_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingSaturateHigh128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> MultiplyDoublingSaturateHigh(Vector<sbyte> left, Vector<sbyte> right) => MultiplyDoublingSaturateHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingSaturateHigh_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MultiplyDoublingSaturateHigh128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> MultiplyDoublingSaturateHigh(Vector<short> left, Vector<short> right) => MultiplyDoublingSaturateHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingSaturateHigh_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingSaturateHigh128(Vector128<short> left, Vector128<short> right);

		public static Vector<int> MultiplyDoublingWideningAndAddSaturateEven(Vector<int> addend, Vector<short> left, Vector<short> right) => MultiplyDoublingWideningAndAddSaturateEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndAddSaturateEven_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningAndAddSaturateEven128(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyDoublingWideningAndAddSaturateEven(Vector<long> addend, Vector<int> left, Vector<int> right) => MultiplyDoublingWideningAndAddSaturateEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndAddSaturateEven_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningAndAddSaturateEven128(Vector128<long> addend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyDoublingWideningAndAddSaturateEven(Vector<short> addend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyDoublingWideningAndAddSaturateEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndAddSaturateEven_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingWideningAndAddSaturateEven128(Vector128<short> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> MultiplyDoublingWideningAndAddSaturateEvenOdd(Vector<int> addend, Vector<short> leftEven, Vector<short> rightOdd) => MultiplyDoublingWideningAndAddSaturateEvenOdd128(addend.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndAddSaturateEvenOdd_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningAndAddSaturateEvenOdd128(Vector128<int> addend, Vector128<short> leftEven, Vector128<short> rightOdd);

		public static Vector<long> MultiplyDoublingWideningAndAddSaturateEvenOdd(Vector<long> addend, Vector<int> leftEven, Vector<int> rightOdd) => MultiplyDoublingWideningAndAddSaturateEvenOdd128(addend.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndAddSaturateEvenOdd_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningAndAddSaturateEvenOdd128(Vector128<long> addend, Vector128<int> leftEven, Vector128<int> rightOdd);

		public static Vector<short> MultiplyDoublingWideningAndAddSaturateEvenOdd(Vector<short> addend, Vector<sbyte> leftEven, Vector<sbyte> rightOdd) => MultiplyDoublingWideningAndAddSaturateEvenOdd128(addend.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndAddSaturateEvenOdd_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingWideningAndAddSaturateEvenOdd128(Vector128<short> addend, Vector128<sbyte> leftEven, Vector128<sbyte> rightOdd);

		public static Vector<int> MultiplyDoublingWideningAndAddSaturateOdd(Vector<int> addend, Vector<short> left, Vector<short> right) => MultiplyDoublingWideningAndAddSaturateOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndAddSaturateOdd_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningAndAddSaturateOdd128(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyDoublingWideningAndAddSaturateOdd(Vector<long> addend, Vector<int> left, Vector<int> right) => MultiplyDoublingWideningAndAddSaturateOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndAddSaturateOdd_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningAndAddSaturateOdd128(Vector128<long> addend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyDoublingWideningAndAddSaturateOdd(Vector<short> addend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyDoublingWideningAndAddSaturateOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndAddSaturateOdd_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingWideningAndAddSaturateOdd128(Vector128<short> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> MultiplyDoublingWideningAndSubtractSaturateEven(Vector<int> minuend, Vector<short> left, Vector<short> right) => MultiplyDoublingWideningAndSubtractSaturateEven128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEven_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningAndSubtractSaturateEven128(Vector128<int> minuend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyDoublingWideningAndSubtractSaturateEven(Vector<long> minuend, Vector<int> left, Vector<int> right) => MultiplyDoublingWideningAndSubtractSaturateEven128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEven_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningAndSubtractSaturateEven128(Vector128<long> minuend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyDoublingWideningAndSubtractSaturateEven(Vector<short> minuend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyDoublingWideningAndSubtractSaturateEven128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEven_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingWideningAndSubtractSaturateEven128(Vector128<short> minuend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> MultiplyDoublingWideningAndSubtractSaturateEvenOdd(Vector<int> minuend, Vector<short> leftEven, Vector<short> rightOdd) => MultiplyDoublingWideningAndSubtractSaturateEvenOdd128(minuend.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEvenOdd_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningAndSubtractSaturateEvenOdd128(Vector128<int> minuend, Vector128<short> leftEven, Vector128<short> rightOdd);

		public static Vector<long> MultiplyDoublingWideningAndSubtractSaturateEvenOdd(Vector<long> minuend, Vector<int> leftEven, Vector<int> rightOdd) => MultiplyDoublingWideningAndSubtractSaturateEvenOdd128(minuend.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEvenOdd_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningAndSubtractSaturateEvenOdd128(Vector128<long> minuend, Vector128<int> leftEven, Vector128<int> rightOdd);

		public static Vector<short> MultiplyDoublingWideningAndSubtractSaturateEvenOdd(Vector<short> minuend, Vector<sbyte> leftEven, Vector<sbyte> rightOdd) => MultiplyDoublingWideningAndSubtractSaturateEvenOdd128(minuend.AsVector128(), leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEvenOdd_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingWideningAndSubtractSaturateEvenOdd128(Vector128<short> minuend, Vector128<sbyte> leftEven, Vector128<sbyte> rightOdd);

		public static Vector<int> MultiplyDoublingWideningAndSubtractSaturateOdd(Vector<int> minuend, Vector<short> left, Vector<short> right) => MultiplyDoublingWideningAndSubtractSaturateOdd128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateOdd_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningAndSubtractSaturateOdd128(Vector128<int> minuend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyDoublingWideningAndSubtractSaturateOdd(Vector<long> minuend, Vector<int> left, Vector<int> right) => MultiplyDoublingWideningAndSubtractSaturateOdd128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateOdd_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningAndSubtractSaturateOdd128(Vector128<long> minuend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyDoublingWideningAndSubtractSaturateOdd(Vector<short> minuend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyDoublingWideningAndSubtractSaturateOdd128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateOdd_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingWideningAndSubtractSaturateOdd128(Vector128<short> minuend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(Vector<int> addend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven_s32_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven128(Vector128<int> addend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<long> MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(Vector<long> addend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven_s64_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven128(Vector128<long> addend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<int> MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(Vector<int> addend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd_s32_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd128(Vector128<int> addend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<long> MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(Vector<long> addend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd_s64_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd128(Vector128<long> addend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<int> MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(Vector<int> minuend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven_s32_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven128(Vector128<int> minuend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<long> MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(Vector<long> minuend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven_s64_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven128(Vector128<long> minuend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<int> MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(Vector<int> minuend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd_s32_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd128(Vector128<int> minuend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<long> MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(Vector<long> minuend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd_s64_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd128(Vector128<long> minuend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<long> MultiplyDoublingWideningSaturateEven(Vector<int> left, Vector<int> right) => MultiplyDoublingWideningSaturateEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateEven_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningSaturateEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyDoublingWideningSaturateEven(Vector<sbyte> left, Vector<sbyte> right) => MultiplyDoublingWideningSaturateEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateEven_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingWideningSaturateEven128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> MultiplyDoublingWideningSaturateEven(Vector<short> left, Vector<short> right) => MultiplyDoublingWideningSaturateEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateEven_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningSaturateEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyDoublingWideningSaturateEvenBySelectedScalar(Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningSaturateEvenBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateEvenBySelectedScalar_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningSaturateEvenBySelectedScalar128(Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<int> MultiplyDoublingWideningSaturateEvenBySelectedScalar(Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningSaturateEvenBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateEvenBySelectedScalar_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningSaturateEvenBySelectedScalar128(Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<long> MultiplyDoublingWideningSaturateOdd(Vector<int> left, Vector<int> right) => MultiplyDoublingWideningSaturateOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateOdd_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningSaturateOdd128(Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyDoublingWideningSaturateOdd(Vector<sbyte> left, Vector<sbyte> right) => MultiplyDoublingWideningSaturateOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateOdd_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyDoublingWideningSaturateOdd128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> MultiplyDoublingWideningSaturateOdd(Vector<short> left, Vector<short> right) => MultiplyDoublingWideningSaturateOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateOdd_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningSaturateOdd128(Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyDoublingWideningSaturateOddBySelectedScalar(Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningSaturateOddBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateOddBySelectedScalar_s32_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyDoublingWideningSaturateOddBySelectedScalar128(Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<int> MultiplyDoublingWideningSaturateOddBySelectedScalar(Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyDoublingWideningSaturateOddBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyDoublingWideningSaturateOddBySelectedScalar_s16_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyDoublingWideningSaturateOddBySelectedScalar128(Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<int> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyRoundedDoublingBySelectedScalarSaturateHigh128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingBySelectedScalarSaturateHigh_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyRoundedDoublingBySelectedScalarSaturateHigh128(Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<long> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector<long> left, Vector<long> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyRoundedDoublingBySelectedScalarSaturateHigh128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingBySelectedScalarSaturateHigh_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyRoundedDoublingBySelectedScalarSaturateHigh128(Vector128<long> left, Vector128<long> right, int rightIndex);

		public static Vector<short> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyRoundedDoublingBySelectedScalarSaturateHigh128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingBySelectedScalarSaturateHigh_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyRoundedDoublingBySelectedScalarSaturateHigh128(Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<int> MultiplyRoundedDoublingSaturateAndAddHigh(Vector<int> addend, Vector<int> left, Vector<int> right) => MultiplyRoundedDoublingSaturateAndAddHigh128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateAndAddHigh_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyRoundedDoublingSaturateAndAddHigh128(Vector128<int> addend, Vector128<int> left, Vector128<int> right);

		public static Vector<long> MultiplyRoundedDoublingSaturateAndAddHigh(Vector<long> addend, Vector<long> left, Vector<long> right) => MultiplyRoundedDoublingSaturateAndAddHigh128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateAndAddHigh_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyRoundedDoublingSaturateAndAddHigh128(Vector128<long> addend, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> MultiplyRoundedDoublingSaturateAndAddHigh(Vector<sbyte> addend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyRoundedDoublingSaturateAndAddHigh128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateAndAddHigh_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MultiplyRoundedDoublingSaturateAndAddHigh128(Vector128<sbyte> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> MultiplyRoundedDoublingSaturateAndAddHigh(Vector<short> addend, Vector<short> left, Vector<short> right) => MultiplyRoundedDoublingSaturateAndAddHigh128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateAndAddHigh_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyRoundedDoublingSaturateAndAddHigh128(Vector128<short> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<int> MultiplyRoundedDoublingSaturateAndSubtractHigh(Vector<int> minuend, Vector<int> left, Vector<int> right) => MultiplyRoundedDoublingSaturateAndSubtractHigh128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateAndSubtractHigh_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyRoundedDoublingSaturateAndSubtractHigh128(Vector128<int> minuend, Vector128<int> left, Vector128<int> right);

		public static Vector<long> MultiplyRoundedDoublingSaturateAndSubtractHigh(Vector<long> minuend, Vector<long> left, Vector<long> right) => MultiplyRoundedDoublingSaturateAndSubtractHigh128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateAndSubtractHigh_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyRoundedDoublingSaturateAndSubtractHigh128(Vector128<long> minuend, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> MultiplyRoundedDoublingSaturateAndSubtractHigh(Vector<sbyte> minuend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyRoundedDoublingSaturateAndSubtractHigh128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateAndSubtractHigh_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MultiplyRoundedDoublingSaturateAndSubtractHigh128(Vector128<sbyte> minuend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> MultiplyRoundedDoublingSaturateAndSubtractHigh(Vector<short> minuend, Vector<short> left, Vector<short> right) => MultiplyRoundedDoublingSaturateAndSubtractHigh128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateAndSubtractHigh_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyRoundedDoublingSaturateAndSubtractHigh128(Vector128<short> minuend, Vector128<short> left, Vector128<short> right);

		public static Vector<int> MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(Vector<int> addend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh_s32_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh128(Vector128<int> addend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<long> MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(Vector<long> addend, Vector<long> left, Vector<long> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh_s64_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh128(Vector128<long> addend, Vector128<long> left, Vector128<long> right, int rightIndex);

		public static Vector<short> MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(Vector<short> addend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh_s16_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh128(Vector128<short> addend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<int> MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(Vector<int> minuend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh_s32_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh128(Vector128<int> minuend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<long> MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(Vector<long> minuend, Vector<long> left, Vector<long> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh_s64_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh128(Vector128<long> minuend, Vector128<long> left, Vector128<long> right, int rightIndex);

		public static Vector<short> MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(Vector<short> minuend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh_s16_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh128(Vector128<short> minuend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<int> MultiplyRoundedDoublingSaturateHigh(Vector<int> left, Vector<int> right) => MultiplyRoundedDoublingSaturateHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateHigh_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyRoundedDoublingSaturateHigh128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> MultiplyRoundedDoublingSaturateHigh(Vector<long> left, Vector<long> right) => MultiplyRoundedDoublingSaturateHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateHigh_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyRoundedDoublingSaturateHigh128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> MultiplyRoundedDoublingSaturateHigh(Vector<sbyte> left, Vector<sbyte> right) => MultiplyRoundedDoublingSaturateHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateHigh_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> MultiplyRoundedDoublingSaturateHigh128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> MultiplyRoundedDoublingSaturateHigh(Vector<short> left, Vector<short> right) => MultiplyRoundedDoublingSaturateHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyRoundedDoublingSaturateHigh_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyRoundedDoublingSaturateHigh128(Vector128<short> left, Vector128<short> right);

		public static Vector<int> MultiplySubtractBySelectedScalar(Vector<int> minuend, Vector<int> left, Vector<int> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplySubtractBySelectedScalar128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplySubtractBySelectedScalar_s32_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplySubtractBySelectedScalar128(Vector128<int> minuend, Vector128<int> left, Vector128<int> right, int rightIndex);

		public static Vector<long> MultiplySubtractBySelectedScalar(Vector<long> minuend, Vector<long> left, Vector<long> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplySubtractBySelectedScalar128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplySubtractBySelectedScalar_s64_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplySubtractBySelectedScalar128(Vector128<long> minuend, Vector128<long> left, Vector128<long> right, int rightIndex);

		public static Vector<short> MultiplySubtractBySelectedScalar(Vector<short> minuend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplySubtractBySelectedScalar128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplySubtractBySelectedScalar_s16_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplySubtractBySelectedScalar128(Vector128<short> minuend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<uint> MultiplySubtractBySelectedScalar(Vector<uint> minuend, Vector<uint> left, Vector<uint> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplySubtractBySelectedScalar128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplySubtractBySelectedScalar_u32_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplySubtractBySelectedScalar128(Vector128<uint> minuend, Vector128<uint> left, Vector128<uint> right, int rightIndex);

		public static Vector<ulong> MultiplySubtractBySelectedScalar(Vector<ulong> minuend, Vector<ulong> left, Vector<ulong> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplySubtractBySelectedScalar128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplySubtractBySelectedScalar_u64_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplySubtractBySelectedScalar128(Vector128<ulong> minuend, Vector128<ulong> left, Vector128<ulong> right, int rightIndex);

		public static Vector<ushort> MultiplySubtractBySelectedScalar(Vector<ushort> minuend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplySubtractBySelectedScalar128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplySubtractBySelectedScalar_u16_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplySubtractBySelectedScalar128(Vector128<ushort> minuend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<ushort> MultiplyWideningEven(Vector<byte> left, Vector<byte> right) => MultiplyWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEven_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyWideningEven128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<long> MultiplyWideningEven(Vector<int> left, Vector<int> right) => MultiplyWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEven_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyWideningEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyWideningEven(Vector<sbyte> left, Vector<sbyte> right) => MultiplyWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEven_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyWideningEven128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> MultiplyWideningEven(Vector<short> left, Vector<short> right) => MultiplyWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEven_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyWideningEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<ulong> MultiplyWideningEven(Vector<uint> left, Vector<uint> right) => MultiplyWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEven_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyWideningEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> MultiplyWideningEven(Vector<ushort> left, Vector<ushort> right) => MultiplyWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEven_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyWideningEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> MultiplyWideningEvenAndAdd(Vector<int> addend, Vector<short> left, Vector<short> right) => MultiplyWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndAdd_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyWideningEvenAndAdd128(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyWideningEvenAndAdd(Vector<long> addend, Vector<int> left, Vector<int> right) => MultiplyWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndAdd_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyWideningEvenAndAdd128(Vector128<long> addend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyWideningEvenAndAdd(Vector<short> addend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndAdd_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyWideningEvenAndAdd128(Vector128<short> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<uint> MultiplyWideningEvenAndAdd(Vector<uint> addend, Vector<ushort> left, Vector<ushort> right) => MultiplyWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndAdd_u32_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyWideningEvenAndAdd128(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<ulong> MultiplyWideningEvenAndAdd(Vector<ulong> addend, Vector<uint> left, Vector<uint> right) => MultiplyWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndAdd_u64_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyWideningEvenAndAdd128(Vector128<ulong> addend, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ushort> MultiplyWideningEvenAndAdd(Vector<ushort> addend, Vector<byte> left, Vector<byte> right) => MultiplyWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndAdd_u16_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyWideningEvenAndAdd128(Vector128<ushort> addend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> MultiplyWideningEvenAndSubtract(Vector<int> minuend, Vector<short> left, Vector<short> right) => MultiplyWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndSubtract_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyWideningEvenAndSubtract128(Vector128<int> minuend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyWideningEvenAndSubtract(Vector<long> minuend, Vector<int> left, Vector<int> right) => MultiplyWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndSubtract_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyWideningEvenAndSubtract128(Vector128<long> minuend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyWideningEvenAndSubtract(Vector<short> minuend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndSubtract_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyWideningEvenAndSubtract128(Vector128<short> minuend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<uint> MultiplyWideningEvenAndSubtract(Vector<uint> minuend, Vector<ushort> left, Vector<ushort> right) => MultiplyWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndSubtract_u32_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyWideningEvenAndSubtract128(Vector128<uint> minuend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<ulong> MultiplyWideningEvenAndSubtract(Vector<ulong> minuend, Vector<uint> left, Vector<uint> right) => MultiplyWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndSubtract_u64_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyWideningEvenAndSubtract128(Vector128<ulong> minuend, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ushort> MultiplyWideningEvenAndSubtract(Vector<ushort> minuend, Vector<byte> left, Vector<byte> right) => MultiplyWideningEvenAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningEvenAndSubtract_u16_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyWideningEvenAndSubtract128(Vector128<ushort> minuend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<ushort> MultiplyWideningOdd(Vector<byte> left, Vector<byte> right) => MultiplyWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOdd_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyWideningOdd128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<long> MultiplyWideningOdd(Vector<int> left, Vector<int> right) => MultiplyWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOdd_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyWideningOdd128(Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyWideningOdd(Vector<sbyte> left, Vector<sbyte> right) => MultiplyWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOdd_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyWideningOdd128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<int> MultiplyWideningOdd(Vector<short> left, Vector<short> right) => MultiplyWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOdd_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyWideningOdd128(Vector128<short> left, Vector128<short> right);

		public static Vector<ulong> MultiplyWideningOdd(Vector<uint> left, Vector<uint> right) => MultiplyWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOdd_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyWideningOdd128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> MultiplyWideningOdd(Vector<ushort> left, Vector<ushort> right) => MultiplyWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOdd_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyWideningOdd128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> MultiplyWideningOddAndAdd(Vector<int> addend, Vector<short> left, Vector<short> right) => MultiplyWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndAdd_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyWideningOddAndAdd128(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyWideningOddAndAdd(Vector<long> addend, Vector<int> left, Vector<int> right) => MultiplyWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndAdd_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyWideningOddAndAdd128(Vector128<long> addend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyWideningOddAndAdd(Vector<short> addend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndAdd_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyWideningOddAndAdd128(Vector128<short> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<uint> MultiplyWideningOddAndAdd(Vector<uint> addend, Vector<ushort> left, Vector<ushort> right) => MultiplyWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndAdd_u32_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyWideningOddAndAdd128(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<ulong> MultiplyWideningOddAndAdd(Vector<ulong> addend, Vector<uint> left, Vector<uint> right) => MultiplyWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndAdd_u64_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyWideningOddAndAdd128(Vector128<ulong> addend, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ushort> MultiplyWideningOddAndAdd(Vector<ushort> addend, Vector<byte> left, Vector<byte> right) => MultiplyWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndAdd_u16_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyWideningOddAndAdd128(Vector128<ushort> addend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> MultiplyWideningOddAndSubtract(Vector<int> minuend, Vector<short> left, Vector<short> right) => MultiplyWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndSubtract_s32_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MultiplyWideningOddAndSubtract128(Vector128<int> minuend, Vector128<short> left, Vector128<short> right);

		public static Vector<long> MultiplyWideningOddAndSubtract(Vector<long> minuend, Vector<int> left, Vector<int> right) => MultiplyWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndSubtract_s64_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> MultiplyWideningOddAndSubtract128(Vector128<long> minuend, Vector128<int> left, Vector128<int> right);

		public static Vector<short> MultiplyWideningOddAndSubtract(Vector<short> minuend, Vector<sbyte> left, Vector<sbyte> right) => MultiplyWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndSubtract_s16_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> MultiplyWideningOddAndSubtract128(Vector128<short> minuend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<uint> MultiplyWideningOddAndSubtract(Vector<uint> minuend, Vector<ushort> left, Vector<ushort> right) => MultiplyWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndSubtract_u32_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MultiplyWideningOddAndSubtract128(Vector128<uint> minuend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<ulong> MultiplyWideningOddAndSubtract(Vector<ulong> minuend, Vector<uint> left, Vector<uint> right) => MultiplyWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndSubtract_u64_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> MultiplyWideningOddAndSubtract128(Vector128<ulong> minuend, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ushort> MultiplyWideningOddAndSubtract(Vector<ushort> minuend, Vector<byte> left, Vector<byte> right) => MultiplyWideningOddAndSubtract128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_MultiplyWideningOddAndSubtract_u16_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> MultiplyWideningOddAndSubtract128(Vector128<ushort> minuend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<int> NegateSaturate(Vector<int> value) => NegateSaturate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_NegateSaturate_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> NegateSaturate128(Vector128<int> value);

		public static Vector<long> NegateSaturate(Vector<long> value) => NegateSaturate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_NegateSaturate_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> NegateSaturate128(Vector128<long> value);

		public static Vector<sbyte> NegateSaturate(Vector<sbyte> value) => NegateSaturate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_NegateSaturate_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> NegateSaturate128(Vector128<sbyte> value);

		public static Vector<short> NegateSaturate(Vector<short> value) => NegateSaturate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_NegateSaturate_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> NegateSaturate128(Vector128<short> value);

		public static Vector<byte> NoMatch(Vector<byte> mask, Vector<byte> left, Vector<byte> right) => NoMatch128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_NoMatch_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> NoMatch128(Vector128<byte> mask, Vector128<byte> left, Vector128<byte> right);

		public static Vector<sbyte> NoMatch(Vector<sbyte> mask, Vector<sbyte> left, Vector<sbyte> right) => NoMatch128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_NoMatch_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> NoMatch128(Vector128<sbyte> mask, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> NoMatch(Vector<short> mask, Vector<short> left, Vector<short> right) => NoMatch128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_NoMatch_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> NoMatch128(Vector128<short> mask, Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> NoMatch(Vector<ushort> mask, Vector<ushort> left, Vector<ushort> right) => NoMatch128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_NoMatch_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> NoMatch128(Vector128<ushort> mask, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> PolynomialMultiply(Vector<byte> left, Vector<byte> right) => PolynomialMultiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_PolynomialMultiply_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> PolynomialMultiply128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<sbyte> PolynomialMultiply(Vector<sbyte> left, Vector<sbyte> right) => PolynomialMultiply128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_PolynomialMultiply_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> PolynomialMultiply128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<ushort> PolynomialMultiplyWideningEven(Vector<byte> left, Vector<byte> right) => PolynomialMultiplyWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_PolynomialMultiplyWideningEven_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> PolynomialMultiplyWideningEven128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<ulong> PolynomialMultiplyWideningEven(Vector<uint> left, Vector<uint> right) => PolynomialMultiplyWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_PolynomialMultiplyWideningEven_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> PolynomialMultiplyWideningEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ushort> PolynomialMultiplyWideningOdd(Vector<byte> left, Vector<byte> right) => PolynomialMultiplyWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_PolynomialMultiplyWideningOdd_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> PolynomialMultiplyWideningOdd128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<ulong> PolynomialMultiplyWideningOdd(Vector<uint> left, Vector<uint> right) => PolynomialMultiplyWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_PolynomialMultiplyWideningOdd_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> PolynomialMultiplyWideningOdd128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> ReciprocalEstimate(Vector<uint> value) => ReciprocalEstimate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ReciprocalEstimate_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ReciprocalEstimate128(Vector128<uint> value);

		public static Vector<uint> ReciprocalSqrtEstimate(Vector<uint> value) => ReciprocalSqrtEstimate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ReciprocalSqrtEstimate_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ReciprocalSqrtEstimate128(Vector128<uint> value);

		public static Vector<short> SaturatingExtractNarrowingLower(Vector<int> value) => SaturatingExtractNarrowingLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingLower_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SaturatingExtractNarrowingLower128(Vector128<int> value);

		public static Vector<int> SaturatingExtractNarrowingLower(Vector<long> value) => SaturatingExtractNarrowingLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingLower_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SaturatingExtractNarrowingLower128(Vector128<long> value);

		public static Vector<sbyte> SaturatingExtractNarrowingLower(Vector<short> value) => SaturatingExtractNarrowingLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingLower_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> SaturatingExtractNarrowingLower128(Vector128<short> value);

		public static Vector<ushort> SaturatingExtractNarrowingLower(Vector<uint> value) => SaturatingExtractNarrowingLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingLower_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SaturatingExtractNarrowingLower128(Vector128<uint> value);

		public static Vector<uint> SaturatingExtractNarrowingLower(Vector<ulong> value) => SaturatingExtractNarrowingLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingLower_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SaturatingExtractNarrowingLower128(Vector128<ulong> value);

		public static Vector<byte> SaturatingExtractNarrowingLower(Vector<ushort> value) => SaturatingExtractNarrowingLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingLower_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SaturatingExtractNarrowingLower128(Vector128<ushort> value);

		public static Vector<byte> SaturatingExtractNarrowingUpper(Vector<byte> even, Vector<ushort> value) => SaturatingExtractNarrowingUpper128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingUpper_u8_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SaturatingExtractNarrowingUpper128(Vector128<byte> even, Vector128<ushort> value);

		public static Vector<int> SaturatingExtractNarrowingUpper(Vector<int> even, Vector<long> value) => SaturatingExtractNarrowingUpper128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingUpper_s32_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SaturatingExtractNarrowingUpper128(Vector128<int> even, Vector128<long> value);

		public static Vector<sbyte> SaturatingExtractNarrowingUpper(Vector<sbyte> even, Vector<short> value) => SaturatingExtractNarrowingUpper128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingUpper_s8_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> SaturatingExtractNarrowingUpper128(Vector128<sbyte> even, Vector128<short> value);

		public static Vector<short> SaturatingExtractNarrowingUpper(Vector<short> even, Vector<int> value) => SaturatingExtractNarrowingUpper128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingUpper_s16_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SaturatingExtractNarrowingUpper128(Vector128<short> even, Vector128<int> value);

		public static Vector<uint> SaturatingExtractNarrowingUpper(Vector<uint> even, Vector<ulong> value) => SaturatingExtractNarrowingUpper128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingUpper_u32_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SaturatingExtractNarrowingUpper128(Vector128<uint> even, Vector128<ulong> value);

		public static Vector<ushort> SaturatingExtractNarrowingUpper(Vector<ushort> even, Vector<uint> value) => SaturatingExtractNarrowingUpper128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractNarrowingUpper_u16_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SaturatingExtractNarrowingUpper128(Vector128<ushort> even, Vector128<uint> value);

		public static Vector<ushort> SaturatingExtractUnsignedNarrowingLower(Vector<int> value) => SaturatingExtractUnsignedNarrowingLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractUnsignedNarrowingLower_s32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SaturatingExtractUnsignedNarrowingLower128(Vector128<int> value);

		public static Vector<uint> SaturatingExtractUnsignedNarrowingLower(Vector<long> value) => SaturatingExtractUnsignedNarrowingLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractUnsignedNarrowingLower_s64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SaturatingExtractUnsignedNarrowingLower128(Vector128<long> value);

		public static Vector<byte> SaturatingExtractUnsignedNarrowingLower(Vector<short> value) => SaturatingExtractUnsignedNarrowingLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractUnsignedNarrowingLower_s16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SaturatingExtractUnsignedNarrowingLower128(Vector128<short> value);

		public static Vector<byte> SaturatingExtractUnsignedNarrowingUpper(Vector<byte> even, Vector<short> value) => SaturatingExtractUnsignedNarrowingUpper128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractUnsignedNarrowingUpper_u8_s16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SaturatingExtractUnsignedNarrowingUpper128(Vector128<byte> even, Vector128<short> value);

		public static Vector<uint> SaturatingExtractUnsignedNarrowingUpper(Vector<uint> even, Vector<long> value) => SaturatingExtractUnsignedNarrowingUpper128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractUnsignedNarrowingUpper_u32_s64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SaturatingExtractUnsignedNarrowingUpper128(Vector128<uint> even, Vector128<long> value);

		public static Vector<ushort> SaturatingExtractUnsignedNarrowingUpper(Vector<ushort> even, Vector<int> value) => SaturatingExtractUnsignedNarrowingUpper128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SaturatingExtractUnsignedNarrowingUpper_u16_s32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SaturatingExtractUnsignedNarrowingUpper128(Vector128<ushort> even, Vector128<int> value);

		public static void Scatter16BitNarrowingNonTemporal(Vector<long> mask, Vector<ulong> addresses, Vector<long> data) => Scatter16BitNarrowingNonTemporal128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitNarrowingNonTemporal_s64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowingNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses, Vector128<long> data);

		public static void Scatter16BitNarrowingNonTemporal(Vector<long> mask, short* address, Vector<long> indices, Vector<long> data) => Scatter16BitNarrowingNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitNarrowingNonTemporal_s64_ps16_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowingNonTemporal128(Vector128<long> mask, short* address, Vector128<long> indices, Vector128<long> data);

		public static void Scatter16BitNarrowingNonTemporal(Vector<long> mask, short* address, Vector<ulong> indices, Vector<long> data) => Scatter16BitNarrowingNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitNarrowingNonTemporal_s64_ps16_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowingNonTemporal128(Vector128<long> mask, short* address, Vector128<ulong> indices, Vector128<long> data);

		public static void Scatter16BitNarrowingNonTemporal(Vector<ulong> mask, Vector<ulong> addresses, Vector<ulong> data) => Scatter16BitNarrowingNonTemporal128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitNarrowingNonTemporal_u64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowingNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses, Vector128<ulong> data);

		public static void Scatter16BitNarrowingNonTemporal(Vector<ulong> mask, ushort* address, Vector<long> indices, Vector<ulong> data) => Scatter16BitNarrowingNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitNarrowingNonTemporal_u64_pu16_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowingNonTemporal128(Vector128<ulong> mask, ushort* address, Vector128<long> indices, Vector128<ulong> data);

		public static void Scatter16BitNarrowingNonTemporal(Vector<ulong> mask, ushort* address, Vector<ulong> indices, Vector<ulong> data) => Scatter16BitNarrowingNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitNarrowingNonTemporal_u64_pu16_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowingNonTemporal128(Vector128<ulong> mask, ushort* address, Vector128<ulong> indices, Vector128<ulong> data);

		public static void Scatter16BitWithByteOffsetsNarrowingNonTemporal(Vector<int> mask, short* address, Vector<uint> offsets, Vector<int> data) => Scatter16BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_s32_ps16_u32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowingNonTemporal128(Vector128<int> mask, short* address, Vector128<uint> offsets, Vector128<int> data);

		public static void Scatter16BitWithByteOffsetsNarrowingNonTemporal(Vector<long> mask, short* address, Vector<long> offsets, Vector<long> data) => Scatter16BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_s64_ps16_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowingNonTemporal128(Vector128<long> mask, short* address, Vector128<long> offsets, Vector128<long> data);

		public static void Scatter16BitWithByteOffsetsNarrowingNonTemporal(Vector<long> mask, short* address, Vector<ulong> offsets, Vector<long> data) => Scatter16BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_s64_ps16_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowingNonTemporal128(Vector128<long> mask, short* address, Vector128<ulong> offsets, Vector128<long> data);

		public static void Scatter16BitWithByteOffsetsNarrowingNonTemporal(Vector<uint> mask, ushort* address, Vector<uint> offsets, Vector<uint> data) => Scatter16BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_u32_pu16_u32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowingNonTemporal128(Vector128<uint> mask, ushort* address, Vector128<uint> offsets, Vector128<uint> data);

		public static void Scatter16BitWithByteOffsetsNarrowingNonTemporal(Vector<ulong> mask, ushort* address, Vector<long> offsets, Vector<ulong> data) => Scatter16BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_u64_pu16_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowingNonTemporal128(Vector128<ulong> mask, ushort* address, Vector128<long> offsets, Vector128<ulong> data);

		public static void Scatter16BitWithByteOffsetsNarrowingNonTemporal(Vector<ulong> mask, ushort* address, Vector<ulong> offsets, Vector<ulong> data) => Scatter16BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_u64_pu16_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowingNonTemporal128(Vector128<ulong> mask, ushort* address, Vector128<ulong> offsets, Vector128<ulong> data);

		public static void Scatter32BitNarrowingNonTemporal(Vector<long> mask, Vector<ulong> addresses, Vector<long> data) => Scatter32BitNarrowingNonTemporal128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitNarrowingNonTemporal_s64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowingNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses, Vector128<long> data);

		public static void Scatter32BitNarrowingNonTemporal(Vector<long> mask, int* address, Vector<long> indices, Vector<long> data) => Scatter32BitNarrowingNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitNarrowingNonTemporal_s64_ps32_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowingNonTemporal128(Vector128<long> mask, int* address, Vector128<long> indices, Vector128<long> data);

		public static void Scatter32BitNarrowingNonTemporal(Vector<long> mask, int* address, Vector<ulong> indices, Vector<long> data) => Scatter32BitNarrowingNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitNarrowingNonTemporal_s64_ps32_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowingNonTemporal128(Vector128<long> mask, int* address, Vector128<ulong> indices, Vector128<long> data);

		public static void Scatter32BitNarrowingNonTemporal(Vector<ulong> mask, Vector<ulong> addresses, Vector<ulong> data) => Scatter32BitNarrowingNonTemporal128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitNarrowingNonTemporal_u64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowingNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses, Vector128<ulong> data);

		public static void Scatter32BitNarrowingNonTemporal(Vector<ulong> mask, uint* address, Vector<long> indices, Vector<ulong> data) => Scatter32BitNarrowingNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitNarrowingNonTemporal_u64_pu32_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowingNonTemporal128(Vector128<ulong> mask, uint* address, Vector128<long> indices, Vector128<ulong> data);

		public static void Scatter32BitNarrowingNonTemporal(Vector<ulong> mask, uint* address, Vector<ulong> indices, Vector<ulong> data) => Scatter32BitNarrowingNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitNarrowingNonTemporal_u64_pu32_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowingNonTemporal128(Vector128<ulong> mask, uint* address, Vector128<ulong> indices, Vector128<ulong> data);

		public static void Scatter32BitWithByteOffsetsNarrowingNonTemporal(Vector<long> mask, int* address, Vector<long> offsets, Vector<long> data) => Scatter32BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitWithByteOffsetsNarrowingNonTemporal_s64_ps32_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitWithByteOffsetsNarrowingNonTemporal128(Vector128<long> mask, int* address, Vector128<long> offsets, Vector128<long> data);

		public static void Scatter32BitWithByteOffsetsNarrowingNonTemporal(Vector<long> mask, int* address, Vector<ulong> offsets, Vector<long> data) => Scatter32BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitWithByteOffsetsNarrowingNonTemporal_s64_ps32_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitWithByteOffsetsNarrowingNonTemporal128(Vector128<long> mask, int* address, Vector128<ulong> offsets, Vector128<long> data);

		public static void Scatter32BitWithByteOffsetsNarrowingNonTemporal(Vector<ulong> mask, uint* address, Vector<long> offsets, Vector<ulong> data) => Scatter32BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitWithByteOffsetsNarrowingNonTemporal_u64_pu32_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitWithByteOffsetsNarrowingNonTemporal128(Vector128<ulong> mask, uint* address, Vector128<long> offsets, Vector128<ulong> data);

		public static void Scatter32BitWithByteOffsetsNarrowingNonTemporal(Vector<ulong> mask, uint* address, Vector<ulong> offsets, Vector<ulong> data) => Scatter32BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter32BitWithByteOffsetsNarrowingNonTemporal_u64_pu32_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitWithByteOffsetsNarrowingNonTemporal128(Vector128<ulong> mask, uint* address, Vector128<ulong> offsets, Vector128<ulong> data);

		public static void Scatter8BitNarrowingNonTemporal(Vector<long> mask, Vector<ulong> addresses, Vector<long> data) => Scatter8BitNarrowingNonTemporal128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter8BitNarrowingNonTemporal_s64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitNarrowingNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses, Vector128<long> data);

		public static void Scatter8BitNarrowingNonTemporal(Vector<ulong> mask, Vector<ulong> addresses, Vector<ulong> data) => Scatter8BitNarrowingNonTemporal128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter8BitNarrowingNonTemporal_u64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitNarrowingNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses, Vector128<ulong> data);

		public static void Scatter8BitWithByteOffsetsNarrowingNonTemporal(Vector<int> mask, sbyte* address, Vector<uint> offsets, Vector<int> data) => Scatter8BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_s32_ps8_u32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowingNonTemporal128(Vector128<int> mask, sbyte* address, Vector128<uint> offsets, Vector128<int> data);

		public static void Scatter8BitWithByteOffsetsNarrowingNonTemporal(Vector<long> mask, sbyte* address, Vector<long> offsets, Vector<long> data) => Scatter8BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_s64_ps8_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowingNonTemporal128(Vector128<long> mask, sbyte* address, Vector128<long> offsets, Vector128<long> data);

		public static void Scatter8BitWithByteOffsetsNarrowingNonTemporal(Vector<long> mask, sbyte* address, Vector<ulong> offsets, Vector<long> data) => Scatter8BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_s64_ps8_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowingNonTemporal128(Vector128<long> mask, sbyte* address, Vector128<ulong> offsets, Vector128<long> data);

		public static void Scatter8BitWithByteOffsetsNarrowingNonTemporal(Vector<uint> mask, byte* address, Vector<uint> offsets, Vector<uint> data) => Scatter8BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_u32_pu8_u32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowingNonTemporal128(Vector128<uint> mask, byte* address, Vector128<uint> offsets, Vector128<uint> data);

		public static void Scatter8BitWithByteOffsetsNarrowingNonTemporal(Vector<ulong> mask, byte* address, Vector<long> offsets, Vector<ulong> data) => Scatter8BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_u64_pu8_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowingNonTemporal128(Vector128<ulong> mask, byte* address, Vector128<long> offsets, Vector128<ulong> data);

		public static void Scatter8BitWithByteOffsetsNarrowingNonTemporal(Vector<ulong> mask, byte* address, Vector<ulong> offsets, Vector<ulong> data) => Scatter8BitWithByteOffsetsNarrowingNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_u64_pu8_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowingNonTemporal128(Vector128<ulong> mask, byte* address, Vector128<ulong> offsets, Vector128<ulong> data);

		public static void ScatterNonTemporal(Vector<double> mask, Vector<ulong> addresses, Vector<double> data) => ScatterNonTemporal128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterNonTemporal_f64_u64_f64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterNonTemporal128(Vector128<double> mask, Vector128<ulong> addresses, Vector128<double> data);

		public static void ScatterNonTemporal(Vector<double> mask, double* address, Vector<long> indices, Vector<double> data) => ScatterNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterNonTemporal_f64_pf64_s64_f64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterNonTemporal128(Vector128<double> mask, double* address, Vector128<long> indices, Vector128<double> data);

		public static void ScatterNonTemporal(Vector<double> mask, double* address, Vector<ulong> indices, Vector<double> data) => ScatterNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterNonTemporal_f64_pf64_u64_f64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterNonTemporal128(Vector128<double> mask, double* address, Vector128<ulong> indices, Vector128<double> data);

		public static void ScatterNonTemporal(Vector<long> mask, Vector<ulong> addresses, Vector<long> data) => ScatterNonTemporal128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterNonTemporal_s64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterNonTemporal128(Vector128<long> mask, Vector128<ulong> addresses, Vector128<long> data);

		public static void ScatterNonTemporal(Vector<long> mask, long* address, Vector<long> indices, Vector<long> data) => ScatterNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterNonTemporal_s64_ps64_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterNonTemporal128(Vector128<long> mask, long* address, Vector128<long> indices, Vector128<long> data);

		public static void ScatterNonTemporal(Vector<long> mask, long* address, Vector<ulong> indices, Vector<long> data) => ScatterNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterNonTemporal_s64_ps64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterNonTemporal128(Vector128<long> mask, long* address, Vector128<ulong> indices, Vector128<long> data);

		public static void ScatterNonTemporal(Vector<ulong> mask, Vector<ulong> addresses, Vector<ulong> data) => ScatterNonTemporal128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterNonTemporal_u64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterNonTemporal128(Vector128<ulong> mask, Vector128<ulong> addresses, Vector128<ulong> data);

		public static void ScatterNonTemporal(Vector<ulong> mask, ulong* address, Vector<long> indices, Vector<ulong> data) => ScatterNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterNonTemporal_u64_pu64_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterNonTemporal128(Vector128<ulong> mask, ulong* address, Vector128<long> indices, Vector128<ulong> data);

		public static void ScatterNonTemporal(Vector<ulong> mask, ulong* address, Vector<ulong> indices, Vector<ulong> data) => ScatterNonTemporal128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterNonTemporal_u64_pu64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterNonTemporal128(Vector128<ulong> mask, ulong* address, Vector128<ulong> indices, Vector128<ulong> data);

		public static void ScatterWithByteOffsetsNonTemporal(Vector<double> mask, double* address, Vector<long> offsets, Vector<double> data) => ScatterWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterWithByteOffsetsNonTemporal_f64_pf64_s64_f64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsetsNonTemporal128(Vector128<double> mask, double* address, Vector128<long> offsets, Vector128<double> data);

		public static void ScatterWithByteOffsetsNonTemporal(Vector<double> mask, double* address, Vector<ulong> offsets, Vector<double> data) => ScatterWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterWithByteOffsetsNonTemporal_f64_pf64_u64_f64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsetsNonTemporal128(Vector128<double> mask, double* address, Vector128<ulong> offsets, Vector128<double> data);

		public static void ScatterWithByteOffsetsNonTemporal(Vector<float> mask, float* address, Vector<uint> offsets, Vector<float> data) => ScatterWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterWithByteOffsetsNonTemporal_f32_pf32_u32_f32_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsetsNonTemporal128(Vector128<float> mask, float* address, Vector128<uint> offsets, Vector128<float> data);

		public static void ScatterWithByteOffsetsNonTemporal(Vector<int> mask, int* address, Vector<uint> offsets, Vector<int> data) => ScatterWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterWithByteOffsetsNonTemporal_s32_ps32_u32_s32_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsetsNonTemporal128(Vector128<int> mask, int* address, Vector128<uint> offsets, Vector128<int> data);

		public static void ScatterWithByteOffsetsNonTemporal(Vector<long> mask, long* address, Vector<long> offsets, Vector<long> data) => ScatterWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterWithByteOffsetsNonTemporal_s64_ps64_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsetsNonTemporal128(Vector128<long> mask, long* address, Vector128<long> offsets, Vector128<long> data);

		public static void ScatterWithByteOffsetsNonTemporal(Vector<long> mask, long* address, Vector<ulong> offsets, Vector<long> data) => ScatterWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterWithByteOffsetsNonTemporal_s64_ps64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsetsNonTemporal128(Vector128<long> mask, long* address, Vector128<ulong> offsets, Vector128<long> data);

		public static void ScatterWithByteOffsetsNonTemporal(Vector<uint> mask, uint* address, Vector<uint> offsets, Vector<uint> data) => ScatterWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterWithByteOffsetsNonTemporal_u32_pu32_u32_u32_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsetsNonTemporal128(Vector128<uint> mask, uint* address, Vector128<uint> offsets, Vector128<uint> data);

		public static void ScatterWithByteOffsetsNonTemporal(Vector<ulong> mask, ulong* address, Vector<long> offsets, Vector<ulong> data) => ScatterWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterWithByteOffsetsNonTemporal_u64_pu64_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsetsNonTemporal128(Vector128<ulong> mask, ulong* address, Vector128<long> offsets, Vector128<ulong> data);

		public static void ScatterWithByteOffsetsNonTemporal(Vector<ulong> mask, ulong* address, Vector<ulong> offsets, Vector<ulong> data) => ScatterWithByteOffsetsNonTemporal128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_sv2_ScatterWithByteOffsetsNonTemporal_u64_pu64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsetsNonTemporal128(Vector128<ulong> mask, ulong* address, Vector128<ulong> offsets, Vector128<ulong> data);

		public static Vector<int> ShiftArithmeticRounded(Vector<int> value, Vector<int> count) => ShiftArithmeticRounded128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticRounded_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftArithmeticRounded128(Vector128<int> value, Vector128<int> count);

		public static Vector<long> ShiftArithmeticRounded(Vector<long> value, Vector<long> count) => ShiftArithmeticRounded128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticRounded_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftArithmeticRounded128(Vector128<long> value, Vector128<long> count);

		public static Vector<sbyte> ShiftArithmeticRounded(Vector<sbyte> value, Vector<sbyte> count) => ShiftArithmeticRounded128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticRounded_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftArithmeticRounded128(Vector128<sbyte> value, Vector128<sbyte> count);

		public static Vector<short> ShiftArithmeticRounded(Vector<short> value, Vector<short> count) => ShiftArithmeticRounded128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticRounded_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftArithmeticRounded128(Vector128<short> value, Vector128<short> count);

		public static Vector<int> ShiftArithmeticRoundedSaturate(Vector<int> value, Vector<int> count) => ShiftArithmeticRoundedSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticRoundedSaturate_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftArithmeticRoundedSaturate128(Vector128<int> value, Vector128<int> count);

		public static Vector<long> ShiftArithmeticRoundedSaturate(Vector<long> value, Vector<long> count) => ShiftArithmeticRoundedSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticRoundedSaturate_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftArithmeticRoundedSaturate128(Vector128<long> value, Vector128<long> count);

		public static Vector<sbyte> ShiftArithmeticRoundedSaturate(Vector<sbyte> value, Vector<sbyte> count) => ShiftArithmeticRoundedSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticRoundedSaturate_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftArithmeticRoundedSaturate128(Vector128<sbyte> value, Vector128<sbyte> count);

		public static Vector<short> ShiftArithmeticRoundedSaturate(Vector<short> value, Vector<short> count) => ShiftArithmeticRoundedSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticRoundedSaturate_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftArithmeticRoundedSaturate128(Vector128<short> value, Vector128<short> count);

		public static Vector<int> ShiftArithmeticSaturate(Vector<int> value, Vector<int> count) => ShiftArithmeticSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticSaturate_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftArithmeticSaturate128(Vector128<int> value, Vector128<int> count);

		public static Vector<long> ShiftArithmeticSaturate(Vector<long> value, Vector<long> count) => ShiftArithmeticSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticSaturate_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftArithmeticSaturate128(Vector128<long> value, Vector128<long> count);

		public static Vector<sbyte> ShiftArithmeticSaturate(Vector<sbyte> value, Vector<sbyte> count) => ShiftArithmeticSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticSaturate_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftArithmeticSaturate128(Vector128<sbyte> value, Vector128<sbyte> count);

		public static Vector<short> ShiftArithmeticSaturate(Vector<short> value, Vector<short> count) => ShiftArithmeticSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftArithmeticSaturate_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftArithmeticSaturate128(Vector128<short> value, Vector128<short> count);

		public static Vector<byte> ShiftLeftAndInsert(Vector<byte> left, Vector<byte> right, [ConstantExpected] byte shift)
		{
			if (shift > 7) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftLeftAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftAndInsert_u8_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftLeftAndInsert128(Vector128<byte> left, Vector128<byte> right, int shift);

		public static Vector<int> ShiftLeftAndInsert(Vector<int> left, Vector<int> right, [ConstantExpected] byte shift)
		{
			if (shift > 31) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftLeftAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftAndInsert_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftLeftAndInsert128(Vector128<int> left, Vector128<int> right, int shift);

		public static Vector<long> ShiftLeftAndInsert(Vector<long> left, Vector<long> right, [ConstantExpected] byte shift)
		{
			if (shift > 63) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftLeftAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftAndInsert_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftLeftAndInsert128(Vector128<long> left, Vector128<long> right, int shift);

		public static Vector<sbyte> ShiftLeftAndInsert(Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected] byte shift)
		{
			if (shift > 7) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftLeftAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftAndInsert_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftLeftAndInsert128(Vector128<sbyte> left, Vector128<sbyte> right, int shift);

		public static Vector<short> ShiftLeftAndInsert(Vector<short> left, Vector<short> right, [ConstantExpected] byte shift)
		{
			if (shift > 15) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftLeftAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftAndInsert_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftLeftAndInsert128(Vector128<short> left, Vector128<short> right, int shift);

		public static Vector<uint> ShiftLeftAndInsert(Vector<uint> left, Vector<uint> right, [ConstantExpected] byte shift)
		{
			if (shift > 31) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftLeftAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftAndInsert_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftLeftAndInsert128(Vector128<uint> left, Vector128<uint> right, int shift);

		public static Vector<ulong> ShiftLeftAndInsert(Vector<ulong> left, Vector<ulong> right, [ConstantExpected] byte shift)
		{
			if (shift > 63) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftLeftAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftAndInsert_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftLeftAndInsert128(Vector128<ulong> left, Vector128<ulong> right, int shift);

		public static Vector<ushort> ShiftLeftAndInsert(Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte shift)
		{
			if (shift > 15) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftLeftAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftAndInsert_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftLeftAndInsert128(Vector128<ushort> left, Vector128<ushort> right, int shift);

		public static Vector<byte> ShiftLeftLogicalSaturate(Vector<byte> value, Vector<sbyte> count) => ShiftLeftLogicalSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalSaturate_u8_s8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftLeftLogicalSaturate128(Vector128<byte> value, Vector128<sbyte> count);

		public static Vector<uint> ShiftLeftLogicalSaturate(Vector<uint> value, Vector<int> count) => ShiftLeftLogicalSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalSaturate_u32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftLeftLogicalSaturate128(Vector128<uint> value, Vector128<int> count);

		public static Vector<ulong> ShiftLeftLogicalSaturate(Vector<ulong> value, Vector<long> count) => ShiftLeftLogicalSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalSaturate_u64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftLeftLogicalSaturate128(Vector128<ulong> value, Vector128<long> count);

		public static Vector<ushort> ShiftLeftLogicalSaturate(Vector<ushort> value, Vector<short> count) => ShiftLeftLogicalSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalSaturate_u16_s16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftLeftLogicalSaturate128(Vector128<ushort> value, Vector128<short> count);

		public static Vector<uint> ShiftLeftLogicalSaturateUnsigned(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count > 31) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalSaturateUnsigned128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalSaturateUnsigned_s32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftLeftLogicalSaturateUnsigned128(Vector128<int> value, int count);

		public static Vector<ulong> ShiftLeftLogicalSaturateUnsigned(Vector<long> value, [ConstantExpected] byte count)
		{
			if (count > 63) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalSaturateUnsigned128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalSaturateUnsigned_s64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftLeftLogicalSaturateUnsigned128(Vector128<long> value, int count);

		public static Vector<byte> ShiftLeftLogicalSaturateUnsigned(Vector<sbyte> value, [ConstantExpected] byte count)
		{
			if (count > 7) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalSaturateUnsigned128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalSaturateUnsigned_s8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftLeftLogicalSaturateUnsigned128(Vector128<sbyte> value, int count);

		public static Vector<ushort> ShiftLeftLogicalSaturateUnsigned(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count > 15) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalSaturateUnsigned128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalSaturateUnsigned_s16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftLeftLogicalSaturateUnsigned128(Vector128<short> value, int count);

		public static Vector<ushort> ShiftLeftLogicalWideningEven(Vector<byte> value, [ConstantExpected] byte count)
		{
			if (count > 7) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningEven_u8_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftLeftLogicalWideningEven128(Vector128<byte> value, int count);

		public static Vector<long> ShiftLeftLogicalWideningEven(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count > 31) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningEven_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftLeftLogicalWideningEven128(Vector128<int> value, int count);

		public static Vector<short> ShiftLeftLogicalWideningEven(Vector<sbyte> value, [ConstantExpected] byte count)
		{
			if (count > 7) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningEven_s8_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftLeftLogicalWideningEven128(Vector128<sbyte> value, int count);

		public static Vector<int> ShiftLeftLogicalWideningEven(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count > 15) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningEven_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftLeftLogicalWideningEven128(Vector128<short> value, int count);

		public static Vector<ulong> ShiftLeftLogicalWideningEven(Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count > 31) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningEven_u32_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftLeftLogicalWideningEven128(Vector128<uint> value, int count);

		public static Vector<uint> ShiftLeftLogicalWideningEven(Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count > 15) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningEven_u16_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftLeftLogicalWideningEven128(Vector128<ushort> value, int count);

		public static Vector<ushort> ShiftLeftLogicalWideningOdd(Vector<byte> value, [ConstantExpected] byte count)
		{
			if (count > 7) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningOdd128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningOdd_u8_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftLeftLogicalWideningOdd128(Vector128<byte> value, int count);

		public static Vector<long> ShiftLeftLogicalWideningOdd(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count > 31) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningOdd128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningOdd_s32_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftLeftLogicalWideningOdd128(Vector128<int> value, int count);

		public static Vector<short> ShiftLeftLogicalWideningOdd(Vector<sbyte> value, [ConstantExpected] byte count)
		{
			if (count > 7) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningOdd128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningOdd_s8_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftLeftLogicalWideningOdd128(Vector128<sbyte> value, int count);

		public static Vector<int> ShiftLeftLogicalWideningOdd(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count > 15) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningOdd128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningOdd_s16_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftLeftLogicalWideningOdd128(Vector128<short> value, int count);

		public static Vector<ulong> ShiftLeftLogicalWideningOdd(Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count > 31) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningOdd128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningOdd_u32_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftLeftLogicalWideningOdd128(Vector128<uint> value, int count);

		public static Vector<uint> ShiftLeftLogicalWideningOdd(Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count > 15) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftLeftLogicalWideningOdd128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLeftLogicalWideningOdd_u16_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftLeftLogicalWideningOdd128(Vector128<ushort> value, int count);

		public static Vector<byte> ShiftLogicalRounded(Vector<byte> value, Vector<sbyte> count) => ShiftLogicalRounded128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLogicalRounded_u8_s8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftLogicalRounded128(Vector128<byte> value, Vector128<sbyte> count);

		public static Vector<uint> ShiftLogicalRounded(Vector<uint> value, Vector<int> count) => ShiftLogicalRounded128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLogicalRounded_u32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftLogicalRounded128(Vector128<uint> value, Vector128<int> count);

		public static Vector<ulong> ShiftLogicalRounded(Vector<ulong> value, Vector<long> count) => ShiftLogicalRounded128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLogicalRounded_u64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftLogicalRounded128(Vector128<ulong> value, Vector128<long> count);

		public static Vector<ushort> ShiftLogicalRounded(Vector<ushort> value, Vector<short> count) => ShiftLogicalRounded128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLogicalRounded_u16_s16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftLogicalRounded128(Vector128<ushort> value, Vector128<short> count);

		public static Vector<byte> ShiftLogicalRoundedSaturate(Vector<byte> value, Vector<sbyte> count) => ShiftLogicalRoundedSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLogicalRoundedSaturate_u8_s8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftLogicalRoundedSaturate128(Vector128<byte> value, Vector128<sbyte> count);

		public static Vector<uint> ShiftLogicalRoundedSaturate(Vector<uint> value, Vector<int> count) => ShiftLogicalRoundedSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLogicalRoundedSaturate_u32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftLogicalRoundedSaturate128(Vector128<uint> value, Vector128<int> count);

		public static Vector<ulong> ShiftLogicalRoundedSaturate(Vector<ulong> value, Vector<long> count) => ShiftLogicalRoundedSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLogicalRoundedSaturate_u64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftLogicalRoundedSaturate128(Vector128<ulong> value, Vector128<long> count);

		public static Vector<ushort> ShiftLogicalRoundedSaturate(Vector<ushort> value, Vector<short> count) => ShiftLogicalRoundedSaturate128(value.AsVector128(), count.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftLogicalRoundedSaturate_u16_s16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftLogicalRoundedSaturate128(Vector128<ushort> value, Vector128<short> count);

		public static Vector<byte> ShiftRightAndInsert(Vector<byte> left, Vector<byte> right, [ConstantExpected] byte shift)
		{
			if (shift < 1 || shift > 8) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftRightAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightAndInsert_u8_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightAndInsert128(Vector128<byte> left, Vector128<byte> right, int shift);

		public static Vector<int> ShiftRightAndInsert(Vector<int> left, Vector<int> right, [ConstantExpected] byte shift)
		{
			if (shift < 1 || shift > 32) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftRightAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightAndInsert_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightAndInsert128(Vector128<int> left, Vector128<int> right, int shift);

		public static Vector<long> ShiftRightAndInsert(Vector<long> left, Vector<long> right, [ConstantExpected] byte shift)
		{
			if (shift < 1 || shift > 64) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftRightAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightAndInsert_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftRightAndInsert128(Vector128<long> left, Vector128<long> right, int shift);

		public static Vector<sbyte> ShiftRightAndInsert(Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected] byte shift)
		{
			if (shift < 1 || shift > 8) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftRightAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightAndInsert_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightAndInsert128(Vector128<sbyte> left, Vector128<sbyte> right, int shift);

		public static Vector<short> ShiftRightAndInsert(Vector<short> left, Vector<short> right, [ConstantExpected] byte shift)
		{
			if (shift < 1 || shift > 16) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftRightAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightAndInsert_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightAndInsert128(Vector128<short> left, Vector128<short> right, int shift);

		public static Vector<uint> ShiftRightAndInsert(Vector<uint> left, Vector<uint> right, [ConstantExpected] byte shift)
		{
			if (shift < 1 || shift > 32) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftRightAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightAndInsert_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightAndInsert128(Vector128<uint> left, Vector128<uint> right, int shift);

		public static Vector<ulong> ShiftRightAndInsert(Vector<ulong> left, Vector<ulong> right, [ConstantExpected] byte shift)
		{
			if (shift < 1 || shift > 64) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftRightAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightAndInsert_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftRightAndInsert128(Vector128<ulong> left, Vector128<ulong> right, int shift);

		public static Vector<ushort> ShiftRightAndInsert(Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte shift)
		{
			if (shift < 1 || shift > 16) throw new ArgumentOutOfRangeException(nameof(shift));
			return ShiftRightAndInsert128(left.AsVector128(), right.AsVector128(), shift).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightAndInsert_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightAndInsert128(Vector128<ushort> left, Vector128<ushort> right, int shift);

		public static Vector<int> ShiftRightArithmeticAdd(Vector<int> addend, Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticAdd_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmeticAdd128(Vector128<int> addend, Vector128<int> value, int count);

		public static Vector<long> ShiftRightArithmeticAdd(Vector<long> addend, Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 64) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticAdd_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftRightArithmeticAdd128(Vector128<long> addend, Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightArithmeticAdd(Vector<sbyte> addend, Vector<sbyte> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticAdd_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmeticAdd128(Vector128<sbyte> addend, Vector128<sbyte> value, int count);

		public static Vector<short> ShiftRightArithmeticAdd(Vector<short> addend, Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticAdd_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmeticAdd128(Vector128<short> addend, Vector128<short> value, int count);

		public static Vector<short> ShiftRightArithmeticNarrowingSaturateEven(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateEven_s32_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmeticNarrowingSaturateEven128(Vector128<int> value, int count);

		public static Vector<int> ShiftRightArithmeticNarrowingSaturateEven(Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateEven_s64_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmeticNarrowingSaturateEven128(Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightArithmeticNarrowingSaturateEven(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateEven_s16_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmeticNarrowingSaturateEven128(Vector128<short> value, int count);

		public static Vector<int> ShiftRightArithmeticNarrowingSaturateOdd(Vector<int> even, Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateOdd_s32_s64_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmeticNarrowingSaturateOdd128(Vector128<int> even, Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightArithmeticNarrowingSaturateOdd(Vector<sbyte> even, Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateOdd_s8_s16_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmeticNarrowingSaturateOdd128(Vector128<sbyte> even, Vector128<short> value, int count);

		public static Vector<short> ShiftRightArithmeticNarrowingSaturateOdd(Vector<short> even, Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateOdd_s16_s32_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmeticNarrowingSaturateOdd128(Vector128<short> even, Vector128<int> value, int count);

		public static Vector<ushort> ShiftRightArithmeticNarrowingSaturateUnsignedEven(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateUnsignedEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedEven_s32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightArithmeticNarrowingSaturateUnsignedEven128(Vector128<int> value, int count);

		public static Vector<uint> ShiftRightArithmeticNarrowingSaturateUnsignedEven(Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateUnsignedEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedEven_s64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightArithmeticNarrowingSaturateUnsignedEven128(Vector128<long> value, int count);

		public static Vector<byte> ShiftRightArithmeticNarrowingSaturateUnsignedEven(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateUnsignedEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedEven_s16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightArithmeticNarrowingSaturateUnsignedEven128(Vector128<short> value, int count);

		public static Vector<byte> ShiftRightArithmeticNarrowingSaturateUnsignedOdd(Vector<byte> even, Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateUnsignedOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedOdd_u8_s16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightArithmeticNarrowingSaturateUnsignedOdd128(Vector128<byte> even, Vector128<short> value, int count);

		public static Vector<uint> ShiftRightArithmeticNarrowingSaturateUnsignedOdd(Vector<uint> even, Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateUnsignedOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedOdd_u32_s64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightArithmeticNarrowingSaturateUnsignedOdd128(Vector128<uint> even, Vector128<long> value, int count);

		public static Vector<ushort> ShiftRightArithmeticNarrowingSaturateUnsignedOdd(Vector<ushort> even, Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticNarrowingSaturateUnsignedOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedOdd_u16_s32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightArithmeticNarrowingSaturateUnsignedOdd128(Vector128<ushort> even, Vector128<int> value, int count);

		public static Vector<int> ShiftRightArithmeticRounded(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRounded128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRounded_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmeticRounded128(Vector128<int> value, int count);

		public static Vector<long> ShiftRightArithmeticRounded(Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 64) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRounded128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRounded_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftRightArithmeticRounded128(Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightArithmeticRounded(Vector<sbyte> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRounded128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRounded_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmeticRounded128(Vector128<sbyte> value, int count);

		public static Vector<short> ShiftRightArithmeticRounded(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRounded128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRounded_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmeticRounded128(Vector128<short> value, int count);

		public static Vector<int> ShiftRightArithmeticRoundedAdd(Vector<int> addend, Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedAdd_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmeticRoundedAdd128(Vector128<int> addend, Vector128<int> value, int count);

		public static Vector<long> ShiftRightArithmeticRoundedAdd(Vector<long> addend, Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 64) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedAdd_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftRightArithmeticRoundedAdd128(Vector128<long> addend, Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightArithmeticRoundedAdd(Vector<sbyte> addend, Vector<sbyte> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedAdd_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmeticRoundedAdd128(Vector128<sbyte> addend, Vector128<sbyte> value, int count);

		public static Vector<short> ShiftRightArithmeticRoundedAdd(Vector<short> addend, Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedAdd_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmeticRoundedAdd128(Vector128<short> addend, Vector128<short> value, int count);

		public static Vector<short> ShiftRightArithmeticRoundedNarrowingSaturateEven(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateEven_s32_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmeticRoundedNarrowingSaturateEven128(Vector128<int> value, int count);

		public static Vector<int> ShiftRightArithmeticRoundedNarrowingSaturateEven(Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateEven_s64_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmeticRoundedNarrowingSaturateEven128(Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightArithmeticRoundedNarrowingSaturateEven(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateEven_s16_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmeticRoundedNarrowingSaturateEven128(Vector128<short> value, int count);

		public static Vector<int> ShiftRightArithmeticRoundedNarrowingSaturateOdd(Vector<int> even, Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateOdd_s32_s64_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmeticRoundedNarrowingSaturateOdd128(Vector128<int> even, Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightArithmeticRoundedNarrowingSaturateOdd(Vector<sbyte> even, Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateOdd_s8_s16_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmeticRoundedNarrowingSaturateOdd128(Vector128<sbyte> even, Vector128<short> value, int count);

		public static Vector<short> ShiftRightArithmeticRoundedNarrowingSaturateOdd(Vector<short> even, Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateOdd_s16_s32_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmeticRoundedNarrowingSaturateOdd128(Vector128<short> even, Vector128<int> value, int count);

		public static Vector<ushort> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven_s32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven128(Vector128<int> value, int count);

		public static Vector<uint> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven_s64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven128(Vector128<long> value, int count);

		public static Vector<byte> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven_s16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven128(Vector128<short> value, int count);

		public static Vector<byte> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(Vector<byte> even, Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd_u8_s16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd128(Vector128<byte> even, Vector128<short> value, int count);

		public static Vector<uint> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(Vector<uint> even, Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd_u32_s64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd128(Vector128<uint> even, Vector128<long> value, int count);

		public static Vector<ushort> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(Vector<ushort> even, Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd_u16_s32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd128(Vector128<ushort> even, Vector128<int> value, int count);

		public static Vector<byte> ShiftRightLogicalAdd(Vector<byte> addend, Vector<byte> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalAdd_u8_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalAdd128(Vector128<byte> addend, Vector128<byte> value, int count);

		public static Vector<uint> ShiftRightLogicalAdd(Vector<uint> addend, Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalAdd_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalAdd128(Vector128<uint> addend, Vector128<uint> value, int count);

		public static Vector<ulong> ShiftRightLogicalAdd(Vector<ulong> addend, Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 64) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalAdd_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftRightLogicalAdd128(Vector128<ulong> addend, Vector128<ulong> value, int count);

		public static Vector<ushort> ShiftRightLogicalAdd(Vector<ushort> addend, Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalAdd_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalAdd128(Vector128<ushort> addend, Vector128<ushort> value, int count);

		public static Vector<short> ShiftRightLogicalNarrowingEven(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingEven_s32_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightLogicalNarrowingEven128(Vector128<int> value, int count);

		public static Vector<int> ShiftRightLogicalNarrowingEven(Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingEven_s64_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightLogicalNarrowingEven128(Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightLogicalNarrowingEven(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingEven_s16_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightLogicalNarrowingEven128(Vector128<short> value, int count);

		public static Vector<ushort> ShiftRightLogicalNarrowingEven(Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingEven_u32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalNarrowingEven128(Vector128<uint> value, int count);

		public static Vector<uint> ShiftRightLogicalNarrowingEven(Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingEven_u64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalNarrowingEven128(Vector128<ulong> value, int count);

		public static Vector<byte> ShiftRightLogicalNarrowingEven(Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingEven_u16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalNarrowingEven128(Vector128<ushort> value, int count);

		public static Vector<byte> ShiftRightLogicalNarrowingOdd(Vector<byte> even, Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingOdd_u8_u16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalNarrowingOdd128(Vector128<byte> even, Vector128<ushort> value, int count);

		public static Vector<int> ShiftRightLogicalNarrowingOdd(Vector<int> even, Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingOdd_s32_s64_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightLogicalNarrowingOdd128(Vector128<int> even, Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightLogicalNarrowingOdd(Vector<sbyte> even, Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingOdd_s8_s16_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightLogicalNarrowingOdd128(Vector128<sbyte> even, Vector128<short> value, int count);

		public static Vector<short> ShiftRightLogicalNarrowingOdd(Vector<short> even, Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingOdd_s16_s32_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightLogicalNarrowingOdd128(Vector128<short> even, Vector128<int> value, int count);

		public static Vector<uint> ShiftRightLogicalNarrowingOdd(Vector<uint> even, Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingOdd_u32_u64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalNarrowingOdd128(Vector128<uint> even, Vector128<ulong> value, int count);

		public static Vector<ushort> ShiftRightLogicalNarrowingOdd(Vector<ushort> even, Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingOdd_u16_u32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalNarrowingOdd128(Vector128<ushort> even, Vector128<uint> value, int count);

		public static Vector<ushort> ShiftRightLogicalNarrowingSaturateEven(Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingSaturateEven_u32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalNarrowingSaturateEven128(Vector128<uint> value, int count);

		public static Vector<uint> ShiftRightLogicalNarrowingSaturateEven(Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingSaturateEven_u64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalNarrowingSaturateEven128(Vector128<ulong> value, int count);

		public static Vector<byte> ShiftRightLogicalNarrowingSaturateEven(Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingSaturateEven_u16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalNarrowingSaturateEven128(Vector128<ushort> value, int count);

		public static Vector<byte> ShiftRightLogicalNarrowingSaturateOdd(Vector<byte> even, Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingSaturateOdd_u8_u16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalNarrowingSaturateOdd128(Vector128<byte> even, Vector128<ushort> value, int count);

		public static Vector<uint> ShiftRightLogicalNarrowingSaturateOdd(Vector<uint> even, Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingSaturateOdd_u32_u64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalNarrowingSaturateOdd128(Vector128<uint> even, Vector128<ulong> value, int count);

		public static Vector<ushort> ShiftRightLogicalNarrowingSaturateOdd(Vector<ushort> even, Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalNarrowingSaturateOdd_u16_u32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalNarrowingSaturateOdd128(Vector128<ushort> even, Vector128<uint> value, int count);

		public static Vector<byte> ShiftRightLogicalRounded(Vector<byte> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRounded128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRounded_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalRounded128(Vector128<byte> value, int count);

		public static Vector<uint> ShiftRightLogicalRounded(Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRounded128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRounded_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalRounded128(Vector128<uint> value, int count);

		public static Vector<ulong> ShiftRightLogicalRounded(Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 64) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRounded128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRounded_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftRightLogicalRounded128(Vector128<ulong> value, int count);

		public static Vector<ushort> ShiftRightLogicalRounded(Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRounded128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRounded_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalRounded128(Vector128<ushort> value, int count);

		public static Vector<byte> ShiftRightLogicalRoundedAdd(Vector<byte> addend, Vector<byte> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedAdd_u8_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalRoundedAdd128(Vector128<byte> addend, Vector128<byte> value, int count);

		public static Vector<uint> ShiftRightLogicalRoundedAdd(Vector<uint> addend, Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedAdd_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalRoundedAdd128(Vector128<uint> addend, Vector128<uint> value, int count);

		public static Vector<ulong> ShiftRightLogicalRoundedAdd(Vector<ulong> addend, Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 64) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedAdd_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ShiftRightLogicalRoundedAdd128(Vector128<ulong> addend, Vector128<ulong> value, int count);

		public static Vector<ushort> ShiftRightLogicalRoundedAdd(Vector<ushort> addend, Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedAdd128(addend.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedAdd_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalRoundedAdd128(Vector128<ushort> addend, Vector128<ushort> value, int count);

		public static Vector<short> ShiftRightLogicalRoundedNarrowingEven(Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_s32_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightLogicalRoundedNarrowingEven128(Vector128<int> value, int count);

		public static Vector<int> ShiftRightLogicalRoundedNarrowingEven(Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_s64_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightLogicalRoundedNarrowingEven128(Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightLogicalRoundedNarrowingEven(Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_s16_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightLogicalRoundedNarrowingEven128(Vector128<short> value, int count);

		public static Vector<ushort> ShiftRightLogicalRoundedNarrowingEven(Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_u32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalRoundedNarrowingEven128(Vector128<uint> value, int count);

		public static Vector<uint> ShiftRightLogicalRoundedNarrowingEven(Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_u64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalRoundedNarrowingEven128(Vector128<ulong> value, int count);

		public static Vector<byte> ShiftRightLogicalRoundedNarrowingEven(Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_u16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalRoundedNarrowingEven128(Vector128<ushort> value, int count);

		public static Vector<byte> ShiftRightLogicalRoundedNarrowingOdd(Vector<byte> even, Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_u8_u16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalRoundedNarrowingOdd128(Vector128<byte> even, Vector128<ushort> value, int count);

		public static Vector<int> ShiftRightLogicalRoundedNarrowingOdd(Vector<int> even, Vector<long> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_s32_s64_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightLogicalRoundedNarrowingOdd128(Vector128<int> even, Vector128<long> value, int count);

		public static Vector<sbyte> ShiftRightLogicalRoundedNarrowingOdd(Vector<sbyte> even, Vector<short> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_s8_s16_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightLogicalRoundedNarrowingOdd128(Vector128<sbyte> even, Vector128<short> value, int count);

		public static Vector<short> ShiftRightLogicalRoundedNarrowingOdd(Vector<short> even, Vector<int> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_s16_s32_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightLogicalRoundedNarrowingOdd128(Vector128<short> even, Vector128<int> value, int count);

		public static Vector<uint> ShiftRightLogicalRoundedNarrowingOdd(Vector<uint> even, Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_u32_u64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalRoundedNarrowingOdd128(Vector128<uint> even, Vector128<ulong> value, int count);

		public static Vector<ushort> ShiftRightLogicalRoundedNarrowingOdd(Vector<ushort> even, Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_u16_u32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalRoundedNarrowingOdd128(Vector128<ushort> even, Vector128<uint> value, int count);

		public static Vector<ushort> ShiftRightLogicalRoundedNarrowingSaturateEven(Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateEven_u32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalRoundedNarrowingSaturateEven128(Vector128<uint> value, int count);

		public static Vector<uint> ShiftRightLogicalRoundedNarrowingSaturateEven(Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateEven_u64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalRoundedNarrowingSaturateEven128(Vector128<ulong> value, int count);

		public static Vector<byte> ShiftRightLogicalRoundedNarrowingSaturateEven(Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingSaturateEven128(value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateEven_u16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalRoundedNarrowingSaturateEven128(Vector128<ushort> value, int count);

		public static Vector<byte> ShiftRightLogicalRoundedNarrowingSaturateOdd(Vector<byte> even, Vector<ushort> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateOdd_u8_u16_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ShiftRightLogicalRoundedNarrowingSaturateOdd128(Vector128<byte> even, Vector128<ushort> value, int count);

		public static Vector<uint> ShiftRightLogicalRoundedNarrowingSaturateOdd(Vector<uint> even, Vector<ulong> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateOdd_u32_u64_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ShiftRightLogicalRoundedNarrowingSaturateOdd128(Vector128<uint> even, Vector128<ulong> value, int count);

		public static Vector<ushort> ShiftRightLogicalRoundedNarrowingSaturateOdd(Vector<ushort> even, Vector<uint> value, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return ShiftRightLogicalRoundedNarrowingSaturateOdd128(even.AsVector128(), value.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateOdd_u16_u32_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ShiftRightLogicalRoundedNarrowingSaturateOdd128(Vector128<ushort> even, Vector128<uint> value, int count);

		public static Vector<uint> SubtractBorrowWideningEven(Vector<uint> left, Vector<uint> right, Vector<uint> borrow) => SubtractBorrowWideningEven128(left.AsVector128(), right.AsVector128(), borrow.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractBorrowWideningEven_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractBorrowWideningEven128(Vector128<uint> left, Vector128<uint> right, Vector128<uint> borrow);

		public static Vector<ulong> SubtractBorrowWideningEven(Vector<ulong> left, Vector<ulong> right, Vector<ulong> borrow) => SubtractBorrowWideningEven128(left.AsVector128(), right.AsVector128(), borrow.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractBorrowWideningEven_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SubtractBorrowWideningEven128(Vector128<ulong> left, Vector128<ulong> right, Vector128<ulong> borrow);

		public static Vector<uint> SubtractBorrowWideningOdd(Vector<uint> left, Vector<uint> right, Vector<uint> borrow) => SubtractBorrowWideningOdd128(left.AsVector128(), right.AsVector128(), borrow.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractBorrowWideningOdd_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractBorrowWideningOdd128(Vector128<uint> left, Vector128<uint> right, Vector128<uint> borrow);

		public static Vector<ulong> SubtractBorrowWideningOdd(Vector<ulong> left, Vector<ulong> right, Vector<ulong> borrow) => SubtractBorrowWideningOdd128(left.AsVector128(), right.AsVector128(), borrow.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractBorrowWideningOdd_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SubtractBorrowWideningOdd128(Vector128<ulong> left, Vector128<ulong> right, Vector128<ulong> borrow);

		public static Vector<short> SubtractHighNarrowingEven(Vector<int> left, Vector<int> right) => SubtractHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingEven_s32_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractHighNarrowingEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<int> SubtractHighNarrowingEven(Vector<long> left, Vector<long> right) => SubtractHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingEven_s64_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractHighNarrowingEven128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> SubtractHighNarrowingEven(Vector<short> left, Vector<short> right) => SubtractHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingEven_s16_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> SubtractHighNarrowingEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> SubtractHighNarrowingEven(Vector<uint> left, Vector<uint> right) => SubtractHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingEven_u32_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractHighNarrowingEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> SubtractHighNarrowingEven(Vector<ulong> left, Vector<ulong> right) => SubtractHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingEven_u64_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractHighNarrowingEven128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<byte> SubtractHighNarrowingEven(Vector<ushort> left, Vector<ushort> right) => SubtractHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingEven_u16_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SubtractHighNarrowingEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> SubtractHighNarrowingOdd(Vector<byte> even, Vector<ushort> left, Vector<ushort> right) => SubtractHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingOdd_u8_u16_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SubtractHighNarrowingOdd128(Vector128<byte> even, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> SubtractHighNarrowingOdd(Vector<int> even, Vector<long> left, Vector<long> right) => SubtractHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingOdd_s32_s64_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractHighNarrowingOdd128(Vector128<int> even, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> SubtractHighNarrowingOdd(Vector<sbyte> even, Vector<short> left, Vector<short> right) => SubtractHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingOdd_s8_s16_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> SubtractHighNarrowingOdd128(Vector128<sbyte> even, Vector128<short> left, Vector128<short> right);

		public static Vector<short> SubtractHighNarrowingOdd(Vector<short> even, Vector<int> left, Vector<int> right) => SubtractHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingOdd_s16_s32_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractHighNarrowingOdd128(Vector128<short> even, Vector128<int> left, Vector128<int> right);

		public static Vector<uint> SubtractHighNarrowingOdd(Vector<uint> even, Vector<ulong> left, Vector<ulong> right) => SubtractHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingOdd_u32_u64_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractHighNarrowingOdd128(Vector128<uint> even, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> SubtractHighNarrowingOdd(Vector<ushort> even, Vector<uint> left, Vector<uint> right) => SubtractHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractHighNarrowingOdd_u16_u32_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractHighNarrowingOdd128(Vector128<ushort> even, Vector128<uint> left, Vector128<uint> right);

		public static Vector<short> SubtractRoundedHighNarrowingEven(Vector<int> left, Vector<int> right) => SubtractRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingEven_s32_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractRoundedHighNarrowingEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<int> SubtractRoundedHighNarrowingEven(Vector<long> left, Vector<long> right) => SubtractRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingEven_s64_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractRoundedHighNarrowingEven128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> SubtractRoundedHighNarrowingEven(Vector<short> left, Vector<short> right) => SubtractRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingEven_s16_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> SubtractRoundedHighNarrowingEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<ushort> SubtractRoundedHighNarrowingEven(Vector<uint> left, Vector<uint> right) => SubtractRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingEven_u32_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractRoundedHighNarrowingEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> SubtractRoundedHighNarrowingEven(Vector<ulong> left, Vector<ulong> right) => SubtractRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingEven_u64_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractRoundedHighNarrowingEven128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<byte> SubtractRoundedHighNarrowingEven(Vector<ushort> left, Vector<ushort> right) => SubtractRoundedHighNarrowingEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingEven_u16_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SubtractRoundedHighNarrowingEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> SubtractRoundedHighNarrowingOdd(Vector<byte> even, Vector<ushort> left, Vector<ushort> right) => SubtractRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingOdd_u8_u16_u16_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SubtractRoundedHighNarrowingOdd128(Vector128<byte> even, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> SubtractRoundedHighNarrowingOdd(Vector<int> even, Vector<long> left, Vector<long> right) => SubtractRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingOdd_s32_s64_s64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractRoundedHighNarrowingOdd128(Vector128<int> even, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> SubtractRoundedHighNarrowingOdd(Vector<sbyte> even, Vector<short> left, Vector<short> right) => SubtractRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingOdd_s8_s16_s16_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> SubtractRoundedHighNarrowingOdd128(Vector128<sbyte> even, Vector128<short> left, Vector128<short> right);

		public static Vector<short> SubtractRoundedHighNarrowingOdd(Vector<short> even, Vector<int> left, Vector<int> right) => SubtractRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingOdd_s16_s32_s32_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractRoundedHighNarrowingOdd128(Vector128<short> even, Vector128<int> left, Vector128<int> right);

		public static Vector<uint> SubtractRoundedHighNarrowingOdd(Vector<uint> even, Vector<ulong> left, Vector<ulong> right) => SubtractRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingOdd_u32_u64_u64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractRoundedHighNarrowingOdd128(Vector128<uint> even, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> SubtractRoundedHighNarrowingOdd(Vector<ushort> even, Vector<uint> left, Vector<uint> right) => SubtractRoundedHighNarrowingOdd128(even.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractRoundedHighNarrowingOdd_u16_u32_u32_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractRoundedHighNarrowingOdd128(Vector128<ushort> even, Vector128<uint> left, Vector128<uint> right);

		public static new Vector<byte> SubtractSaturate(Vector<byte> left, Vector<byte> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractSaturate_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> SubtractSaturate128(Vector128<byte> left, Vector128<byte> right);

		public static new Vector<int> SubtractSaturate(Vector<int> left, Vector<int> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractSaturate_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractSaturate128(Vector128<int> left, Vector128<int> right);

		public static new Vector<long> SubtractSaturate(Vector<long> left, Vector<long> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractSaturate_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SubtractSaturate128(Vector128<long> left, Vector128<long> right);

		public static new Vector<sbyte> SubtractSaturate(Vector<sbyte> left, Vector<sbyte> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractSaturate_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> SubtractSaturate128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static new Vector<short> SubtractSaturate(Vector<short> left, Vector<short> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractSaturate_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractSaturate128(Vector128<short> left, Vector128<short> right);

		public static new Vector<uint> SubtractSaturate(Vector<uint> left, Vector<uint> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractSaturate_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractSaturate128(Vector128<uint> left, Vector128<uint> right);

		public static new Vector<ulong> SubtractSaturate(Vector<ulong> left, Vector<ulong> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractSaturate_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SubtractSaturate128(Vector128<ulong> left, Vector128<ulong> right);

		public static new Vector<ushort> SubtractSaturate(Vector<ushort> left, Vector<ushort> right) => SubtractSaturate128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractSaturate_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractSaturate128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<ushort> SubtractWideningEven(Vector<byte> left, Vector<byte> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractWideningEven128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<long> SubtractWideningEven(Vector<int> left, Vector<int> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SubtractWideningEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<int> SubtractWideningEven(Vector<int> left, Vector<short> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_s32_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractWideningEven128(Vector128<int> left, Vector128<short> right);

		public static Vector<long> SubtractWideningEven(Vector<long> left, Vector<int> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_s64_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SubtractWideningEven128(Vector128<long> left, Vector128<int> right);

		public static Vector<short> SubtractWideningEven(Vector<sbyte> left, Vector<sbyte> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractWideningEven128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> SubtractWideningEven(Vector<short> left, Vector<sbyte> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_s16_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractWideningEven128(Vector128<short> left, Vector128<sbyte> right);

		public static Vector<int> SubtractWideningEven(Vector<short> left, Vector<short> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractWideningEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<ulong> SubtractWideningEven(Vector<uint> left, Vector<uint> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SubtractWideningEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> SubtractWideningEven(Vector<uint> left, Vector<ushort> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_u32_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractWideningEven128(Vector128<uint> left, Vector128<ushort> right);

		public static Vector<ulong> SubtractWideningEven(Vector<ulong> left, Vector<uint> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_u64_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SubtractWideningEven128(Vector128<ulong> left, Vector128<uint> right);

		public static Vector<ushort> SubtractWideningEven(Vector<ushort> left, Vector<byte> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_u16_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractWideningEven128(Vector128<ushort> left, Vector128<byte> right);

		public static Vector<uint> SubtractWideningEven(Vector<ushort> left, Vector<ushort> right) => SubtractWideningEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEven_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractWideningEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<long> SubtractWideningEvenOdd(Vector<int> leftEven, Vector<int> rightOdd) => SubtractWideningEvenOdd128(leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEvenOdd_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SubtractWideningEvenOdd128(Vector128<int> leftEven, Vector128<int> rightOdd);

		public static Vector<short> SubtractWideningEvenOdd(Vector<sbyte> leftEven, Vector<sbyte> rightOdd) => SubtractWideningEvenOdd128(leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEvenOdd_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractWideningEvenOdd128(Vector128<sbyte> leftEven, Vector128<sbyte> rightOdd);

		public static Vector<int> SubtractWideningEvenOdd(Vector<short> leftEven, Vector<short> rightOdd) => SubtractWideningEvenOdd128(leftEven.AsVector128(), rightOdd.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningEvenOdd_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractWideningEvenOdd128(Vector128<short> leftEven, Vector128<short> rightOdd);

		public static Vector<ushort> SubtractWideningOdd(Vector<byte> left, Vector<byte> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_u8_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractWideningOdd128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<long> SubtractWideningOdd(Vector<int> left, Vector<int> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SubtractWideningOdd128(Vector128<int> left, Vector128<int> right);

		public static Vector<int> SubtractWideningOdd(Vector<int> left, Vector<short> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_s32_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractWideningOdd128(Vector128<int> left, Vector128<short> right);

		public static Vector<long> SubtractWideningOdd(Vector<long> left, Vector<int> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_s64_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SubtractWideningOdd128(Vector128<long> left, Vector128<int> right);

		public static Vector<short> SubtractWideningOdd(Vector<sbyte> left, Vector<sbyte> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractWideningOdd128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> SubtractWideningOdd(Vector<short> left, Vector<sbyte> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_s16_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractWideningOdd128(Vector128<short> left, Vector128<sbyte> right);

		public static Vector<int> SubtractWideningOdd(Vector<short> left, Vector<short> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractWideningOdd128(Vector128<short> left, Vector128<short> right);

		public static Vector<ulong> SubtractWideningOdd(Vector<uint> left, Vector<uint> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_u32_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SubtractWideningOdd128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<uint> SubtractWideningOdd(Vector<uint> left, Vector<ushort> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_u32_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractWideningOdd128(Vector128<uint> left, Vector128<ushort> right);

		public static Vector<ulong> SubtractWideningOdd(Vector<ulong> left, Vector<uint> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_u64_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SubtractWideningOdd128(Vector128<ulong> left, Vector128<uint> right);

		public static Vector<ushort> SubtractWideningOdd(Vector<ushort> left, Vector<byte> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_u16_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SubtractWideningOdd128(Vector128<ushort> left, Vector128<byte> right);

		public static Vector<uint> SubtractWideningOdd(Vector<ushort> left, Vector<ushort> right) => SubtractWideningOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOdd_u16_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SubtractWideningOdd128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<long> SubtractWideningOddEven(Vector<int> leftOdd, Vector<int> rightEven) => SubtractWideningOddEven128(leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOddEven_s32_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SubtractWideningOddEven128(Vector128<int> leftOdd, Vector128<int> rightEven);

		public static Vector<short> SubtractWideningOddEven(Vector<sbyte> leftOdd, Vector<sbyte> rightEven) => SubtractWideningOddEven128(leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOddEven_s8_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SubtractWideningOddEven128(Vector128<sbyte> leftOdd, Vector128<sbyte> rightEven);

		public static Vector<int> SubtractWideningOddEven(Vector<short> leftOdd, Vector<short> rightEven) => SubtractWideningOddEven128(leftOdd.AsVector128(), rightEven.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_SubtractWideningOddEven_s16_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SubtractWideningOddEven128(Vector128<short> leftOdd, Vector128<short> rightEven);

		public static Vector<byte> VectorTableLookup((Vector<byte> data1, Vector<byte> data2) table, Vector<byte> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> VectorTableLookup128(Vector128<byte> data1, Vector128<byte> data2, Vector128<byte> indices);

		public static Vector<double> VectorTableLookup((Vector<double> data1, Vector<double> data2) table, Vector<ulong> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_f64", Header = "il2x_simd.h")]
		private static extern Vector128<double> VectorTableLookup128(Vector128<double> data1, Vector128<double> data2, Vector128<ulong> indices);

		public static Vector<float> VectorTableLookup((Vector<float> data1, Vector<float> data2) table, Vector<uint> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> VectorTableLookup128(Vector128<float> data1, Vector128<float> data2, Vector128<uint> indices);

		public static Vector<int> VectorTableLookup((Vector<int> data1, Vector<int> data2) table, Vector<uint> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> VectorTableLookup128(Vector128<int> data1, Vector128<int> data2, Vector128<uint> indices);

		public static Vector<long> VectorTableLookup((Vector<long> data1, Vector<long> data2) table, Vector<ulong> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> VectorTableLookup128(Vector128<long> data1, Vector128<long> data2, Vector128<ulong> indices);

		public static Vector<sbyte> VectorTableLookup((Vector<sbyte> data1, Vector<sbyte> data2) table, Vector<byte> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_s8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> VectorTableLookup128(Vector128<sbyte> data1, Vector128<sbyte> data2, Vector128<byte> indices);

		public static Vector<short> VectorTableLookup((Vector<short> data1, Vector<short> data2) table, Vector<ushort> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_s16", Header = "il2x_simd.h")]
		private static extern Vector128<short> VectorTableLookup128(Vector128<short> data1, Vector128<short> data2, Vector128<ushort> indices);

		public static Vector<uint> VectorTableLookup((Vector<uint> data1, Vector<uint> data2) table, Vector<uint> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> VectorTableLookup128(Vector128<uint> data1, Vector128<uint> data2, Vector128<uint> indices);

		public static Vector<ulong> VectorTableLookup((Vector<ulong> data1, Vector<ulong> data2) table, Vector<ulong> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> VectorTableLookup128(Vector128<ulong> data1, Vector128<ulong> data2, Vector128<ulong> indices);

		public static Vector<ushort> VectorTableLookup((Vector<ushort> data1, Vector<ushort> data2) table, Vector<ushort> indices) => VectorTableLookup128(table.data1.AsVector128(), table.data2.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_tbl2_u16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> VectorTableLookup128(Vector128<ushort> data1, Vector128<ushort> data2, Vector128<ushort> indices);

		public static Vector<byte> VectorTableLookupExtension(Vector<byte> defaultValues, Vector<byte> data, Vector<byte> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> VectorTableLookupExtension128(Vector128<byte> defaultValues, Vector128<byte> data, Vector128<byte> indices);

		public static Vector<double> VectorTableLookupExtension(Vector<double> defaultValues, Vector<double> data, Vector<ulong> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_f64_f64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> VectorTableLookupExtension128(Vector128<double> defaultValues, Vector128<double> data, Vector128<ulong> indices);

		public static Vector<float> VectorTableLookupExtension(Vector<float> defaultValues, Vector<float> data, Vector<uint> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_f32_f32_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> VectorTableLookupExtension128(Vector128<float> defaultValues, Vector128<float> data, Vector128<uint> indices);

		public static Vector<int> VectorTableLookupExtension(Vector<int> defaultValues, Vector<int> data, Vector<uint> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_s32_s32_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> VectorTableLookupExtension128(Vector128<int> defaultValues, Vector128<int> data, Vector128<uint> indices);

		public static Vector<long> VectorTableLookupExtension(Vector<long> defaultValues, Vector<long> data, Vector<ulong> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_s64_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> VectorTableLookupExtension128(Vector128<long> defaultValues, Vector128<long> data, Vector128<ulong> indices);

		public static Vector<sbyte> VectorTableLookupExtension(Vector<sbyte> defaultValues, Vector<sbyte> data, Vector<byte> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_s8_s8_u8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> VectorTableLookupExtension128(Vector128<sbyte> defaultValues, Vector128<sbyte> data, Vector128<byte> indices);

		public static Vector<short> VectorTableLookupExtension(Vector<short> defaultValues, Vector<short> data, Vector<ushort> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_s16_s16_u16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> VectorTableLookupExtension128(Vector128<short> defaultValues, Vector128<short> data, Vector128<ushort> indices);

		public static Vector<uint> VectorTableLookupExtension(Vector<uint> defaultValues, Vector<uint> data, Vector<uint> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> VectorTableLookupExtension128(Vector128<uint> defaultValues, Vector128<uint> data, Vector128<uint> indices);

		public static Vector<ulong> VectorTableLookupExtension(Vector<ulong> defaultValues, Vector<ulong> data, Vector<ulong> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> VectorTableLookupExtension128(Vector128<ulong> defaultValues, Vector128<ulong> data, Vector128<ulong> indices);

		public static Vector<ushort> VectorTableLookupExtension(Vector<ushort> defaultValues, Vector<ushort> data, Vector<ushort> indices) => VectorTableLookupExtension128(defaultValues.AsVector128(), data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_VectorTableLookupExtension_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> VectorTableLookupExtension128(Vector128<ushort> defaultValues, Vector128<ushort> data, Vector128<ushort> indices);

		public static Vector<byte> Xor(Vector<byte> value1, Vector<byte> value2, Vector<byte> value3) => Xor128(value1.AsVector128(), value2.AsVector128(), value3.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Xor_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Xor128(Vector128<byte> value1, Vector128<byte> value2, Vector128<byte> value3);

		public static Vector<int> Xor(Vector<int> value1, Vector<int> value2, Vector<int> value3) => Xor128(value1.AsVector128(), value2.AsVector128(), value3.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Xor_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Xor128(Vector128<int> value1, Vector128<int> value2, Vector128<int> value3);

		public static Vector<long> Xor(Vector<long> value1, Vector<long> value2, Vector<long> value3) => Xor128(value1.AsVector128(), value2.AsVector128(), value3.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Xor_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Xor128(Vector128<long> value1, Vector128<long> value2, Vector128<long> value3);

		public static Vector<sbyte> Xor(Vector<sbyte> value1, Vector<sbyte> value2, Vector<sbyte> value3) => Xor128(value1.AsVector128(), value2.AsVector128(), value3.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Xor_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Xor128(Vector128<sbyte> value1, Vector128<sbyte> value2, Vector128<sbyte> value3);

		public static Vector<short> Xor(Vector<short> value1, Vector<short> value2, Vector<short> value3) => Xor128(value1.AsVector128(), value2.AsVector128(), value3.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Xor_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Xor128(Vector128<short> value1, Vector128<short> value2, Vector128<short> value3);

		public static Vector<uint> Xor(Vector<uint> value1, Vector<uint> value2, Vector<uint> value3) => Xor128(value1.AsVector128(), value2.AsVector128(), value3.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Xor_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Xor128(Vector128<uint> value1, Vector128<uint> value2, Vector128<uint> value3);

		public static Vector<ulong> Xor(Vector<ulong> value1, Vector<ulong> value2, Vector<ulong> value3) => Xor128(value1.AsVector128(), value2.AsVector128(), value3.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Xor_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Xor128(Vector128<ulong> value1, Vector128<ulong> value2, Vector128<ulong> value3);

		public static Vector<ushort> Xor(Vector<ushort> value1, Vector<ushort> value2, Vector<ushort> value3) => Xor128(value1.AsVector128(), value2.AsVector128(), value3.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_sv2_Xor_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Xor128(Vector128<ushort> value1, Vector128<ushort> value2, Vector128<ushort> value3);

		public static Vector<byte> XorRotateRight(Vector<byte> left, Vector<byte> right, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return XorRotateRight128(left.AsVector128(), right.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_XorRotateRight_u8_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> XorRotateRight128(Vector128<byte> left, Vector128<byte> right, int count);

		public static Vector<int> XorRotateRight(Vector<int> left, Vector<int> right, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return XorRotateRight128(left.AsVector128(), right.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_XorRotateRight_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> XorRotateRight128(Vector128<int> left, Vector128<int> right, int count);

		public static Vector<long> XorRotateRight(Vector<long> left, Vector<long> right, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 64) throw new ArgumentOutOfRangeException(nameof(count));
			return XorRotateRight128(left.AsVector128(), right.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_XorRotateRight_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> XorRotateRight128(Vector128<long> left, Vector128<long> right, int count);

		public static Vector<sbyte> XorRotateRight(Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 8) throw new ArgumentOutOfRangeException(nameof(count));
			return XorRotateRight128(left.AsVector128(), right.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_XorRotateRight_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> XorRotateRight128(Vector128<sbyte> left, Vector128<sbyte> right, int count);

		public static Vector<short> XorRotateRight(Vector<short> left, Vector<short> right, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return XorRotateRight128(left.AsVector128(), right.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_XorRotateRight_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> XorRotateRight128(Vector128<short> left, Vector128<short> right, int count);

		public static Vector<uint> XorRotateRight(Vector<uint> left, Vector<uint> right, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
			return XorRotateRight128(left.AsVector128(), right.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_XorRotateRight_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> XorRotateRight128(Vector128<uint> left, Vector128<uint> right, int count);

		public static Vector<ulong> XorRotateRight(Vector<ulong> left, Vector<ulong> right, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 64) throw new ArgumentOutOfRangeException(nameof(count));
			return XorRotateRight128(left.AsVector128(), right.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_XorRotateRight_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> XorRotateRight128(Vector128<ulong> left, Vector128<ulong> right, int count);

		public static Vector<ushort> XorRotateRight(Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte count)
		{
			if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
			return XorRotateRight128(left.AsVector128(), right.AsVector128(), count).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_sv2_XorRotateRight_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> XorRotateRight128(Vector128<ushort> left, Vector128<ushort> right, int count);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSve2, Is64Bit = true)]
		public new abstract class Arm64 : Sve.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
