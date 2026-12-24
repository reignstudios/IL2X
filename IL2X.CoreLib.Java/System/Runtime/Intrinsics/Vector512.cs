using System.Numerics;
using System.Runtime.CompilerServices;
using IL2X;
using IL2X.Runtime;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// Operations on <see cref="Vector512{T}"/>, a vector of 512 bits. Most are carried out on the two 256 bit
	/// halves. See <see cref="Vector128"/> for how vector code is compiled.
	/// </summary>
	public static unsafe partial class Vector512
	{
		/// <summary>Always false on the Java target.</summary>
		public static extern bool IsHardwareAccelerated { [RuntimeIntrinsic(RuntimeIntrinsics.Vector512IsHardwareAccelerated)] get; }

		// ---- reinterpretation ----

		/// <summary>The same bits as a vector of another element type.</summary>
		public static Vector512<TTo> As<TFrom, TTo>(this Vector512<TFrom> vector) => vector.Cast<TTo>();

		public static Vector512<sbyte> AsSByte<T>(this Vector512<T> vector) => vector.Cast<sbyte>();

		public static Vector512<byte> AsByte<T>(this Vector512<T> vector) => vector.Cast<byte>();

		public static Vector512<short> AsInt16<T>(this Vector512<T> vector) => vector.Cast<short>();

		public static Vector512<ushort> AsUInt16<T>(this Vector512<T> vector) => vector.Cast<ushort>();

		public static Vector512<int> AsInt32<T>(this Vector512<T> vector) => vector.Cast<int>();

		public static Vector512<uint> AsUInt32<T>(this Vector512<T> vector) => vector.Cast<uint>();

		public static Vector512<long> AsInt64<T>(this Vector512<T> vector) => vector.Cast<long>();

		public static Vector512<ulong> AsUInt64<T>(this Vector512<T> vector) => vector.Cast<ulong>();

		public static Vector512<float> AsSingle<T>(this Vector512<T> vector) => vector.Cast<float>();

		public static Vector512<double> AsDouble<T>(this Vector512<T> vector) => vector.Cast<double>();

		// ---- creation ----

		/// <summary>A vector with all elements set to the same value.</summary>
		public static Vector512<T> Create<T>(T value)
		{
			return Create(Vector256.Create(value), Vector256.Create(value));
		}

		public static Vector512<sbyte> Create(sbyte value) => Create<sbyte>(value);

		public static Vector512<byte> Create(byte value) => Create<byte>(value);

		public static Vector512<short> Create(short value) => Create<short>(value);

		public static Vector512<ushort> Create(ushort value) => Create<ushort>(value);

		public static Vector512<int> Create(int value) => Create<int>(value);

		public static Vector512<uint> Create(uint value) => Create<uint>(value);

		public static Vector512<long> Create(long value) => Create<long>(value);

		public static Vector512<ulong> Create(ulong value) => Create<ulong>(value);

		public static Vector512<float> Create(float value) => Create<float>(value);

		public static Vector512<double> Create(double value) => Create<double>(value);

		public static Vector512<sbyte> Create(sbyte e0, sbyte e1, sbyte e2, sbyte e3, sbyte e4, sbyte e5, sbyte e6, sbyte e7, sbyte e8, sbyte e9, sbyte e10, sbyte e11, sbyte e12, sbyte e13, sbyte e14, sbyte e15, sbyte e16, sbyte e17, sbyte e18, sbyte e19, sbyte e20, sbyte e21, sbyte e22, sbyte e23, sbyte e24, sbyte e25, sbyte e26, sbyte e27, sbyte e28, sbyte e29, sbyte e30, sbyte e31, sbyte e32, sbyte e33, sbyte e34, sbyte e35, sbyte e36, sbyte e37, sbyte e38, sbyte e39, sbyte e40, sbyte e41, sbyte e42, sbyte e43, sbyte e44, sbyte e45, sbyte e46, sbyte e47, sbyte e48, sbyte e49, sbyte e50, sbyte e51, sbyte e52, sbyte e53, sbyte e54, sbyte e55, sbyte e56, sbyte e57, sbyte e58, sbyte e59, sbyte e60, sbyte e61, sbyte e62, sbyte e63) => Create(Vector256.Create(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15, e16, e17, e18, e19, e20, e21, e22, e23, e24, e25, e26, e27, e28, e29, e30, e31), Vector256.Create(e32, e33, e34, e35, e36, e37, e38, e39, e40, e41, e42, e43, e44, e45, e46, e47, e48, e49, e50, e51, e52, e53, e54, e55, e56, e57, e58, e59, e60, e61, e62, e63));

		public static Vector512<byte> Create(byte e0, byte e1, byte e2, byte e3, byte e4, byte e5, byte e6, byte e7, byte e8, byte e9, byte e10, byte e11, byte e12, byte e13, byte e14, byte e15, byte e16, byte e17, byte e18, byte e19, byte e20, byte e21, byte e22, byte e23, byte e24, byte e25, byte e26, byte e27, byte e28, byte e29, byte e30, byte e31, byte e32, byte e33, byte e34, byte e35, byte e36, byte e37, byte e38, byte e39, byte e40, byte e41, byte e42, byte e43, byte e44, byte e45, byte e46, byte e47, byte e48, byte e49, byte e50, byte e51, byte e52, byte e53, byte e54, byte e55, byte e56, byte e57, byte e58, byte e59, byte e60, byte e61, byte e62, byte e63) => Create(Vector256.Create(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15, e16, e17, e18, e19, e20, e21, e22, e23, e24, e25, e26, e27, e28, e29, e30, e31), Vector256.Create(e32, e33, e34, e35, e36, e37, e38, e39, e40, e41, e42, e43, e44, e45, e46, e47, e48, e49, e50, e51, e52, e53, e54, e55, e56, e57, e58, e59, e60, e61, e62, e63));

		public static Vector512<short> Create(short e0, short e1, short e2, short e3, short e4, short e5, short e6, short e7, short e8, short e9, short e10, short e11, short e12, short e13, short e14, short e15, short e16, short e17, short e18, short e19, short e20, short e21, short e22, short e23, short e24, short e25, short e26, short e27, short e28, short e29, short e30, short e31) => Create(Vector256.Create(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15), Vector256.Create(e16, e17, e18, e19, e20, e21, e22, e23, e24, e25, e26, e27, e28, e29, e30, e31));

		public static Vector512<ushort> Create(ushort e0, ushort e1, ushort e2, ushort e3, ushort e4, ushort e5, ushort e6, ushort e7, ushort e8, ushort e9, ushort e10, ushort e11, ushort e12, ushort e13, ushort e14, ushort e15, ushort e16, ushort e17, ushort e18, ushort e19, ushort e20, ushort e21, ushort e22, ushort e23, ushort e24, ushort e25, ushort e26, ushort e27, ushort e28, ushort e29, ushort e30, ushort e31) => Create(Vector256.Create(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15), Vector256.Create(e16, e17, e18, e19, e20, e21, e22, e23, e24, e25, e26, e27, e28, e29, e30, e31));

		public static Vector512<int> Create(int e0, int e1, int e2, int e3, int e4, int e5, int e6, int e7, int e8, int e9, int e10, int e11, int e12, int e13, int e14, int e15) => Create(Vector256.Create(e0, e1, e2, e3, e4, e5, e6, e7), Vector256.Create(e8, e9, e10, e11, e12, e13, e14, e15));

		public static Vector512<uint> Create(uint e0, uint e1, uint e2, uint e3, uint e4, uint e5, uint e6, uint e7, uint e8, uint e9, uint e10, uint e11, uint e12, uint e13, uint e14, uint e15) => Create(Vector256.Create(e0, e1, e2, e3, e4, e5, e6, e7), Vector256.Create(e8, e9, e10, e11, e12, e13, e14, e15));

		public static Vector512<long> Create(long e0, long e1, long e2, long e3, long e4, long e5, long e6, long e7) => Create(Vector256.Create(e0, e1, e2, e3), Vector256.Create(e4, e5, e6, e7));

		public static Vector512<ulong> Create(ulong e0, ulong e1, ulong e2, ulong e3, ulong e4, ulong e5, ulong e6, ulong e7) => Create(Vector256.Create(e0, e1, e2, e3), Vector256.Create(e4, e5, e6, e7));

		public static Vector512<float> Create(float e0, float e1, float e2, float e3, float e4, float e5, float e6, float e7, float e8, float e9, float e10, float e11, float e12, float e13, float e14, float e15) => Create(Vector256.Create(e0, e1, e2, e3, e4, e5, e6, e7), Vector256.Create(e8, e9, e10, e11, e12, e13, e14, e15));

		public static Vector512<double> Create(double e0, double e1, double e2, double e3, double e4, double e5, double e6, double e7) => Create(Vector256.Create(e0, e1, e2, e3), Vector256.Create(e4, e5, e6, e7));

		/// <summary>A vector made of two halves.</summary>
		public static Vector512<T> Create<T>(Vector256<T> lower, Vector256<T> upper)
		{
			return new Vector512<T>(lower, upper);
		}

		/// <summary>A vector with the first element set to a value and all others zero.</summary>
		public static Vector512<T> CreateScalar<T>(T value)
		{
			Vector512<T> result = default;
			result.Set<T>(0, value);
			return result;
		}

		public static Vector512<T> CreateScalarUnsafe<T>(T value) => CreateScalar(value);

		/// <summary>A vector whose elements are start, start + step, start + 2 * step and so on.</summary>
		public static Vector512<T> CreateSequence<T>(T start, T step)
		{
			Vector512<T> result = default;
			for (int i = 0; i < Vector512<T>.Count; i++) result.Set<T>(i, Scalar<T>.Add(start, Scalar<T>.Multiply(Scalar<T>.FromInt32(i), step)));
			return result;
		}

		public static Vector512<T> Create<T>(T[] values) => Create(values, 0);

		public static Vector512<T> Create<T>(T[] values, int index)
		{
			if (values == null) throw new NullReferenceException();
			if ((uint)index > (uint)values.Length || values.Length - index < Vector512<T>.Count) throw new ArgumentOutOfRangeException("index");
			return FromArray(values, index);
		}

		public static Vector512<T> Create<T>(ReadOnlySpan<T> values)
		{
			if (values.Length < Vector512<T>.Count) throw new ArgumentOutOfRangeException("values");
			return FromSpan(values);
		}

		// ---- arrays and spans ----
		// Element by element: an array is no memory a vector can be read from in one piece on this target.

		internal static Vector512<T> FromArray<T>(T[] values, int index)
		{
			Vector512<T> result = default;
			for (int i = 0; i < Vector512<T>.Count; i++) result.Set<T>(i, values[index + i]);
			return result;
		}

		internal static Vector512<T> FromSpan<T>(ReadOnlySpan<T> values)
		{
			Vector512<T> result = default;
			for (int i = 0; i < Vector512<T>.Count; i++) result.Set<T>(i, values[i]);
			return result;
		}

		internal static void ToArray<T>(Vector512<T> vector, T[] destination, int index)
		{
			for (int i = 0; i < Vector512<T>.Count; i++) destination[index + i] = vector.Get<T>(i);
		}

		internal static void ToSpan<T>(Vector512<T> vector, Span<T> destination)
		{
			for (int i = 0; i < Vector512<T>.Count; i++) destination[i] = vector.Get<T>(i);
		}

		// ---- elements ----

		public static T GetElement<T>(this Vector512<T> vector, int index)
		{
			if ((uint)index >= (uint)Vector512<T>.Count) throw new ArgumentOutOfRangeException("index");
			return vector.Get<T>(index);
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		public static Vector512<T> WithElement<T>(this Vector512<T> vector, int index, T value)
		{
			if ((uint)index >= (uint)Vector512<T>.Count) throw new ArgumentOutOfRangeException("index");
			Vector512<T> result = vector;
			result.Set<T>(index, value);
			return result;
		}

		/// <summary>The first element.</summary>
		public static T ToScalar<T>(this Vector512<T> vector) => vector.Get<T>(0);

		public static Vector256<T> GetLower<T>(this Vector512<T> vector) => vector._lower;

		public static Vector256<T> GetUpper<T>(this Vector512<T> vector) => vector._upper;

		public static Vector512<T> WithLower<T>(this Vector512<T> vector, Vector256<T> value) => Create(value, vector._upper);

		public static Vector512<T> WithUpper<T>(this Vector512<T> vector, Vector256<T> value) => Create(vector._lower, value);

		// ---- memory ----
		// The Java target: the members with a pointer are declared and are unsafe code where they are called.
		// LoadUnsafe and StoreUnsafe take a reference to an element of an array (IL2X.Runtime.ElementRefs).

		/// <summary>Reads a vector from memory, which does not have to be aligned.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector512<T> Load<T>(T* source);

		/// <summary>Deviation from .NET: the alignment of the address is not checked; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector512<T> LoadAligned<T>(T* source);

		/// <summary>
		/// The Java target: the reference has to lead to an element of an array, and the vector is read from that
		/// element on, with the bounds of the array checked.
		/// </summary>
		public static Vector512<T> LoadUnsafe<T>(ref readonly T source) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source));

		public static Vector512<T> LoadUnsafe<T>(ref readonly T source, nuint elementOffset) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source) + (int)elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Store<T>(this Vector512<T> source, T* destination);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAligned<T>(this Vector512<T> source, T* destination);

		/// <summary>The Java target: the reference has to lead to an element of an array, as for <see cref="LoadUnsafe{T}(ref readonly T)"/>.</summary>
		public static void StoreUnsafe<T>(this Vector512<T> source, ref T destination) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination));

		public static void StoreUnsafe<T>(this Vector512<T> source, ref T destination, nuint elementOffset) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination) + (int)elementOffset);

		public static void CopyTo<T>(this Vector512<T> vector, T[] destination)
		{
			CopyTo(vector, destination, 0);
		}

		public static void CopyTo<T>(this Vector512<T> vector, T[] destination, int startIndex)
		{
			if (destination == null) throw new NullReferenceException();
			if ((uint)startIndex >= (uint)destination.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (destination.Length - startIndex < Vector512<T>.Count) throw new ArgumentException("Destination is too short.");
			ToArray(vector, destination, startIndex);
		}

		public static void CopyTo<T>(this Vector512<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector512<T>.Count) throw new ArgumentException("Destination is too short.");
			ToSpan(vector, destination);
		}

		public static bool TryCopyTo<T>(this Vector512<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector512<T>.Count) return false;
			ToSpan(vector, destination);
			return true;
		}

		// ---- arithmetic ----

		public static Vector512<T> Add<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.Add(left._lower, right._lower), Vector256.Add(left._upper, right._upper));
		}

		public static Vector512<T> Subtract<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.Subtract(left._lower, right._lower), Vector256.Subtract(left._upper, right._upper));
		}

		public static Vector512<T> Multiply<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.Multiply(left._lower, right._lower), Vector256.Multiply(left._upper, right._upper));
		}

		public static Vector512<T> Multiply<T>(Vector512<T> left, T right) => Multiply(left, Create(right));

		public static Vector512<T> Multiply<T>(T left, Vector512<T> right) => Multiply(Create(left), right);

		public static Vector512<T> Divide<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.Divide(left._lower, right._lower), Vector256.Divide(left._upper, right._upper));
		}

		public static Vector512<T> Divide<T>(Vector512<T> left, T right) => Divide(left, Create(right));

		public static Vector512<T> Negate<T>(Vector512<T> value)
		{
			return Create(Vector256.Negate(value._lower), Vector256.Negate(value._upper));
		}

		/// <summary>The absolute values; like in .NET, the smallest value of a signed integer type stays what it is.</summary>
		public static Vector512<T> Abs<T>(Vector512<T> value)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			return Create(Vector256.Abs(value._lower), Vector256.Abs(value._upper));
		}

		public static Vector512<T> Sqrt<T>(Vector512<T> value)
		{
			return Create(Vector256.Sqrt(value._lower), Vector256.Sqrt(value._upper));
		}

		/// <summary>The sum of all elements. The elements are added in pairs, (e0 + e1) + (e2 + e3), with the halves of wider vectors added last: the order in which .NET adds them on the CPUs it has vector instructions for. It is the same in every SIMD level, so the rounding of floating point sums does not depend on the level.</summary>
		public static T Sum<T>(Vector512<T> vector) => Scalar<T>.Add(Vector256.Sum(vector._lower), Vector256.Sum(vector._upper));

		/// <summary>The sum of the products of the elements, added in the order of <see cref="Sum{T}(Vector512{T})"/>.</summary>
		public static T Dot<T>(Vector512<T> left, Vector512<T> right) => Sum(Multiply(left, right));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements. For floating point numbers this is the IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0.</summary>
		public static Vector512<T> Min<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.Min(left._lower, right._lower), Vector256.Min(left._upper, right._upper));
		}

		/// <summary>The larger elements. For floating point numbers this is the IEEE 754 maximum, like Math.Max: NaN wins and +0 is larger than -0.</summary>
		public static Vector512<T> Max<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.Max(left._lower, right._lower), Vector256.Max(left._upper, right._upper));
		}

		/// <summary>'left &lt; right ? left : right' for every element, which is what the minimum instruction of x86 computes. Deviation from .NET, where the result for NaN and zeros of different sign depends on the CPU: it is the same on every target here.</summary>
		public static Vector512<T> MinNative<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.MinNative(left._lower, right._lower), Vector256.MinNative(left._upper, right._upper));
		}

		/// <summary>'left &gt; right ? left : right' for every element; see <see cref="MinNative{T}(Vector512{T}, Vector512{T})"/>.</summary>
		public static Vector512<T> MaxNative<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.MaxNative(left._lower, right._lower), Vector256.MaxNative(left._upper, right._upper));
		}

		public static Vector512<T> Clamp<T>(Vector512<T> value, Vector512<T> min, Vector512<T> max) => Min(Max(value, min), max);

		// ---- bits ----

		public static Vector512<T> BitwiseAnd<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.BitwiseAnd(left._lower, right._lower), Vector256.BitwiseAnd(left._upper, right._upper));
		}

		public static Vector512<T> BitwiseOr<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.BitwiseOr(left._lower, right._lower), Vector256.BitwiseOr(left._upper, right._upper));
		}

		public static Vector512<T> Xor<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.Xor(left._lower, right._lower), Vector256.Xor(left._upper, right._upper));
		}

		/// <summary>left &amp; ~right</summary>
		public static Vector512<T> AndNot<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.AndNot(left._lower, right._lower), Vector256.AndNot(left._upper, right._upper));
		}

		public static Vector512<T> OnesComplement<T>(Vector512<T> vector)
		{
			return Create(Vector256.OnesComplement(vector._lower), Vector256.OnesComplement(vector._upper));
		}

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		public static Vector512<T> ConditionalSelect<T>(Vector512<T> condition, Vector512<T> left, Vector512<T> right)
		{
			// one instruction: 0xCA is the truth table of 'condition ? left : right'
			return BitwiseOr(BitwiseAnd(left, condition), AndNot(right, condition));
		}

		/// <summary>Shifts the bits of every element; like in .NET, only as many bits of the count are used as it takes to shift an element.</summary>
		public static Vector512<T> ShiftLeft<T>(Vector512<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			return Create(Vector256.ShiftLeft(value._lower, shiftCount), Vector256.ShiftLeft(value._upper, shiftCount));
		}

		/// <summary>Shifts like the &gt;&gt; operator of the element type does: signed elements keep their sign.</summary>
		public static Vector512<T> ShiftRightArithmetic<T>(Vector512<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			return Create(Vector256.ShiftRightArithmetic(value._lower, shiftCount), Vector256.ShiftRightArithmetic(value._upper, shiftCount));
		}

		public static Vector512<T> ShiftRightLogical<T>(Vector512<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			return Create(Vector256.ShiftRightLogical(value._lower, shiftCount), Vector256.ShiftRightLogical(value._upper, shiftCount));
		}

		/// <summary>One bit per element, set when the most significant bit of the element is set.</summary>
		public static ulong ExtractMostSignificantBits<T>(this Vector512<T> vector)
		{
			return Vector256.ExtractMostSignificantBits(vector._lower) | ((ulong)Vector256.ExtractMostSignificantBits(vector._upper) << Vector256<T>.Count);
		}

		// ---- comparison ----

		/// <summary>Compares element by element: all bits of an element of the result are set where the comparison holds, and none where it does not.</summary>
		public static Vector512<T> Equals<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.Equals(left._lower, right._lower), Vector256.Equals(left._upper, right._upper));
		}

		public static Vector512<T> GreaterThan<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.GreaterThan(left._lower, right._lower), Vector256.GreaterThan(left._upper, right._upper));
		}

		public static Vector512<T> GreaterThanOrEqual<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.GreaterThanOrEqual(left._lower, right._lower), Vector256.GreaterThanOrEqual(left._upper, right._upper));
		}

		public static Vector512<T> LessThan<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.LessThan(left._lower, right._lower), Vector256.LessThan(left._upper, right._upper));
		}

		public static Vector512<T> LessThanOrEqual<T>(Vector512<T> left, Vector512<T> right)
		{
			return Create(Vector256.LessThanOrEqual(left._lower, right._lower), Vector256.LessThanOrEqual(left._upper, right._upper));
		}

		public static Vector512<T> IsNaN<T>(Vector512<T> vector)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return OnesComplement(Equals(vector, vector));
			return default;
		}

		/// <summary>All bits set for the elements whose sign bit is set.</summary>
		public static Vector512<T> IsNegative<T>(Vector512<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(vector.AsInt32(), default).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(vector.AsInt64(), default).As<long, T>();
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return default;
			return LessThan(vector, default);
		}

		/// <summary>All bits of the vector are set: the result of a comparison that holds for every element.</summary>
		internal static bool AllSet<T>(Vector512<T> mask)
		{
			return Vector256.AllSet(mask._lower) && Vector256.AllSet(mask._upper);
		}

		/// <summary>Some bit of the vector is set: the result of a comparison that holds for at least one element.</summary>
		internal static bool AnySet<T>(Vector512<T> mask)
		{
			return Vector256.AnySet(mask._lower) || Vector256.AnySet(mask._upper);
		}

		public static bool EqualsAll<T>(Vector512<T> left, Vector512<T> right) => AllSet(Equals(left, right));

		public static bool EqualsAny<T>(Vector512<T> left, Vector512<T> right) => AnySet(Equals(left, right));

		public static bool GreaterThanAll<T>(Vector512<T> left, Vector512<T> right) => AllSet(GreaterThan(left, right));

		public static bool GreaterThanAny<T>(Vector512<T> left, Vector512<T> right) => AnySet(GreaterThan(left, right));

		public static bool GreaterThanOrEqualAll<T>(Vector512<T> left, Vector512<T> right) => AllSet(GreaterThanOrEqual(left, right));

		public static bool GreaterThanOrEqualAny<T>(Vector512<T> left, Vector512<T> right) => AnySet(GreaterThanOrEqual(left, right));

		public static bool LessThanAll<T>(Vector512<T> left, Vector512<T> right) => AllSet(LessThan(left, right));

		public static bool LessThanAny<T>(Vector512<T> left, Vector512<T> right) => AnySet(LessThan(left, right));

		public static bool LessThanOrEqualAll<T>(Vector512<T> left, Vector512<T> right) => AllSet(LessThanOrEqual(left, right));

		public static bool LessThanOrEqualAny<T>(Vector512<T> left, Vector512<T> right) => AnySet(LessThanOrEqual(left, right));

		// ---- rounding and conversion ----

		public static Vector512<float> Floor(Vector512<float> vector)
		{
			return Create(Vector256.Floor(vector._lower), Vector256.Floor(vector._upper));
		}

		public static Vector512<double> Floor(Vector512<double> vector)
		{
			return Create(Vector256.Floor(vector._lower), Vector256.Floor(vector._upper));
		}

		public static Vector512<float> Ceiling(Vector512<float> vector)
		{
			return Create(Vector256.Ceiling(vector._lower), Vector256.Ceiling(vector._upper));
		}

		public static Vector512<double> Ceiling(Vector512<double> vector)
		{
			return Create(Vector256.Ceiling(vector._lower), Vector256.Ceiling(vector._upper));
		}

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		public static Vector512<float> Round(Vector512<float> vector)
		{
			return Create(Vector256.Round(vector._lower), Vector256.Round(vector._upper));
		}

		public static Vector512<double> Round(Vector512<double> vector)
		{
			return Create(Vector256.Round(vector._lower), Vector256.Round(vector._upper));
		}

		public static Vector512<float> Truncate(Vector512<float> vector)
		{
			return Create(Vector256.Truncate(vector._lower), Vector256.Truncate(vector._upper));
		}

		public static Vector512<double> Truncate(Vector512<double> vector)
		{
			return Create(Vector256.Truncate(vector._lower), Vector256.Truncate(vector._upper));
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector512<int> ConvertToInt32(Vector512<float> vector) => Create(Vector256.ConvertToInt32(vector._lower), Vector256.ConvertToInt32(vector._upper));

		/// <summary>Converts with the instruction of the CPU, which is faster than <see cref="ConvertToInt32(Vector512{float})"/> and differs from it for values out of range and NaN: on x86 they become int.MinValue. Deviation from .NET: that is also the result where no instruction is used.</summary>
		public static Vector512<int> ConvertToInt32Native(Vector512<float> vector)
		{
			return Create(Vector256.ConvertToInt32Native(vector._lower), Vector256.ConvertToInt32Native(vector._upper));
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector512<uint> ConvertToUInt32(Vector512<float> vector) => Create(Vector256.ConvertToUInt32(vector._lower), Vector256.ConvertToUInt32(vector._upper));

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector512<long> ConvertToInt64(Vector512<double> vector) => Create(Vector256.ConvertToInt64(vector._lower), Vector256.ConvertToInt64(vector._upper));

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector512<ulong> ConvertToUInt64(Vector512<double> vector) => Create(Vector256.ConvertToUInt64(vector._lower), Vector256.ConvertToUInt64(vector._upper));

		public static Vector512<float> ConvertToSingle(Vector512<int> vector)
		{
			return Create(Vector256.ConvertToSingle(vector._lower), Vector256.ConvertToSingle(vector._upper));
		}

		public static Vector512<float> ConvertToSingle(Vector512<uint> vector)
		{
			return Create(Vector256.ConvertToSingle(vector._lower), Vector256.ConvertToSingle(vector._upper));
		}

		public static Vector512<double> ConvertToDouble(Vector512<long> vector)
		{
			return Create(Vector256.ConvertToDouble(vector._lower), Vector256.ConvertToDouble(vector._upper));
		}

		public static Vector512<double> ConvertToDouble(Vector512<ulong> vector)
		{
			return Create(Vector256.ConvertToDouble(vector._lower), Vector256.ConvertToDouble(vector._upper));
		}

		// ---- shuffle ----

		/// <summary>Picks the elements of the result by index; an index out of range gives 0.</summary>
		public static Vector512<sbyte> Shuffle(Vector512<sbyte> vector, Vector512<sbyte> indices)
		{
			Vector512<sbyte> result = default;
			for (int i = 0; i < Vector512<sbyte>.Count; i++)
			{
				ulong index = (ulong)indices.Get<sbyte>(i);
				if (index < (ulong)Vector512<sbyte>.Count) result.Set<sbyte>(i, vector.Get<sbyte>((int)index));
			}
			return result;
		}

		public static Vector512<byte> Shuffle(Vector512<byte> vector, Vector512<byte> indices)
		{
			Vector512<byte> result = default;
			for (int i = 0; i < Vector512<byte>.Count; i++)
			{
				ulong index = (ulong)indices.Get<byte>(i);
				if (index < (ulong)Vector512<byte>.Count) result.Set<byte>(i, vector.Get<byte>((int)index));
			}
			return result;
		}

		public static Vector512<short> Shuffle(Vector512<short> vector, Vector512<short> indices)
		{
			Vector512<short> result = default;
			for (int i = 0; i < Vector512<short>.Count; i++)
			{
				ulong index = (ulong)indices.Get<short>(i);
				if (index < (ulong)Vector512<short>.Count) result.Set<short>(i, vector.Get<short>((int)index));
			}
			return result;
		}

		public static Vector512<ushort> Shuffle(Vector512<ushort> vector, Vector512<ushort> indices)
		{
			Vector512<ushort> result = default;
			for (int i = 0; i < Vector512<ushort>.Count; i++)
			{
				ulong index = (ulong)indices.Get<ushort>(i);
				if (index < (ulong)Vector512<ushort>.Count) result.Set<ushort>(i, vector.Get<ushort>((int)index));
			}
			return result;
		}

		public static Vector512<int> Shuffle(Vector512<int> vector, Vector512<int> indices)
		{
			Vector512<int> result = default;
			for (int i = 0; i < Vector512<int>.Count; i++)
			{
				ulong index = (ulong)indices.Get<int>(i);
				if (index < (ulong)Vector512<int>.Count) result.Set<int>(i, vector.Get<int>((int)index));
			}
			return result;
		}

		public static Vector512<uint> Shuffle(Vector512<uint> vector, Vector512<uint> indices)
		{
			Vector512<uint> result = default;
			for (int i = 0; i < Vector512<uint>.Count; i++)
			{
				ulong index = (ulong)indices.Get<uint>(i);
				if (index < (ulong)Vector512<uint>.Count) result.Set<uint>(i, vector.Get<uint>((int)index));
			}
			return result;
		}

		public static Vector512<long> Shuffle(Vector512<long> vector, Vector512<long> indices)
		{
			Vector512<long> result = default;
			for (int i = 0; i < Vector512<long>.Count; i++)
			{
				ulong index = (ulong)indices.Get<long>(i);
				if (index < (ulong)Vector512<long>.Count) result.Set<long>(i, vector.Get<long>((int)index));
			}
			return result;
		}

		public static Vector512<ulong> Shuffle(Vector512<ulong> vector, Vector512<ulong> indices)
		{
			Vector512<ulong> result = default;
			for (int i = 0; i < Vector512<ulong>.Count; i++)
			{
				ulong index = (ulong)indices.Get<ulong>(i);
				if (index < (ulong)Vector512<ulong>.Count) result.Set<ulong>(i, vector.Get<ulong>((int)index));
			}
			return result;
		}

		public static Vector512<float> Shuffle(Vector512<float> vector, Vector512<int> indices)
		{
			Vector512<float> result = default;
			for (int i = 0; i < Vector512<float>.Count; i++)
			{
				ulong index = (ulong)indices.Get<int>(i);
				if (index < (ulong)Vector512<float>.Count) result.Set<float>(i, vector.Get<float>((int)index));
			}
			return result;
		}

		public static Vector512<double> Shuffle(Vector512<double> vector, Vector512<long> indices)
		{
			Vector512<double> result = default;
			for (int i = 0; i < Vector512<double>.Count; i++)
			{
				ulong index = (ulong)indices.Get<long>(i);
				if (index < (ulong)Vector512<double>.Count) result.Set<double>(i, vector.Get<double>((int)index));
			}
			return result;
		}

		// ---- System.Numerics.Vector<T> ----

		/// <summary>The lower elements of the vector as a Vector&lt;T&gt;, which has 128 bits on the Java target.</summary>
		public static Vector<T> AsVector<T>(this Vector512<T> value) => new Vector<T>(value._lower._lower);

		/// <summary>A Vector&lt;T&gt; as a 512 bit vector; the elements added are 0.</summary>
		public static Vector512<T> AsVector512<T>(this Vector<T> value) => Create(value.AsVector256(), default);
	}
}
