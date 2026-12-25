using System.Runtime.CompilerServices;
using IL2X;
using IL2X.Runtime;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// Operations on <see cref="Vector64{T}"/>, a vector of 64 bits: 8 bytes, 2 floats, 1 double and so on.
	///
	/// The operations are plain element by element code.
	/// See <see cref="Vector128"/> for how vector code is compiled.
	/// </summary>
	public static unsafe partial class Vector64
	{
		/// <summary>Always false on the Java target.</summary>
		public static extern bool IsHardwareAccelerated { [RuntimeIntrinsic(RuntimeIntrinsics.Vector64IsHardwareAccelerated)] get; }

		// ---- reinterpretation ----

		/// <summary>The same bits as a vector of another element type.</summary>
		public static Vector64<TTo> As<TFrom, TTo>(this Vector64<TFrom> vector) => vector.Cast<TTo>();

		public static Vector64<sbyte> AsSByte<T>(this Vector64<T> vector) => vector.Cast<sbyte>();

		public static Vector64<byte> AsByte<T>(this Vector64<T> vector) => vector.Cast<byte>();

		public static Vector64<short> AsInt16<T>(this Vector64<T> vector) => vector.Cast<short>();

		public static Vector64<ushort> AsUInt16<T>(this Vector64<T> vector) => vector.Cast<ushort>();

		public static Vector64<int> AsInt32<T>(this Vector64<T> vector) => vector.Cast<int>();

		public static Vector64<uint> AsUInt32<T>(this Vector64<T> vector) => vector.Cast<uint>();

		public static Vector64<long> AsInt64<T>(this Vector64<T> vector) => vector.Cast<long>();

		public static Vector64<ulong> AsUInt64<T>(this Vector64<T> vector) => vector.Cast<ulong>();

		public static Vector64<float> AsSingle<T>(this Vector64<T> vector) => vector.Cast<float>();

		public static Vector64<double> AsDouble<T>(this Vector64<T> vector) => vector.Cast<double>();

		// ---- creation ----

		/// <summary>A vector with all elements set to the same value.</summary>
		public static Vector64<T> Create<T>(T value)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, value);
			return result;
		}

		public static Vector64<sbyte> Create(sbyte value) => Create<sbyte>(value);

		public static Vector64<byte> Create(byte value) => Create<byte>(value);

		public static Vector64<short> Create(short value) => Create<short>(value);

		public static Vector64<ushort> Create(ushort value) => Create<ushort>(value);

		public static Vector64<int> Create(int value) => Create<int>(value);

		public static Vector64<uint> Create(uint value) => Create<uint>(value);

		public static Vector64<long> Create(long value) => Create<long>(value);

		public static Vector64<ulong> Create(ulong value) => Create<ulong>(value);

		public static Vector64<float> Create(float value) => Create<float>(value);

		public static Vector64<double> Create(double value) => Create<double>(value);

		public static Vector64<sbyte> Create(sbyte e0, sbyte e1, sbyte e2, sbyte e3, sbyte e4, sbyte e5, sbyte e6, sbyte e7)
		{
			Vector64<sbyte> result = default;
			result.Set<sbyte>(0, e0); result.Set<sbyte>(1, e1); result.Set<sbyte>(2, e2); result.Set<sbyte>(3, e3);
			result.Set<sbyte>(4, e4); result.Set<sbyte>(5, e5); result.Set<sbyte>(6, e6); result.Set<sbyte>(7, e7);
			return result;
		}

		public static Vector64<byte> Create(byte e0, byte e1, byte e2, byte e3, byte e4, byte e5, byte e6, byte e7)
		{
			Vector64<byte> result = default;
			result.Set<byte>(0, e0); result.Set<byte>(1, e1); result.Set<byte>(2, e2); result.Set<byte>(3, e3);
			result.Set<byte>(4, e4); result.Set<byte>(5, e5); result.Set<byte>(6, e6); result.Set<byte>(7, e7);
			return result;
		}

		public static Vector64<short> Create(short e0, short e1, short e2, short e3)
		{
			Vector64<short> result = default;
			result.Set<short>(0, e0); result.Set<short>(1, e1); result.Set<short>(2, e2); result.Set<short>(3, e3);
			return result;
		}

		public static Vector64<ushort> Create(ushort e0, ushort e1, ushort e2, ushort e3)
		{
			Vector64<ushort> result = default;
			result.Set<ushort>(0, e0); result.Set<ushort>(1, e1); result.Set<ushort>(2, e2); result.Set<ushort>(3, e3);
			return result;
		}

		public static Vector64<int> Create(int e0, int e1)
		{
			Vector64<int> result = default;
			result.Set<int>(0, e0); result.Set<int>(1, e1);
			return result;
		}

		public static Vector64<uint> Create(uint e0, uint e1)
		{
			Vector64<uint> result = default;
			result.Set<uint>(0, e0); result.Set<uint>(1, e1);
			return result;
		}

		public static Vector64<float> Create(float e0, float e1)
		{
			Vector64<float> result = default;
			result.Set<float>(0, e0); result.Set<float>(1, e1);
			return result;
		}

		/// <summary>A vector with the first element set to a value and all others zero.</summary>
		public static Vector64<T> CreateScalar<T>(T value)
		{
			Vector64<T> result = default;
			result.Set<T>(0, value);
			return result;
		}

		public static Vector64<T> CreateScalarUnsafe<T>(T value) => CreateScalar(value);

		/// <summary>A vector whose elements are start, start + step, start + 2 * step and so on.</summary>
		public static Vector64<T> CreateSequence<T>(T start, T step)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Add(start, Scalar<T>.Multiply(Scalar<T>.FromInt32(i), step)));
			return result;
		}

		public static Vector64<T> Create<T>(T[] values) => Create(values, 0);

		public static Vector64<T> Create<T>(T[] values, int index)
		{
			if (values == null) throw new NullReferenceException();
			if ((uint)index > (uint)values.Length || values.Length - index < Vector64<T>.Count) throw new ArgumentOutOfRangeException("index");
			return FromArray(values, index);
		}

		public static Vector64<T> Create<T>(ReadOnlySpan<T> values)
		{
			if (values.Length < Vector64<T>.Count) throw new ArgumentOutOfRangeException("values");
			return FromSpan(values);
		}

		// ---- arrays and spans ----
		// Element by element: an array is no memory a vector can be read from in one piece on this target.

		internal static Vector64<T> FromArray<T>(T[] values, int index)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, values[index + i]);
			return result;
		}

		internal static Vector64<T> FromSpan<T>(ReadOnlySpan<T> values)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, values[i]);
			return result;
		}

		internal static void ToArray<T>(Vector64<T> vector, T[] destination, int index)
		{
			for (int i = 0; i < Vector64<T>.Count; i++) destination[index + i] = vector.Get<T>(i);
		}

		internal static void ToSpan<T>(Vector64<T> vector, Span<T> destination)
		{
			for (int i = 0; i < Vector64<T>.Count; i++) destination[i] = vector.Get<T>(i);
		}

		// ---- elements ----

		public static T GetElement<T>(this Vector64<T> vector, int index)
		{
			if ((uint)index >= (uint)Vector64<T>.Count) throw new ArgumentOutOfRangeException("index");
			return vector.Get<T>(index);
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		public static Vector64<T> WithElement<T>(this Vector64<T> vector, int index, T value)
		{
			if ((uint)index >= (uint)Vector64<T>.Count) throw new ArgumentOutOfRangeException("index");
			Vector64<T> result = vector;
			result.Set<T>(index, value);
			return result;
		}

		/// <summary>The first element.</summary>
		public static T ToScalar<T>(this Vector64<T> vector) => vector.Get<T>(0);

		/// <summary>A 128 bit vector with this vector as its lower half and zero as its upper half.</summary>
		public static Vector128<T> ToVector128<T>(this Vector64<T> vector) => new Vector128<T>(vector._value, 0);

		/// <summary>Like <see cref="ToVector128{T}(Vector64{T})"/>. Deviation from .NET, which leaves the upper half undefined: here it is always 0, so that results do not depend on what happens to be in memory.</summary>
		public static Vector128<T> ToVector128Unsafe<T>(this Vector64<T> vector) => new Vector128<T>(vector._value, 0);

		// ---- memory ----
		// The Java target: the members with a pointer are declared and are unsafe code where they are called.
		// LoadUnsafe and StoreUnsafe take a reference to an element of an array (IL2X.Runtime.ElementRefs).

		/// <summary>Reads a vector from memory, which does not have to be aligned.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector64<T> Load<T>(T* source);

		/// <summary>Deviation from .NET: the alignment of the address is not checked; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector64<T> LoadAligned<T>(T* source);

		/// <summary>
		/// The Java target: the reference has to lead to an element of an array, and the vector is read from that
		/// element on, with the bounds of the array checked.
		/// </summary>
		public static Vector64<T> LoadUnsafe<T>(ref readonly T source) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source));

		public static Vector64<T> LoadUnsafe<T>(ref readonly T source, nuint elementOffset) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source) + (int)elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Store<T>(this Vector64<T> source, T* destination);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAligned<T>(this Vector64<T> source, T* destination);

		/// <summary>The Java target: the reference has to lead to an element of an array, as for <see cref="LoadUnsafe{T}(ref readonly T)"/>.</summary>
		public static void StoreUnsafe<T>(this Vector64<T> source, ref T destination) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination));

		public static void StoreUnsafe<T>(this Vector64<T> source, ref T destination, nuint elementOffset) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination) + (int)elementOffset);

		public static void CopyTo<T>(this Vector64<T> vector, T[] destination)
		{
			CopyTo(vector, destination, 0);
		}

		public static void CopyTo<T>(this Vector64<T> vector, T[] destination, int startIndex)
		{
			if (destination == null) throw new NullReferenceException();
			if ((uint)startIndex >= (uint)destination.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (destination.Length - startIndex < Vector64<T>.Count) throw new ArgumentException("Destination is too short.");
			ToArray(vector, destination, startIndex);
		}

		public static void CopyTo<T>(this Vector64<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector64<T>.Count) throw new ArgumentException("Destination is too short.");
			ToSpan(vector, destination);
		}

		public static bool TryCopyTo<T>(this Vector64<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector64<T>.Count) return false;
			ToSpan(vector, destination);
			return true;
		}

		// ---- arithmetic ----

		public static Vector64<T> Add<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Add(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		public static Vector64<T> Subtract<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Subtract(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		public static Vector64<T> Multiply<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Multiply(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		public static Vector64<T> Multiply<T>(Vector64<T> left, T right) => Multiply(left, Create(right));

		public static Vector64<T> Multiply<T>(T left, Vector64<T> right) => Multiply(Create(left), right);

		public static Vector64<T> Divide<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Divide(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		public static Vector64<T> Divide<T>(Vector64<T> left, T right) => Divide(left, Create(right));

		public static Vector64<T> Negate<T>(Vector64<T> value)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Negate(value.Get<T>(i)));
			return result;
		}

		/// <summary>The absolute values; like in .NET, the smallest value of a signed integer type stays what it is.</summary>
		public static Vector64<T> Abs<T>(Vector64<T> value)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Abs(value.Get<T>(i)));
			return result;
		}

		public static Vector64<T> Sqrt<T>(Vector64<T> value)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Sqrt(value.Get<T>(i)));
			return result;
		}

		/// <summary>The sum of all elements, added in pairs like <see cref="Vector128.Sum{T}(Vector128{T})"/> adds them: (e0 + e1) + (e2 + e3). A vector of one element is that element.</summary>
		public static T Sum<T>(Vector64<T> vector)
		{
			if (Vector64<T>.Count == 1) return vector.Get<T>(0);
			T result = Scalar<T>.Add(vector.Get<T>(0), vector.Get<T>(1));
			for (int i = 2; i < Vector64<T>.Count; i += 2) result = Scalar<T>.Add(result, Scalar<T>.Add(vector.Get<T>(i), vector.Get<T>(i + 1)));
			return result;
		}

		/// <summary>The sum of the products of the elements, added in the order of <see cref="Sum{T}(Vector64{T})"/>.</summary>
		public static T Dot<T>(Vector64<T> left, Vector64<T> right) => Sum(Multiply(left, right));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements. For floating point numbers this is the IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0.</summary>
		public static Vector64<T> Min<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Min(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		/// <summary>The larger elements. For floating point numbers this is the IEEE 754 maximum, like Math.Max: NaN wins and +0 is larger than -0.</summary>
		public static Vector64<T> Max<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Max(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		/// <summary>'left &lt; right ? left : right' for every element. Deviation from .NET, where the result for NaN and zeros of different sign depends on the CPU: it is the same on every target here, and the same as <see cref="Vector128.MinNative{T}(Vector128{T}, Vector128{T})"/> gives.</summary>
		public static Vector64<T> MinNative<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(LessThan(left, right), left, right);
			return Min(left, right);
		}

		/// <summary>'left &gt; right ? left : right' for every element; see <see cref="MinNative{T}(Vector64{T}, Vector64{T})"/>.</summary>
		public static Vector64<T> MaxNative<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(GreaterThan(left, right), left, right);
			return Max(left, right);
		}

		public static Vector64<T> Clamp<T>(Vector64<T> value, Vector64<T> min, Vector64<T> max) => Min(Max(value, min), max);

		// ---- bits ----

		public static Vector64<T> BitwiseAnd<T>(Vector64<T> left, Vector64<T> right) => new Vector64<T>(left._value & right._value);

		public static Vector64<T> BitwiseOr<T>(Vector64<T> left, Vector64<T> right) => new Vector64<T>(left._value | right._value);

		public static Vector64<T> Xor<T>(Vector64<T> left, Vector64<T> right) => new Vector64<T>(left._value ^ right._value);

		/// <summary>left &amp; ~right</summary>
		public static Vector64<T> AndNot<T>(Vector64<T> left, Vector64<T> right) => new Vector64<T>(left._value & ~right._value);

		public static Vector64<T> OnesComplement<T>(Vector64<T> vector) => new Vector64<T>(~vector._value);

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		public static Vector64<T> ConditionalSelect<T>(Vector64<T> condition, Vector64<T> left, Vector64<T> right) => new Vector64<T>((left._value & condition._value) | (right._value & ~condition._value));

		/// <summary>Shifts the bits of every element; like in .NET, only as many bits of the count are used as it takes to shift an element.</summary>
		public static Vector64<T> ShiftLeft<T>(Vector64<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.ShiftLeft(value.Get<T>(i), shiftCount));
			return result;
		}

		/// <summary>Shifts like the &gt;&gt; operator of the element type does: signed elements keep their sign.</summary>
		public static Vector64<T> ShiftRightArithmetic<T>(Vector64<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.ShiftRightArithmetic(value.Get<T>(i), shiftCount));
			return result;
		}

		public static Vector64<T> ShiftRightLogical<T>(Vector64<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.ShiftRightLogical(value.Get<T>(i), shiftCount));
			return result;
		}

		/// <summary>One bit per element, set when the most significant bit of the element is set.</summary>
		public static uint ExtractMostSignificantBits<T>(this Vector64<T> vector)
		{
			uint result = 0;
			for (int i = 0; i < Vector64<T>.Count; i++)
			{
				if (Scalar<T>.IsSignBitSet(vector.Get<T>(i))) result |= 1u << i;
			}
			return result;
		}

		// ---- comparison ----

		/// <summary>Compares element by element: all bits of an element of the result are set where the comparison holds, and none where it does not.</summary>
		public static Vector64<T> Equals<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Equals(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector64<T> GreaterThan<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.GreaterThan(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector64<T> GreaterThanOrEqual<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.GreaterThanOrEqual(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector64<T> LessThan<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.LessThan(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector64<T> LessThanOrEqual<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.LessThanOrEqual(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector64<T> IsNaN<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return OnesComplement(Equals(vector, vector));
			return default;
		}

		/// <summary>All bits set for the elements whose sign bit is set.</summary>
		public static Vector64<T> IsNegative<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(vector.AsInt32(), default).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(vector.AsInt64(), default).As<long, T>();
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return default;
			return LessThan(vector, default);
		}

		/// <summary>All bits of the vector are set: the result of a comparison that holds for every element.</summary>
		internal static bool AllSet<T>(Vector64<T> mask) => mask._value == ulong.MaxValue;

		/// <summary>Some bit of the vector is set: the result of a comparison that holds for at least one element.</summary>
		internal static bool AnySet<T>(Vector64<T> mask) => mask._value != 0;

		public static bool EqualsAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(Equals(left, right));

		public static bool EqualsAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(Equals(left, right));

		public static bool GreaterThanAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(GreaterThan(left, right));

		public static bool GreaterThanAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(GreaterThan(left, right));

		public static bool GreaterThanOrEqualAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(GreaterThanOrEqual(left, right));

		public static bool GreaterThanOrEqualAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(GreaterThanOrEqual(left, right));

		public static bool LessThanAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(LessThan(left, right));

		public static bool LessThanAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(LessThan(left, right));

		public static bool LessThanOrEqualAll<T>(Vector64<T> left, Vector64<T> right) => AllSet(LessThanOrEqual(left, right));

		public static bool LessThanOrEqualAny<T>(Vector64<T> left, Vector64<T> right) => AnySet(LessThanOrEqual(left, right));

		// ---- rounding and conversion ----

		public static Vector64<float> Floor(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Floor(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Floor(Vector64<double> vector) => CreateScalar(Math.Floor(vector.ToScalar()));

		public static Vector64<float> Ceiling(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Ceiling(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Ceiling(Vector64<double> vector) => CreateScalar(Math.Ceiling(vector.ToScalar()));

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		public static Vector64<float> Round(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Round(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Round(Vector64<double> vector) => CreateScalar(Math.Round(vector.ToScalar()));

		public static Vector64<float> Truncate(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Truncate(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Truncate(Vector64<double> vector) => CreateScalar(Math.Truncate(vector.ToScalar()));

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector64<int> ConvertToInt32(Vector64<float> vector)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++) result.Set<int>(i, Saturating.ToInt32(vector.Get<float>(i)));
			return result;
		}

		/// <summary>Values out of range and NaN become int.MinValue, as with the instruction of x86. Deviation from .NET, where the result for them depends on the CPU: it is the same on every target here, and the same as <see cref="Vector128.ConvertToInt32Native(Vector128{float})"/> gives.</summary>
		public static Vector64<int> ConvertToInt32Native(Vector64<float> vector)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++) result.Set<int>(i, Saturating.ToInt32Native(vector.Get<float>(i)));
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector64<uint> ConvertToUInt32(Vector64<float> vector)
		{
			Vector64<uint> result = default;
			for (int i = 0; i < Vector64<uint>.Count; i++) result.Set<uint>(i, Saturating.ToUInt32(vector.Get<float>(i)));
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector64<long> ConvertToInt64(Vector64<double> vector) => CreateScalar(Saturating.ToInt64(vector.ToScalar()));

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector64<ulong> ConvertToUInt64(Vector64<double> vector) => CreateScalar(Saturating.ToUInt64(vector.ToScalar()));

		public static Vector64<float> ConvertToSingle(Vector64<int> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, (float)vector.Get<int>(i));
			return result;
		}

		public static Vector64<float> ConvertToSingle(Vector64<uint> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, (float)vector.Get<uint>(i));
			return result;
		}

		public static Vector64<double> ConvertToDouble(Vector64<long> vector) => CreateScalar((double)vector.ToScalar());

		public static Vector64<double> ConvertToDouble(Vector64<ulong> vector) => CreateScalar((double)vector.ToScalar());

		// ---- shuffle ----

		/// <summary>Picks the elements of the result by index; an index out of range gives 0.</summary>
		public static Vector64<sbyte> Shuffle(Vector64<sbyte> vector, Vector64<sbyte> indices)
		{
			Vector64<sbyte> result = default;
			for (int i = 0; i < Vector64<sbyte>.Count; i++)
			{
				ulong index = (ulong)indices.Get<sbyte>(i);
				if (index < (ulong)Vector64<sbyte>.Count) result.Set<sbyte>(i, vector.Get<sbyte>((int)index));
			}
			return result;
		}

		public static Vector64<byte> Shuffle(Vector64<byte> vector, Vector64<byte> indices)
		{
			Vector64<byte> result = default;
			for (int i = 0; i < Vector64<byte>.Count; i++)
			{
				ulong index = (ulong)indices.Get<byte>(i);
				if (index < (ulong)Vector64<byte>.Count) result.Set<byte>(i, vector.Get<byte>((int)index));
			}
			return result;
		}

		public static Vector64<short> Shuffle(Vector64<short> vector, Vector64<short> indices)
		{
			Vector64<short> result = default;
			for (int i = 0; i < Vector64<short>.Count; i++)
			{
				ulong index = (ulong)indices.Get<short>(i);
				if (index < (ulong)Vector64<short>.Count) result.Set<short>(i, vector.Get<short>((int)index));
			}
			return result;
		}

		public static Vector64<ushort> Shuffle(Vector64<ushort> vector, Vector64<ushort> indices)
		{
			Vector64<ushort> result = default;
			for (int i = 0; i < Vector64<ushort>.Count; i++)
			{
				ulong index = (ulong)indices.Get<ushort>(i);
				if (index < (ulong)Vector64<ushort>.Count) result.Set<ushort>(i, vector.Get<ushort>((int)index));
			}
			return result;
		}

		public static Vector64<int> Shuffle(Vector64<int> vector, Vector64<int> indices)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++)
			{
				ulong index = (ulong)indices.Get<int>(i);
				if (index < (ulong)Vector64<int>.Count) result.Set<int>(i, vector.Get<int>((int)index));
			}
			return result;
		}

		public static Vector64<uint> Shuffle(Vector64<uint> vector, Vector64<uint> indices)
		{
			Vector64<uint> result = default;
			for (int i = 0; i < Vector64<uint>.Count; i++)
			{
				ulong index = (ulong)indices.Get<uint>(i);
				if (index < (ulong)Vector64<uint>.Count) result.Set<uint>(i, vector.Get<uint>((int)index));
			}
			return result;
		}

		public static Vector64<float> Shuffle(Vector64<float> vector, Vector64<int> indices)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++)
			{
				ulong index = (ulong)indices.Get<int>(i);
				if (index < (ulong)Vector64<float>.Count) result.Set<float>(i, vector.Get<float>((int)index));
			}
			return result;
		}
	}
}
