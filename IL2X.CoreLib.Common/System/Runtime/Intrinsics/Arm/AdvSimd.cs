using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// NEON (Advanced SIMD). This file has the 128 bit forms of the common operations, which the cross platform vector
	/// types run on; AdvSimd.Extended.cs has the rest of what .NET has: the forms on Vector64&lt;T&gt;, the forms on the
	/// lowest element, widening, narrowing, saturating and rounding, loads and stores, the methods on several vectors.
	/// A Vector64&lt;T&gt; is a NEON vector of half the width where one of these methods takes or returns it; the
	/// methods of the class Vector64 itself are plain code.
	///
	/// Deviations from .NET: SPEC.md, "The class Arm.AdvSimd". On 32 bit ARM (where .NET has no intrinsics at all)
	/// the methods NEON has only on ARM64 do not compile: those for vectors of double, the class Arm64, the lookups
	/// in tables of 16 bytes, and rounding, fused multiplication, MinNumber and MaxNumber need a CPU and compiler
	/// options for ARMv8.
	/// The cross platform vector types use these methods: Vector128 runs on them, Vector&lt;T&gt; is Vector128 on
	/// ARM, and Vector256 and Vector512 are halves of it (see <see cref="Vector128"/>).
	///
	/// The ARM classes are tested on ARM64 (Linux, Windows and macOS). On 32 bit ARM they have not run yet: no test
	/// machine has such a processor.
	/// </summary>
	[InstructionSet(InstructionSet.AdvSimd)]
	public abstract unsafe partial class AdvSimd : ArmBase
	{
		internal AdvSimd() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "vaddq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Add(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vaddq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Add(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vaddq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Add(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vaddq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Add(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vaddq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Add(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vaddq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Add(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vaddq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> Add(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vaddq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Add(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vaddq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Add(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vsubq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Subtract(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vsubq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Subtract(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vsubq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Subtract(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vsubq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Subtract(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vsubq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Subtract(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vsubq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Subtract(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vsubq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> Subtract(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vsubq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Subtract(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vsubq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Subtract(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vmulq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Multiply(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmulq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Multiply(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vmulq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Multiply(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vmulq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Multiply(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vmulq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Multiply(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vmulq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Multiply(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vmulq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Multiply(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vqaddq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> AddSaturate(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vqaddq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> AddSaturate(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vqaddq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddSaturate(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vqaddq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddSaturate(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vqaddq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> AddSaturate(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vqaddq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AddSaturate(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vqaddq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> AddSaturate(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vqaddq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AddSaturate(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vqsubq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> SubtractSaturate(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vqsubq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> SubtractSaturate(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vqsubq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> SubtractSaturate(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vqsubq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> SubtractSaturate(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vqsubq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> SubtractSaturate(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vqsubq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> SubtractSaturate(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vqsubq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> SubtractSaturate(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vqsubq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> SubtractSaturate(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vandq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> And(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vandq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> And(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vandq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> And(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vandq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> And(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vandq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> And(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vandq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> And(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vandq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> And(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vandq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> And(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_vandq_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> And(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vandq_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> And(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vorrq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Or(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vorrq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Or(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vorrq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Or(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vorrq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Or(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vorrq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Or(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vorrq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Or(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vorrq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> Or(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vorrq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Or(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_vorrq_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Or(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vorrq_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> Or(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "veorq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Xor(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "veorq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Xor(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "veorq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Xor(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "veorq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Xor(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "veorq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Xor(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "veorq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Xor(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "veorq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> Xor(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "veorq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Xor(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_veorq_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Xor(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_veorq_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> Xor(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vbicq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> BitwiseClear(Vector128<sbyte> value, Vector128<sbyte> mask);

		[NativeExtern(NativeTarget.C, "vbicq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> BitwiseClear(Vector128<byte> value, Vector128<byte> mask);

		[NativeExtern(NativeTarget.C, "vbicq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> BitwiseClear(Vector128<short> value, Vector128<short> mask);

		[NativeExtern(NativeTarget.C, "vbicq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> BitwiseClear(Vector128<ushort> value, Vector128<ushort> mask);

		[NativeExtern(NativeTarget.C, "vbicq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> BitwiseClear(Vector128<int> value, Vector128<int> mask);

		[NativeExtern(NativeTarget.C, "vbicq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> BitwiseClear(Vector128<uint> value, Vector128<uint> mask);

		[NativeExtern(NativeTarget.C, "vbicq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> BitwiseClear(Vector128<long> value, Vector128<long> mask);

		[NativeExtern(NativeTarget.C, "vbicq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> BitwiseClear(Vector128<ulong> value, Vector128<ulong> mask);

		[NativeExtern(NativeTarget.C, "il2x_vbicq_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> BitwiseClear(Vector128<float> value, Vector128<float> mask);

		[NativeExtern(NativeTarget.C, "il2x_vbicq_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> BitwiseClear(Vector128<double> value, Vector128<double> mask);

		[NativeExtern(NativeTarget.C, "vornq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> OrNot(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vornq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> OrNot(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vornq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> OrNot(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vornq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> OrNot(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vornq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> OrNot(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vornq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> OrNot(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vornq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> OrNot(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vornq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> OrNot(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_vornq_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> OrNot(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vornq_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> OrNot(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "vmvnq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Not(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vmvnq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Not(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "vmvnq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Not(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vmvnq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Not(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "vmvnq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Not(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vmvnq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Not(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_vmvnq_u8__s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> Not(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "il2x_vmvnq_u8__u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Not(Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_vmvnq_u32__f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Not(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vmvnq_u8__f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> Not(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vbslq_s8__s8_s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> BitwiseSelect(Vector128<sbyte> select, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vbslq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> BitwiseSelect(Vector128<byte> select, Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vbslq_s16__s16_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> BitwiseSelect(Vector128<short> select, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vbslq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> BitwiseSelect(Vector128<ushort> select, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vbslq_s32__s32_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> BitwiseSelect(Vector128<int> select, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vbslq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> BitwiseSelect(Vector128<uint> select, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vbslq_s64__s64_s64_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> BitwiseSelect(Vector128<long> select, Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vbslq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> BitwiseSelect(Vector128<ulong> select, Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_vbslq_f32__f32_f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> BitwiseSelect(Vector128<float> select, Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vbslq_f64__f64_f64_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> BitwiseSelect(Vector128<double> select, Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vabsq_s8__s8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Abs(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "il2x_vabsq_s16__s16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Abs(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "il2x_vabsq_s32__s32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Abs(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vabsq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Abs(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vnegq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Negate(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vnegq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Negate(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vnegq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Negate(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vnegq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Negate(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vminq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Min(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vminq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Min(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vminq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Min(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vminq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Min(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vminq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Min(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vminq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Min(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vminq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Min(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vmaxq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Max(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmaxq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Max(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vmaxq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Max(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vmaxq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Max(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vmaxq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Max(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vmaxq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Max(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vmaxq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Max(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vminnmq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MinNumber(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vmaxnmq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MaxNumber(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vceqq_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> CompareEqual(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vceqq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> CompareEqual(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vceqq_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> CompareEqual(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vceqq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareEqual(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vceqq_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> CompareEqual(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vceqq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> CompareEqual(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vceqq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgtq_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> CompareGreaterThan(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vcgtq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> CompareGreaterThan(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgtq_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> CompareGreaterThan(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vcgtq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareGreaterThan(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgtq_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> CompareGreaterThan(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vcgtq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> CompareGreaterThan(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgtq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareGreaterThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgeq_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> CompareGreaterThanOrEqual(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vcgeq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> CompareGreaterThanOrEqual(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgeq_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> CompareGreaterThanOrEqual(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vcgeq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareGreaterThanOrEqual(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgeq_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> CompareGreaterThanOrEqual(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vcgeq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> CompareGreaterThanOrEqual(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgeq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareGreaterThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcltq_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> CompareLessThan(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vcltq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> CompareLessThan(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcltq_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> CompareLessThan(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vcltq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareLessThan(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vcltq_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> CompareLessThan(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vcltq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> CompareLessThan(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vcltq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareLessThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcleq_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> CompareLessThanOrEqual(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vcleq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> CompareLessThanOrEqual(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcleq_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> CompareLessThanOrEqual(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vcleq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareLessThanOrEqual(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vcleq_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> CompareLessThanOrEqual(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vcleq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> CompareLessThanOrEqual(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vcleq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareLessThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vtstq_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> CompareTest(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vtstq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> CompareTest(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vtstq_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> CompareTest(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vtstq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareTest(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vtstq_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> CompareTest(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vtstq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> CompareTest(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vabdq_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> AbsoluteDifference(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vabdq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> AbsoluteDifference(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vabdq_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifference(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vabdq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifference(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vabdq_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AbsoluteDifference(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vabdq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AbsoluteDifference(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vabdq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> AbsoluteDifference(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vmlaq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> MultiplyAdd(Vector128<sbyte> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmlaq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> MultiplyAdd(Vector128<byte> addend, Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vmlaq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyAdd(Vector128<short> addend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vmlaq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyAdd(Vector128<ushort> addend, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vmlaq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyAdd(Vector128<int> addend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vmlaq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyAdd(Vector128<uint> addend, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vmlsq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> MultiplySubtract(Vector128<sbyte> minuend, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmlsq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> MultiplySubtract(Vector128<byte> minuend, Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vmlsq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplySubtract(Vector128<short> minuend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vmlsq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplySubtract(Vector128<ushort> minuend, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vmlsq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplySubtract(Vector128<int> minuend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vmlsq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplySubtract(Vector128<uint> minuend, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vfmaq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> FusedMultiplyAdd(Vector128<float> addend, Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vfmsq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> FusedMultiplySubtract(Vector128<float> minuend, Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vrecpeq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalEstimate(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vrecpeq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ReciprocalEstimate(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vrsqrteq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalSquareRootEstimate(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vrsqrteq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ReciprocalSquareRootEstimate(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vrecpsq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalStep(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vrsqrtsq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalSquareRootStep(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vshlq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftLeftLogical(Vector128<sbyte> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshlq_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftLeftLogical(Vector128<byte> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshlq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLeftLogical(Vector128<short> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshlq_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLeftLogical(Vector128<ushort> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshlq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLeftLogical(Vector128<int> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshlq_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLeftLogical(Vector128<uint> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshlq_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLeftLogical(Vector128<long> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshlq_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLeftLogical(Vector128<ulong> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vshrq_n_u8__s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightLogical(Vector128<sbyte> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshrq_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightLogical(Vector128<byte> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vshrq_n_u16__s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogical(Vector128<short> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshrq_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogical(Vector128<ushort> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vshrq_n_u32__s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogical(Vector128<int> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshrq_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogical(Vector128<uint> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vshrq_n_u64__s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightLogical(Vector128<long> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshrq_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftRightLogical(Vector128<ulong> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshrq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightArithmetic(Vector128<sbyte> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshrq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightArithmetic(Vector128<short> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshrq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightArithmetic(Vector128<int> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "vshrq_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightArithmetic(Vector128<long> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vshlq_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftLogical(Vector128<sbyte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "vshlq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftLogical(Vector128<byte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "il2x_vshlq_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLogical(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "vshlq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLogical(Vector128<ushort> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "il2x_vshlq_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLogical(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "vshlq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLogical(Vector128<uint> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vshlq_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLogical(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "vshlq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLogical(Vector128<ulong> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "vshlq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftArithmetic(Vector128<sbyte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "vshlq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftArithmetic(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "vshlq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftArithmetic(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "vshlq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftArithmetic(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "vcntq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> PopCount(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vcntq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> PopCount(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "vclzq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> LeadingZeroCount(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vclzq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> LeadingZeroCount(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "vclzq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> LeadingZeroCount(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vclzq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> LeadingZeroCount(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "vclzq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> LeadingZeroCount(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vclzq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> LeadingZeroCount(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vclsq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> LeadingSignCount(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vclsq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> LeadingSignCount(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vclsq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> LeadingSignCount(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev16q_s8__s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ReverseElement8(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev16q_u8__u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ReverseElement8(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev32q_s8__s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ReverseElement8(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev32q_u8__u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ReverseElement8(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64q_s8__s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ReverseElement8(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64q_u8__u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ReverseElement8(Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev32q_s16__s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ReverseElement16(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev32q_u16__u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ReverseElement16(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64q_s16__s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ReverseElement16(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64q_u16__u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ReverseElement16(Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64q_s32__s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ReverseElement32(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64q_u32__u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ReverseElement32(Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "vld1q_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> LoadVector128(sbyte* address);

		[NativeExtern(NativeTarget.C, "vld1q_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> LoadVector128(byte* address);

		[NativeExtern(NativeTarget.C, "vld1q_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> LoadVector128(short* address);

		[NativeExtern(NativeTarget.C, "vld1q_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> LoadVector128(ushort* address);

		[NativeExtern(NativeTarget.C, "vld1q_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> LoadVector128(int* address);

		[NativeExtern(NativeTarget.C, "vld1q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> LoadVector128(uint* address);

		[NativeExtern(NativeTarget.C, "vld1q_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> LoadVector128(long* address);

		[NativeExtern(NativeTarget.C, "vld1q_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> LoadVector128(ulong* address);

		[NativeExtern(NativeTarget.C, "vld1q_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> LoadVector128(float* address);

		[NativeExtern(NativeTarget.C, "vld1q_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> LoadVector128(double* address);

		[NativeExtern(NativeTarget.C, "vst1q_s8", Header = "il2x_simd.h")]
		public static extern void Store(sbyte* address, Vector128<sbyte> source);

		[NativeExtern(NativeTarget.C, "vst1q_u8", Header = "il2x_simd.h")]
		public static extern void Store(byte* address, Vector128<byte> source);

		[NativeExtern(NativeTarget.C, "vst1q_s16", Header = "il2x_simd.h")]
		public static extern void Store(short* address, Vector128<short> source);

		[NativeExtern(NativeTarget.C, "vst1q_u16", Header = "il2x_simd.h")]
		public static extern void Store(ushort* address, Vector128<ushort> source);

		[NativeExtern(NativeTarget.C, "vst1q_s32", Header = "il2x_simd.h")]
		public static extern void Store(int* address, Vector128<int> source);

		[NativeExtern(NativeTarget.C, "vst1q_u32", Header = "il2x_simd.h")]
		public static extern void Store(uint* address, Vector128<uint> source);

		[NativeExtern(NativeTarget.C, "vst1q_s64", Header = "il2x_simd.h")]
		public static extern void Store(long* address, Vector128<long> source);

		[NativeExtern(NativeTarget.C, "vst1q_u64", Header = "il2x_simd.h")]
		public static extern void Store(ulong* address, Vector128<ulong> source);

		[NativeExtern(NativeTarget.C, "vst1q_f32", Header = "il2x_simd.h")]
		public static extern void Store(float* address, Vector128<float> source);

		[NativeExtern(NativeTarget.C, "vst1q_f64", Header = "il2x_simd.h")]
		public static extern void Store(double* address, Vector128<double> source);

		[NativeExtern(NativeTarget.C, "vdupq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> DuplicateToVector128(sbyte value);

		[NativeExtern(NativeTarget.C, "vdupq_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> DuplicateToVector128(byte value);

		[NativeExtern(NativeTarget.C, "vdupq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> DuplicateToVector128(short value);

		[NativeExtern(NativeTarget.C, "vdupq_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> DuplicateToVector128(ushort value);

		[NativeExtern(NativeTarget.C, "vdupq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DuplicateToVector128(int value);

		[NativeExtern(NativeTarget.C, "vdupq_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> DuplicateToVector128(uint value);

		[NativeExtern(NativeTarget.C, "vdupq_n_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> DuplicateToVector128(float value);

		[NativeExtern(NativeTarget.C, "vgetq_lane_s8", Header = "il2x_simd.h")]
		public static extern sbyte Extract(Vector128<sbyte> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "vgetq_lane_u8", Header = "il2x_simd.h")]
		public static extern byte Extract(Vector128<byte> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "vgetq_lane_s16", Header = "il2x_simd.h")]
		public static extern short Extract(Vector128<short> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "vgetq_lane_u16", Header = "il2x_simd.h")]
		public static extern ushort Extract(Vector128<ushort> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "vgetq_lane_s32", Header = "il2x_simd.h")]
		public static extern int Extract(Vector128<int> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "vgetq_lane_u32", Header = "il2x_simd.h")]
		public static extern uint Extract(Vector128<uint> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "vgetq_lane_s64", Header = "il2x_simd.h")]
		public static extern long Extract(Vector128<long> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "vgetq_lane_u64", Header = "il2x_simd.h")]
		public static extern ulong Extract(Vector128<ulong> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "vgetq_lane_f32", Header = "il2x_simd.h")]
		public static extern float Extract(Vector128<float> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "vgetq_lane_f64", Header = "il2x_simd.h")]
		public static extern double Extract(Vector128<double> vector, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_s8__s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Insert(Vector128<sbyte> vector, [ConstantExpected] byte index, sbyte data);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_u8__u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Insert(Vector128<byte> vector, [ConstantExpected] byte index, byte data);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_s16__s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Insert(Vector128<short> vector, [ConstantExpected] byte index, short data);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_u16__u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Insert(Vector128<ushort> vector, [ConstantExpected] byte index, ushort data);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_s32__s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Insert(Vector128<int> vector, [ConstantExpected] byte index, int data);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_u32__u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Insert(Vector128<uint> vector, [ConstantExpected] byte index, uint data);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_s64__s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> Insert(Vector128<long> vector, [ConstantExpected] byte index, long data);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_u64__u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Insert(Vector128<ulong> vector, [ConstantExpected] byte index, ulong data);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Insert(Vector128<float> vector, [ConstantExpected] byte index, float data);

		[NativeExtern(NativeTarget.C, "il2x_vsetq_lane_f64__f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> Insert(Vector128<double> vector, [ConstantExpected] byte index, double data);

		[NativeExtern(NativeTarget.C, "vextq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ExtractVector128(Vector128<sbyte> upper, Vector128<sbyte> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vextq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ExtractVector128(Vector128<byte> upper, Vector128<byte> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vextq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ExtractVector128(Vector128<short> upper, Vector128<short> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vextq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ExtractVector128(Vector128<ushort> upper, Vector128<ushort> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vextq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ExtractVector128(Vector128<int> upper, Vector128<int> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vextq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ExtractVector128(Vector128<uint> upper, Vector128<uint> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vextq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ExtractVector128(Vector128<long> upper, Vector128<long> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vextq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ExtractVector128(Vector128<ulong> upper, Vector128<ulong> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vextq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> ExtractVector128(Vector128<float> upper, Vector128<float> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vextq_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> ExtractVector128(Vector128<double> upper, Vector128<double> lower, [ConstantExpected] byte value);

		[NativeExtern(NativeTarget.C, "vcvtq_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToInt32RoundToZero(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvtnq_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToInt32RoundToEven(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvtaq_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToInt32RoundAwayFromZero(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvtmq_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToInt32RoundToNegativeInfinity(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvtpq_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToInt32RoundToPositiveInfinity(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvtq_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ConvertToUInt32RoundToZero(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvtq_f32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToSingle(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vcvtq_f32_u32", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToSingle(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vrndmq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Floor(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vrndpq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> Ceiling(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vrndnq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundToNearest(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vrndq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundToZero(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vrndaq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundAwayFromZero(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vrndmq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundToNegativeInfinity(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vrndpq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundToPositiveInfinity(Vector128<float> value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.AdvSimd, Is64Bit = true)]
		public new abstract partial class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "vaddq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Add(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vsubq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Subtract(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vmulq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Multiply(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vdivq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> Divide(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vdivq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Divide(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vabsq_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> Abs(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "vabsq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Abs(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vnegq_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> Negate(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "vnegq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Negate(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vminq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Min(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vmaxq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Max(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vminnmq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MinNumber(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vmaxnmq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MaxNumber(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vceqq_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareEqual(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vceqq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareEqual(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vceqq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> CompareEqual(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcgtq_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareGreaterThan(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vcgtq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareGreaterThan(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vcgtq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> CompareGreaterThan(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcgeq_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareGreaterThanOrEqual(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vcgeq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareGreaterThanOrEqual(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vcgeq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> CompareGreaterThanOrEqual(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcltq_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareLessThan(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vcltq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareLessThan(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vcltq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> CompareLessThan(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcleq_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareLessThanOrEqual(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vcleq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareLessThanOrEqual(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vcleq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> CompareLessThanOrEqual(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vabdq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> AbsoluteDifference(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vfmaq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> FusedMultiplyAdd(Vector128<double> addend, Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vfmsq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> FusedMultiplySubtract(Vector128<double> minuend, Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vsqrtq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> Sqrt(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "vsqrtq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Sqrt(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vrecpeq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> ReciprocalEstimate(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vrsqrteq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> ReciprocalSquareRootEstimate(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vrecpsq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> ReciprocalStep(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vrsqrtsq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> ReciprocalSquareRootStep(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vdupq_n_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> DuplicateToVector128(long value);

			[NativeExtern(NativeTarget.C, "vdupq_n_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> DuplicateToVector128(ulong value);

			[NativeExtern(NativeTarget.C, "vdupq_n_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> DuplicateToVector128(double value);

			[NativeExtern(NativeTarget.C, "vcvtq_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertToInt64RoundToZero(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtnq_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertToInt64RoundToEven(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtq_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertToUInt64RoundToZero(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtq_f64_s64", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertToDouble(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "vcvtq_f64_u64", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertToDouble(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "vrndmq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Floor(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vrndpq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> Ceiling(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vrndnq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> RoundToNearest(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vrndq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> RoundToZero(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vrndaq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> RoundAwayFromZero(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vrndmq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> RoundToNegativeInfinity(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vrndpq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> RoundToPositiveInfinity(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vpaddq_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> AddPairwise(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vpaddq_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> AddPairwise(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vpaddq_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> AddPairwise(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vpaddq_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> AddPairwise(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vpaddq_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> AddPairwise(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vpaddq_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> AddPairwise(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vpaddq_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> AddPairwise(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vpaddq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> AddPairwise(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "vpaddq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> AddPairwise(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vpaddq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> AddPairwise(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vpmaxq_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> MaxPairwise(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vpmaxq_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> MaxPairwise(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vpmaxq_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> MaxPairwise(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vpmaxq_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> MaxPairwise(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vpmaxq_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> MaxPairwise(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vpmaxq_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> MaxPairwise(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vpmaxq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> MaxPairwise(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vpmaxq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MaxPairwise(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vpminq_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> MinPairwise(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vpminq_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> MinPairwise(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vpminq_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> MinPairwise(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vpminq_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> MinPairwise(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vpminq_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> MinPairwise(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vpminq_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> MinPairwise(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vpminq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> MinPairwise(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vpminq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MinPairwise(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vzip1q_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ZipLow(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vzip1q_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ZipLow(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vzip1q_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ZipLow(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vzip1q_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ZipLow(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vzip1q_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> ZipLow(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vzip1q_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ZipLow(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vzip1q_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ZipLow(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vzip1q_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ZipLow(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "vzip1q_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> ZipLow(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vzip1q_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> ZipLow(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vzip2q_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ZipHigh(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vzip2q_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ZipHigh(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vzip2q_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ZipHigh(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vzip2q_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ZipHigh(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vzip2q_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> ZipHigh(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vzip2q_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ZipHigh(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vzip2q_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ZipHigh(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vzip2q_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ZipHigh(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "vzip2q_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> ZipHigh(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vzip2q_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> ZipHigh(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> UnzipEven(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> UnzipEven(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> UnzipEven(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> UnzipEven(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> UnzipEven(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> UnzipEven(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> UnzipEven(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> UnzipEven(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> UnzipEven(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vuzp1q_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> UnzipEven(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> UnzipOdd(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> UnzipOdd(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> UnzipOdd(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> UnzipOdd(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> UnzipOdd(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> UnzipOdd(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> UnzipOdd(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> UnzipOdd(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> UnzipOdd(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vuzp2q_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> UnzipOdd(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> TransposeEven(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> TransposeEven(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> TransposeEven(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> TransposeEven(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> TransposeEven(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> TransposeEven(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> TransposeEven(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> TransposeEven(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> TransposeEven(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vtrn1q_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> TransposeEven(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> TransposeOdd(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> TransposeOdd(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> TransposeOdd(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> TransposeOdd(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> TransposeOdd(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> TransposeOdd(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> TransposeOdd(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> TransposeOdd(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> TransposeOdd(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vtrn2q_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> TransposeOdd(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vrbitq_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ReverseElementBits(Vector128<sbyte> value);

			[NativeExtern(NativeTarget.C, "vrbitq_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ReverseElementBits(Vector128<byte> value);

			[NativeExtern(NativeTarget.C, "vqtbl1q_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> VectorTableLookup(Vector128<byte> table, Vector128<byte> byteIndexes);

			[NativeExtern(NativeTarget.C, "il2x_vqtbl1q_s8__s8_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> VectorTableLookup(Vector128<sbyte> table, Vector128<sbyte> byteIndexes);
		}
	}
}
