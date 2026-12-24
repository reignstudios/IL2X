using System.Numerics;
using System.Runtime.CompilerServices;
using IL2X;
using IL2X.Runtime;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// Operations on <see cref="Vector128{T}"/>, a vector of 128 bits: 16 bytes, 4 floats, 2 doubles and so on.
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
	public static unsafe partial class Vector128
	{
		/// <summary>Always false on the Java target.</summary>
		public static extern bool IsHardwareAccelerated { [RuntimeIntrinsic(RuntimeIntrinsics.Vector128IsHardwareAccelerated)] get; }

		// ---- reinterpretation ----

		/// <summary>The same bits as a vector of another element type.</summary>
		public static Vector128<TTo> As<TFrom, TTo>(this Vector128<TFrom> vector) => vector.Cast<TTo>();

		public static Vector128<sbyte> AsSByte<T>(this Vector128<T> vector) => vector.Cast<sbyte>();

		public static Vector128<byte> AsByte<T>(this Vector128<T> vector) => vector.Cast<byte>();

		public static Vector128<short> AsInt16<T>(this Vector128<T> vector) => vector.Cast<short>();

		public static Vector128<ushort> AsUInt16<T>(this Vector128<T> vector) => vector.Cast<ushort>();

		public static Vector128<int> AsInt32<T>(this Vector128<T> vector) => vector.Cast<int>();

		public static Vector128<uint> AsUInt32<T>(this Vector128<T> vector) => vector.Cast<uint>();

		public static Vector128<long> AsInt64<T>(this Vector128<T> vector) => vector.Cast<long>();

		public static Vector128<ulong> AsUInt64<T>(this Vector128<T> vector) => vector.Cast<ulong>();

		public static Vector128<float> AsSingle<T>(this Vector128<T> vector) => vector.Cast<float>();

		public static Vector128<double> AsDouble<T>(this Vector128<T> vector) => vector.Cast<double>();

		// ---- creation ----

		/// <summary>A vector with all elements set to the same value.</summary>
		public static Vector128<T> Create<T>(T value)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, value);
			return result;
		}

		public static Vector128<sbyte> Create(sbyte value) => Create<sbyte>(value);

		public static Vector128<byte> Create(byte value) => Create<byte>(value);

		public static Vector128<short> Create(short value) => Create<short>(value);

		public static Vector128<ushort> Create(ushort value) => Create<ushort>(value);

		public static Vector128<int> Create(int value) => Create<int>(value);

		public static Vector128<uint> Create(uint value) => Create<uint>(value);

		public static Vector128<long> Create(long value) => Create<long>(value);

		public static Vector128<ulong> Create(ulong value) => Create<ulong>(value);

		public static Vector128<float> Create(float value) => Create<float>(value);

		public static Vector128<double> Create(double value) => Create<double>(value);

		public static Vector128<sbyte> Create(sbyte e0, sbyte e1, sbyte e2, sbyte e3, sbyte e4, sbyte e5, sbyte e6, sbyte e7, sbyte e8, sbyte e9, sbyte e10, sbyte e11, sbyte e12, sbyte e13, sbyte e14, sbyte e15)
		{
			Vector128<sbyte> result = default;
			result.Set<sbyte>(0, e0); result.Set<sbyte>(1, e1); result.Set<sbyte>(2, e2); result.Set<sbyte>(3, e3);
			result.Set<sbyte>(4, e4); result.Set<sbyte>(5, e5); result.Set<sbyte>(6, e6); result.Set<sbyte>(7, e7);
			result.Set<sbyte>(8, e8); result.Set<sbyte>(9, e9); result.Set<sbyte>(10, e10); result.Set<sbyte>(11, e11);
			result.Set<sbyte>(12, e12); result.Set<sbyte>(13, e13); result.Set<sbyte>(14, e14); result.Set<sbyte>(15, e15);
			return result;
		}

		public static Vector128<byte> Create(byte e0, byte e1, byte e2, byte e3, byte e4, byte e5, byte e6, byte e7, byte e8, byte e9, byte e10, byte e11, byte e12, byte e13, byte e14, byte e15)
		{
			Vector128<byte> result = default;
			result.Set<byte>(0, e0); result.Set<byte>(1, e1); result.Set<byte>(2, e2); result.Set<byte>(3, e3);
			result.Set<byte>(4, e4); result.Set<byte>(5, e5); result.Set<byte>(6, e6); result.Set<byte>(7, e7);
			result.Set<byte>(8, e8); result.Set<byte>(9, e9); result.Set<byte>(10, e10); result.Set<byte>(11, e11);
			result.Set<byte>(12, e12); result.Set<byte>(13, e13); result.Set<byte>(14, e14); result.Set<byte>(15, e15);
			return result;
		}

		public static Vector128<short> Create(short e0, short e1, short e2, short e3, short e4, short e5, short e6, short e7)
		{
			Vector128<short> result = default;
			result.Set<short>(0, e0); result.Set<short>(1, e1); result.Set<short>(2, e2); result.Set<short>(3, e3);
			result.Set<short>(4, e4); result.Set<short>(5, e5); result.Set<short>(6, e6); result.Set<short>(7, e7);
			return result;
		}

		public static Vector128<ushort> Create(ushort e0, ushort e1, ushort e2, ushort e3, ushort e4, ushort e5, ushort e6, ushort e7)
		{
			Vector128<ushort> result = default;
			result.Set<ushort>(0, e0); result.Set<ushort>(1, e1); result.Set<ushort>(2, e2); result.Set<ushort>(3, e3);
			result.Set<ushort>(4, e4); result.Set<ushort>(5, e5); result.Set<ushort>(6, e6); result.Set<ushort>(7, e7);
			return result;
		}

		public static Vector128<int> Create(int e0, int e1, int e2, int e3)
		{
			Vector128<int> result = default;
			result.Set<int>(0, e0); result.Set<int>(1, e1); result.Set<int>(2, e2); result.Set<int>(3, e3);
			return result;
		}

		public static Vector128<uint> Create(uint e0, uint e1, uint e2, uint e3)
		{
			Vector128<uint> result = default;
			result.Set<uint>(0, e0); result.Set<uint>(1, e1); result.Set<uint>(2, e2); result.Set<uint>(3, e3);
			return result;
		}

		public static Vector128<long> Create(long e0, long e1)
		{
			Vector128<long> result = default;
			result.Set<long>(0, e0); result.Set<long>(1, e1);
			return result;
		}

		public static Vector128<ulong> Create(ulong e0, ulong e1)
		{
			Vector128<ulong> result = default;
			result.Set<ulong>(0, e0); result.Set<ulong>(1, e1);
			return result;
		}

		public static Vector128<float> Create(float e0, float e1, float e2, float e3)
		{
			Vector128<float> result = default;
			result.Set<float>(0, e0); result.Set<float>(1, e1); result.Set<float>(2, e2); result.Set<float>(3, e3);
			return result;
		}

		public static Vector128<double> Create(double e0, double e1)
		{
			Vector128<double> result = default;
			result.Set<double>(0, e0); result.Set<double>(1, e1);
			return result;
		}

		/// <summary>A vector made of two halves.</summary>
		public static Vector128<T> Create<T>(Vector64<T> lower, Vector64<T> upper) => new Vector128<T>(lower._value, upper._value);

		/// <summary>A vector whose two halves are the same.</summary>
		public static Vector128<T> Create<T>(Vector64<T> value) => new Vector128<T>(value._value, value._value);

		/// <summary>A vector with the first element set to a value and all others zero.</summary>
		public static Vector128<T> CreateScalar<T>(T value)
		{
			Vector128<T> result = default;
			result.Set<T>(0, value);
			return result;
		}

		public static Vector128<T> CreateScalarUnsafe<T>(T value) => CreateScalar(value);

		/// <summary>A vector whose elements are start, start + step, start + 2 * step and so on.</summary>
		public static Vector128<T> CreateSequence<T>(T start, T step)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Add(start, Scalar<T>.Multiply(Scalar<T>.FromInt32(i), step)));
			return result;
		}

		public static Vector128<T> Create<T>(T[] values) => Create(values, 0);

		public static Vector128<T> Create<T>(T[] values, int index)
		{
			if (values == null) throw new NullReferenceException();
			if ((uint)index > (uint)values.Length || values.Length - index < Vector128<T>.Count) throw new ArgumentOutOfRangeException("index");
			return FromArray(values, index);
		}

		public static Vector128<T> Create<T>(ReadOnlySpan<T> values)
		{
			if (values.Length < Vector128<T>.Count) throw new ArgumentOutOfRangeException("values");
			return FromSpan(values);
		}

		// ---- arrays and spans ----
		// Element by element: an array is no memory a vector can be read from in one piece on this target.

		internal static Vector128<T> FromArray<T>(T[] values, int index)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, values[index + i]);
			return result;
		}

		internal static Vector128<T> FromSpan<T>(ReadOnlySpan<T> values)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, values[i]);
			return result;
		}

		internal static void ToArray<T>(Vector128<T> vector, T[] destination, int index)
		{
			for (int i = 0; i < Vector128<T>.Count; i++) destination[index + i] = vector.Get<T>(i);
		}

		internal static void ToSpan<T>(Vector128<T> vector, Span<T> destination)
		{
			for (int i = 0; i < Vector128<T>.Count; i++) destination[i] = vector.Get<T>(i);
		}

		// ---- elements ----

		public static T GetElement<T>(this Vector128<T> vector, int index)
		{
			if ((uint)index >= (uint)Vector128<T>.Count) throw new ArgumentOutOfRangeException("index");
			return vector.Get<T>(index);
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		public static Vector128<T> WithElement<T>(this Vector128<T> vector, int index, T value)
		{
			if ((uint)index >= (uint)Vector128<T>.Count) throw new ArgumentOutOfRangeException("index");
			Vector128<T> result = vector;
			result.Set<T>(index, value);
			return result;
		}

		/// <summary>The first element.</summary>
		public static T ToScalar<T>(this Vector128<T> vector) => vector.Get<T>(0);

		/// <summary>The lower 64 bits.</summary>
		public static Vector64<T> GetLower<T>(this Vector128<T> vector) => new Vector64<T>(vector._lower);

		/// <summary>The upper 64 bits.</summary>
		public static Vector64<T> GetUpper<T>(this Vector128<T> vector) => new Vector64<T>(vector._upper);

		public static Vector128<T> WithLower<T>(this Vector128<T> vector, Vector64<T> value) => new Vector128<T>(value._value, vector._upper);

		public static Vector128<T> WithUpper<T>(this Vector128<T> vector, Vector64<T> value) => new Vector128<T>(vector._lower, value._value);

		/// <summary>A 256 bit vector with this vector as its lower half and zero as its upper half.</summary>
		public static Vector256<T> ToVector256<T>(this Vector128<T> vector) => Vector256.Create(vector, default);

		public static Vector256<T> ToVector256Unsafe<T>(this Vector128<T> vector) => Vector256.Create(vector, default);

		// ---- memory ----
		// The Java target: the members with a pointer are declared and are unsafe code where they are called.
		// LoadUnsafe and StoreUnsafe take a reference to an element of an array (IL2X.Runtime.ElementRefs).

		/// <summary>Reads a vector from memory, which does not have to be aligned.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector128<T> Load<T>(T* source);

		/// <summary>Deviation from .NET: the alignment of the address is not checked; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector128<T> LoadAligned<T>(T* source);

		/// <summary>
		/// The Java target: the reference has to lead to an element of an array, and the vector is read from that
		/// element on, with the bounds of the array checked.
		/// </summary>
		public static Vector128<T> LoadUnsafe<T>(ref readonly T source) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source));

		public static Vector128<T> LoadUnsafe<T>(ref readonly T source, nuint elementOffset) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source) + (int)elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Store<T>(this Vector128<T> source, T* destination);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAligned<T>(this Vector128<T> source, T* destination);

		/// <summary>The Java target: the reference has to lead to an element of an array, as for <see cref="LoadUnsafe{T}(ref readonly T)"/>.</summary>
		public static void StoreUnsafe<T>(this Vector128<T> source, ref T destination) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination));

		public static void StoreUnsafe<T>(this Vector128<T> source, ref T destination, nuint elementOffset) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination) + (int)elementOffset);

		public static void CopyTo<T>(this Vector128<T> vector, T[] destination)
		{
			CopyTo(vector, destination, 0);
		}

		public static void CopyTo<T>(this Vector128<T> vector, T[] destination, int startIndex)
		{
			if (destination == null) throw new NullReferenceException();
			if ((uint)startIndex >= (uint)destination.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (destination.Length - startIndex < Vector128<T>.Count) throw new ArgumentException("Destination is too short.");
			ToArray(vector, destination, startIndex);
		}

		public static void CopyTo<T>(this Vector128<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector128<T>.Count) throw new ArgumentException("Destination is too short.");
			ToSpan(vector, destination);
		}

		public static bool TryCopyTo<T>(this Vector128<T> vector, Span<T> destination)
		{
			if (destination.Length < Vector128<T>.Count) return false;
			ToSpan(vector, destination);
			return true;
		}

		// ---- arithmetic ----

		public static Vector128<T> Add<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Add(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		public static Vector128<T> Subtract<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Subtract(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		public static Vector128<T> Multiply<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Multiply(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		public static Vector128<T> Multiply<T>(Vector128<T> left, T right) => Multiply(left, Create(right));

		public static Vector128<T> Multiply<T>(T left, Vector128<T> right) => Multiply(Create(left), right);

		public static Vector128<T> Divide<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Divide(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		public static Vector128<T> Divide<T>(Vector128<T> left, T right) => Divide(left, Create(right));

		public static Vector128<T> Negate<T>(Vector128<T> value)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Negate(value.Get<T>(i)));
			return result;
		}

		/// <summary>The absolute values; like in .NET, the smallest value of a signed integer type stays what it is.</summary>
		public static Vector128<T> Abs<T>(Vector128<T> value)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Abs(value.Get<T>(i)));
			return result;
		}

		public static Vector128<T> Sqrt<T>(Vector128<T> value)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Sqrt(value.Get<T>(i)));
			return result;
		}

		/// <summary>The sum of all elements. The elements are added in pairs, (e0 + e1) + (e2 + e3), with the halves of wider vectors added last: the order in which .NET adds them on the CPUs it has vector instructions for. It is the same in every SIMD level, so the rounding of floating point sums does not depend on the level.</summary>
		public static T Sum<T>(Vector128<T> vector)
		{
			T result = Scalar<T>.Add(vector.Get<T>(0), vector.Get<T>(1));
			for (int i = 2; i < Vector128<T>.Count; i += 2) result = Scalar<T>.Add(result, Scalar<T>.Add(vector.Get<T>(i), vector.Get<T>(i + 1)));
			return result;
		}

		/// <summary>The sum of the products of the elements, added in the order of <see cref="Sum{T}(Vector128{T})"/>.</summary>
		public static T Dot<T>(Vector128<T> left, Vector128<T> right) => Sum(Multiply(left, right));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements. For floating point numbers this is the IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0.</summary>
		public static Vector128<T> Min<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Min(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		/// <summary>The larger elements. For floating point numbers this is the IEEE 754 maximum, like Math.Max: NaN wins and +0 is larger than -0.</summary>
		public static Vector128<T> Max<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Max(left.Get<T>(i), right.Get<T>(i)));
			return result;
		}

		/// <summary>'left &lt; right ? left : right' for every element, which is what the minimum instruction of x86 computes. Deviation from .NET, where the result for NaN and zeros of different sign depends on the CPU: it is the same on every target here.</summary>
		public static Vector128<T> MinNative<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(LessThan(left, right), left, right);
			return Min(left, right);
		}

		/// <summary>'left &gt; right ? left : right' for every element; see <see cref="MinNative{T}(Vector128{T}, Vector128{T})"/>.</summary>
		public static Vector128<T> MaxNative<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(GreaterThan(left, right), left, right);
			return Max(left, right);
		}

		public static Vector128<T> Clamp<T>(Vector128<T> value, Vector128<T> min, Vector128<T> max) => Min(Max(value, min), max);

		// ---- bits ----

		public static Vector128<T> BitwiseAnd<T>(Vector128<T> left, Vector128<T> right)
		{
			return new Vector128<T>(left._lower & right._lower, left._upper & right._upper);
		}

		public static Vector128<T> BitwiseOr<T>(Vector128<T> left, Vector128<T> right)
		{
			return new Vector128<T>(left._lower | right._lower, left._upper | right._upper);
		}

		public static Vector128<T> Xor<T>(Vector128<T> left, Vector128<T> right)
		{
			return new Vector128<T>(left._lower ^ right._lower, left._upper ^ right._upper);
		}

		/// <summary>left &amp; ~right</summary>
		public static Vector128<T> AndNot<T>(Vector128<T> left, Vector128<T> right)
		{
			return new Vector128<T>(left._lower & ~right._lower, left._upper & ~right._upper);
		}

		public static Vector128<T> OnesComplement<T>(Vector128<T> vector)
		{
			return new Vector128<T>(~vector._lower, ~vector._upper);
		}

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		public static Vector128<T> ConditionalSelect<T>(Vector128<T> condition, Vector128<T> left, Vector128<T> right)
		{
			return BitwiseOr(BitwiseAnd(left, condition), AndNot(right, condition));
		}

		/// <summary>Shifts the bits of every element; like in .NET, only as many bits of the count are used as it takes to shift an element.</summary>
		public static Vector128<T> ShiftLeft<T>(Vector128<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.ShiftLeft(value.Get<T>(i), shiftCount));
			return result;
		}

		/// <summary>Shifts like the &gt;&gt; operator of the element type does: signed elements keep their sign.</summary>
		public static Vector128<T> ShiftRightArithmetic<T>(Vector128<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.ShiftRightArithmetic(value.Get<T>(i), shiftCount));
			return result;
		}

		public static Vector128<T> ShiftRightLogical<T>(Vector128<T> value, int shiftCount)
		{
			shiftCount &= Scalar<T>.Size * 8 - 1;
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.ShiftRightLogical(value.Get<T>(i), shiftCount));
			return result;
		}

		/// <summary>One bit per element, set when the most significant bit of the element is set.</summary>
		public static uint ExtractMostSignificantBits<T>(this Vector128<T> vector)
		{
			uint result = 0;
			for (int i = 0; i < Vector128<T>.Count; i++)
			{
				if (Scalar<T>.IsSignBitSet(vector.Get<T>(i))) result |= 1u << i;
			}
			return result;
		}

		// ---- comparison ----

		/// <summary>Compares element by element: all bits of an element of the result are set where the comparison holds, and none where it does not.</summary>
		public static Vector128<T> Equals<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Equals(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector128<T> GreaterThan<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.GreaterThan(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector128<T> GreaterThanOrEqual<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.GreaterThanOrEqual(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector128<T> LessThan<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.LessThan(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector128<T> LessThanOrEqual<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.LessThanOrEqual(left.Get<T>(i), right.Get<T>(i)) ? Scalar<T>.AllBitsSet : default!);
			return result;
		}

		public static Vector128<T> IsNaN<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return OnesComplement(Equals(vector, vector));
			return default;
		}

		/// <summary>All bits set for the elements whose sign bit is set.</summary>
		public static Vector128<T> IsNegative<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(vector.AsInt32(), default).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(vector.AsInt64(), default).As<long, T>();
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return default;
			return LessThan(vector, default);
		}

		/// <summary>All bits of the vector are set: the result of a comparison that holds for every element.</summary>
		internal static bool AllSet<T>(Vector128<T> mask) => (mask._lower & mask._upper) == ulong.MaxValue;

		/// <summary>Some bit of the vector is set: the result of a comparison that holds for at least one element.</summary>
		internal static bool AnySet<T>(Vector128<T> mask) => (mask._lower | mask._upper) != 0;

		public static bool EqualsAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(Equals(left, right));

		public static bool EqualsAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(Equals(left, right));

		public static bool GreaterThanAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(GreaterThan(left, right));

		public static bool GreaterThanAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(GreaterThan(left, right));

		public static bool GreaterThanOrEqualAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(GreaterThanOrEqual(left, right));

		public static bool GreaterThanOrEqualAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(GreaterThanOrEqual(left, right));

		public static bool LessThanAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(LessThan(left, right));

		public static bool LessThanAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(LessThan(left, right));

		public static bool LessThanOrEqualAll<T>(Vector128<T> left, Vector128<T> right) => AllSet(LessThanOrEqual(left, right));

		public static bool LessThanOrEqualAny<T>(Vector128<T> left, Vector128<T> right) => AnySet(LessThanOrEqual(left, right));

		// ---- rounding and conversion ----

		public static Vector128<float> Floor(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Floor(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Floor(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Floor(vector.Get<double>(i)));
			return result;
		}

		public static Vector128<float> Ceiling(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Ceiling(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Ceiling(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Ceiling(vector.Get<double>(i)));
			return result;
		}

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		public static Vector128<float> Round(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Round(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Round(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Round(vector.Get<double>(i)));
			return result;
		}

		public static Vector128<float> Truncate(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Truncate(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Truncate(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Truncate(vector.Get<double>(i)));
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector128<int> ConvertToInt32(Vector128<float> vector)
		{
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++) result.Set<int>(i, Saturating.ToInt32(vector.Get<float>(i)));
			return result;
		}

		/// <summary>Converts with the instruction of the CPU, which is faster than <see cref="ConvertToInt32(Vector128{float})"/> and differs from it for values out of range and NaN: on x86 they become int.MinValue. Deviation from .NET: that is also the result where no instruction is used.</summary>
		public static Vector128<int> ConvertToInt32Native(Vector128<float> vector)
		{
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++) result.Set<int>(i, Saturating.ToInt32Native(vector.Get<float>(i)));
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector128<uint> ConvertToUInt32(Vector128<float> vector)
		{
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++) result.Set<uint>(i, Saturating.ToUInt32(vector.Get<float>(i)));
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector128<long> ConvertToInt64(Vector128<double> vector)
		{
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++) result.Set<long>(i, Saturating.ToInt64(vector.Get<double>(i)));
			return result;
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector128<ulong> ConvertToUInt64(Vector128<double> vector)
		{
			Vector128<ulong> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++) result.Set<ulong>(i, Saturating.ToUInt64(vector.Get<double>(i)));
			return result;
		}

		public static Vector128<float> ConvertToSingle(Vector128<int> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, (float)vector.Get<int>(i));
			return result;
		}

		public static Vector128<float> ConvertToSingle(Vector128<uint> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, (float)vector.Get<uint>(i));
			return result;
		}

		public static Vector128<double> ConvertToDouble(Vector128<long> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, (double)vector.Get<long>(i));
			return result;
		}

		public static Vector128<double> ConvertToDouble(Vector128<ulong> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, (double)vector.Get<ulong>(i));
			return result;
		}

		// ---- shuffle ----

		/// <summary>Picks the elements of the result by index; an index out of range gives 0.</summary>
		public static Vector128<sbyte> Shuffle(Vector128<sbyte> vector, Vector128<sbyte> indices)
		{
			Vector128<sbyte> result = default;
			for (int i = 0; i < Vector128<sbyte>.Count; i++)
			{
				ulong index = (ulong)indices.Get<sbyte>(i);
				if (index < (ulong)Vector128<sbyte>.Count) result.Set<sbyte>(i, vector.Get<sbyte>((int)index));
			}
			return result;
		}

		public static Vector128<byte> Shuffle(Vector128<byte> vector, Vector128<byte> indices)
		{
			Vector128<byte> result = default;
			for (int i = 0; i < Vector128<byte>.Count; i++)
			{
				ulong index = (ulong)indices.Get<byte>(i);
				if (index < (ulong)Vector128<byte>.Count) result.Set<byte>(i, vector.Get<byte>((int)index));
			}
			return result;
		}

		public static Vector128<short> Shuffle(Vector128<short> vector, Vector128<short> indices)
		{
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++)
			{
				ulong index = (ulong)indices.Get<short>(i);
				if (index < (ulong)Vector128<short>.Count) result.Set<short>(i, vector.Get<short>((int)index));
			}
			return result;
		}

		public static Vector128<ushort> Shuffle(Vector128<ushort> vector, Vector128<ushort> indices)
		{
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++)
			{
				ulong index = (ulong)indices.Get<ushort>(i);
				if (index < (ulong)Vector128<ushort>.Count) result.Set<ushort>(i, vector.Get<ushort>((int)index));
			}
			return result;
		}

		public static Vector128<int> Shuffle(Vector128<int> vector, Vector128<int> indices)
		{
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++)
			{
				ulong index = (ulong)indices.Get<int>(i);
				if (index < (ulong)Vector128<int>.Count) result.Set<int>(i, vector.Get<int>((int)index));
			}
			return result;
		}

		public static Vector128<uint> Shuffle(Vector128<uint> vector, Vector128<uint> indices)
		{
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++)
			{
				ulong index = (ulong)indices.Get<uint>(i);
				if (index < (ulong)Vector128<uint>.Count) result.Set<uint>(i, vector.Get<uint>((int)index));
			}
			return result;
		}

		public static Vector128<long> Shuffle(Vector128<long> vector, Vector128<long> indices)
		{
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++)
			{
				ulong index = (ulong)indices.Get<long>(i);
				if (index < (ulong)Vector128<long>.Count) result.Set<long>(i, vector.Get<long>((int)index));
			}
			return result;
		}

		public static Vector128<ulong> Shuffle(Vector128<ulong> vector, Vector128<ulong> indices)
		{
			Vector128<ulong> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++)
			{
				ulong index = (ulong)indices.Get<ulong>(i);
				if (index < (ulong)Vector128<ulong>.Count) result.Set<ulong>(i, vector.Get<ulong>((int)index));
			}
			return result;
		}

		public static Vector128<float> Shuffle(Vector128<float> vector, Vector128<int> indices)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++)
			{
				ulong index = (ulong)indices.Get<int>(i);
				if (index < (ulong)Vector128<float>.Count) result.Set<float>(i, vector.Get<float>((int)index));
			}
			return result;
		}

		public static Vector128<double> Shuffle(Vector128<double> vector, Vector128<long> indices)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++)
			{
				ulong index = (ulong)indices.Get<long>(i);
				if (index < (ulong)Vector128<double>.Count) result.Set<double>(i, vector.Get<double>((int)index));
			}
			return result;
		}

		// ---- System.Numerics.Vector<T> ----

		/// <summary>The vector as a Vector&lt;T&gt;; when that is wider, the elements added are 0.</summary>
		public static Vector<T> AsVector<T>(this Vector128<T> value)
		{
			return new Vector<T>(value);
		}

		/// <summary>The first 128 bits of a Vector&lt;T&gt;.</summary>
		public static Vector128<T> AsVector128<T>(this Vector<T> value) => value._lower;

		// ---- System.Numerics.Vector2, Vector3, Vector4, Plane and Quaternion ----

		// These have the elements a Vector128<float> begins with: the conversions copy them one by one.

		/// <summary>The elements of the vector, followed by two elements that are 0.</summary>
		public static Vector128<float> AsVector128(this Vector2 value)
		{
			return Create(value.X, value.Y, 0f, 0f);
		}

		/// <summary>The elements of the vector, followed by one element that is 0.</summary>
		public static Vector128<float> AsVector128(this Vector3 value)
		{
			return Create(value.X, value.Y, value.Z, 0f);
		}

		public static Vector128<float> AsVector128(this Vector4 value) => Create(value.X, value.Y, value.Z, value.W);

		/// <summary>The normal of the plane and its distance as the four elements.</summary>
		public static Vector128<float> AsVector128(this Plane value) => Create(value.Normal.X, value.Normal.Y, value.Normal.Z, value.D);

		public static Vector128<float> AsVector128(this Quaternion value) => Create(value.X, value.Y, value.Z, value.W);

		/// <summary>The elements of the vector, followed by two elements .NET leaves undefined. Deviation from .NET: here they are always 0, so that results do not depend on what happens to be in memory.</summary>
		public static Vector128<float> AsVector128Unsafe(this Vector2 value) => AsVector128(value);

		/// <summary>The elements of the vector, followed by one element .NET leaves undefined. Deviation from .NET: here it is always 0, so that results do not depend on what happens to be in memory.</summary>
		public static Vector128<float> AsVector128Unsafe(this Vector3 value) => AsVector128(value);

		/// <summary>The first two elements.</summary>
		public static Vector2 AsVector2(this Vector128<float> value) => new Vector2(value.Get<float>(0), value.Get<float>(1));

		/// <summary>The first three elements.</summary>
		public static Vector3 AsVector3(this Vector128<float> value) => new Vector3(value.Get<float>(0), value.Get<float>(1), value.Get<float>(2));

		public static Vector4 AsVector4(this Vector128<float> value) => new Vector4(value.Get<float>(0), value.Get<float>(1), value.Get<float>(2), value.Get<float>(3));

		public static Plane AsPlane(this Vector128<float> value) => new Plane(value.Get<float>(0), value.Get<float>(1), value.Get<float>(2), value.Get<float>(3));

		public static Quaternion AsQuaternion(this Vector128<float> value) => new Quaternion(value.Get<float>(0), value.Get<float>(1), value.Get<float>(2), value.Get<float>(3));
	}
}
