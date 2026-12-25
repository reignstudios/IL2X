using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;
using IL2X;
using IL2X.Runtime;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// Operations on <see cref="Vector128{T}"/>, a vector of 128 bits: 16 bytes, 4 floats, 2 doubles and so on.
	///
	/// How vector code is compiled (the model of .NET Native AOT):
	///  - <c>IsHardwareAccelerated</c>, the <c>IsSupported</c> of the hardware intrinsics classes, <c>Count</c> and
	///    'typeof(T) == typeof(float)' are constants of the SIMD level a program is compiled for
	///    (--simd-level on the command line). The compiler evaluates them while it lowers IL, and the side of a
	///    branch that is not taken is never compiled. Nothing is tested when the program runs.
	///  - What is left of a method is the one path for its element type and level: a hardware intrinsic
	///    where the level has one, and plain element by element code otherwise (always with --simd-level none).
	///  - Every operation has a path for SSE (x86) and one for NEON (ARM). The methods of
	///    <see cref="AdvSimd.Arm64"/> are for ARM64 only: on 32 bit ARM the operations that need them (everything
	///    with double, comparisons of 64 bit integers, division, square roots and rounding) are plain code.
	///  - In the code of Vector128, Vector256 and Vector512 the <c>IsSupported</c> of an intrinsics class is only
	///    true for the instructions the build runs that vector type on, which can be fewer than the program is
	///    built for. Everywhere else it says what the program is built for.
	///  - The results are the same in every level; where .NET leaves a result to the CPU, the documentation
	///    of the member says what it is here.
	/// </summary>
	public static unsafe partial class Vector128
	{
		/// <summary>
		/// Operations on 128 bit vectors use vector instructions in the SIMD level of the build: SSE2 on x86 and
		/// NEON on ARM.
		/// </summary>
		public static extern bool IsHardwareAccelerated { [RuntimeIntrinsic(RuntimeIntrinsics.Vector128IsHardwareAccelerated)] get; }

		// ---- reinterpretation ----

		/// <summary>The same bits as a vector of another element type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<TTo> As<TFrom, TTo>(this Vector128<TFrom> vector) => *(Vector128<TTo>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<sbyte> AsSByte<T>(this Vector128<T> vector) => *(Vector128<sbyte>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<byte> AsByte<T>(this Vector128<T> vector) => *(Vector128<byte>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<short> AsInt16<T>(this Vector128<T> vector) => *(Vector128<short>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ushort> AsUInt16<T>(this Vector128<T> vector) => *(Vector128<ushort>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> AsInt32<T>(this Vector128<T> vector) => *(Vector128<int>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> AsUInt32<T>(this Vector128<T> vector) => *(Vector128<uint>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<long> AsInt64<T>(this Vector128<T> vector) => *(Vector128<long>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ulong> AsUInt64<T>(this Vector128<T> vector) => *(Vector128<ulong>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> AsSingle<T>(this Vector128<T> vector) => *(Vector128<float>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> AsDouble<T>(this Vector128<T> vector) => *(Vector128<double>*)&vector;

		// ---- creation ----

		/// <summary>A vector with all elements set to the same value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Create<T>(T value)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return Sse2.SetAllVector128((sbyte)(object)value!).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return Sse2.SetAllVector128((sbyte)(byte)(object)value!).As<sbyte, T>();
				if (typeof(T) == typeof(short)) return Sse2.SetAllVector128((short)(object)value!).As<short, T>();
				if (typeof(T) == typeof(ushort)) return Sse2.SetAllVector128((short)(ushort)(object)value!).As<short, T>();
				if (typeof(T) == typeof(int)) return Sse2.SetAllVector128((int)(object)value!).As<int, T>();
				if (typeof(T) == typeof(uint)) return Sse2.SetAllVector128((int)(uint)(object)value!).As<int, T>();
				if (typeof(T) == typeof(long)) return Sse2.SetAllVector128((long)(object)value!).As<long, T>();
				if (typeof(T) == typeof(ulong)) return Sse2.SetAllVector128((long)(ulong)(object)value!).As<long, T>();
				if (typeof(T) == typeof(float)) return Sse.SetAllVector128((float)(object)value!).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.SetAllVector128((double)(object)value!).As<double, T>();
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return AdvSimd.DuplicateToVector128((sbyte)(object)value!).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.DuplicateToVector128((byte)(object)value!).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.DuplicateToVector128((short)(object)value!).As<short, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.DuplicateToVector128((ushort)(object)value!).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.DuplicateToVector128((int)(object)value!).As<int, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.DuplicateToVector128((uint)(object)value!).As<uint, T>();
				if (typeof(T) == typeof(float)) return AdvSimd.DuplicateToVector128((float)(object)value!).As<float, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(long)) return AdvSimd.Arm64.DuplicateToVector128((long)(object)value!).As<long, T>();
					if (typeof(T) == typeof(ulong)) return AdvSimd.Arm64.DuplicateToVector128((ulong)(object)value!).As<ulong, T>();
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.DuplicateToVector128((double)(object)value!).As<double, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector.Duplicate((sbyte)(object)value!).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector.Duplicate((byte)(object)value!).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector.Duplicate((short)(object)value!).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector.Duplicate((ushort)(object)value!).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector.Duplicate((int)(object)value!).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector.Duplicate((uint)(object)value!).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector.Duplicate((long)(object)value!).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector.Duplicate((ulong)(object)value!).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector.Duplicate((float)(object)value!).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Duplicate((double)(object)value!).As<double, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = value;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<sbyte> Create(sbyte value) => Create<sbyte>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<byte> Create(byte value) => Create<byte>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<short> Create(short value) => Create<short>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ushort> Create(ushort value) => Create<ushort>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> Create(int value) => Create<int>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> Create(uint value) => Create<uint>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<long> Create(long value) => Create<long>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ulong> Create(ulong value) => Create<ulong>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> Create(float value) => Create<float>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> Create(double value) => Create<double>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<sbyte> Create(sbyte e0, sbyte e1, sbyte e2, sbyte e3, sbyte e4, sbyte e5, sbyte e6, sbyte e7, sbyte e8, sbyte e9, sbyte e10, sbyte e11, sbyte e12, sbyte e13, sbyte e14, sbyte e15)
		{
			if (Sse2.IsSupported) return Sse2.SetVector128(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15);
			Vector128<sbyte> result = default;
			sbyte* elements = (sbyte*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			elements[4] = e4; elements[5] = e5; elements[6] = e6; elements[7] = e7;
			elements[8] = e8; elements[9] = e9; elements[10] = e10; elements[11] = e11;
			elements[12] = e12; elements[13] = e13; elements[14] = e14; elements[15] = e15;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<byte> Create(byte e0, byte e1, byte e2, byte e3, byte e4, byte e5, byte e6, byte e7, byte e8, byte e9, byte e10, byte e11, byte e12, byte e13, byte e14, byte e15)
		{
			if (Sse2.IsSupported) return Sse2.SetVector128((sbyte)e0, (sbyte)e1, (sbyte)e2, (sbyte)e3, (sbyte)e4, (sbyte)e5, (sbyte)e6, (sbyte)e7, (sbyte)e8, (sbyte)e9, (sbyte)e10, (sbyte)e11, (sbyte)e12, (sbyte)e13, (sbyte)e14, (sbyte)e15).AsByte();
			Vector128<byte> result = default;
			byte* elements = (byte*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			elements[4] = e4; elements[5] = e5; elements[6] = e6; elements[7] = e7;
			elements[8] = e8; elements[9] = e9; elements[10] = e10; elements[11] = e11;
			elements[12] = e12; elements[13] = e13; elements[14] = e14; elements[15] = e15;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<short> Create(short e0, short e1, short e2, short e3, short e4, short e5, short e6, short e7)
		{
			if (Sse2.IsSupported) return Sse2.SetVector128(e0, e1, e2, e3, e4, e5, e6, e7);
			Vector128<short> result = default;
			short* elements = (short*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			elements[4] = e4; elements[5] = e5; elements[6] = e6; elements[7] = e7;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ushort> Create(ushort e0, ushort e1, ushort e2, ushort e3, ushort e4, ushort e5, ushort e6, ushort e7)
		{
			if (Sse2.IsSupported) return Sse2.SetVector128((short)e0, (short)e1, (short)e2, (short)e3, (short)e4, (short)e5, (short)e6, (short)e7).AsUInt16();
			Vector128<ushort> result = default;
			ushort* elements = (ushort*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			elements[4] = e4; elements[5] = e5; elements[6] = e6; elements[7] = e7;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> Create(int e0, int e1, int e2, int e3)
		{
			if (Sse2.IsSupported) return Sse2.SetVector128(e0, e1, e2, e3);
			Vector128<int> result = default;
			int* elements = (int*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> Create(uint e0, uint e1, uint e2, uint e3)
		{
			if (Sse2.IsSupported) return Sse2.SetVector128((int)e0, (int)e1, (int)e2, (int)e3).AsUInt32();
			Vector128<uint> result = default;
			uint* elements = (uint*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<long> Create(long e0, long e1)
		{
			if (Sse2.IsSupported) return Sse2.SetVector128Reversed(e1, e0);
			Vector128<long> result = default;
			long* elements = (long*)&result;
			elements[0] = e0; elements[1] = e1;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ulong> Create(ulong e0, ulong e1)
		{
			if (Sse2.IsSupported) return Sse2.SetVector128Reversed((long)e1, (long)e0).AsUInt64();
			Vector128<ulong> result = default;
			ulong* elements = (ulong*)&result;
			elements[0] = e0; elements[1] = e1;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> Create(float e0, float e1, float e2, float e3)
		{
			if (Sse2.IsSupported) return Sse.SetVector128(e0, e1, e2, e3);
			Vector128<float> result = default;
			float* elements = (float*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> Create(double e0, double e1)
		{
			if (Sse2.IsSupported) return Sse2.SetVector128(e0, e1);
			Vector128<double> result = default;
			double* elements = (double*)&result;
			elements[0] = e0; elements[1] = e1;
			return result;
		}

		/// <summary>A vector made of two halves.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Create<T>(Vector64<T> lower, Vector64<T> upper) => new Vector128<T>(lower._value, upper._value);

		/// <summary>A vector whose two halves are the same.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Create<T>(Vector64<T> value) => new Vector128<T>(value._value, value._value);

		/// <summary>A vector with the first element set to a value and all others zero.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> CreateScalar<T>(T value)
		{
			Vector128<T> result = default;
			*(T*)&result = value;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> CreateScalarUnsafe<T>(T value) => CreateScalar(value);

		/// <summary>A vector whose elements are start, start + step, start + 2 * step and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> CreateSequence<T>(T start, T step)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Add(start, Scalar<T>.Multiply(Scalar<T>.FromInt32(i), step));
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Create<T>(T[] values) => Create(values, 0);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Create<T>(T[] values, int index)
		{
			if (values == null) throw new NullReferenceException();
			if ((uint)index > (uint)values.Length || values.Length - index < Vector128<T>.Count) throw new ArgumentOutOfRangeException("index");
			return LoadUnsafe(ref values[index]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Create<T>(ReadOnlySpan<T> values)
		{
			if (values.Length < Vector128<T>.Count) throw new ArgumentOutOfRangeException("values");
			return LoadUnsafe(in values[0]);
		}

		// ---- elements ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T GetElement<T>(this Vector128<T> vector, int index)
		{
			if ((uint)index >= (uint)Vector128<T>.Count) throw new ArgumentOutOfRangeException("index");
			return ((T*)&vector)[index];
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> WithElement<T>(this Vector128<T> vector, int index, T value)
		{
			if ((uint)index >= (uint)Vector128<T>.Count) throw new ArgumentOutOfRangeException("index");
			Vector128<T> result = vector;
			((T*)&result)[index] = value;
			return result;
		}

		/// <summary>The first element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T ToScalar<T>(this Vector128<T> vector) => *(T*)&vector;

		/// <summary>The lower 64 bits.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> GetLower<T>(this Vector128<T> vector) => new Vector64<T>(vector._lower);

		/// <summary>The upper 64 bits.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> GetUpper<T>(this Vector128<T> vector) => new Vector64<T>(vector._upper);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> WithLower<T>(this Vector128<T> vector, Vector64<T> value) => new Vector128<T>(value._value, vector._upper);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> WithUpper<T>(this Vector128<T> vector, Vector64<T> value) => new Vector128<T>(vector._lower, value._value);

		/// <summary>A 256 bit vector with this vector as its lower half and zero as its upper half.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ToVector256<T>(this Vector128<T> vector) => Vector256.Create(vector, default);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ToVector256Unsafe<T>(this Vector128<T> vector) => Vector256.Create(vector, default);

		// ---- memory ----
		// Load, LoadUnsafe, Store and StoreUnsafe work for any address, so they copy the bytes: a read or write
		// through a pointer to the vector would let the C compiler rely on an aligned address, and on asm.js such
		// a read gives the bytes at the address rounded down.

		/// <summary>Reads a vector from memory, which does not have to be aligned.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Load<T>(T* source)
		{
			// RISC-V reads a number at an address that is no multiple of its size byte by byte, and a vector of bytes in one instruction
			if (RiscVVector.IsSupported) return RiscVVector.Load((byte*)source).As<byte, T>();
			return Unsafe.ReadUnaligned<Vector128<T>>(source);
		}

		/// <summary>Deviation from .NET: the alignment of the address is not checked; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> LoadAligned<T>(T* source) => *(Vector128<T>*)source;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> LoadUnsafe<T>(ref readonly T source)
		{
			if (RiscVVector.IsSupported)
			{
				fixed (T* address = &source) return RiscVVector.Load((byte*)address).As<byte, T>();
			}
			fixed (T* pointer = &source) return Unsafe.ReadUnaligned<Vector128<T>>(pointer);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> LoadUnsafe<T>(ref readonly T source, nuint elementOffset)
		{
			if (RiscVVector.IsSupported)
			{
				fixed (T* address = &source) return RiscVVector.Load((byte*)(address + elementOffset)).As<byte, T>();
			}
			fixed (T* pointer = &source) return Unsafe.ReadUnaligned<Vector128<T>>(pointer + elementOffset);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Store<T>(this Vector128<T> source, T* destination)
		{
			if (RiscVVector.IsSupported)
			{
				RiscVVector.Store((byte*)destination, source.AsByte());
				return;
			}
			Unsafe.WriteUnaligned(destination, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreAligned<T>(this Vector128<T> source, T* destination)
		{
			*(Vector128<T>*)destination = source;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreUnsafe<T>(this Vector128<T> source, ref T destination)
		{
			if (RiscVVector.IsSupported)
			{
				fixed (T* address = &destination) RiscVVector.Store((byte*)address, source.AsByte());
				return;
			}
			fixed (T* pointer = &destination) Unsafe.WriteUnaligned(pointer, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreUnsafe<T>(this Vector128<T> source, ref T destination, nuint elementOffset)
		{
			if (RiscVVector.IsSupported)
			{
				fixed (T* address = &destination) RiscVVector.Store((byte*)(address + elementOffset), source.AsByte());
				return;
			}
			fixed (T* pointer = &destination) Unsafe.WriteUnaligned(pointer + elementOffset, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyTo<T>(this Vector128<T> vector, T[] destination)
		{
			CopyTo(vector, destination, 0);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyTo<T>(this Vector128<T> vector, T[] destination, int startIndex)
		{
			if (destination == null) throw new NullReferenceException();
			if ((uint)startIndex >= (uint)destination.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (destination.Length - startIndex < Vector128<T>.Count) throw new ArgumentException("Destination is too short.");
			vector.StoreUnsafe(ref destination[startIndex]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyTo<T>(this Vector128<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector128<T>.Count) throw new ArgumentException("Destination is too short.");
			vector.StoreUnsafe(ref destination[0]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool TryCopyTo<T>(this Vector128<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector128<T>.Count) return false;
			vector.StoreUnsafe(ref destination[0]);
			return true;
		}

		// ---- arithmetic ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Add<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.Add(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.Add(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return Sse2.Add(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Sse2.Add(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return Sse2.Add(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return Sse2.Add(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.Add(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.Add(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.Add(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return AdvSimd.Add(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return AdvSimd.Add(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.Add(left.AsDouble(), right.AsDouble()).As<double, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector.Add(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Add(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector.Add(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector.Add(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return RiscVVector.Add(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return RiscVVector.Add(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Add(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Subtract<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.Subtract(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.Subtract(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return Sse2.Subtract(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Sse2.Subtract(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return Sse2.Subtract(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return Sse2.Subtract(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.Subtract(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.Subtract(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.Subtract(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return AdvSimd.Subtract(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return AdvSimd.Subtract(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.Subtract(left.AsDouble(), right.AsDouble()).As<double, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector.Subtract(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Subtract(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector.Subtract(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector.Subtract(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return RiscVVector.Subtract(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return RiscVVector.Subtract(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Subtract(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Multiply<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.Multiply(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.Multiply(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Sse2.MultiplyLow(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (Sse41.IsSupported)
				{
					if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return Sse41.MultiplyLow(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				}
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.Multiply(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.Multiply(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.Multiply(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return AdvSimd.Multiply(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.Multiply(left.AsDouble(), right.AsDouble()).As<double, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector.Multiply(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Multiply(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector.Multiply(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector.Multiply(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return RiscVVector.Multiply(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return RiscVVector.Multiply(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Multiply(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Multiply<T>(Vector128<T> left, T right) => Multiply(left, Create(right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Multiply<T>(T left, Vector128<T> right) => Multiply(Create(left), right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Divide<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.Divide(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.Divide(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (AdvSimd.Arm64.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.Arm64.Divide(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return AdvSimd.Arm64.Divide(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector.Divide(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Divide(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Divide(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Divide<T>(Vector128<T> left, T right) => Divide(left, Create(right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Negate<T>(Vector128<T> value)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.Xor(value.AsSingle(), Vector128.Create(-0.0f)).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.Xor(value.AsDouble(), Vector128.Create(-0.0)).As<double, T>();
				return Subtract(default, value);
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.Negate(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.Negate(value.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.Negate(value.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return AdvSimd.Negate(value.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return Subtract(default, value);
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.Negate(value.AsDouble()).As<double, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector.Negate(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Negate(value.AsDouble()).As<double, T>();
				return Subtract(default, value);
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Negate(((T*)&value)[i]);
			return result;
		}

		/// <summary>The absolute values; like in .NET, the smallest value of a signed integer type stays what it is.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Abs<T>(Vector128<T> value)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.And(value.AsSingle(), Vector128.Create(0x7FFFFFFF).AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.And(value.AsDouble(), Vector128.Create(0x7FFFFFFFFFFFFFFF).AsDouble()).As<double, T>();
				if (Ssse3.IsSupported)
				{
					if (typeof(T) == typeof(sbyte)) return Ssse3.Abs(value.AsSByte()).As<byte, T>();
					if (typeof(T) == typeof(short)) return Ssse3.Abs(value.AsInt16()).As<ushort, T>();
					if (typeof(T) == typeof(int)) return Ssse3.Abs(value.AsInt32()).As<uint, T>();
				}
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.Abs(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte)) return AdvSimd.Abs(value.AsSByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.Abs(value.AsInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.Abs(value.AsInt32()).As<uint, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.Abs(value.AsDouble()).As<double, T>();
					if (typeof(T) == typeof(long)) return AdvSimd.Arm64.Abs(value.AsInt64()).As<ulong, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector.Abs(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Abs(value.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte)) return RiscVVector.Abs(value.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector.Abs(value.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(int)) return RiscVVector.Abs(value.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(long)) return RiscVVector.Abs(value.AsInt64()).As<long, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Abs(((T*)&value)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Sqrt<T>(Vector128<T> value)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.Sqrt(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.Sqrt(value.AsDouble()).As<double, T>();
			}
			if (AdvSimd.Arm64.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.Arm64.Sqrt(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return AdvSimd.Arm64.Sqrt(value.AsDouble()).As<double, T>();
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector.Sqrt(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Sqrt(value.AsDouble()).As<double, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Sqrt(((T*)&value)[i]);
			return result;
		}

		/// <summary>The sum of all elements. The elements are added in pairs, (e0 + e1) + (e2 + e3), with the halves of wider vectors added last: the order in which .NET adds them on the CPUs it has vector instructions for. It is the same in every SIMD level, so the rounding of floating point sums does not depend on the level.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Sum<T>(Vector128<T> vector)
		{
			T* elements = (T*)&vector;
			T result = Scalar<T>.Add(elements[0], elements[1]);
			for (int i = 2; i < Vector128<T>.Count; i += 2) result = Scalar<T>.Add(result, Scalar<T>.Add(elements[i], elements[i + 1]));
			return result;
		}

		/// <summary>The sum of the products of the elements, added in the order of <see cref="Sum{T}(Vector128{T})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Dot<T>(Vector128<T> left, Vector128<T> right) => Sum(Multiply(left, right));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements. For floating point numbers this is the IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Min<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(short)) return Sse2.Min(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(byte)) return Sse2.Min(left.AsByte(), right.AsByte()).As<byte, T>();
				if (Sse41.IsSupported)
				{
					if (typeof(T) == typeof(sbyte)) return Sse41.Min(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
					if (typeof(T) == typeof(ushort)) return Sse41.Min(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
					if (typeof(T) == typeof(int)) return Sse41.Min(left.AsInt32(), right.AsInt32()).As<int, T>();
					if (typeof(T) == typeof(uint)) return Sse41.Min(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				}
				if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(left, right), IsNaN(left)), BitwiseAnd(Equals(left, right), IsNegative(left))), left, right);
				return ConditionalSelect(LessThan(left, right), left, right);
			}
			if (AdvSimd.IsSupported)
			{
				// the minimum instruction of ARM is the IEEE 754 minimum
				if (typeof(T) == typeof(sbyte)) return AdvSimd.Min(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.Min(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.Min(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.Min(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.Min(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.Min(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(float)) return AdvSimd.Min(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.Min(left.AsDouble(), right.AsDouble()).As<double, T>();
					if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return ConditionalSelect(LessThan(left, right), left, right);
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector.Min(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector.Min(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector.Min(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector.Min(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector.Min(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector.Min(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector.Min(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector.Min(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector.Min(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Min(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Min(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		/// <summary>The larger elements. For floating point numbers this is the IEEE 754 maximum, like Math.Max: NaN wins and +0 is larger than -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Max<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(short)) return Sse2.Max(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(byte)) return Sse2.Max(left.AsByte(), right.AsByte()).As<byte, T>();
				if (Sse41.IsSupported)
				{
					if (typeof(T) == typeof(sbyte)) return Sse41.Max(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
					if (typeof(T) == typeof(ushort)) return Sse41.Max(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
					if (typeof(T) == typeof(int)) return Sse41.Max(left.AsInt32(), right.AsInt32()).As<int, T>();
					if (typeof(T) == typeof(uint)) return Sse41.Max(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				}
				if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(right, left), IsNaN(left)), BitwiseAnd(Equals(left, right), IsNegative(right))), left, right);
				return ConditionalSelect(GreaterThan(left, right), left, right);
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return AdvSimd.Max(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.Max(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.Max(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.Max(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.Max(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.Max(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(float)) return AdvSimd.Max(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.Max(left.AsDouble(), right.AsDouble()).As<double, T>();
					if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return ConditionalSelect(GreaterThan(left, right), left, right);
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector.Max(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector.Max(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector.Max(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector.Max(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector.Max(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector.Max(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector.Max(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector.Max(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector.Max(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.Max(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Max(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		/// <summary>'left &lt; right ? left : right' for every element, which is what the minimum instruction of x86 computes. Deviation from .NET, where the result for NaN and zeros of different sign depends on the CPU: it is the same on every target here.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> MinNative<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.Min(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.Min(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(LessThan(left, right), left, right);
			return Min(left, right);
		}

		/// <summary>'left &gt; right ? left : right' for every element; see <see cref="MinNative{T}(Vector128{T}, Vector128{T})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> MaxNative<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.Max(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.Max(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(GreaterThan(left, right), left, right);
			return Max(left, right);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Clamp<T>(Vector128<T> value, Vector128<T> min, Vector128<T> max) => Min(Max(value, min), max);

		// ---- bits ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> BitwiseAnd<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported) return Sse2.And(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (AdvSimd.IsSupported) return AdvSimd.And(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (RiscVVector.IsSupported) return RiscVVector.And(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			return new Vector128<T>(left._lower & right._lower, left._upper & right._upper);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> BitwiseOr<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported) return Sse2.Or(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (AdvSimd.IsSupported) return AdvSimd.Or(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (RiscVVector.IsSupported) return RiscVVector.Or(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			return new Vector128<T>(left._lower | right._lower, left._upper | right._upper);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Xor<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported) return Sse2.Xor(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (AdvSimd.IsSupported) return AdvSimd.Xor(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (RiscVVector.IsSupported) return RiscVVector.Xor(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			return new Vector128<T>(left._lower ^ right._lower, left._upper ^ right._upper);
		}

		/// <summary>left &amp; ~right</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> AndNot<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported) return Sse2.AndNot(right.AsUInt64(), left.AsUInt64()).As<ulong, T>();
			if (AdvSimd.IsSupported) return AdvSimd.BitwiseClear(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (RiscVVector.IsSupported) return RiscVVector.AndNot(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			return new Vector128<T>(left._lower & ~right._lower, left._upper & ~right._upper);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> OnesComplement<T>(Vector128<T> vector)
		{
			if (Sse2.IsSupported) return Sse2.Xor(vector.AsUInt64(), Vector128.Create(ulong.MaxValue)).As<ulong, T>();
			if (AdvSimd.IsSupported) return AdvSimd.Not(vector.AsUInt64()).As<ulong, T>();
			if (RiscVVector.IsSupported) return RiscVVector.Not(vector.AsUInt64()).As<ulong, T>();
			return new Vector128<T>(~vector._lower, ~vector._upper);
		}

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ConditionalSelect<T>(Vector128<T> condition, Vector128<T> left, Vector128<T> right)
		{
			if (AdvSimd.IsSupported) return AdvSimd.BitwiseSelect(condition.AsUInt64(), left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (RiscVVector.IsSupported) return RiscVVector.Select(condition.AsUInt64(), left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			return BitwiseOr(BitwiseAnd(left, condition), AndNot(right, condition));
		}

		/// <summary>Shifts the bits of every element; like in .NET, only as many bits of the count are used as it takes to shift an element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ShiftLeft<T>(Vector128<T> value, int shiftCount)
		{
			shiftCount &= sizeof(T) * 8 - 1;
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Sse2.ShiftLeftLogical(value.AsUInt16(), (byte)shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return Sse2.ShiftLeftLogical(value.AsUInt32(), (byte)shiftCount).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return Sse2.ShiftLeftLogical(value.AsUInt64(), (byte)shiftCount).As<ulong, T>();
			}
			if (AdvSimd.IsSupported)
			{
				// ARM shifts each element by the count in the same element of a second vector, to the right when it is negative
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.ShiftLogical(value.AsByte(), Vector128.Create((sbyte)shiftCount)).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.ShiftLogical(value.AsUInt16(), Vector128.Create((short)shiftCount)).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return AdvSimd.ShiftLogical(value.AsUInt32(), Vector128.Create(shiftCount)).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return AdvSimd.ShiftLogical(value.AsUInt64(), Vector128.Create((long)shiftCount)).As<ulong, T>();
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector.ShiftLeft(value.AsByte(), shiftCount).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector.ShiftLeft(value.AsUInt16(), shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return RiscVVector.ShiftLeft(value.AsUInt32(), shiftCount).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return RiscVVector.ShiftLeft(value.AsUInt64(), shiftCount).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.ShiftLeft(((T*)&value)[i], shiftCount);
			return result;
		}

		/// <summary>Shifts like the &gt;&gt; operator of the element type does: signed elements keep their sign.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ShiftRightArithmetic<T>(Vector128<T> value, int shiftCount)
		{
			shiftCount &= sizeof(T) * 8 - 1;
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(short)) return Sse2.ShiftRightArithmetic(value.AsInt16(), (byte)shiftCount).As<short, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(float)) return Sse2.ShiftRightArithmetic(value.AsInt32(), (byte)shiftCount).As<int, T>();
				if (typeof(T) == typeof(ushort)) return Sse2.ShiftRightLogical(value.AsUInt16(), (byte)shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(uint)) return Sse2.ShiftRightLogical(value.AsUInt32(), (byte)shiftCount).As<uint, T>();
				if (typeof(T) == typeof(ulong)) return Sse2.ShiftRightLogical(value.AsUInt64(), (byte)shiftCount).As<ulong, T>();
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return AdvSimd.ShiftArithmetic(value.AsSByte(), Vector128.Create((sbyte)(-shiftCount))).As<sbyte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.ShiftArithmetic(value.AsInt16(), Vector128.Create((short)(-shiftCount))).As<short, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(float)) return AdvSimd.ShiftArithmetic(value.AsInt32(), Vector128.Create(-shiftCount)).As<int, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(double)) return AdvSimd.ShiftArithmetic(value.AsInt64(), Vector128.Create((long)(-shiftCount))).As<long, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.ShiftLogical(value.AsByte(), Vector128.Create((sbyte)(-shiftCount))).As<byte, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.ShiftLogical(value.AsUInt16(), Vector128.Create((short)(-shiftCount))).As<ushort, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.ShiftLogical(value.AsUInt32(), Vector128.Create(-shiftCount)).As<uint, T>();
				if (typeof(T) == typeof(ulong)) return AdvSimd.ShiftLogical(value.AsUInt64(), Vector128.Create((long)(-shiftCount))).As<ulong, T>();
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector.ShiftRightArithmetic(value.AsSByte(), shiftCount).As<sbyte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector.ShiftRightArithmetic(value.AsInt16(), shiftCount).As<short, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(float)) return RiscVVector.ShiftRightArithmetic(value.AsInt32(), shiftCount).As<int, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(double)) return RiscVVector.ShiftRightArithmetic(value.AsInt64(), shiftCount).As<long, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector.ShiftRightLogical(value.AsByte(), shiftCount).As<byte, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector.ShiftRightLogical(value.AsUInt16(), shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector.ShiftRightLogical(value.AsUInt32(), shiftCount).As<uint, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector.ShiftRightLogical(value.AsUInt64(), shiftCount).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.ShiftRightArithmetic(((T*)&value)[i], shiftCount);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ShiftRightLogical<T>(Vector128<T> value, int shiftCount)
		{
			shiftCount &= sizeof(T) * 8 - 1;
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Sse2.ShiftRightLogical(value.AsUInt16(), (byte)shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return Sse2.ShiftRightLogical(value.AsUInt32(), (byte)shiftCount).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return Sse2.ShiftRightLogical(value.AsUInt64(), (byte)shiftCount).As<ulong, T>();
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.ShiftLogical(value.AsByte(), Vector128.Create((sbyte)(-shiftCount))).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.ShiftLogical(value.AsUInt16(), Vector128.Create((short)(-shiftCount))).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return AdvSimd.ShiftLogical(value.AsUInt32(), Vector128.Create(-shiftCount)).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return AdvSimd.ShiftLogical(value.AsUInt64(), Vector128.Create((long)(-shiftCount))).As<ulong, T>();
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector.ShiftRightLogical(value.AsByte(), shiftCount).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector.ShiftRightLogical(value.AsUInt16(), shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return RiscVVector.ShiftRightLogical(value.AsUInt32(), shiftCount).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return RiscVVector.ShiftRightLogical(value.AsUInt64(), shiftCount).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.ShiftRightLogical(((T*)&value)[i], shiftCount);
			return result;
		}

		/// <summary>One bit per element, set when the most significant bit of the element is set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint ExtractMostSignificantBits<T>(this Vector128<T> vector)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float) || typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return (uint)Sse.MoveMask(vector.AsSingle());
				if (typeof(T) == typeof(double) || typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return (uint)Sse2.MoveMask(vector.AsDouble());
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return (uint)Sse2.MoveMask(vector.AsByte());
				// 16 bit elements: narrowed with signed saturation they keep their sign
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return (uint)Sse2.MoveMask(Sse2.PackSignedSaturate(vector.AsInt16(), default));
			}
			if (AdvSimd.Arm64.IsSupported)
			{
				// ARM has no instruction that collects the sign bits: every element is turned into the bit that stands for it
				// in the result (or 0), and the elements are added in pairs until one element holds the bits of a half
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte))
				{
					Vector128<byte> bits = AdvSimd.And(AdvSimd.ShiftRightArithmetic(vector.AsSByte(), 7).AsByte(), Vector128.Create((byte)1, 2, 4, 8, 16, 32, 64, 128, 1, 2, 4, 8, 16, 32, 64, 128));
					bits = AdvSimd.Arm64.AddPairwise(bits, bits);
					bits = AdvSimd.Arm64.AddPairwise(bits, bits);
					bits = AdvSimd.Arm64.AddPairwise(bits, bits);
					return AdvSimd.Extract(bits.AsUInt16(), 0);
				}
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort))
				{
					Vector128<ushort> bits = AdvSimd.And(AdvSimd.ShiftRightArithmetic(vector.AsInt16(), 15).AsUInt16(), Vector128.Create((ushort)1, 2, 4, 8, 16, 32, 64, 128));
					bits = AdvSimd.Arm64.AddPairwise(bits, bits);
					bits = AdvSimd.Arm64.AddPairwise(bits, bits);
					bits = AdvSimd.Arm64.AddPairwise(bits, bits);
					return AdvSimd.Extract(bits, 0);
				}
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float))
				{
					Vector128<uint> bits = AdvSimd.And(AdvSimd.ShiftRightArithmetic(vector.AsInt32(), 31).AsUInt32(), Vector128.Create(1u, 2u, 4u, 8u));
					bits = AdvSimd.Arm64.AddPairwise(bits, bits);
					bits = AdvSimd.Arm64.AddPairwise(bits, bits);
					return AdvSimd.Extract(bits, 0);
				}
				return (uint)(vector._lower >> 63) | (uint)(vector._upper >> 63) << 1;
			}
			if (RiscVVector.IsSupported)
			{
				// RISC-V has no instruction that collects the sign bits of a vector in a number: in each half the sign bits are
				// kept and one multiplication moves every one of them to its place at the top of the half
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return (uint)(((vector._lower & 0x8080808080808080UL) * 0x0002040810204081UL) >> 56) | (uint)(((vector._upper & 0x8080808080808080UL) * 0x0002040810204081UL) >> 56) << 8;
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return (uint)(((vector._lower & 0x8000800080008000UL) * 0x0000200040008001UL) >> 60) | (uint)(((vector._upper & 0x8000800080008000UL) * 0x0000200040008001UL) >> 60) << 4;
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return (uint)(vector._lower >> 31) & 1 | (uint)(vector._lower >> 62) & 2 | (uint)(vector._upper >> 29) & 4 | (uint)(vector._upper >> 60) & 8;
				return (uint)(vector._lower >> 63) | (uint)(vector._upper >> 63) << 1;
			}
			uint result = 0;
			for (int i = 0; i < Vector128<T>.Count; i++)
			{
				if (Scalar<T>.IsSignBitSet(((T*)&vector)[i])) result |= 1u << i;
			}
			return result;
		}

		// ---- comparison ----

		/// <summary>Compares element by element: all bits of an element of the result are set where the comparison holds, and none where it does not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Equals<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.CompareEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.CompareEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return Sse2.CompareEqual(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Sse2.CompareEqual(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return Sse2.CompareEqual(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (Sse41.IsSupported)
				{
					if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return Sse41.CompareEqual(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				}
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.CompareEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.CompareEqual(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.CompareEqual(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return AdvSimd.CompareEqual(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.CompareEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
					if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return AdvSimd.Arm64.CompareEqual(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector.CompareEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.CompareEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector.CompareEqual(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector.CompareEqual(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return RiscVVector.CompareEqual(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return RiscVVector.CompareEqual(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Equals(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> GreaterThan<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.CompareGreaterThan(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.CompareGreaterThan(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte)) return Sse2.CompareGreaterThan(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(short)) return Sse2.CompareGreaterThan(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(int)) return Sse2.CompareGreaterThan(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(byte)) return Sse2.CompareGreaterThan(Sse2.Xor(left.AsSByte(), Vector128.Create(sbyte.MinValue)), Sse2.Xor(right.AsSByte(), Vector128.Create(sbyte.MinValue))).As<sbyte, T>();
				if (typeof(T) == typeof(ushort)) return Sse2.CompareGreaterThan(Sse2.Xor(left.AsInt16(), Vector128.Create(short.MinValue)), Sse2.Xor(right.AsInt16(), Vector128.Create(short.MinValue))).As<short, T>();
				if (typeof(T) == typeof(uint)) return Sse2.CompareGreaterThan(Sse2.Xor(left.AsInt32(), Vector128.Create(int.MinValue)), Sse2.Xor(right.AsInt32(), Vector128.Create(int.MinValue))).As<int, T>();
				if (Sse42.IsSupported)
				{
					if (typeof(T) == typeof(long)) return Sse42.CompareGreaterThan(left.AsInt64(), right.AsInt64()).As<long, T>();
					if (typeof(T) == typeof(ulong)) return Sse42.CompareGreaterThan(Sse42.Xor(left.AsInt64(), Vector128.Create(long.MinValue)), Sse42.Xor(right.AsInt64(), Vector128.Create(long.MinValue))).As<long, T>();
				}
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.CompareGreaterThan(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte)) return AdvSimd.CompareGreaterThan(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.CompareGreaterThan(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.CompareGreaterThan(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.CompareGreaterThan(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.CompareGreaterThan(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.CompareGreaterThan(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.CompareGreaterThan(left.AsDouble(), right.AsDouble()).As<double, T>();
					if (typeof(T) == typeof(long)) return AdvSimd.Arm64.CompareGreaterThan(left.AsInt64(), right.AsInt64()).As<long, T>();
					if (typeof(T) == typeof(ulong)) return AdvSimd.Arm64.CompareGreaterThan(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector.CompareGreaterThan(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector.CompareGreaterThan(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector.CompareGreaterThan(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector.CompareGreaterThan(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector.CompareGreaterThan(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector.CompareGreaterThan(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector.CompareGreaterThan(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector.CompareGreaterThan(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector.CompareGreaterThan(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.CompareGreaterThan(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.GreaterThan(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> GreaterThanOrEqual<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.CompareGreaterThanOrEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.CompareGreaterThanOrEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
				return OnesComplement(GreaterThan(right, left));
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.CompareGreaterThanOrEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte)) return AdvSimd.CompareGreaterThanOrEqual(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.CompareGreaterThanOrEqual(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.CompareGreaterThanOrEqual(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.CompareGreaterThanOrEqual(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.CompareGreaterThanOrEqual(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.CompareGreaterThanOrEqual(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.CompareGreaterThanOrEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
					if (typeof(T) == typeof(long)) return AdvSimd.Arm64.CompareGreaterThanOrEqual(left.AsInt64(), right.AsInt64()).As<long, T>();
					if (typeof(T) == typeof(ulong)) return AdvSimd.Arm64.CompareGreaterThanOrEqual(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector.CompareGreaterThanOrEqual(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector.CompareGreaterThanOrEqual(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector.CompareGreaterThanOrEqual(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector.CompareGreaterThanOrEqual(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector.CompareGreaterThanOrEqual(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector.CompareGreaterThanOrEqual(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector.CompareGreaterThanOrEqual(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector.CompareGreaterThanOrEqual(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector.CompareGreaterThanOrEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.CompareGreaterThanOrEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.GreaterThanOrEqual(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> LessThan<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.CompareLessThan(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.CompareLessThan(left.AsDouble(), right.AsDouble()).As<double, T>();
				return GreaterThan(right, left);
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.CompareLessThan(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte)) return AdvSimd.CompareLessThan(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.CompareLessThan(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.CompareLessThan(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.CompareLessThan(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.CompareLessThan(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.CompareLessThan(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.CompareLessThan(left.AsDouble(), right.AsDouble()).As<double, T>();
					if (typeof(T) == typeof(long)) return AdvSimd.Arm64.CompareLessThan(left.AsInt64(), right.AsInt64()).As<long, T>();
					if (typeof(T) == typeof(ulong)) return AdvSimd.Arm64.CompareLessThan(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector.CompareGreaterThan(right.AsSByte(), left.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector.CompareGreaterThan(right.AsByte(), left.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector.CompareGreaterThan(right.AsInt16(), left.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector.CompareGreaterThan(right.AsUInt16(), left.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector.CompareGreaterThan(right.AsInt32(), left.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector.CompareGreaterThan(right.AsUInt32(), left.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector.CompareGreaterThan(right.AsInt64(), left.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector.CompareGreaterThan(right.AsUInt64(), left.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector.CompareGreaterThan(right.AsSingle(), left.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.CompareGreaterThan(right.AsDouble(), left.AsDouble()).As<double, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.LessThan(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> LessThanOrEqual<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Sse.CompareLessThanOrEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Sse2.CompareLessThanOrEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
				return OnesComplement(GreaterThan(left, right));
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(float)) return AdvSimd.CompareLessThanOrEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(sbyte)) return AdvSimd.CompareLessThanOrEqual(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.CompareLessThanOrEqual(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.CompareLessThanOrEqual(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.CompareLessThanOrEqual(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.CompareLessThanOrEqual(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.CompareLessThanOrEqual(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (AdvSimd.Arm64.IsSupported)
				{
					if (typeof(T) == typeof(double)) return AdvSimd.Arm64.CompareLessThanOrEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
					if (typeof(T) == typeof(long)) return AdvSimd.Arm64.CompareLessThanOrEqual(left.AsInt64(), right.AsInt64()).As<long, T>();
					if (typeof(T) == typeof(ulong)) return AdvSimd.Arm64.CompareLessThanOrEqual(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				}
			}
			if (RiscVVector.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector.CompareGreaterThanOrEqual(right.AsSByte(), left.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector.CompareGreaterThanOrEqual(right.AsByte(), left.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector.CompareGreaterThanOrEqual(right.AsInt16(), left.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector.CompareGreaterThanOrEqual(right.AsUInt16(), left.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector.CompareGreaterThanOrEqual(right.AsInt32(), left.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector.CompareGreaterThanOrEqual(right.AsUInt32(), left.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector.CompareGreaterThanOrEqual(right.AsInt64(), left.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector.CompareGreaterThanOrEqual(right.AsUInt64(), left.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector.CompareGreaterThanOrEqual(right.AsSingle(), left.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector.CompareGreaterThanOrEqual(right.AsDouble(), left.AsDouble()).As<double, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.LessThanOrEqual(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsNaN<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return OnesComplement(Equals(vector, vector));
			return default;
		}

		/// <summary>All bits set for the elements whose sign bit is set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsNegative<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(vector.AsInt32(), default).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(vector.AsInt64(), default).As<long, T>();
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return default;
			return LessThan(vector, default);
		}

		/// <summary>All bits of the vector are set: the result of a comparison that holds for every element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static bool AllSet<T>(Vector128<T> mask) => (mask._lower & mask._upper) == ulong.MaxValue;

		/// <summary>Some bit of the vector is set: the result of a comparison that holds for at least one element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static bool AnySet<T>(Vector128<T> mask) => (mask._lower | mask._upper) != 0;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(Equals(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(Equals(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(GreaterThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(GreaterThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(GreaterThanOrEqual(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(GreaterThanOrEqual(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(LessThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(LessThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(LessThanOrEqual(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(LessThanOrEqual(left, right));

		// ---- rounding and conversion ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> Floor(Vector128<float> vector)
		{
			if (Sse41.IsSupported) return Sse41.Floor(vector);
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Floor(vector);
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Floor(((float*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> Floor(Vector128<double> vector)
		{
			if (Sse41.IsSupported) return Sse41.Floor(vector);
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Arm64.Floor(vector);
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Floor(((double*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> Ceiling(Vector128<float> vector)
		{
			if (Sse41.IsSupported) return Sse41.Ceiling(vector);
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Ceiling(vector);
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Ceiling(((float*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> Ceiling(Vector128<double> vector)
		{
			if (Sse41.IsSupported) return Sse41.Ceiling(vector);
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Arm64.Ceiling(vector);
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Ceiling(((double*)&vector)[i]);
			return result;
		}

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> Round(Vector128<float> vector)
		{
			if (Sse41.IsSupported) return Sse41.RoundToNearestInteger(vector);
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.RoundToNearest(vector);
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Round(((float*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> Round(Vector128<double> vector)
		{
			if (Sse41.IsSupported) return Sse41.RoundToNearestInteger(vector);
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Arm64.RoundToNearest(vector);
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Round(((double*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> Truncate(Vector128<float> vector)
		{
			if (Sse41.IsSupported) return Sse41.RoundToZero(vector);
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.RoundToZero(vector);
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Truncate(((float*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> Truncate(Vector128<double> vector)
		{
			if (Sse41.IsSupported) return Sse41.RoundToZero(vector);
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Arm64.RoundToZero(vector);
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Truncate(((double*)&vector)[i]);
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> ConvertToInt32(Vector128<float> vector)
		{
			if (Sse2.IsSupported)
			{
				// The instruction of x86 gives int.MinValue for NaN and for every value out of range. That is the
				// value of a cast for the ones below the range; the ones above it become int.MaxValue (all bits
				// of int.MinValue turned around) and NaN becomes 0.
				Vector128<int> converted = Sse2.ConvertToVector128Int32WithTruncation(vector);
				Vector128<float> above = Sse.CompareGreaterThanOrEqual(vector, Vector128.Create(2147483648f));
				Vector128<float> number = Sse.CompareEqual(vector, vector);
				return Sse2.And(Sse2.Xor(converted, above.AsInt32()), number.AsInt32());
			}
			if (AdvSimd.IsSupported) return AdvSimd.ConvertToInt32RoundToZero(vector); // the instruction of ARM converts like a cast in .NET
			if (RiscVVector.IsSupported) return RiscVVector.ConvertToInt32(vector);
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++) ((int*)&result)[i] = Saturating.ToInt32(((float*)&vector)[i]);
			return result;
		}

		/// <summary>Converts with the instruction of the CPU, which is faster than <see cref="ConvertToInt32(Vector128{float})"/> and differs from it for values out of range and NaN: on x86 they become int.MinValue. Deviation from .NET: that is also the result where no instruction is used.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> ConvertToInt32Native(Vector128<float> vector)
		{
			if (Sse2.IsSupported) return Sse2.ConvertToVector128Int32WithTruncation(vector);
			if (AdvSimd.IsSupported)
			{
				// the instruction of ARM gives the closest value and 0 for NaN; int.MinValue, which x86 gives, is put in their place
				Vector128<float> inRange = AdvSimd.And(AdvSimd.CompareGreaterThanOrEqual(vector, Vector128.Create(-2147483648f)), AdvSimd.CompareLessThan(vector, Vector128.Create(2147483648f)));
				return AdvSimd.BitwiseSelect(inRange.AsInt32(), AdvSimd.ConvertToInt32RoundToZero(vector), Vector128.Create(int.MinValue));
			}
			if (RiscVVector.IsSupported)
			{
				// int.MinValue, which x86 gives, is put in the place of values out of range and NaN
				Vector128<float> inRange = BitwiseAnd(GreaterThanOrEqual(vector, Vector128.Create(-2147483648f)), LessThan(vector, Vector128.Create(2147483648f)));
				return ConditionalSelect(inRange.AsInt32(), RiscVVector.ConvertToInt32(vector), Vector128.Create(int.MinValue));
			}
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++) ((int*)&result)[i] = Saturating.ToInt32Native(((float*)&vector)[i]);
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> ConvertToUInt32(Vector128<float> vector)
		{
			if (AdvSimd.IsSupported) return AdvSimd.ConvertToUInt32RoundToZero(vector);
			if (RiscVVector.IsSupported) return RiscVVector.ConvertToUInt32(vector);
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++) ((uint*)&result)[i] = Saturating.ToUInt32(((float*)&vector)[i]);
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<long> ConvertToInt64(Vector128<double> vector)
		{
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Arm64.ConvertToInt64RoundToZero(vector);
			if (RiscVVector.IsSupported) return RiscVVector.ConvertToInt64(vector);
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++) ((long*)&result)[i] = Saturating.ToInt64(((double*)&vector)[i]);
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ulong> ConvertToUInt64(Vector128<double> vector)
		{
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Arm64.ConvertToUInt64RoundToZero(vector);
			if (RiscVVector.IsSupported) return RiscVVector.ConvertToUInt64(vector);
			Vector128<ulong> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++) ((ulong*)&result)[i] = Saturating.ToUInt64(((double*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> ConvertToSingle(Vector128<int> vector)
		{
			if (Sse2.IsSupported) return Sse2.ConvertToVector128Single(vector);
			if (AdvSimd.IsSupported) return AdvSimd.ConvertToSingle(vector);
			if (RiscVVector.IsSupported) return RiscVVector.ConvertToSingle(vector);
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = (float)((int*)&vector)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> ConvertToSingle(Vector128<uint> vector)
		{
			if (AdvSimd.IsSupported) return AdvSimd.ConvertToSingle(vector);
			if (RiscVVector.IsSupported) return RiscVVector.ConvertToSingle(vector);
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = (float)((uint*)&vector)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> ConvertToDouble(Vector128<long> vector)
		{
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Arm64.ConvertToDouble(vector);
			if (RiscVVector.IsSupported) return RiscVVector.ConvertToDouble(vector);
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = (double)((long*)&vector)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> ConvertToDouble(Vector128<ulong> vector)
		{
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Arm64.ConvertToDouble(vector);
			if (RiscVVector.IsSupported) return RiscVVector.ConvertToDouble(vector);
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = (double)((ulong*)&vector)[i];
			return result;
		}

		// ---- shuffle ----

		/// <summary>Picks the elements of the result by index; an index out of range gives 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<sbyte> Shuffle(Vector128<sbyte> vector, Vector128<sbyte> indices)
		{
			Vector128<sbyte> result = default;
			for (int i = 0; i < Vector128<sbyte>.Count; i++)
			{
				ulong index = (ulong)((sbyte*)&indices)[i];
				if (index < (ulong)Vector128<sbyte>.Count) ((sbyte*)&result)[i] = ((sbyte*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<byte> Shuffle(Vector128<byte> vector, Vector128<byte> indices)
		{
			Vector128<byte> result = default;
			for (int i = 0; i < Vector128<byte>.Count; i++)
			{
				ulong index = (ulong)((byte*)&indices)[i];
				if (index < (ulong)Vector128<byte>.Count) ((byte*)&result)[i] = ((byte*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<short> Shuffle(Vector128<short> vector, Vector128<short> indices)
		{
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++)
			{
				ulong index = (ulong)((short*)&indices)[i];
				if (index < (ulong)Vector128<short>.Count) ((short*)&result)[i] = ((short*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ushort> Shuffle(Vector128<ushort> vector, Vector128<ushort> indices)
		{
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++)
			{
				ulong index = (ulong)((ushort*)&indices)[i];
				if (index < (ulong)Vector128<ushort>.Count) ((ushort*)&result)[i] = ((ushort*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> Shuffle(Vector128<int> vector, Vector128<int> indices)
		{
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++)
			{
				ulong index = (ulong)((int*)&indices)[i];
				if (index < (ulong)Vector128<int>.Count) ((int*)&result)[i] = ((int*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> Shuffle(Vector128<uint> vector, Vector128<uint> indices)
		{
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++)
			{
				ulong index = (ulong)((uint*)&indices)[i];
				if (index < (ulong)Vector128<uint>.Count) ((uint*)&result)[i] = ((uint*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<long> Shuffle(Vector128<long> vector, Vector128<long> indices)
		{
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++)
			{
				ulong index = (ulong)((long*)&indices)[i];
				if (index < (ulong)Vector128<long>.Count) ((long*)&result)[i] = ((long*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ulong> Shuffle(Vector128<ulong> vector, Vector128<ulong> indices)
		{
			Vector128<ulong> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++)
			{
				ulong index = (ulong)((ulong*)&indices)[i];
				if (index < (ulong)Vector128<ulong>.Count) ((ulong*)&result)[i] = ((ulong*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> Shuffle(Vector128<float> vector, Vector128<int> indices)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++)
			{
				ulong index = (ulong)((int*)&indices)[i];
				if (index < (ulong)Vector128<float>.Count) ((float*)&result)[i] = ((float*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> Shuffle(Vector128<double> vector, Vector128<long> indices)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++)
			{
				ulong index = (ulong)((long*)&indices)[i];
				if (index < (ulong)Vector128<double>.Count) ((double*)&result)[i] = ((double*)&vector)[index];
			}
			return result;
		}

		// ---- System.Numerics.Vector<T> ----

		/// <summary>The vector as a Vector&lt;T&gt;; when that is wider, the elements added are 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> AsVector<T>(this Vector128<T> value)
		{
			Vector<T> result = default;
			*(Vector128<T>*)&result = value;
			return result;
		}

		/// <summary>The first 128 bits of a Vector&lt;T&gt;.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> AsVector128<T>(this Vector<T> value) => *(Vector128<T>*)&value;

		// ---- System.Numerics.Vector2, Vector3, Vector4, Plane and Quaternion ----

		// These have the layout of the first elements of a Vector128<float>: the conversions copy the elements,
		// which the C compiler turns into one load or store.

		/// <summary>The elements of the vector, followed by two elements that are 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> AsVector128(this Vector2 value)
		{
			Vector128<float> result = default;
			*(Vector2*)&result = value;
			return result;
		}

		/// <summary>The elements of the vector, followed by one element that is 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> AsVector128(this Vector3 value)
		{
			Vector128<float> result = default;
			*(Vector3*)&result = value;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> AsVector128(this Vector4 value) => *(Vector128<float>*)&value;

		/// <summary>The normal of the plane and its distance as the four elements.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> AsVector128(this Plane value) => *(Vector128<float>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> AsVector128(this Quaternion value) => *(Vector128<float>*)&value;

		/// <summary>The elements of the vector, followed by two elements .NET leaves undefined. Deviation from .NET: here they are always 0, so that results do not depend on what happens to be in memory.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> AsVector128Unsafe(this Vector2 value) => AsVector128(value);

		/// <summary>The elements of the vector, followed by one element .NET leaves undefined. Deviation from .NET: here it is always 0, so that results do not depend on what happens to be in memory.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> AsVector128Unsafe(this Vector3 value) => AsVector128(value);

		/// <summary>The first two elements.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 AsVector2(this Vector128<float> value) => *(Vector2*)&value;

		/// <summary>The first three elements.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 AsVector3(this Vector128<float> value) => *(Vector3*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 AsVector4(this Vector128<float> value) => *(Vector4*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Plane AsPlane(this Vector128<float> value) => *(Plane*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion AsQuaternion(this Vector128<float> value) => *(Quaternion*)&value;
	}
}
