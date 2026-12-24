using System.Numerics;
using System.Runtime.CompilerServices;
using IL2X;
using IL2X.Runtime;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// Operations on <see cref="Vector256{T}"/>, a vector of 256 bits. Most are carried out on the two 128 bit halves.
	///
	/// How vector code is compiled on the Java target:
	///  - <c>IsHardwareAccelerated</c> and the <c>IsSupported</c> of the hardware intrinsics classes are false,
	///    and with <c>Count</c> and 'typeof(T) == typeof(float)' they are constants. The compiler evaluates them
	///    while it lowers IL, and the side of a branch that is not taken is never compiled.
	///  - Every operation is plain code, element by element (<see cref="Scalar{T}"/>): the class files of this
	///    target have no vector instructions.
	///  - The results are those of the other targets; where .NET leaves a result to the CPU, the documentation
	///    of the member says what it is here.
	/// </summary>
	public static unsafe partial class Vector256
	{
		/// <summary>Always false on the Java target.</summary>
		public static extern bool IsHardwareAccelerated { [RuntimeIntrinsic(RuntimeIntrinsics.Vector256IsHardwareAccelerated)] get; }

		// ---- reinterpretation ----

		/// <summary>The same bits as a vector of another element type.</summary>
		public static Vector256<TTo> As<TFrom, TTo>(this Vector256<TFrom> vector) => vector.Cast<TTo>();

		public static Vector256<sbyte> AsSByte<T>(this Vector256<T> vector) => vector.Cast<sbyte>();

		public static Vector256<byte> AsByte<T>(this Vector256<T> vector) => vector.Cast<byte>();

		public static Vector256<short> AsInt16<T>(this Vector256<T> vector) => vector.Cast<short>();

		public static Vector256<ushort> AsUInt16<T>(this Vector256<T> vector) => vector.Cast<ushort>();

		public static Vector256<int> AsInt32<T>(this Vector256<T> vector) => vector.Cast<int>();

		public static Vector256<uint> AsUInt32<T>(this Vector256<T> vector) => vector.Cast<uint>();

		public static Vector256<long> AsInt64<T>(this Vector256<T> vector) => vector.Cast<long>();

		public static Vector256<ulong> AsUInt64<T>(this Vector256<T> vector) => vector.Cast<ulong>();

		public static Vector256<float> AsSingle<T>(this Vector256<T> vector) => vector.Cast<float>();

		public static Vector256<double> AsDouble<T>(this Vector256<T> vector) => vector.Cast<double>();

		// ---- creation ----

		/// <summary>A vector with all elements set to the same value.</summary>
		public static Vector256<T> Create<T>(T value)
		{
			return Create(Vector128.Create(value), Vector128.Create(value));
		}

		public static Vector256<sbyte> Create(sbyte value) => Create<sbyte>(value);

		public static Vector256<byte> Create(byte value) => Create<byte>(value);

		public static Vector256<short> Create(short value) => Create<short>(value);

		public static Vector256<ushort> Create(ushort value) => Create<ushort>(value);

		public static Vector256<int> Create(int value) => Create<int>(value);

		public static Vector256<uint> Create(uint value) => Create<uint>(value);

		public static Vector256<long> Create(long value) => Create<long>(value);

		public static Vector256<ulong> Create(ulong value) => Create<ulong>(value);

		public static Vector256<float> Create(float value) => Create<float>(value);

		public static Vector256<double> Create(double value) => Create<double>(value);

		public static Vector256<sbyte> Create(sbyte e0, sbyte e1, sbyte e2, sbyte e3, sbyte e4, sbyte e5, sbyte e6, sbyte e7, sbyte e8, sbyte e9, sbyte e10, sbyte e11, sbyte e12, sbyte e13, sbyte e14, sbyte e15, sbyte e16, sbyte e17, sbyte e18, sbyte e19, sbyte e20, sbyte e21, sbyte e22, sbyte e23, sbyte e24, sbyte e25, sbyte e26, sbyte e27, sbyte e28, sbyte e29, sbyte e30, sbyte e31) => Create(Vector128.Create(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15), Vector128.Create(e16, e17, e18, e19, e20, e21, e22, e23, e24, e25, e26, e27, e28, e29, e30, e31));

		public static Vector256<byte> Create(byte e0, byte e1, byte e2, byte e3, byte e4, byte e5, byte e6, byte e7, byte e8, byte e9, byte e10, byte e11, byte e12, byte e13, byte e14, byte e15, byte e16, byte e17, byte e18, byte e19, byte e20, byte e21, byte e22, byte e23, byte e24, byte e25, byte e26, byte e27, byte e28, byte e29, byte e30, byte e31) => Create(Vector128.Create(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15), Vector128.Create(e16, e17, e18, e19, e20, e21, e22, e23, e24, e25, e26, e27, e28, e29, e30, e31));

		public static Vector256<short> Create(short e0, short e1, short e2, short e3, short e4, short e5, short e6, short e7, short e8, short e9, short e10, short e11, short e12, short e13, short e14, short e15) => Create(Vector128.Create(e0, e1, e2, e3, e4, e5, e6, e7), Vector128.Create(e8, e9, e10, e11, e12, e13, e14, e15));

		public static Vector256<ushort> Create(ushort e0, ushort e1, ushort e2, ushort e3, ushort e4, ushort e5, ushort e6, ushort e7, ushort e8, ushort e9, ushort e10, ushort e11, ushort e12, ushort e13, ushort e14, ushort e15) => Create(Vector128.Create(e0, e1, e2, e3, e4, e5, e6, e7), Vector128.Create(e8, e9, e10, e11, e12, e13, e14, e15));

		public static Vector256<int> Create(int e0, int e1, int e2, int e3, int e4, int e5, int e6, int e7) => Create(Vector128.Create(e0, e1, e2, e3), Vector128.Create(e4, e5, e6, e7));

		public static Vector256<uint> Create(uint e0, uint e1, uint e2, uint e3, uint e4, uint e5, uint e6, uint e7) => Create(Vector128.Create(e0, e1, e2, e3), Vector128.Create(e4, e5, e6, e7));

		public static Vector256<long> Create(long e0, long e1, long e2, long e3) => Create(Vector128.Create(e0, e1), Vector128.Create(e2, e3));

		public static Vector256<ulong> Create(ulong e0, ulong e1, ulong e2, ulong e3) => Create(Vector128.Create(e0, e1), Vector128.Create(e2, e3));

		public static Vector256<float> Create(float e0, float e1, float e2, float e3, float e4, float e5, float e6, float e7) => Create(Vector128.Create(e0, e1, e2, e3), Vector128.Create(e4, e5, e6, e7));

		public static Vector256<double> Create(double e0, double e1, double e2, double e3) => Create(Vector128.Create(e0, e1), Vector128.Create(e2, e3));

		/// <summary>A vector made of two halves.</summary>
		public static Vector256<T> Create<T>(Vector128<T> lower, Vector128<T> upper)
		{
			return new Vector256<T>(lower, upper);
		}

		/// <summary>A vector with the first element set to a value and all others zero.</summary>
		public static Vector256<T> CreateScalar<T>(T value)
		{
			Vector256<T> result = default;
			result.Set<T>(0, value);
			return result;
		}

		public static Vector256<T> CreateScalarUnsafe<T>(T value) => CreateScalar(value);

		/// <summary>A vector whose elements are start, start + step, start + 2 * step and so on.</summary>
		public static Vector256<T> CreateSequence<T>(T start, T step)
		{
			Vector256<T> result = default;
			for (int i = 0; i < Vector256<T>.Count; i++) result.Set<T>(i, Scalar<T>.Add(start, Scalar<T>.Multiply(Scalar<T>.FromInt32(i), step)));
			return result;
		}

		public static Vector256<T> Create<T>(T[] values) => Create(values, 0);

		public static Vector256<T> Create<T>(T[] values, int index)
		{
			if (values == null) throw new NullReferenceException();
			if ((uint)index > (uint)values.Length || values.Length - index < Vector256<T>.Count) throw new ArgumentOutOfRangeException("index");
			return FromArray(values, index);
		}

		public static Vector256<T> Create<T>(ReadOnlySpan<T> values)
		{
			if (values.Length < Vector256<T>.Count) throw new ArgumentOutOfRangeException("values");
			return FromSpan(values);
		}

		// ---- arrays and spans ----
		// Element by element: an array is no memory a vector can be read from in one piece on this target.

		internal static Vector256<T> FromArray<T>(T[] values, int index)
		{
			Vector256<T> result = default;
			for (int i = 0; i < Vector256<T>.Count; i++) result.Set<T>(i, values[index + i]);
			return result;
		}

		internal static Vector256<T> FromSpan<T>(ReadOnlySpan<T> values)
		{
			Vector256<T> result = default;
			for (int i = 0; i < Vector256<T>.Count; i++) result.Set<T>(i, values[i]);
			return result;
		}

		internal static void ToArray<T>(Vector256<T> vector, T[] destination, int index)
		{
			for (int i = 0; i < Vector256<T>.Count; i++) destination[index + i] = vector.Get<T>(i);
		}

		internal static void ToSpan<T>(Vector256<T> vector, Span<T> destination)
		{
			for (int i = 0; i < Vector256<T>.Count; i++) destination[i] = vector.Get<T>(i);
		}

		// ---- elements ----

		public static T GetElement<T>(this Vector256<T> vector, int index)
		{
			if ((uint)index >= (uint)Vector256<T>.Count) throw new ArgumentOutOfRangeException("index");
			return vector.Get<T>(index);
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		public static Vector256<T> WithElement<T>(this Vector256<T> vector, int index, T value)
		{
			if ((uint)index >= (uint)Vector256<T>.Count) throw new ArgumentOutOfRangeException("index");
			Vector256<T> result = vector;
			result.Set<T>(index, value);
			return result;
		}

		/// <summary>The first element.</summary>
		public static T ToScalar<T>(this Vector256<T> vector) => vector.Get<T>(0);

		public static Vector128<T> GetLower<T>(this Vector256<T> vector) => vector._lower;

		public static Vector128<T> GetUpper<T>(this Vector256<T> vector) => vector._upper;

		public static Vector256<T> WithLower<T>(this Vector256<T> vector, Vector128<T> value) => Create(value, vector._upper);

		public static Vector256<T> WithUpper<T>(this Vector256<T> vector, Vector128<T> value) => Create(vector._lower, value);

		/// <summary>A 512 bit vector with this vector as its lower half and zero as its upper half.</summary>
		public static Vector512<T> ToVector512<T>(this Vector256<T> vector) => Vector512.Create(vector, default);

		public static Vector512<T> ToVector512Unsafe<T>(this Vector256<T> vector) => Vector512.Create(vector, default);

		// ---- memory ----
		// The Java target: the members with a pointer are declared and are unsafe code where they are called.
		// LoadUnsafe and StoreUnsafe take a reference to an element of an array (IL2X.Runtime.ElementRefs).

		/// <summary>Reads a vector from memory, which does not have to be aligned.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector256<T> Load<T>(T* source);

		/// <summary>Deviation from .NET: the alignment of the address is not checked; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector256<T> LoadAligned<T>(T* source);

		/// <summary>
		/// The Java target: the reference has to lead to an element of an array, and the vector is read from that
		/// element on, with the bounds of the array checked.
		/// </summary>
		public static Vector256<T> LoadUnsafe<T>(ref readonly T source) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source));

		public static Vector256<T> LoadUnsafe<T>(ref readonly T source, nuint elementOffset) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source) + (int)elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Store<T>(this Vector256<T> source, T* destination);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAligned<T>(this Vector256<T> source, T* destination);

		/// <summary>The Java target: the reference has to lead to an element of an array, as for <see cref="LoadUnsafe{T}(ref readonly T)"/>.</summary>
		public static void StoreUnsafe<T>(this Vector256<T> source, ref T destination) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination));

		public static void StoreUnsafe<T>(this Vector256<T> source, ref T destination, nuint elementOffset) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination) + (int)elementOffset);

		public static void CopyTo<T>(this Vector256<T> vector, T[] destination)
		{
			CopyTo(vector, destination, 0);
		}

		public static void CopyTo<T>(this Vector256<T> vector, T[] destination, int startIndex)
		{
			if (destination == null) throw new NullReferenceException();
			if ((uint)startIndex >= (uint)destination.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (destination.Length - startIndex < Vector256<T>.Count) throw new ArgumentException("Destination is too short.");
			ToArray(vector, destination, startIndex);
		}

		public static void CopyTo<T>(this Vector256<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector256<T>.Count) throw new ArgumentException("Destination is too short.");
			ToSpan(vector, destination);
		}

		public static bool TryCopyTo<T>(this Vector256<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector256<T>.Count) return false;
			ToSpan(vector, destination);
			return true;
		}

		// ---- arithmetic ----

		public static Vector256<T> Add<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.Add(left._lower, right._lower), Vector128.Add(left._upper, right._upper));
		}

		public static Vector256<T> Subtract<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.Subtract(left._lower, right._lower), Vector128.Subtract(left._upper, right._upper));
		}

		public static Vector256<T> Multiply<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.Multiply(left._lower, right._lower), Vector128.Multiply(left._upper, right._upper));
		}

		public static Vector256<T> Multiply<T>(Vector256<T> left, T right) => Multiply(left, Create(right));

		public static Vector256<T> Multiply<T>(T left, Vector256<T> right) => Multiply(Create(left), right);

		public static Vector256<T> Divide<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.Divide(left._lower, right._lower), Vector128.Divide(left._upper, right._upper));
		}

		public static Vector256<T> Divide<T>(Vector256<T> left, T right) => Divide(left, Create(right));

		public static Vector256<T> Negate<T>(Vector256<T> value)
		{
			return Create(Vector128.Negate(value._lower), Vector128.Negate(value._upper));
		}

		/// <summary>The absolute values; like in .NET, the smallest value of a signed integer type stays what it is.</summary>
		public static Vector256<T> Abs<T>(Vector256<T> value)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			return Create(Vector128.Abs(value._lower), Vector128.Abs(value._upper));
		}

		public static Vector256<T> Sqrt<T>(Vector256<T> value)
		{
			return Create(Vector128.Sqrt(value._lower), Vector128.Sqrt(value._upper));
		}

		/// <summary>The sum of all elements. The elements are added in pairs, (e0 + e1) + (e2 + e3), with the halves of wider vectors added last: the order in which .NET adds them on the CPUs it has vector instructions for. It is the same in every SIMD level, so the rounding of floating point sums does not depend on the level.</summary>
		public static T Sum<T>(Vector256<T> vector) => Scalar<T>.Add(Vector128.Sum(vector._lower), Vector128.Sum(vector._upper));

		/// <summary>The sum of the products of the elements, added in the order of <see cref="Sum{T}(Vector256{T})"/>.</summary>
		public static T Dot<T>(Vector256<T> left, Vector256<T> right) => Sum(Multiply(left, right));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements. For floating point numbers this is the IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0.</summary>
		public static Vector256<T> Min<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.Min(left._lower, right._lower), Vector128.Min(left._upper, right._upper));
		}

		/// <summary>The larger elements. For floating point numbers this is the IEEE 754 maximum, like Math.Max: NaN wins and +0 is larger than -0.</summary>
		public static Vector256<T> Max<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.Max(left._lower, right._lower), Vector128.Max(left._upper, right._upper));
		}

		/// <summary>'left &lt; right ? left : right' for every element, which is what the minimum instruction of x86 computes. Deviation from .NET, where the result for NaN and zeros of different sign depends on the CPU: it is the same on every target here.</summary>
		public static Vector256<T> MinNative<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.MinNative(left._lower, right._lower), Vector128.MinNative(left._upper, right._upper));
		}

		/// <summary>'left &gt; right ? left : right' for every element; see <see cref="MinNative{T}(Vector256{T}, Vector256{T})"/>.</summary>
		public static Vector256<T> MaxNative<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.MaxNative(left._lower, right._lower), Vector128.MaxNative(left._upper, right._upper));
		}

		public static Vector256<T> Clamp<T>(Vector256<T> value, Vector256<T> min, Vector256<T> max) => Min(Max(value, min), max);

		// ---- bits ----

		public static Vector256<T> BitwiseAnd<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.BitwiseAnd(left._lower, right._lower), Vector128.BitwiseAnd(left._upper, right._upper));
		}

		public static Vector256<T> BitwiseOr<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.BitwiseOr(left._lower, right._lower), Vector128.BitwiseOr(left._upper, right._upper));
		}

		public static Vector256<T> Xor<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.Xor(left._lower, right._lower), Vector128.Xor(left._upper, right._upper));
		}

		/// <summary>left &amp; ~right</summary>
		public static Vector256<T> AndNot<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.AndNot(left._lower, right._lower), Vector128.AndNot(left._upper, right._upper));
		}

		public static Vector256<T> OnesComplement<T>(Vector256<T> vector)
		{
			return Create(Vector128.OnesComplement(vector._lower), Vector128.OnesComplement(vector._upper));
		}

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		public static Vector256<T> ConditionalSelect<T>(Vector256<T> condition, Vector256<T> left, Vector256<T> right) => BitwiseOr(BitwiseAnd(left, condition), AndNot(right, condition));

		/// <summary>Shifts the bits of every element; like in .NET, only as many bits of the count are used as it takes to shift an element.</summary>
		public static Vector256<T> ShiftLeft<T>(Vector256<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			return Create(Vector128.ShiftLeft(value._lower, shiftCount), Vector128.ShiftLeft(value._upper, shiftCount));
		}

		/// <summary>Shifts like the &gt;&gt; operator of the element type does: signed elements keep their sign.</summary>
		public static Vector256<T> ShiftRightArithmetic<T>(Vector256<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			return Create(Vector128.ShiftRightArithmetic(value._lower, shiftCount), Vector128.ShiftRightArithmetic(value._upper, shiftCount));
		}

		public static Vector256<T> ShiftRightLogical<T>(Vector256<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			return Create(Vector128.ShiftRightLogical(value._lower, shiftCount), Vector128.ShiftRightLogical(value._upper, shiftCount));
		}

		/// <summary>One bit per element, set when the most significant bit of the element is set.</summary>
		public static uint ExtractMostSignificantBits<T>(this Vector256<T> vector)
		{
			return Vector128.ExtractMostSignificantBits(vector._lower) | (Vector128.ExtractMostSignificantBits(vector._upper) << Vector128<T>.Count);
		}

		// ---- comparison ----

		/// <summary>Compares element by element: all bits of an element of the result are set where the comparison holds, and none where it does not.</summary>
		public static Vector256<T> Equals<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.Equals(left._lower, right._lower), Vector128.Equals(left._upper, right._upper));
		}

		public static Vector256<T> GreaterThan<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.GreaterThan(left._lower, right._lower), Vector128.GreaterThan(left._upper, right._upper));
		}

		public static Vector256<T> GreaterThanOrEqual<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.GreaterThanOrEqual(left._lower, right._lower), Vector128.GreaterThanOrEqual(left._upper, right._upper));
		}

		public static Vector256<T> LessThan<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.LessThan(left._lower, right._lower), Vector128.LessThan(left._upper, right._upper));
		}

		public static Vector256<T> LessThanOrEqual<T>(Vector256<T> left, Vector256<T> right)
		{
			return Create(Vector128.LessThanOrEqual(left._lower, right._lower), Vector128.LessThanOrEqual(left._upper, right._upper));
		}

		public static Vector256<T> IsNaN<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return OnesComplement(Equals(vector, vector));
			return default;
		}

		/// <summary>All bits set for the elements whose sign bit is set.</summary>
		public static Vector256<T> IsNegative<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(vector.AsInt32(), default).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(vector.AsInt64(), default).As<long, T>();
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return default;
			return LessThan(vector, default);
		}

		/// <summary>All bits of the vector are set: the result of a comparison that holds for every element.</summary>
		internal static bool AllSet<T>(Vector256<T> mask) => Vector128.AllSet(mask._lower) && Vector128.AllSet(mask._upper);

		/// <summary>Some bit of the vector is set: the result of a comparison that holds for at least one element.</summary>
		internal static bool AnySet<T>(Vector256<T> mask) => Vector128.AnySet(mask._lower) || Vector128.AnySet(mask._upper);

		public static bool EqualsAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(Equals(left, right));

		public static bool EqualsAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(Equals(left, right));

		public static bool GreaterThanAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(GreaterThan(left, right));

		public static bool GreaterThanAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(GreaterThan(left, right));

		public static bool GreaterThanOrEqualAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(GreaterThanOrEqual(left, right));

		public static bool GreaterThanOrEqualAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(GreaterThanOrEqual(left, right));

		public static bool LessThanAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(LessThan(left, right));

		public static bool LessThanAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(LessThan(left, right));

		public static bool LessThanOrEqualAll<T>(Vector256<T> left, Vector256<T> right) => AllSet(LessThanOrEqual(left, right));

		public static bool LessThanOrEqualAny<T>(Vector256<T> left, Vector256<T> right) => AnySet(LessThanOrEqual(left, right));

		// ---- rounding and conversion ----

		public static Vector256<float> Floor(Vector256<float> vector)
		{
			return Create(Vector128.Floor(vector._lower), Vector128.Floor(vector._upper));
		}

		public static Vector256<double> Floor(Vector256<double> vector)
		{
			return Create(Vector128.Floor(vector._lower), Vector128.Floor(vector._upper));
		}

		public static Vector256<float> Ceiling(Vector256<float> vector)
		{
			return Create(Vector128.Ceiling(vector._lower), Vector128.Ceiling(vector._upper));
		}

		public static Vector256<double> Ceiling(Vector256<double> vector)
		{
			return Create(Vector128.Ceiling(vector._lower), Vector128.Ceiling(vector._upper));
		}

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		public static Vector256<float> Round(Vector256<float> vector)
		{
			return Create(Vector128.Round(vector._lower), Vector128.Round(vector._upper));
		}

		public static Vector256<double> Round(Vector256<double> vector)
		{
			return Create(Vector128.Round(vector._lower), Vector128.Round(vector._upper));
		}

		public static Vector256<float> Truncate(Vector256<float> vector)
		{
			return Create(Vector128.Truncate(vector._lower), Vector128.Truncate(vector._upper));
		}

		public static Vector256<double> Truncate(Vector256<double> vector)
		{
			return Create(Vector128.Truncate(vector._lower), Vector128.Truncate(vector._upper));
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector256<int> ConvertToInt32(Vector256<float> vector)
		{
			return Create(Vector128.ConvertToInt32(vector._lower), Vector128.ConvertToInt32(vector._upper));
		}

		/// <summary>Converts with the instruction of the CPU, which is faster than <see cref="ConvertToInt32(Vector256{float})"/> and differs from it for values out of range and NaN: on x86 they become int.MinValue. Deviation from .NET: that is also the result where no instruction is used.</summary>
		public static Vector256<int> ConvertToInt32Native(Vector256<float> vector)
		{
			return Create(Vector128.ConvertToInt32Native(vector._lower), Vector128.ConvertToInt32Native(vector._upper));
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector256<uint> ConvertToUInt32(Vector256<float> vector) => Create(Vector128.ConvertToUInt32(vector._lower), Vector128.ConvertToUInt32(vector._upper));

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector256<long> ConvertToInt64(Vector256<double> vector) => Create(Vector128.ConvertToInt64(vector._lower), Vector128.ConvertToInt64(vector._upper));

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector256<ulong> ConvertToUInt64(Vector256<double> vector) => Create(Vector128.ConvertToUInt64(vector._lower), Vector128.ConvertToUInt64(vector._upper));

		public static Vector256<float> ConvertToSingle(Vector256<int> vector)
		{
			return Create(Vector128.ConvertToSingle(vector._lower), Vector128.ConvertToSingle(vector._upper));
		}

		public static Vector256<float> ConvertToSingle(Vector256<uint> vector) => Create(Vector128.ConvertToSingle(vector._lower), Vector128.ConvertToSingle(vector._upper));

		public static Vector256<double> ConvertToDouble(Vector256<long> vector) => Create(Vector128.ConvertToDouble(vector._lower), Vector128.ConvertToDouble(vector._upper));

		public static Vector256<double> ConvertToDouble(Vector256<ulong> vector) => Create(Vector128.ConvertToDouble(vector._lower), Vector128.ConvertToDouble(vector._upper));

		// ---- shuffle ----

		/// <summary>Picks the elements of the result by index; an index out of range gives 0.</summary>
		public static Vector256<sbyte> Shuffle(Vector256<sbyte> vector, Vector256<sbyte> indices)
		{
			Vector256<sbyte> result = default;
			for (int i = 0; i < Vector256<sbyte>.Count; i++)
			{
				ulong index = (ulong)indices.Get<sbyte>(i);
				if (index < (ulong)Vector256<sbyte>.Count) result.Set<sbyte>(i, vector.Get<sbyte>((int)index));
			}
			return result;
		}

		public static Vector256<byte> Shuffle(Vector256<byte> vector, Vector256<byte> indices)
		{
			Vector256<byte> result = default;
			for (int i = 0; i < Vector256<byte>.Count; i++)
			{
				ulong index = (ulong)indices.Get<byte>(i);
				if (index < (ulong)Vector256<byte>.Count) result.Set<byte>(i, vector.Get<byte>((int)index));
			}
			return result;
		}

		public static Vector256<short> Shuffle(Vector256<short> vector, Vector256<short> indices)
		{
			Vector256<short> result = default;
			for (int i = 0; i < Vector256<short>.Count; i++)
			{
				ulong index = (ulong)indices.Get<short>(i);
				if (index < (ulong)Vector256<short>.Count) result.Set<short>(i, vector.Get<short>((int)index));
			}
			return result;
		}

		public static Vector256<ushort> Shuffle(Vector256<ushort> vector, Vector256<ushort> indices)
		{
			Vector256<ushort> result = default;
			for (int i = 0; i < Vector256<ushort>.Count; i++)
			{
				ulong index = (ulong)indices.Get<ushort>(i);
				if (index < (ulong)Vector256<ushort>.Count) result.Set<ushort>(i, vector.Get<ushort>((int)index));
			}
			return result;
		}

		public static Vector256<int> Shuffle(Vector256<int> vector, Vector256<int> indices)
		{
			Vector256<int> result = default;
			for (int i = 0; i < Vector256<int>.Count; i++)
			{
				ulong index = (ulong)indices.Get<int>(i);
				if (index < (ulong)Vector256<int>.Count) result.Set<int>(i, vector.Get<int>((int)index));
			}
			return result;
		}

		public static Vector256<uint> Shuffle(Vector256<uint> vector, Vector256<uint> indices)
		{
			Vector256<uint> result = default;
			for (int i = 0; i < Vector256<uint>.Count; i++)
			{
				ulong index = (ulong)indices.Get<uint>(i);
				if (index < (ulong)Vector256<uint>.Count) result.Set<uint>(i, vector.Get<uint>((int)index));
			}
			return result;
		}

		public static Vector256<long> Shuffle(Vector256<long> vector, Vector256<long> indices)
		{
			Vector256<long> result = default;
			for (int i = 0; i < Vector256<long>.Count; i++)
			{
				ulong index = (ulong)indices.Get<long>(i);
				if (index < (ulong)Vector256<long>.Count) result.Set<long>(i, vector.Get<long>((int)index));
			}
			return result;
		}

		public static Vector256<ulong> Shuffle(Vector256<ulong> vector, Vector256<ulong> indices)
		{
			Vector256<ulong> result = default;
			for (int i = 0; i < Vector256<ulong>.Count; i++)
			{
				ulong index = (ulong)indices.Get<ulong>(i);
				if (index < (ulong)Vector256<ulong>.Count) result.Set<ulong>(i, vector.Get<ulong>((int)index));
			}
			return result;
		}

		public static Vector256<float> Shuffle(Vector256<float> vector, Vector256<int> indices)
		{
			Vector256<float> result = default;
			for (int i = 0; i < Vector256<float>.Count; i++)
			{
				ulong index = (ulong)indices.Get<int>(i);
				if (index < (ulong)Vector256<float>.Count) result.Set<float>(i, vector.Get<float>((int)index));
			}
			return result;
		}

		public static Vector256<double> Shuffle(Vector256<double> vector, Vector256<long> indices)
		{
			Vector256<double> result = default;
			for (int i = 0; i < Vector256<double>.Count; i++)
			{
				ulong index = (ulong)indices.Get<long>(i);
				if (index < (ulong)Vector256<double>.Count) result.Set<double>(i, vector.Get<double>((int)index));
			}
			return result;
		}

		// ---- System.Numerics.Vector<T> ----

		/// <summary>The vector as a Vector&lt;T&gt;; when that is narrower, it holds the lower half.</summary>
		public static Vector<T> AsVector<T>(this Vector256<T> value) => new Vector<T>(value._lower);

		/// <summary>A Vector&lt;T&gt; as a 256 bit vector; when it is narrower, the elements added are 0.</summary>
		public static Vector256<T> AsVector256<T>(this Vector<T> value)
		{
			return Create(value.AsVector128(), default);
		}
	}
}
