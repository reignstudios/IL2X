using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.X86;
using IL2X;
using IL2X.Runtime;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// Operations on <see cref="Vector256{T}"/>, a vector of 256 bits. Where the SIMD level has no 256 bit
	/// instruction for an operation, it is carried out on the two 128 bit halves.
	///
	/// How vector code is compiled (the model of .NET Native AOT):
	///  - <c>IsHardwareAccelerated</c>, the <c>IsSupported</c> of the hardware intrinsics classes, <c>Count</c> and
	///    'typeof(T) == typeof(float)' are constants of the SIMD level a program is compiled for
	///    (--simd-level on the command line). The compiler evaluates them while it lowers IL, and the side of a
	///    branch that is not taken is never compiled. Nothing is tested when the program runs.
	///  - What is left of a method is the one path for its element type and level: a hardware intrinsic
	///    where the level has one, and plain element by element code otherwise (always with --simd-level none).
	///  - In the code of Vector128, Vector256 and Vector512 the <c>IsSupported</c> of an intrinsics class is only
	///    true for the instructions the build runs that vector type on, which can be fewer than the program is
	///    built for. Everywhere else it says what the program is built for.
	///  - The results are the same in every level; where .NET leaves a result to the CPU, the documentation
	///    of the member says what it is here.
	/// </summary>
	public static unsafe partial class Vector256
	{
		/// <summary>Operations on 256 bit vectors use 256 bit vector instructions in the SIMD level of the build: AVX2 on x86.</summary>
		public static extern bool IsHardwareAccelerated { [RuntimeIntrinsic(RuntimeIntrinsics.Vector256IsHardwareAccelerated)] get; }

		// ---- reinterpretation ----

		/// <summary>The same bits as a vector of another element type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<TTo> As<TFrom, TTo>(this Vector256<TFrom> vector) => *(Vector256<TTo>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<sbyte> AsSByte<T>(this Vector256<T> vector) => *(Vector256<sbyte>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<byte> AsByte<T>(this Vector256<T> vector) => *(Vector256<byte>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<short> AsInt16<T>(this Vector256<T> vector) => *(Vector256<short>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ushort> AsUInt16<T>(this Vector256<T> vector) => *(Vector256<ushort>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> AsInt32<T>(this Vector256<T> vector) => *(Vector256<int>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> AsUInt32<T>(this Vector256<T> vector) => *(Vector256<uint>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<long> AsInt64<T>(this Vector256<T> vector) => *(Vector256<long>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ulong> AsUInt64<T>(this Vector256<T> vector) => *(Vector256<ulong>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> AsSingle<T>(this Vector256<T> vector) => *(Vector256<float>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> AsDouble<T>(this Vector256<T> vector) => *(Vector256<double>*)&vector;

		// ---- creation ----

		/// <summary>A vector with all elements set to the same value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Create<T>(T value)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector256.Duplicate((sbyte)(object)value!).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector256.Duplicate((byte)(object)value!).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector256.Duplicate((short)(object)value!).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector256.Duplicate((ushort)(object)value!).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector256.Duplicate((int)(object)value!).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector256.Duplicate((uint)(object)value!).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector256.Duplicate((long)(object)value!).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector256.Duplicate((ulong)(object)value!).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector256.Duplicate((float)(object)value!).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Duplicate((double)(object)value!).As<double, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return Avx.SetAllVector256((sbyte)(object)value!).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return Avx.SetAllVector256((sbyte)(byte)(object)value!).As<sbyte, T>();
				if (typeof(T) == typeof(short)) return Avx.SetAllVector256((short)(object)value!).As<short, T>();
				if (typeof(T) == typeof(ushort)) return Avx.SetAllVector256((short)(ushort)(object)value!).As<short, T>();
				if (typeof(T) == typeof(int)) return Avx.SetAllVector256((int)(object)value!).As<int, T>();
				if (typeof(T) == typeof(uint)) return Avx.SetAllVector256((int)(uint)(object)value!).As<int, T>();
				if (typeof(T) == typeof(long)) return Avx.SetAllVector256((long)(object)value!).As<long, T>();
				if (typeof(T) == typeof(ulong)) return Avx.SetAllVector256((long)(ulong)(object)value!).As<long, T>();
				if (typeof(T) == typeof(float)) return Avx.SetAllVector256((float)(object)value!).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.SetAllVector256((double)(object)value!).As<double, T>();
			}
			return Create(Vector128.Create(value), Vector128.Create(value));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<sbyte> Create(sbyte value) => Create<sbyte>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<byte> Create(byte value) => Create<byte>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<short> Create(short value) => Create<short>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ushort> Create(ushort value) => Create<ushort>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> Create(int value) => Create<int>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> Create(uint value) => Create<uint>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<long> Create(long value) => Create<long>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ulong> Create(ulong value) => Create<ulong>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> Create(float value) => Create<float>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> Create(double value) => Create<double>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<sbyte> Create(sbyte e0, sbyte e1, sbyte e2, sbyte e3, sbyte e4, sbyte e5, sbyte e6, sbyte e7, sbyte e8, sbyte e9, sbyte e10, sbyte e11, sbyte e12, sbyte e13, sbyte e14, sbyte e15, sbyte e16, sbyte e17, sbyte e18, sbyte e19, sbyte e20, sbyte e21, sbyte e22, sbyte e23, sbyte e24, sbyte e25, sbyte e26, sbyte e27, sbyte e28, sbyte e29, sbyte e30, sbyte e31) => Create(Vector128.Create(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15), Vector128.Create(e16, e17, e18, e19, e20, e21, e22, e23, e24, e25, e26, e27, e28, e29, e30, e31));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<byte> Create(byte e0, byte e1, byte e2, byte e3, byte e4, byte e5, byte e6, byte e7, byte e8, byte e9, byte e10, byte e11, byte e12, byte e13, byte e14, byte e15, byte e16, byte e17, byte e18, byte e19, byte e20, byte e21, byte e22, byte e23, byte e24, byte e25, byte e26, byte e27, byte e28, byte e29, byte e30, byte e31) => Create(Vector128.Create(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15), Vector128.Create(e16, e17, e18, e19, e20, e21, e22, e23, e24, e25, e26, e27, e28, e29, e30, e31));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<short> Create(short e0, short e1, short e2, short e3, short e4, short e5, short e6, short e7, short e8, short e9, short e10, short e11, short e12, short e13, short e14, short e15) => Create(Vector128.Create(e0, e1, e2, e3, e4, e5, e6, e7), Vector128.Create(e8, e9, e10, e11, e12, e13, e14, e15));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ushort> Create(ushort e0, ushort e1, ushort e2, ushort e3, ushort e4, ushort e5, ushort e6, ushort e7, ushort e8, ushort e9, ushort e10, ushort e11, ushort e12, ushort e13, ushort e14, ushort e15) => Create(Vector128.Create(e0, e1, e2, e3, e4, e5, e6, e7), Vector128.Create(e8, e9, e10, e11, e12, e13, e14, e15));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> Create(int e0, int e1, int e2, int e3, int e4, int e5, int e6, int e7) => Create(Vector128.Create(e0, e1, e2, e3), Vector128.Create(e4, e5, e6, e7));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> Create(uint e0, uint e1, uint e2, uint e3, uint e4, uint e5, uint e6, uint e7) => Create(Vector128.Create(e0, e1, e2, e3), Vector128.Create(e4, e5, e6, e7));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<long> Create(long e0, long e1, long e2, long e3) => Create(Vector128.Create(e0, e1), Vector128.Create(e2, e3));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ulong> Create(ulong e0, ulong e1, ulong e2, ulong e3) => Create(Vector128.Create(e0, e1), Vector128.Create(e2, e3));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> Create(float e0, float e1, float e2, float e3, float e4, float e5, float e6, float e7) => Create(Vector128.Create(e0, e1, e2, e3), Vector128.Create(e4, e5, e6, e7));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> Create(double e0, double e1, double e2, double e3) => Create(Vector128.Create(e0, e1), Vector128.Create(e2, e3));

		/// <summary>A vector made of two halves.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Create<T>(Vector128<T> lower, Vector128<T> upper)
		{
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.ToVector256(lower.AsSingle(), upper.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.ToVector256(lower.AsDouble(), upper.AsDouble()).As<double, T>();
				if (Vector256<T>.IsSupported) return Avx.ToVector256(lower.AsUInt64(), upper.AsUInt64()).As<ulong, T>();
			}
			return new Vector256<T>(lower, upper);
		}

		/// <summary>A vector with the first element set to a value and all others zero.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> CreateScalar<T>(T value)
		{
			Vector256<T> result = default;
			*(T*)&result = value;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> CreateScalarUnsafe<T>(T value) => CreateScalar(value);

		/// <summary>A vector whose elements are start, start + step, start + 2 * step and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> CreateSequence<T>(T start, T step)
		{
			Vector256<T> result = default;
			for (int i = 0; i < Vector256<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Add(start, Scalar<T>.Multiply(Scalar<T>.FromInt32(i), step));
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Create<T>(T[] values) => Create(values, 0);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Create<T>(T[] values, int index)
		{
			if (values == null) throw new NullReferenceException();
			if ((uint)index > (uint)values.Length || values.Length - index < Vector256<T>.Count) throw new ArgumentOutOfRangeException("index");
			return LoadUnsafe(ref values[index]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Create<T>(ReadOnlySpan<T> values)
		{
			if (values.Length < Vector256<T>.Count) throw new ArgumentOutOfRangeException("values");
			return LoadUnsafe(in values[0]);
		}

		// ---- elements ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T GetElement<T>(this Vector256<T> vector, int index)
		{
			if ((uint)index >= (uint)Vector256<T>.Count) throw new ArgumentOutOfRangeException("index");
			return ((T*)&vector)[index];
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> WithElement<T>(this Vector256<T> vector, int index, T value)
		{
			if ((uint)index >= (uint)Vector256<T>.Count) throw new ArgumentOutOfRangeException("index");
			Vector256<T> result = vector;
			((T*)&result)[index] = value;
			return result;
		}

		/// <summary>The first element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T ToScalar<T>(this Vector256<T> vector) => *(T*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> GetLower<T>(this Vector256<T> vector) => vector._lower;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> GetUpper<T>(this Vector256<T> vector) => vector._upper;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> WithLower<T>(this Vector256<T> vector, Vector128<T> value) => Create(value, vector._upper);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> WithUpper<T>(this Vector256<T> vector, Vector128<T> value) => Create(vector._lower, value);

		/// <summary>A 512 bit vector with this vector as its lower half and zero as its upper half.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> ToVector512<T>(this Vector256<T> vector) => Vector512.Create(vector, default);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> ToVector512Unsafe<T>(this Vector256<T> vector) => Vector512.Create(vector, default);

		// ---- memory ----
		// Load, LoadUnsafe, Store and StoreUnsafe work for any address, so they copy the bytes: a read or write
		// through a pointer to the vector would let the C compiler rely on an aligned address, and on asm.js such
		// a read gives the bytes at the address rounded down.

		/// <summary>Reads a vector from memory, which does not have to be aligned.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Load<T>(T* source)
		{
			// RISC-V: 32 bytes with one instruction where the registers are that wide; else the halves are read and
			// written as Vector128 does it, 16 bytes with one instruction
			if (RiscVVector256.IsSupported) return RiscVVector256.Load((byte*)source).As<byte, T>();
			if (RiscVVector.IsSupported) return Create(Vector128.Load(source), Vector128.Load(source + Vector128<T>.Count));
			return Unsafe.ReadUnaligned<Vector256<T>>(source);
		}

		/// <summary>Deviation from .NET: the alignment of the address is not checked; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> LoadAligned<T>(T* source) => *(Vector256<T>*)source;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> LoadUnsafe<T>(ref readonly T source)
		{
			if (RiscVVector256.IsSupported)
			{
				fixed (T* address = &source) return RiscVVector256.Load((byte*)address).As<byte, T>();
			}
			if (RiscVVector.IsSupported) return Create(Vector128.LoadUnsafe(in source), Vector128.LoadUnsafe(in source, (nuint)Vector128<T>.Count));
			fixed (T* pointer = &source) return Unsafe.ReadUnaligned<Vector256<T>>(pointer);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> LoadUnsafe<T>(ref readonly T source, nuint elementOffset)
		{
			if (RiscVVector256.IsSupported)
			{
				fixed (T* address = &source) return RiscVVector256.Load((byte*)(address + elementOffset)).As<byte, T>();
			}
			if (RiscVVector.IsSupported) return Create(Vector128.LoadUnsafe(in source, elementOffset), Vector128.LoadUnsafe(in source, elementOffset + (nuint)Vector128<T>.Count));
			fixed (T* pointer = &source) return Unsafe.ReadUnaligned<Vector256<T>>(pointer + elementOffset);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Store<T>(this Vector256<T> source, T* destination)
		{
			if (RiscVVector256.IsSupported)
			{
				RiscVVector256.Store((byte*)destination, source.AsByte());
				return;
			}
			if (RiscVVector.IsSupported)
			{
				source._lower.Store(destination);
				source._upper.Store(destination + Vector128<T>.Count);
				return;
			}
			Unsafe.WriteUnaligned(destination, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreAligned<T>(this Vector256<T> source, T* destination)
		{
			*(Vector256<T>*)destination = source;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreUnsafe<T>(this Vector256<T> source, ref T destination)
		{
			if (RiscVVector256.IsSupported)
			{
				fixed (T* address = &destination) RiscVVector256.Store((byte*)address, source.AsByte());
				return;
			}
			if (RiscVVector.IsSupported)
			{
				source._lower.StoreUnsafe(ref destination);
				source._upper.StoreUnsafe(ref destination, (nuint)Vector128<T>.Count);
				return;
			}
			fixed (T* pointer = &destination) Unsafe.WriteUnaligned(pointer, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreUnsafe<T>(this Vector256<T> source, ref T destination, nuint elementOffset)
		{
			if (RiscVVector256.IsSupported)
			{
				fixed (T* address = &destination) RiscVVector256.Store((byte*)(address + elementOffset), source.AsByte());
				return;
			}
			if (RiscVVector.IsSupported)
			{
				source._lower.StoreUnsafe(ref destination, elementOffset);
				source._upper.StoreUnsafe(ref destination, elementOffset + (nuint)Vector128<T>.Count);
				return;
			}
			fixed (T* pointer = &destination) Unsafe.WriteUnaligned(pointer + elementOffset, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyTo<T>(this Vector256<T> vector, T[] destination)
		{
			CopyTo(vector, destination, 0);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyTo<T>(this Vector256<T> vector, T[] destination, int startIndex)
		{
			if (destination == null) throw new NullReferenceException();
			if ((uint)startIndex >= (uint)destination.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (destination.Length - startIndex < Vector256<T>.Count) throw new ArgumentException("Destination is too short.");
			vector.StoreUnsafe(ref destination[startIndex]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyTo<T>(this Vector256<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector256<T>.Count) throw new ArgumentException("Destination is too short.");
			vector.StoreUnsafe(ref destination[0]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool TryCopyTo<T>(this Vector256<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector256<T>.Count) return false;
			vector.StoreUnsafe(ref destination[0]);
			return true;
		}

		// ---- arithmetic ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Add<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector256.Add(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Add(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector256.Add(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector256.Add(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return RiscVVector256.Add(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return RiscVVector256.Add(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.Add(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.Add(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return Avx2.Add(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Avx2.Add(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return Avx2.Add(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return Avx2.Add(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			return Create(Vector128.Add(left._lower, right._lower), Vector128.Add(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Subtract<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector256.Subtract(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Subtract(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector256.Subtract(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector256.Subtract(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return RiscVVector256.Subtract(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return RiscVVector256.Subtract(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.Subtract(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.Subtract(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return Avx2.Subtract(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Avx2.Subtract(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return Avx2.Subtract(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return Avx2.Subtract(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			return Create(Vector128.Subtract(left._lower, right._lower), Vector128.Subtract(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Multiply<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector256.Multiply(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Multiply(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector256.Multiply(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector256.Multiply(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return RiscVVector256.Multiply(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return RiscVVector256.Multiply(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.Multiply(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.Multiply(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Avx2.MultiplyLow(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return Avx2.MultiplyLow(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
			}
			return Create(Vector128.Multiply(left._lower, right._lower), Vector128.Multiply(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Multiply<T>(Vector256<T> left, T right) => Multiply(left, Create(right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Multiply<T>(T left, Vector256<T> right) => Multiply(Create(left), right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Divide<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector256.Divide(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Divide(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.Divide(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.Divide(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			return Create(Vector128.Divide(left._lower, right._lower), Vector128.Divide(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Divide<T>(Vector256<T> left, T right) => Divide(left, Create(right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Negate<T>(Vector256<T> value)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector256.Negate(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Negate(value.AsDouble()).As<double, T>();
				return Subtract(default, value);
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.Xor(value.AsSingle(), Vector256.Create(-0.0f)).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.Xor(value.AsDouble(), Vector256.Create(-0.0)).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				return Subtract(default, value);
			}
			return Create(Vector128.Negate(value._lower), Vector128.Negate(value._upper));
		}

		/// <summary>The absolute values; like in .NET, the smallest value of a signed integer type stays what it is.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Abs<T>(Vector256<T> value)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector256.Abs(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Abs(value.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte)) return RiscVVector256.Abs(value.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector256.Abs(value.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(int)) return RiscVVector256.Abs(value.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(long)) return RiscVVector256.Abs(value.AsInt64()).As<long, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.And(value.AsSingle(), Vector256.Create(0x7FFFFFFF).AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.And(value.AsDouble(), Vector256.Create(0x7FFFFFFFFFFFFFFF).AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return Avx2.Abs(value.AsSByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return Avx2.Abs(value.AsInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return Avx2.Abs(value.AsInt32()).As<uint, T>();
			}
			return Create(Vector128.Abs(value._lower), Vector128.Abs(value._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Sqrt<T>(Vector256<T> value)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector256.Sqrt(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Sqrt(value.AsDouble()).As<double, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.Sqrt(value.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.Sqrt(value.AsDouble()).As<double, T>();
			}
			return Create(Vector128.Sqrt(value._lower), Vector128.Sqrt(value._upper));
		}

		/// <summary>The sum of all elements. The elements are added in pairs, (e0 + e1) + (e2 + e3), with the halves of wider vectors added last: the order in which .NET adds them on the CPUs it has vector instructions for. It is the same in every SIMD level, so the rounding of floating point sums does not depend on the level.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Sum<T>(Vector256<T> vector) => Scalar<T>.Add(Vector128.Sum(vector._lower), Vector128.Sum(vector._upper));

		/// <summary>The sum of the products of the elements, added in the order of <see cref="Sum{T}(Vector256{T})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Dot<T>(Vector256<T> left, Vector256<T> right) => Sum(Multiply(left, right));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements. For floating point numbers this is the IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Min<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector256.Min(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector256.Min(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector256.Min(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector256.Min(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector256.Min(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector256.Min(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector256.Min(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector256.Min(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector256.Min(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Min(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(short)) return Avx2.Min(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(byte)) return Avx2.Min(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(sbyte)) return Avx2.Min(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(ushort)) return Avx2.Min(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return Avx2.Min(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return Avx2.Min(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(left, right), IsNaN(left)), BitwiseAnd(Equals(left, right), IsNegative(left))), left, right);
				return ConditionalSelect(LessThan(left, right), left, right);
			}
			return Create(Vector128.Min(left._lower, right._lower), Vector128.Min(left._upper, right._upper));
		}

		/// <summary>The larger elements. For floating point numbers this is the IEEE 754 maximum, like Math.Max: NaN wins and +0 is larger than -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Max<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector256.Max(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector256.Max(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector256.Max(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector256.Max(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector256.Max(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector256.Max(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector256.Max(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector256.Max(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector256.Max(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.Max(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(short)) return Avx2.Max(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(byte)) return Avx2.Max(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(sbyte)) return Avx2.Max(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(ushort)) return Avx2.Max(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return Avx2.Max(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return Avx2.Max(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(right, left), IsNaN(left)), BitwiseAnd(Equals(left, right), IsNegative(right))), left, right);
				return ConditionalSelect(GreaterThan(left, right), left, right);
			}
			return Create(Vector128.Max(left._lower, right._lower), Vector128.Max(left._upper, right._upper));
		}

		/// <summary>'left &lt; right ? left : right' for every element, which is what the minimum instruction of x86 computes. Deviation from .NET, where the result for NaN and zeros of different sign depends on the CPU: it is the same on every target here.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> MinNative<T>(Vector256<T> left, Vector256<T> right)
		{
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.Min(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.Min(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			return Create(Vector128.MinNative(left._lower, right._lower), Vector128.MinNative(left._upper, right._upper));
		}

		/// <summary>'left &gt; right ? left : right' for every element; see <see cref="MinNative{T}(Vector256{T}, Vector256{T})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> MaxNative<T>(Vector256<T> left, Vector256<T> right)
		{
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.Max(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.Max(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			return Create(Vector128.MaxNative(left._lower, right._lower), Vector128.MaxNative(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Clamp<T>(Vector256<T> value, Vector256<T> min, Vector256<T> max) => Min(Max(value, min), max);

		// ---- bits ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> BitwiseAnd<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.And(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (Avx.IsSupported) return Avx.And(left.AsDouble(), right.AsDouble()).As<double, T>();
			return Create(Vector128.BitwiseAnd(left._lower, right._lower), Vector128.BitwiseAnd(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> BitwiseOr<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.Or(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (Avx.IsSupported) return Avx.Or(left.AsDouble(), right.AsDouble()).As<double, T>();
			return Create(Vector128.BitwiseOr(left._lower, right._lower), Vector128.BitwiseOr(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Xor<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.Xor(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (Avx.IsSupported) return Avx.Xor(left.AsDouble(), right.AsDouble()).As<double, T>();
			return Create(Vector128.Xor(left._lower, right._lower), Vector128.Xor(left._upper, right._upper));
		}

		/// <summary>left &amp; ~right</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> AndNot<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.AndNot(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			if (Avx.IsSupported) return Avx.AndNot(right.AsDouble(), left.AsDouble()).As<double, T>();
			return Create(Vector128.AndNot(left._lower, right._lower), Vector128.AndNot(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> OnesComplement<T>(Vector256<T> vector)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.Not(vector.AsUInt64()).As<ulong, T>();
			if (Avx.IsSupported) return Avx.Xor(vector.AsDouble(), Vector256.Create(ulong.MaxValue).AsDouble()).As<double, T>();
			return Create(Vector128.OnesComplement(vector._lower), Vector128.OnesComplement(vector._upper));
		}

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ConditionalSelect<T>(Vector256<T> condition, Vector256<T> left, Vector256<T> right) => BitwiseOr(BitwiseAnd(left, condition), AndNot(right, condition));

		/// <summary>Shifts the bits of every element; like in .NET, only as many bits of the count are used as it takes to shift an element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ShiftLeft<T>(Vector256<T> value, int shiftCount)
		{
			shiftCount &= sizeof(T) * 8 - 1;
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector256.ShiftLeft(value.AsByte(), shiftCount).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector256.ShiftLeft(value.AsUInt16(), shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return RiscVVector256.ShiftLeft(value.AsUInt32(), shiftCount).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return RiscVVector256.ShiftLeft(value.AsUInt64(), shiftCount).As<ulong, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Avx2.ShiftLeftLogical(value.AsUInt16(), (byte)shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return Avx2.ShiftLeftLogical(value.AsUInt32(), (byte)shiftCount).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return Avx2.ShiftLeftLogical(value.AsUInt64(), (byte)shiftCount).As<ulong, T>();
			}
			return Create(Vector128.ShiftLeft(value._lower, shiftCount), Vector128.ShiftLeft(value._upper, shiftCount));
		}

		/// <summary>Shifts like the &gt;&gt; operator of the element type does: signed elements keep their sign.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ShiftRightArithmetic<T>(Vector256<T> value, int shiftCount)
		{
			shiftCount &= sizeof(T) * 8 - 1;
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector256.ShiftRightArithmetic(value.AsSByte(), shiftCount).As<sbyte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector256.ShiftRightArithmetic(value.AsInt16(), shiftCount).As<short, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(float)) return RiscVVector256.ShiftRightArithmetic(value.AsInt32(), shiftCount).As<int, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(double)) return RiscVVector256.ShiftRightArithmetic(value.AsInt64(), shiftCount).As<long, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector256.ShiftRightLogical(value.AsByte(), shiftCount).As<byte, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector256.ShiftRightLogical(value.AsUInt16(), shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector256.ShiftRightLogical(value.AsUInt32(), shiftCount).As<uint, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector256.ShiftRightLogical(value.AsUInt64(), shiftCount).As<ulong, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(short)) return Avx2.ShiftRightArithmetic(value.AsInt16(), (byte)shiftCount).As<short, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(float)) return Avx2.ShiftRightArithmetic(value.AsInt32(), (byte)shiftCount).As<int, T>();
				if (typeof(T) == typeof(ushort)) return Avx2.ShiftRightLogical(value.AsUInt16(), (byte)shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(uint)) return Avx2.ShiftRightLogical(value.AsUInt32(), (byte)shiftCount).As<uint, T>();
				if (typeof(T) == typeof(ulong)) return Avx2.ShiftRightLogical(value.AsUInt64(), (byte)shiftCount).As<ulong, T>();
			}
			return Create(Vector128.ShiftRightArithmetic(value._lower, shiftCount), Vector128.ShiftRightArithmetic(value._upper, shiftCount));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ShiftRightLogical<T>(Vector256<T> value, int shiftCount)
		{
			shiftCount &= sizeof(T) * 8 - 1;
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector256.ShiftRightLogical(value.AsByte(), shiftCount).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector256.ShiftRightLogical(value.AsUInt16(), shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return RiscVVector256.ShiftRightLogical(value.AsUInt32(), shiftCount).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return RiscVVector256.ShiftRightLogical(value.AsUInt64(), shiftCount).As<ulong, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Avx2.ShiftRightLogical(value.AsUInt16(), (byte)shiftCount).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return Avx2.ShiftRightLogical(value.AsUInt32(), (byte)shiftCount).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return Avx2.ShiftRightLogical(value.AsUInt64(), (byte)shiftCount).As<ulong, T>();
			}
			return Create(Vector128.ShiftRightLogical(value._lower, shiftCount), Vector128.ShiftRightLogical(value._upper, shiftCount));
		}

		/// <summary>One bit per element, set when the most significant bit of the element is set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint ExtractMostSignificantBits<T>(this Vector256<T> vector)
		{
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float) || typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return (uint)Avx.MoveMask(vector.AsSingle());
				if (typeof(T) == typeof(double) || typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return (uint)Avx.MoveMask(vector.AsDouble());
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return (uint)Avx2.MoveMask(vector.AsByte());
			}
			return Vector128.ExtractMostSignificantBits(vector._lower) | (Vector128.ExtractMostSignificantBits(vector._upper) << Vector128<T>.Count);
		}

		// ---- comparison ----

		/// <summary>Compares element by element: all bits of an element of the result are set where the comparison holds, and none where it does not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Equals<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(float)) return RiscVVector256.CompareEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.CompareEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return RiscVVector256.CompareEqual(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return RiscVVector256.CompareEqual(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return RiscVVector256.CompareEqual(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return RiscVVector256.CompareEqual(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.CompareEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.CompareEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return Avx2.CompareEqual(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Avx2.CompareEqual(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint)) return Avx2.CompareEqual(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong)) return Avx2.CompareEqual(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			return Create(Vector128.Equals(left._lower, right._lower), Vector128.Equals(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> GreaterThan<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector256.CompareGreaterThan(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector256.CompareGreaterThan(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector256.CompareGreaterThan(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector256.CompareGreaterThan(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector256.CompareGreaterThan(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector256.CompareGreaterThan(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector256.CompareGreaterThan(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector256.CompareGreaterThan(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector256.CompareGreaterThan(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.CompareGreaterThan(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.CompareGreaterThan(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.CompareGreaterThan(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return Avx2.CompareGreaterThan(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(short)) return Avx2.CompareGreaterThan(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(int)) return Avx2.CompareGreaterThan(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(byte)) return Avx2.CompareGreaterThan(Avx2.Xor(left.AsSByte(), Vector256.Create(sbyte.MinValue)), Avx2.Xor(right.AsSByte(), Vector256.Create(sbyte.MinValue))).As<sbyte, T>();
				if (typeof(T) == typeof(ushort)) return Avx2.CompareGreaterThan(Avx2.Xor(left.AsInt16(), Vector256.Create(short.MinValue)), Avx2.Xor(right.AsInt16(), Vector256.Create(short.MinValue))).As<short, T>();
				if (typeof(T) == typeof(uint)) return Avx2.CompareGreaterThan(Avx2.Xor(left.AsInt32(), Vector256.Create(int.MinValue)), Avx2.Xor(right.AsInt32(), Vector256.Create(int.MinValue))).As<int, T>();
				if (typeof(T) == typeof(long)) return Avx2.CompareGreaterThan(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return Avx2.CompareGreaterThan(Avx2.Xor(left.AsInt64(), Vector256.Create(long.MinValue)), Avx2.Xor(right.AsInt64(), Vector256.Create(long.MinValue))).As<long, T>();
			}
			return Create(Vector128.GreaterThan(left._lower, right._lower), Vector128.GreaterThan(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> GreaterThanOrEqual<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.CompareGreaterThanOrEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.CompareGreaterThanOrEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.CompareGreaterThanOrEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				return OnesComplement(GreaterThan(right, left));
			}
			return Create(Vector128.GreaterThanOrEqual(left._lower, right._lower), Vector128.GreaterThanOrEqual(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> LessThan<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector256.CompareGreaterThan(right.AsSByte(), left.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector256.CompareGreaterThan(right.AsByte(), left.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector256.CompareGreaterThan(right.AsInt16(), left.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector256.CompareGreaterThan(right.AsUInt16(), left.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector256.CompareGreaterThan(right.AsInt32(), left.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector256.CompareGreaterThan(right.AsUInt32(), left.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector256.CompareGreaterThan(right.AsInt64(), left.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector256.CompareGreaterThan(right.AsUInt64(), left.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector256.CompareGreaterThan(right.AsSingle(), left.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.CompareGreaterThan(right.AsDouble(), left.AsDouble()).As<double, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.CompareLessThan(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.CompareLessThan(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				return GreaterThan(right, left);
			}
			return Create(Vector128.LessThan(left._lower, right._lower), Vector128.LessThan(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> LessThanOrEqual<T>(Vector256<T> left, Vector256<T> right)
		{
			if (RiscVVector256.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsSByte(), left.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsByte(), left.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsInt16(), left.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsUInt16(), left.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsInt32(), left.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsUInt32(), left.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsInt64(), left.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsUInt64(), left.AsUInt64()).As<ulong, T>();
				if (typeof(T) == typeof(float)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsSingle(), left.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return RiscVVector256.CompareGreaterThanOrEqual(right.AsDouble(), left.AsDouble()).As<double, T>();
			}
			if (Avx.IsSupported)
			{
				if (typeof(T) == typeof(float)) return Avx.CompareLessThanOrEqual(left.AsSingle(), right.AsSingle()).As<float, T>();
				if (typeof(T) == typeof(double)) return Avx.CompareLessThanOrEqual(left.AsDouble(), right.AsDouble()).As<double, T>();
			}
			if (Avx2.IsSupported)
			{
				return OnesComplement(GreaterThan(left, right));
			}
			return Create(Vector128.LessThanOrEqual(left._lower, right._lower), Vector128.LessThanOrEqual(left._upper, right._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsNaN<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return OnesComplement(Equals(vector, vector));
			return default;
		}

		/// <summary>All bits set for the elements whose sign bit is set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsNegative<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(vector.AsInt32(), default).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(vector.AsInt64(), default).As<long, T>();
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return default;
			return LessThan(vector, default);
		}

		/// <summary>All bits of the vector are set: the result of a comparison that holds for every element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static bool AllSet<T>(Vector256<T> mask) => Vector128.AllSet(mask._lower) && Vector128.AllSet(mask._upper);

		/// <summary>Some bit of the vector is set: the result of a comparison that holds for at least one element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static bool AnySet<T>(Vector256<T> mask) => Vector128.AnySet(mask._lower) || Vector128.AnySet(mask._upper);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(Equals(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(Equals(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(GreaterThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(GreaterThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(GreaterThanOrEqual(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(GreaterThanOrEqual(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(LessThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(LessThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(LessThanOrEqual(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(LessThanOrEqual(left, right));

		// ---- rounding and conversion ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> Floor(Vector256<float> vector)
		{
			if (Avx.IsSupported) return Avx.Floor(vector);
			return Create(Vector128.Floor(vector._lower), Vector128.Floor(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> Floor(Vector256<double> vector)
		{
			if (Avx.IsSupported) return Avx.Floor(vector);
			return Create(Vector128.Floor(vector._lower), Vector128.Floor(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> Ceiling(Vector256<float> vector)
		{
			if (Avx.IsSupported) return Avx.Ceiling(vector);
			return Create(Vector128.Ceiling(vector._lower), Vector128.Ceiling(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> Ceiling(Vector256<double> vector)
		{
			if (Avx.IsSupported) return Avx.Ceiling(vector);
			return Create(Vector128.Ceiling(vector._lower), Vector128.Ceiling(vector._upper));
		}

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> Round(Vector256<float> vector)
		{
			if (Avx.IsSupported) return Avx.RoundToNearestInteger(vector);
			return Create(Vector128.Round(vector._lower), Vector128.Round(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> Round(Vector256<double> vector)
		{
			if (Avx.IsSupported) return Avx.RoundToNearestInteger(vector);
			return Create(Vector128.Round(vector._lower), Vector128.Round(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> Truncate(Vector256<float> vector)
		{
			if (Avx.IsSupported) return Avx.RoundToZero(vector);
			return Create(Vector128.Truncate(vector._lower), Vector128.Truncate(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> Truncate(Vector256<double> vector)
		{
			if (Avx.IsSupported) return Avx.RoundToZero(vector);
			return Create(Vector128.Truncate(vector._lower), Vector128.Truncate(vector._upper));
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> ConvertToInt32(Vector256<float> vector)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.ConvertToInt32(vector);
			if (Avx.IsSupported)
			{
				// as Vector128.ConvertToInt32 with SSE2: int.MaxValue above the range and 0 for NaN, where the instruction gives int.MinValue
				Vector256<float> converted = Avx.ConvertToVector256Int32WithTruncation(vector).AsSingle();
				Vector256<float> above = Avx.CompareGreaterThanOrEqual(vector, Vector256.Create(2147483648f));
				Vector256<float> number = Avx.CompareEqual(vector, vector);
				return Avx.And(Avx.Xor(converted, above), number).AsInt32();
			}
			return Create(Vector128.ConvertToInt32(vector._lower), Vector128.ConvertToInt32(vector._upper));
		}

		/// <summary>Converts with the instruction of the CPU, which is faster than <see cref="ConvertToInt32(Vector256{float})"/> and differs from it for values out of range and NaN: on x86 they become int.MinValue. Deviation from .NET: that is also the result where no instruction is used.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> ConvertToInt32Native(Vector256<float> vector)
		{
			if (RiscVVector256.IsSupported)
			{
				// int.MinValue, which x86 gives, is put in the place of values out of range and NaN
				Vector256<float> inRange = BitwiseAnd(GreaterThanOrEqual(vector, Vector256.Create(-2147483648f)), LessThan(vector, Vector256.Create(2147483648f)));
				return ConditionalSelect(inRange.AsInt32(), RiscVVector256.ConvertToInt32(vector), Vector256.Create(int.MinValue));
			}
			if (Avx.IsSupported) return Avx.ConvertToVector256Int32WithTruncation(vector);
			return Create(Vector128.ConvertToInt32Native(vector._lower), Vector128.ConvertToInt32Native(vector._upper));
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> ConvertToUInt32(Vector256<float> vector)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.ConvertToUInt32(vector);
			return Create(Vector128.ConvertToUInt32(vector._lower), Vector128.ConvertToUInt32(vector._upper));
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<long> ConvertToInt64(Vector256<double> vector)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.ConvertToInt64(vector);
			return Create(Vector128.ConvertToInt64(vector._lower), Vector128.ConvertToInt64(vector._upper));
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ulong> ConvertToUInt64(Vector256<double> vector)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.ConvertToUInt64(vector);
			return Create(Vector128.ConvertToUInt64(vector._lower), Vector128.ConvertToUInt64(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> ConvertToSingle(Vector256<int> vector)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.ConvertToSingle(vector);
			if (Avx.IsSupported) return Avx.ConvertToVector256Single(vector);
			return Create(Vector128.ConvertToSingle(vector._lower), Vector128.ConvertToSingle(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> ConvertToSingle(Vector256<uint> vector)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.ConvertToSingle(vector);
			return Create(Vector128.ConvertToSingle(vector._lower), Vector128.ConvertToSingle(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> ConvertToDouble(Vector256<long> vector)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.ConvertToDouble(vector);
			return Create(Vector128.ConvertToDouble(vector._lower), Vector128.ConvertToDouble(vector._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> ConvertToDouble(Vector256<ulong> vector)
		{
			if (RiscVVector256.IsSupported) return RiscVVector256.ConvertToDouble(vector);
			return Create(Vector128.ConvertToDouble(vector._lower), Vector128.ConvertToDouble(vector._upper));
		}

		// ---- shuffle ----

		/// <summary>Picks the elements of the result by index; an index out of range gives 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<sbyte> Shuffle(Vector256<sbyte> vector, Vector256<sbyte> indices)
		{
			Vector256<sbyte> result = default;
			for (int i = 0; i < Vector256<sbyte>.Count; i++)
			{
				ulong index = (ulong)((sbyte*)&indices)[i];
				if (index < (ulong)Vector256<sbyte>.Count) ((sbyte*)&result)[i] = ((sbyte*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<byte> Shuffle(Vector256<byte> vector, Vector256<byte> indices)
		{
			Vector256<byte> result = default;
			for (int i = 0; i < Vector256<byte>.Count; i++)
			{
				ulong index = (ulong)((byte*)&indices)[i];
				if (index < (ulong)Vector256<byte>.Count) ((byte*)&result)[i] = ((byte*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<short> Shuffle(Vector256<short> vector, Vector256<short> indices)
		{
			Vector256<short> result = default;
			for (int i = 0; i < Vector256<short>.Count; i++)
			{
				ulong index = (ulong)((short*)&indices)[i];
				if (index < (ulong)Vector256<short>.Count) ((short*)&result)[i] = ((short*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ushort> Shuffle(Vector256<ushort> vector, Vector256<ushort> indices)
		{
			Vector256<ushort> result = default;
			for (int i = 0; i < Vector256<ushort>.Count; i++)
			{
				ulong index = (ulong)((ushort*)&indices)[i];
				if (index < (ulong)Vector256<ushort>.Count) ((ushort*)&result)[i] = ((ushort*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> Shuffle(Vector256<int> vector, Vector256<int> indices)
		{
			Vector256<int> result = default;
			for (int i = 0; i < Vector256<int>.Count; i++)
			{
				ulong index = (ulong)((int*)&indices)[i];
				if (index < (ulong)Vector256<int>.Count) ((int*)&result)[i] = ((int*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> Shuffle(Vector256<uint> vector, Vector256<uint> indices)
		{
			Vector256<uint> result = default;
			for (int i = 0; i < Vector256<uint>.Count; i++)
			{
				ulong index = (ulong)((uint*)&indices)[i];
				if (index < (ulong)Vector256<uint>.Count) ((uint*)&result)[i] = ((uint*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<long> Shuffle(Vector256<long> vector, Vector256<long> indices)
		{
			Vector256<long> result = default;
			for (int i = 0; i < Vector256<long>.Count; i++)
			{
				ulong index = (ulong)((long*)&indices)[i];
				if (index < (ulong)Vector256<long>.Count) ((long*)&result)[i] = ((long*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ulong> Shuffle(Vector256<ulong> vector, Vector256<ulong> indices)
		{
			Vector256<ulong> result = default;
			for (int i = 0; i < Vector256<ulong>.Count; i++)
			{
				ulong index = (ulong)((ulong*)&indices)[i];
				if (index < (ulong)Vector256<ulong>.Count) ((ulong*)&result)[i] = ((ulong*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> Shuffle(Vector256<float> vector, Vector256<int> indices)
		{
			Vector256<float> result = default;
			for (int i = 0; i < Vector256<float>.Count; i++)
			{
				ulong index = (ulong)((int*)&indices)[i];
				if (index < (ulong)Vector256<float>.Count) ((float*)&result)[i] = ((float*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> Shuffle(Vector256<double> vector, Vector256<long> indices)
		{
			Vector256<double> result = default;
			for (int i = 0; i < Vector256<double>.Count; i++)
			{
				ulong index = (ulong)((long*)&indices)[i];
				if (index < (ulong)Vector256<double>.Count) ((double*)&result)[i] = ((double*)&vector)[index];
			}
			return result;
		}

		// ---- System.Numerics.Vector<T> ----

		/// <summary>The vector as a Vector&lt;T&gt;; when that is narrower, it holds the lower half.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> AsVector<T>(this Vector256<T> value) => *(Vector<T>*)&value;

		/// <summary>A Vector&lt;T&gt; as a 256 bit vector; when it is narrower, the elements added are 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> AsVector256<T>(this Vector<T> value)
		{
			// by the size of Vector<T>, not by IsHardwareAccelerated: a build can have one without the other
			if (Vector<byte>.Count == 32) return *(Vector256<T>*)&value;
			return Create(value.AsVector128(), default);
		}
	}
}
