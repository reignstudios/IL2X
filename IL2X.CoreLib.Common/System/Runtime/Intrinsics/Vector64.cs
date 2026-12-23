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
	public static unsafe partial class Vector64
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

		// ---- arithmetic ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Add<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Add(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Subtract<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Subtract(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Multiply<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Multiply(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Multiply<T>(Vector64<T> left, T right) => Multiply(left, Create(right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Multiply<T>(T left, Vector64<T> right) => Multiply(Create(left), right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Divide<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Divide(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Divide<T>(Vector64<T> left, T right) => Divide(left, Create(right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Negate<T>(Vector64<T> value)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Negate(((T*)&value)[i]);
			return result;
		}

		/// <summary>The absolute values; like in .NET, the smallest value of a signed integer type stays what it is.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Abs<T>(Vector64<T> value)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Abs(((T*)&value)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Sqrt<T>(Vector64<T> value)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Sqrt(((T*)&value)[i]);
			return result;
		}

		/// <summary>The sum of all elements, added in pairs like <see cref="Vector128.Sum{T}(Vector128{T})"/> adds them: (e0 + e1) + (e2 + e3). A vector of one element is that element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Sum<T>(Vector64<T> vector)
		{
			T* elements = (T*)&vector;
			if (Vector64<T>.Count == 1) return elements[0];
			T result = Scalar<T>.Add(elements[0], elements[1]);
			for (int i = 2; i < Vector64<T>.Count; i += 2) result = Scalar<T>.Add(result, Scalar<T>.Add(elements[i], elements[i + 1]));
			return result;
		}

		/// <summary>The sum of the products of the elements, added in the order of <see cref="Sum{T}(Vector64{T})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Dot<T>(Vector64<T> left, Vector64<T> right) => Sum(Multiply(left, right));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements. For floating point numbers this is the IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Min<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Min(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		/// <summary>The larger elements. For floating point numbers this is the IEEE 754 maximum, like Math.Max: NaN wins and +0 is larger than -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Max<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Max(((T*)&left)[i], ((T*)&right)[i]);
			return result;
		}

		/// <summary>'left &lt; right ? left : right' for every element. Deviation from .NET, where the result for NaN and zeros of different sign depends on the CPU: it is the same on every target here, and the same as <see cref="Vector128.MinNative{T}(Vector128{T}, Vector128{T})"/> gives.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> MinNative<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(LessThan(left, right), left, right);
			return Min(left, right);
		}

		/// <summary>'left &gt; right ? left : right' for every element; see <see cref="MinNative{T}(Vector64{T}, Vector64{T})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> MaxNative<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(GreaterThan(left, right), left, right);
			return Max(left, right);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Clamp<T>(Vector64<T> value, Vector64<T> min, Vector64<T> max) => Min(Max(value, min), max);

		// ---- bits ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> BitwiseAnd<T>(Vector64<T> left, Vector64<T> right) => new Vector64<T>(left._value & right._value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> BitwiseOr<T>(Vector64<T> left, Vector64<T> right) => new Vector64<T>(left._value | right._value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Xor<T>(Vector64<T> left, Vector64<T> right) => new Vector64<T>(left._value ^ right._value);

		/// <summary>left &amp; ~right</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> AndNot<T>(Vector64<T> left, Vector64<T> right) => new Vector64<T>(left._value & ~right._value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> OnesComplement<T>(Vector64<T> vector) => new Vector64<T>(~vector._value);

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> ConditionalSelect<T>(Vector64<T> condition, Vector64<T> left, Vector64<T> right) => new Vector64<T>((left._value & condition._value) | (right._value & ~condition._value));

		/// <summary>Shifts the bits of every element; like in .NET, only as many bits of the count are used as it takes to shift an element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> ShiftLeft<T>(Vector64<T> value, int shiftCount)
		{
			shiftCount &= sizeof(T) * 8 - 1;
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.ShiftLeft(((T*)&value)[i], shiftCount);
			return result;
		}

		/// <summary>Shifts like the &gt;&gt; operator of the element type does: signed elements keep their sign.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> ShiftRightArithmetic<T>(Vector64<T> value, int shiftCount)
		{
			shiftCount &= sizeof(T) * 8 - 1;
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.ShiftRightArithmetic(((T*)&value)[i], shiftCount);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> ShiftRightLogical<T>(Vector64<T> value, int shiftCount)
		{
			shiftCount &= sizeof(T) * 8 - 1;
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.ShiftRightLogical(((T*)&value)[i], shiftCount);
			return result;
		}

		/// <summary>One bit per element, set when the most significant bit of the element is set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint ExtractMostSignificantBits<T>(this Vector64<T> vector)
		{
			uint result = 0;
			for (int i = 0; i < Vector64<T>.Count; i++)
			{
				if (Scalar<T>.IsSignBitSet(((T*)&vector)[i])) result |= 1u << i;
			}
			return result;
		}

		// ---- comparison ----

		/// <summary>Compares element by element: all bits of an element of the result are set where the comparison holds, and none where it does not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> Equals<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Equals(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> GreaterThan<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.GreaterThan(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> GreaterThanOrEqual<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.GreaterThanOrEqual(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> LessThan<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.LessThan(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> LessThanOrEqual<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.LessThanOrEqual(((T*)&left)[i], ((T*)&right)[i]) ? Scalar<T>.AllBitsSet : default!;
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> IsNaN<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return OnesComplement(Equals(vector, vector));
			return default;
		}

		/// <summary>All bits set for the elements whose sign bit is set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> IsNegative<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(vector.AsInt32(), default).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(vector.AsInt64(), default).As<long, T>();
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return default;
			return LessThan(vector, default);
		}

		/// <summary>All bits of the vector are set: the result of a comparison that holds for every element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static bool AllSet<T>(Vector64<T> mask) => mask._value == ulong.MaxValue;

		/// <summary>Some bit of the vector is set: the result of a comparison that holds for at least one element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static bool AnySet<T>(Vector64<T> mask) => mask._value != 0;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(Equals(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(Equals(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(GreaterThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(GreaterThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(GreaterThanOrEqual(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(GreaterThanOrEqual(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(LessThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(LessThan(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(LessThanOrEqual(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(LessThanOrEqual(left, right));

		// ---- rounding and conversion ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> Floor(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) ((float*)&result)[i] = MathF.Floor(((float*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<double> Floor(Vector64<double> vector) => CreateScalar(Math.Floor(vector.ToScalar()));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> Ceiling(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) ((float*)&result)[i] = MathF.Ceiling(((float*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<double> Ceiling(Vector64<double> vector) => CreateScalar(Math.Ceiling(vector.ToScalar()));

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> Round(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) ((float*)&result)[i] = MathF.Round(((float*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<double> Round(Vector64<double> vector) => CreateScalar(Math.Round(vector.ToScalar()));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> Truncate(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) ((float*)&result)[i] = MathF.Truncate(((float*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<double> Truncate(Vector64<double> vector) => CreateScalar(Math.Truncate(vector.ToScalar()));

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<int> ConvertToInt32(Vector64<float> vector)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++) ((int*)&result)[i] = Saturating.ToInt32(((float*)&vector)[i]);
			return result;
		}

		/// <summary>Values out of range and NaN become int.MinValue, as with the instruction of x86. Deviation from .NET, where the result for them depends on the CPU: it is the same on every target here, and the same as <see cref="Vector128.ConvertToInt32Native(Vector128{float})"/> gives.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<int> ConvertToInt32Native(Vector64<float> vector)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++) ((int*)&result)[i] = Saturating.ToInt32Native(((float*)&vector)[i]);
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<uint> ConvertToUInt32(Vector64<float> vector)
		{
			Vector64<uint> result = default;
			for (int i = 0; i < Vector64<uint>.Count; i++) ((uint*)&result)[i] = Saturating.ToUInt32(((float*)&vector)[i]);
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<long> ConvertToInt64(Vector64<double> vector) => CreateScalar(Saturating.ToInt64(vector.ToScalar()));

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<ulong> ConvertToUInt64(Vector64<double> vector) => CreateScalar(Saturating.ToUInt64(vector.ToScalar()));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> ConvertToSingle(Vector64<int> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) ((float*)&result)[i] = (float)((int*)&vector)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> ConvertToSingle(Vector64<uint> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) ((float*)&result)[i] = (float)((uint*)&vector)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<double> ConvertToDouble(Vector64<long> vector) => CreateScalar((double)vector.ToScalar());

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<double> ConvertToDouble(Vector64<ulong> vector) => CreateScalar((double)vector.ToScalar());

		// ---- shuffle ----

		/// <summary>Picks the elements of the result by index; an index out of range gives 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<sbyte> Shuffle(Vector64<sbyte> vector, Vector64<sbyte> indices)
		{
			Vector64<sbyte> result = default;
			for (int i = 0; i < Vector64<sbyte>.Count; i++)
			{
				ulong index = (ulong)((sbyte*)&indices)[i];
				if (index < (ulong)Vector64<sbyte>.Count) ((sbyte*)&result)[i] = ((sbyte*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<byte> Shuffle(Vector64<byte> vector, Vector64<byte> indices)
		{
			Vector64<byte> result = default;
			for (int i = 0; i < Vector64<byte>.Count; i++)
			{
				ulong index = (ulong)((byte*)&indices)[i];
				if (index < (ulong)Vector64<byte>.Count) ((byte*)&result)[i] = ((byte*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<short> Shuffle(Vector64<short> vector, Vector64<short> indices)
		{
			Vector64<short> result = default;
			for (int i = 0; i < Vector64<short>.Count; i++)
			{
				ulong index = (ulong)((short*)&indices)[i];
				if (index < (ulong)Vector64<short>.Count) ((short*)&result)[i] = ((short*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<ushort> Shuffle(Vector64<ushort> vector, Vector64<ushort> indices)
		{
			Vector64<ushort> result = default;
			for (int i = 0; i < Vector64<ushort>.Count; i++)
			{
				ulong index = (ulong)((ushort*)&indices)[i];
				if (index < (ulong)Vector64<ushort>.Count) ((ushort*)&result)[i] = ((ushort*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<int> Shuffle(Vector64<int> vector, Vector64<int> indices)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++)
			{
				ulong index = (ulong)((int*)&indices)[i];
				if (index < (ulong)Vector64<int>.Count) ((int*)&result)[i] = ((int*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<uint> Shuffle(Vector64<uint> vector, Vector64<uint> indices)
		{
			Vector64<uint> result = default;
			for (int i = 0; i < Vector64<uint>.Count; i++)
			{
				ulong index = (ulong)((uint*)&indices)[i];
				if (index < (ulong)Vector64<uint>.Count) ((uint*)&result)[i] = ((uint*)&vector)[index];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<float> Shuffle(Vector64<float> vector, Vector64<int> indices)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++)
			{
				ulong index = (ulong)((int*)&indices)[i];
				if (index < (ulong)Vector64<float>.Count) ((float*)&result)[i] = ((float*)&vector)[index];
			}
			return result;
		}
	}
}
