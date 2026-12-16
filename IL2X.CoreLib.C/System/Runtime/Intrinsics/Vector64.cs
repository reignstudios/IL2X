using System.Runtime.CompilerServices;
using IL2X;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// Operations on <see cref="Vector64{T}"/>, a vector of 64 bits: 8 bytes, 2 floats, 1 double and so on.
	///
	/// Deviation from .NET: the operations are plain element by element code in every SIMD level, on ARM too,
	/// where .NET uses the 64 bit forms of NEON. The results are the same.
	/// See <see cref="Vector128"/> for how vector code is compiled.
	/// </summary>
	public static unsafe class Vector64
	{
		/// <summary>Always false: no SIMD level has vector instructions for 64 bit vectors here.</summary>
		public static extern bool IsHardwareAccelerated { [RuntimeIntrinsic(RuntimeIntrinsics.Vector64IsHardwareAccelerated)] get; }

		// ---- reinterpretation ----

		/// <summary>The same bits as a vector of another element type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<TTo> As<TFrom, TTo>(this Vector64<TFrom> vector) => *(Vector64<TTo>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<sbyte> AsSByte<T>(this Vector64<T> vector) => *(Vector64<sbyte>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<byte> AsByte<T>(this Vector64<T> vector) => *(Vector64<byte>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<short> AsInt16<T>(this Vector64<T> vector) => *(Vector64<short>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<ushort> AsUInt16<T>(this Vector64<T> vector) => *(Vector64<ushort>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<int> AsInt32<T>(this Vector64<T> vector) => *(Vector64<int>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<uint> AsUInt32<T>(this Vector64<T> vector) => *(Vector64<uint>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<long> AsInt64<T>(this Vector64<T> vector) => *(Vector64<long>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<ulong> AsUInt64<T>(this Vector64<T> vector) => *(Vector64<ulong>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> AsSingle<T>(this Vector64<T> vector) => *(Vector64<float>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<double> AsDouble<T>(this Vector64<T> vector) => *(Vector64<double>*)&vector;

		// ---- creation ----

		/// <summary>A vector with all elements set to the same value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Create<T>(T value)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = value;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<sbyte> Create(sbyte value) => Create<sbyte>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<byte> Create(byte value) => Create<byte>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<short> Create(short value) => Create<short>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<ushort> Create(ushort value) => Create<ushort>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<int> Create(int value) => Create<int>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<uint> Create(uint value) => Create<uint>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<long> Create(long value) => Create<long>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<ulong> Create(ulong value) => Create<ulong>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> Create(float value) => Create<float>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<double> Create(double value) => Create<double>(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<sbyte> Create(sbyte e0, sbyte e1, sbyte e2, sbyte e3, sbyte e4, sbyte e5, sbyte e6, sbyte e7)
		{
			Vector64<sbyte> result = default;
			sbyte* elements = (sbyte*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			elements[4] = e4; elements[5] = e5; elements[6] = e6; elements[7] = e7;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<byte> Create(byte e0, byte e1, byte e2, byte e3, byte e4, byte e5, byte e6, byte e7)
		{
			Vector64<byte> result = default;
			byte* elements = (byte*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			elements[4] = e4; elements[5] = e5; elements[6] = e6; elements[7] = e7;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<short> Create(short e0, short e1, short e2, short e3)
		{
			Vector64<short> result = default;
			short* elements = (short*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<ushort> Create(ushort e0, ushort e1, ushort e2, ushort e3)
		{
			Vector64<ushort> result = default;
			ushort* elements = (ushort*)&result;
			elements[0] = e0; elements[1] = e1; elements[2] = e2; elements[3] = e3;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<int> Create(int e0, int e1)
		{
			Vector64<int> result = default;
			int* elements = (int*)&result;
			elements[0] = e0; elements[1] = e1;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<uint> Create(uint e0, uint e1)
		{
			Vector64<uint> result = default;
			uint* elements = (uint*)&result;
			elements[0] = e0; elements[1] = e1;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> Create(float e0, float e1)
		{
			Vector64<float> result = default;
			float* elements = (float*)&result;
			elements[0] = e0; elements[1] = e1;
			return result;
		}

		/// <summary>A vector with the first element set to a value and all others zero.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> CreateScalar<T>(T value)
		{
			Vector64<T> result = default;
			*(T*)&result = value;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> CreateScalarUnsafe<T>(T value) => CreateScalar(value);

		/// <summary>A vector whose elements are start, start + step, start + 2 * step and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> CreateSequence<T>(T start, T step)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Add(start, Scalar<T>.Multiply(Scalar<T>.FromInt32(i), step));
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Create<T>(T[] values) => Create(values, 0);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Create<T>(T[] values, int index)
		{
			if (values == null) throw new NullReferenceException();
			if ((uint)index > (uint)values.Length || values.Length - index < Vector64<T>.Count) throw new ArgumentOutOfRangeException("index");
			return LoadUnsafe(ref values[index]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Create<T>(ReadOnlySpan<T> values)
		{
			if (values.Length < Vector64<T>.Count) throw new ArgumentOutOfRangeException("values");
			return LoadUnsafe(in values[0]);
		}

		// ---- elements ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T GetElement<T>(this Vector64<T> vector, int index)
		{
			if ((uint)index >= (uint)Vector64<T>.Count) throw new ArgumentOutOfRangeException("index");
			return ((T*)&vector)[index];
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> WithElement<T>(this Vector64<T> vector, int index, T value)
		{
			if ((uint)index >= (uint)Vector64<T>.Count) throw new ArgumentOutOfRangeException("index");
			Vector64<T> result = vector;
			((T*)&result)[index] = value;
			return result;
		}

		/// <summary>The first element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T ToScalar<T>(this Vector64<T> vector) => *(T*)&vector;

		/// <summary>A 128 bit vector with this vector as its lower half and zero as its upper half.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ToVector128<T>(this Vector64<T> vector) => new Vector128<T>(vector._value, 0);

		/// <summary>Like <see cref="ToVector128{T}(Vector64{T})"/>. Deviation from .NET, which leaves the upper half undefined: here it is always 0, so that results do not depend on what happens to be in memory.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ToVector128Unsafe<T>(this Vector64<T> vector) => new Vector128<T>(vector._value, 0);

		// ---- memory ----
		// Load, LoadUnsafe, Store and StoreUnsafe work for any address, so they copy the bytes: a read or write
		// through a pointer to the vector would let the C compiler rely on an aligned address, and on asm.js such
		// a read gives the bytes at the address rounded down.

		/// <summary>Reads a vector from memory, which does not have to be aligned.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Load<T>(T* source) => Unsafe.ReadUnaligned<Vector64<T>>(source);

		/// <summary>Deviation from .NET: the alignment of the address is not checked; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> LoadAligned<T>(T* source) => *(Vector64<T>*)source;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> LoadUnsafe<T>(ref readonly T source)
		{
			fixed (T* pointer = &source) return Unsafe.ReadUnaligned<Vector64<T>>(pointer);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> LoadUnsafe<T>(ref readonly T source, nuint elementOffset)
		{
			fixed (T* pointer = &source) return Unsafe.ReadUnaligned<Vector64<T>>(pointer + elementOffset);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Store<T>(this Vector64<T> source, T* destination)
		{
			Unsafe.WriteUnaligned(destination, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreAligned<T>(this Vector64<T> source, T* destination)
		{
			*(Vector64<T>*)destination = source;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreUnsafe<T>(this Vector64<T> source, ref T destination)
		{
			fixed (T* pointer = &destination) Unsafe.WriteUnaligned(pointer, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreUnsafe<T>(this Vector64<T> source, ref T destination, nuint elementOffset)
		{
			fixed (T* pointer = &destination) Unsafe.WriteUnaligned(pointer + elementOffset, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyTo<T>(this Vector64<T> vector, T[] destination)
		{
			CopyTo(vector, destination, 0);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyTo<T>(this Vector64<T> vector, T[] destination, int startIndex)
		{
			if (destination == null) throw new NullReferenceException();
			if ((uint)startIndex >= (uint)destination.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (destination.Length - startIndex < Vector64<T>.Count) throw new ArgumentException("Destination is too short.");
			vector.StoreUnsafe(ref destination[startIndex]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyTo<T>(this Vector64<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector64<T>.Count) throw new ArgumentException("Destination is too short.");
			vector.StoreUnsafe(ref destination[0]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool TryCopyTo<T>(this Vector64<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector64<T>.Count) return false;
			vector.StoreUnsafe(ref destination[0]);
			return true;
		}
	}
}
