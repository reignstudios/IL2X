using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using IL2X;
using IL2X.Runtime;

namespace System.Numerics
{
	/// <summary>
	/// Operations on <see cref="Vector{T}"/>, which has 128 bits on the Java target: they are the operations of
	/// <see cref="Vector128"/>.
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
	public static unsafe partial class Vector
	{
		/// <summary>Always false on the Java target.</summary>
		public static extern bool IsHardwareAccelerated { [RuntimeIntrinsic(RuntimeIntrinsics.VectorIsHardwareAccelerated)] get; }

		// ---- reinterpretation ----

		/// <summary>The same bits as a vector of another element type.</summary>
		public static Vector<TTo> As<TFrom, TTo>(this Vector<TFrom> vector) => vector.Cast<TTo>();

		public static Vector<sbyte> AsVectorSByte<T>(Vector<T> value) => value.Cast<sbyte>();

		public static Vector<byte> AsVectorByte<T>(Vector<T> value) => value.Cast<byte>();

		public static Vector<short> AsVectorInt16<T>(Vector<T> value) => value.Cast<short>();

		public static Vector<ushort> AsVectorUInt16<T>(Vector<T> value) => value.Cast<ushort>();

		public static Vector<int> AsVectorInt32<T>(Vector<T> value) => value.Cast<int>();

		public static Vector<uint> AsVectorUInt32<T>(Vector<T> value) => value.Cast<uint>();

		public static Vector<long> AsVectorInt64<T>(Vector<T> value) => value.Cast<long>();

		public static Vector<ulong> AsVectorUInt64<T>(Vector<T> value) => value.Cast<ulong>();

		public static Vector<float> AsVectorSingle<T>(Vector<T> value) => value.Cast<float>();

		public static Vector<double> AsVectorDouble<T>(Vector<T> value) => value.Cast<double>();

		public static Vector<nint> AsVectorNInt<T>(Vector<T> value) => value.Cast<nint>();

		public static Vector<nuint> AsVectorNUInt<T>(Vector<T> value) => value.Cast<nuint>();

		// ---- creation ----

		/// <summary>A vector with all elements set to the same value.</summary>
		public static Vector<T> Create<T>(T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Create(value).AsVector();
			return Vector128.Create(value).AsVector();
		}

		/// <summary>A vector whose elements are start, start + step, start + 2 * step and so on.</summary>
		public static Vector<T> CreateSequence<T>(T start, T step)
		{
			Vector<T> result = default;
			for (int i = 0; i < Vector<T>.Count; i++) result.Set<T>(i, Scalar<T>.Add(start, Scalar<T>.Multiply(Scalar<T>.FromInt32(i), step)));
			return result;
		}

		public static Vector<T> Create<T>(ReadOnlySpan<T> values)
		{
			if (values.Length < Vector<T>.Count) throw new ArgumentOutOfRangeException("values");
			return FromSpan(values);
		}

		// ---- arrays and spans ----
		// Element by element: an array is no memory a vector can be read from in one piece on this target.

		internal static Vector<T> FromArray<T>(T[] values, int index)
		{
			Vector<T> result = default;
			for (int i = 0; i < Vector<T>.Count; i++) result.Set<T>(i, values[index + i]);
			return result;
		}

		internal static Vector<T> FromSpan<T>(ReadOnlySpan<T> values)
		{
			Vector<T> result = default;
			for (int i = 0; i < Vector<T>.Count; i++) result.Set<T>(i, values[i]);
			return result;
		}

		internal static void ToArray<T>(Vector<T> vector, T[] destination, int index)
		{
			for (int i = 0; i < Vector<T>.Count; i++) destination[index + i] = vector.Get<T>(i);
		}

		internal static void ToSpan<T>(Vector<T> vector, Span<T> destination)
		{
			for (int i = 0; i < Vector<T>.Count; i++) destination[i] = vector.Get<T>(i);
		}

		// ---- elements ----

		public static T GetElement<T>(this Vector<T> vector, int index)
		{
			if ((uint)index >= (uint)Vector<T>.Count) throw new ArgumentOutOfRangeException("index");
			return vector.Get<T>(index);
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		public static Vector<T> WithElement<T>(this Vector<T> vector, int index, T value)
		{
			if ((uint)index >= (uint)Vector<T>.Count) throw new ArgumentOutOfRangeException("index");
			Vector<T> result = vector;
			result.Set<T>(index, value);
			return result;
		}

		/// <summary>The first element.</summary>
		public static T ToScalar<T>(this Vector<T> vector) => vector.Get<T>(0);

		// ---- memory ----
		// The Java target: the members with a pointer are declared and are unsafe code where they are called.
		// LoadUnsafe and StoreUnsafe take a reference to an element of an array (IL2X.Runtime.ElementRefs).

		/// <summary>Reads a vector from memory, which does not have to be aligned.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector<T> Load<T>(T* source);

		/// <summary>Deviation from .NET: the alignment of the address is not checked; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector<T> LoadAligned<T>(T* source);

		/// <summary>Deviation from .NET: the alignment of the address is not checked and the read is an ordinary one; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector<T> LoadAlignedNonTemporal<T>(T* source);

		/// <summary>
		/// The Java target: the reference has to lead to an element of an array, and the vector is read from that
		/// element on, with the bounds of the array checked.
		/// </summary>
		public static Vector<T> LoadUnsafe<T>(ref readonly T source) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source));

		public static Vector<T> LoadUnsafe<T>(ref readonly T source, nuint elementOffset) => FromArray(ElementRefs.Elements(in source), ElementRefs.IndexOf(in source) + (int)elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Store<T>(this Vector<T> source, T* destination);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAligned<T>(this Vector<T> source, T* destination);

		/// <summary>Deviation from .NET: the alignment of the address is not checked and the write is an ordinary one that goes through the cache.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAlignedNonTemporal<T>(this Vector<T> source, T* destination);

		/// <summary>The Java target: the reference has to lead to an element of an array, as for <see cref="LoadUnsafe{T}(ref readonly T)"/>.</summary>
		public static void StoreUnsafe<T>(this Vector<T> source, ref T destination) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination));

		public static void StoreUnsafe<T>(this Vector<T> source, ref T destination, nuint elementOffset) => ToArray(source, ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination) + (int)elementOffset);

		// ---- arithmetic ----

		public static Vector<T> Add<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Add(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Add(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> Subtract<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Subtract(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Subtract(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> Multiply<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Multiply(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Multiply(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> Multiply<T>(Vector<T> left, T right) => Multiply(left, Create(right));

		public static Vector<T> Multiply<T>(T left, Vector<T> right) => Multiply(Create(left), right);

		public static Vector<T> Divide<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Divide(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Divide(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> Divide<T>(Vector<T> left, T right) => Divide(left, Create(right));

		public static Vector<T> Negate<T>(Vector<T> value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Negate(value.AsVector256()).AsVector();
			return Vector128.Negate(value.AsVector128()).AsVector();
		}

		/// <summary>The absolute values; like in .NET, the smallest value of a signed integer type stays what it is.</summary>
		public static Vector<T> Abs<T>(Vector<T> value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Abs(value.AsVector256()).AsVector();
			return Vector128.Abs(value.AsVector128()).AsVector();
		}

		public static Vector<T> SquareRoot<T>(Vector<T> value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Sqrt(value.AsVector256()).AsVector();
			return Vector128.Sqrt(value.AsVector128()).AsVector();
		}

		/// <summary>The sum of all elements. The elements are added in pairs, (e0 + e1) + (e2 + e3), with the halves of wider vectors added last: the order in which .NET adds them on the CPUs it has vector instructions for. It is the same in every SIMD level, so the rounding of floating point sums does not depend on the level.</summary>
		public static T Sum<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Sum(vector.AsVector256());
			return Vector128.Sum(vector.AsVector128());
		}

		/// <summary>The sum of the products of the elements, added in the order of <see cref="Sum{T}(Vector{T})"/>.</summary>
		public static T Dot<T>(Vector<T> left, Vector<T> right) => Sum(Multiply(left, right));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements. For floating point numbers this is the IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0.</summary>
		public static Vector<T> Min<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Min(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Min(left.AsVector128(), right.AsVector128()).AsVector();
		}

		/// <summary>The larger elements. For floating point numbers this is the IEEE 754 maximum, like Math.Max: NaN wins and +0 is larger than -0.</summary>
		public static Vector<T> Max<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Max(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Max(left.AsVector128(), right.AsVector128()).AsVector();
		}

		/// <summary>'left &lt; right ? left : right' for every element, which is what the minimum instruction of x86 computes. Deviation from .NET, where the result for NaN and zeros of different sign depends on the CPU: it is the same on every target here.</summary>
		public static Vector<T> MinNative<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MinNative(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MinNative(left.AsVector128(), right.AsVector128()).AsVector();
		}

		/// <summary>'left &gt; right ? left : right' for every element; see <see cref="MinNative{T}(Vector{T}, Vector{T})"/>.</summary>
		public static Vector<T> MaxNative<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MaxNative(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MaxNative(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> Clamp<T>(Vector<T> value, Vector<T> min, Vector<T> max) => Min(Max(value, min), max);

		// ---- bits ----

		public static Vector<T> BitwiseAnd<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.BitwiseAnd(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.BitwiseAnd(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> BitwiseOr<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.BitwiseOr(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.BitwiseOr(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> Xor<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Xor(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Xor(left.AsVector128(), right.AsVector128()).AsVector();
		}

		/// <summary>left &amp; ~right</summary>
		public static Vector<T> AndNot<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.AndNot(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.AndNot(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> OnesComplement<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.OnesComplement(vector.AsVector256()).AsVector();
			return Vector128.OnesComplement(vector.AsVector128()).AsVector();
		}

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		public static Vector<T> ConditionalSelect<T>(Vector<T> condition, Vector<T> left, Vector<T> right) => BitwiseOr(BitwiseAnd(left, condition), AndNot(right, condition));

		/// <summary>Shifts the bits of every element; like in .NET, only as many bits of the count are used as it takes to shift an element.</summary>
		public static Vector<T> ShiftLeft<T>(Vector<T> value, int shiftCount)
		{
			if (Vector<byte>.Count == 32) return Vector256.ShiftLeft(value.AsVector256(), shiftCount).AsVector();
			return Vector128.ShiftLeft(value.AsVector128(), shiftCount).AsVector();
		}

		/// <summary>Shifts like the &gt;&gt; operator of the element type does: signed elements keep their sign.</summary>
		public static Vector<T> ShiftRightArithmetic<T>(Vector<T> value, int shiftCount)
		{
			if (Vector<byte>.Count == 32) return Vector256.ShiftRightArithmetic(value.AsVector256(), shiftCount).AsVector();
			return Vector128.ShiftRightArithmetic(value.AsVector128(), shiftCount).AsVector();
		}

		public static Vector<T> ShiftRightLogical<T>(Vector<T> value, int shiftCount)
		{
			if (Vector<byte>.Count == 32) return Vector256.ShiftRightLogical(value.AsVector256(), shiftCount).AsVector();
			return Vector128.ShiftRightLogical(value.AsVector128(), shiftCount).AsVector();
		}

		// The overloads .NET has for every element type. The pointer sized types are shifted as the integers of their size.

		public static Vector<byte> ShiftLeft(Vector<byte> value, int shiftCount) => ShiftLeft<byte>(value, shiftCount);

		public static Vector<short> ShiftLeft(Vector<short> value, int shiftCount) => ShiftLeft<short>(value, shiftCount);

		public static Vector<int> ShiftLeft(Vector<int> value, int shiftCount) => ShiftLeft<int>(value, shiftCount);

		public static Vector<long> ShiftLeft(Vector<long> value, int shiftCount) => ShiftLeft<long>(value, shiftCount);

		public static Vector<nint> ShiftLeft(Vector<nint> value, int shiftCount)
		{
			return ShiftLeft<long>(value.As<nint, long>(), shiftCount).As<long, nint>();
			return ShiftLeft<int>(value.As<nint, int>(), shiftCount).As<int, nint>();
		}

		public static Vector<nuint> ShiftLeft(Vector<nuint> value, int shiftCount)
		{
			return ShiftLeft<ulong>(value.As<nuint, ulong>(), shiftCount).As<ulong, nuint>();
			return ShiftLeft<uint>(value.As<nuint, uint>(), shiftCount).As<uint, nuint>();
		}

		public static Vector<sbyte> ShiftLeft(Vector<sbyte> value, int shiftCount) => ShiftLeft<sbyte>(value, shiftCount);

		public static Vector<ushort> ShiftLeft(Vector<ushort> value, int shiftCount) => ShiftLeft<ushort>(value, shiftCount);

		public static Vector<uint> ShiftLeft(Vector<uint> value, int shiftCount) => ShiftLeft<uint>(value, shiftCount);

		public static Vector<ulong> ShiftLeft(Vector<ulong> value, int shiftCount) => ShiftLeft<ulong>(value, shiftCount);

		public static Vector<short> ShiftRightArithmetic(Vector<short> value, int shiftCount) => ShiftRightArithmetic<short>(value, shiftCount);

		public static Vector<int> ShiftRightArithmetic(Vector<int> value, int shiftCount) => ShiftRightArithmetic<int>(value, shiftCount);

		public static Vector<long> ShiftRightArithmetic(Vector<long> value, int shiftCount) => ShiftRightArithmetic<long>(value, shiftCount);

		public static Vector<nint> ShiftRightArithmetic(Vector<nint> value, int shiftCount)
		{
			return ShiftRightArithmetic<long>(value.As<nint, long>(), shiftCount).As<long, nint>();
			return ShiftRightArithmetic<int>(value.As<nint, int>(), shiftCount).As<int, nint>();
		}

		public static Vector<sbyte> ShiftRightArithmetic(Vector<sbyte> value, int shiftCount) => ShiftRightArithmetic<sbyte>(value, shiftCount);

		public static Vector<byte> ShiftRightLogical(Vector<byte> value, int shiftCount) => ShiftRightLogical<byte>(value, shiftCount);

		public static Vector<short> ShiftRightLogical(Vector<short> value, int shiftCount) => ShiftRightLogical<short>(value, shiftCount);

		public static Vector<int> ShiftRightLogical(Vector<int> value, int shiftCount) => ShiftRightLogical<int>(value, shiftCount);

		public static Vector<long> ShiftRightLogical(Vector<long> value, int shiftCount) => ShiftRightLogical<long>(value, shiftCount);

		public static Vector<nint> ShiftRightLogical(Vector<nint> value, int shiftCount)
		{
			return ShiftRightLogical<long>(value.As<nint, long>(), shiftCount).As<long, nint>();
			return ShiftRightLogical<int>(value.As<nint, int>(), shiftCount).As<int, nint>();
		}

		public static Vector<nuint> ShiftRightLogical(Vector<nuint> value, int shiftCount)
		{
			return ShiftRightLogical<ulong>(value.As<nuint, ulong>(), shiftCount).As<ulong, nuint>();
			return ShiftRightLogical<uint>(value.As<nuint, uint>(), shiftCount).As<uint, nuint>();
		}

		public static Vector<sbyte> ShiftRightLogical(Vector<sbyte> value, int shiftCount) => ShiftRightLogical<sbyte>(value, shiftCount);

		public static Vector<ushort> ShiftRightLogical(Vector<ushort> value, int shiftCount) => ShiftRightLogical<ushort>(value, shiftCount);

		public static Vector<uint> ShiftRightLogical(Vector<uint> value, int shiftCount) => ShiftRightLogical<uint>(value, shiftCount);

		public static Vector<ulong> ShiftRightLogical(Vector<ulong> value, int shiftCount) => ShiftRightLogical<ulong>(value, shiftCount);

		// ---- comparison ----

		/// <summary>Compares element by element: all bits of an element of the result are set where the comparison holds, and none where it does not.</summary>
		public static Vector<T> Equals<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Equals(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Equals(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> GreaterThan<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThan(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.GreaterThan(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> GreaterThanOrEqual<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanOrEqual(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.GreaterThanOrEqual(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> LessThan<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThan(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.LessThan(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> LessThanOrEqual<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanOrEqual(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.LessThanOrEqual(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static Vector<T> IsNaN<T>(Vector<T> vector)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return OnesComplement(Equals(vector, vector));
			return default;
		}

		/// <summary>All bits set for the elements whose sign bit is set.</summary>
		public static Vector<T> IsNegative<T>(Vector<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(AsVectorInt32(vector), default).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(AsVectorInt64(vector), default).As<long, T>();
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return default;
			return LessThan(vector, default);
		}

		public static bool EqualsAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.EqualsAll(left.AsVector256(), right.AsVector256());
			return Vector128.EqualsAll(left.AsVector128(), right.AsVector128());
		}

		public static bool EqualsAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.EqualsAny(left.AsVector256(), right.AsVector256());
			return Vector128.EqualsAny(left.AsVector128(), right.AsVector128());
		}

		public static bool GreaterThanAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanAll(left.AsVector256(), right.AsVector256());
			return Vector128.GreaterThanAll(left.AsVector128(), right.AsVector128());
		}

		public static bool GreaterThanAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanAny(left.AsVector256(), right.AsVector256());
			return Vector128.GreaterThanAny(left.AsVector128(), right.AsVector128());
		}

		public static bool GreaterThanOrEqualAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanOrEqualAll(left.AsVector256(), right.AsVector256());
			return Vector128.GreaterThanOrEqualAll(left.AsVector128(), right.AsVector128());
		}

		public static bool GreaterThanOrEqualAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanOrEqualAny(left.AsVector256(), right.AsVector256());
			return Vector128.GreaterThanOrEqualAny(left.AsVector128(), right.AsVector128());
		}

		public static bool LessThanAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanAll(left.AsVector256(), right.AsVector256());
			return Vector128.LessThanAll(left.AsVector128(), right.AsVector128());
		}

		public static bool LessThanAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanAny(left.AsVector256(), right.AsVector256());
			return Vector128.LessThanAny(left.AsVector128(), right.AsVector128());
		}

		public static bool LessThanOrEqualAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanOrEqualAll(left.AsVector256(), right.AsVector256());
			return Vector128.LessThanOrEqualAll(left.AsVector128(), right.AsVector128());
		}

		public static bool LessThanOrEqualAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanOrEqualAny(left.AsVector256(), right.AsVector256());
			return Vector128.LessThanOrEqualAny(left.AsVector128(), right.AsVector128());
		}

		// ---- rounding and conversion ----

		public static Vector<float> Floor(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Floor(vector.AsVector256()).AsVector();
			return Vector128.Floor(vector.AsVector128()).AsVector();
		}

		public static Vector<double> Floor(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Floor(vector.AsVector256()).AsVector();
			return Vector128.Floor(vector.AsVector128()).AsVector();
		}

		public static Vector<float> Ceiling(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Ceiling(vector.AsVector256()).AsVector();
			return Vector128.Ceiling(vector.AsVector128()).AsVector();
		}

		public static Vector<double> Ceiling(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Ceiling(vector.AsVector256()).AsVector();
			return Vector128.Ceiling(vector.AsVector128()).AsVector();
		}

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		public static Vector<float> Round(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Round(vector.AsVector256()).AsVector();
			return Vector128.Round(vector.AsVector128()).AsVector();
		}

		public static Vector<double> Round(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Round(vector.AsVector256()).AsVector();
			return Vector128.Round(vector.AsVector128()).AsVector();
		}

		public static Vector<float> Truncate(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Truncate(vector.AsVector256()).AsVector();
			return Vector128.Truncate(vector.AsVector128()).AsVector();
		}

		public static Vector<double> Truncate(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Truncate(vector.AsVector256()).AsVector();
			return Vector128.Truncate(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector<int> ConvertToInt32(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToInt32(vector.AsVector256()).AsVector();
			return Vector128.ConvertToInt32(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts with the instruction of the CPU, which is faster than <see cref="ConvertToInt32(Vector{float})"/> and differs from it for values out of range and NaN: on x86 they become int.MinValue. Deviation from .NET: that is also the result where no instruction is used.</summary>
		public static Vector<int> ConvertToInt32Native(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToInt32Native(vector.AsVector256()).AsVector();
			return Vector128.ConvertToInt32Native(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector<uint> ConvertToUInt32(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToUInt32(vector.AsVector256()).AsVector();
			return Vector128.ConvertToUInt32(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector<long> ConvertToInt64(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToInt64(vector.AsVector256()).AsVector();
			return Vector128.ConvertToInt64(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		public static Vector<ulong> ConvertToUInt64(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToUInt64(vector.AsVector256()).AsVector();
			return Vector128.ConvertToUInt64(vector.AsVector128()).AsVector();
		}

		public static Vector<float> ConvertToSingle(Vector<int> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToSingle(vector.AsVector256()).AsVector();
			return Vector128.ConvertToSingle(vector.AsVector128()).AsVector();
		}

		public static Vector<float> ConvertToSingle(Vector<uint> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToSingle(vector.AsVector256()).AsVector();
			return Vector128.ConvertToSingle(vector.AsVector128()).AsVector();
		}

		public static Vector<double> ConvertToDouble(Vector<long> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToDouble(vector.AsVector256()).AsVector();
			return Vector128.ConvertToDouble(vector.AsVector128()).AsVector();
		}

		public static Vector<double> ConvertToDouble(Vector<ulong> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToDouble(vector.AsVector256()).AsVector();
			return Vector128.ConvertToDouble(vector.AsVector128()).AsVector();
		}

		// ---- widening and narrowing ----

		// These are loops over the elements.

		/// <summary>Converts every element to the type of twice the size: the lower half of the elements goes to low and the upper half to high.</summary>
		public static void Widen(Vector<byte> source, out Vector<ushort> low, out Vector<ushort> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		public static void Widen(Vector<ushort> source, out Vector<uint> low, out Vector<uint> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		public static void Widen(Vector<uint> source, out Vector<ulong> low, out Vector<ulong> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		public static void Widen(Vector<sbyte> source, out Vector<short> low, out Vector<short> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		public static void Widen(Vector<short> source, out Vector<int> low, out Vector<int> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		public static void Widen(Vector<int> source, out Vector<long> low, out Vector<long> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		public static void Widen(Vector<float> source, out Vector<double> low, out Vector<double> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		/// <summary>Converts the lower half of the elements to the type of twice the size.</summary>
		public static Vector<ushort> WidenLower(Vector<byte> source)
		{
			Vector<ushort> result = default;
			for (int i = 0; i < Vector<ushort>.Count; i++) result.Set<ushort>(i, source.Get<byte>(i));
			return result;
		}

		public static Vector<uint> WidenLower(Vector<ushort> source)
		{
			Vector<uint> result = default;
			for (int i = 0; i < Vector<uint>.Count; i++) result.Set<uint>(i, source.Get<ushort>(i));
			return result;
		}

		public static Vector<ulong> WidenLower(Vector<uint> source)
		{
			Vector<ulong> result = default;
			for (int i = 0; i < Vector<ulong>.Count; i++) result.Set<ulong>(i, source.Get<uint>(i));
			return result;
		}

		public static Vector<short> WidenLower(Vector<sbyte> source)
		{
			Vector<short> result = default;
			for (int i = 0; i < Vector<short>.Count; i++) result.Set<short>(i, source.Get<sbyte>(i));
			return result;
		}

		public static Vector<int> WidenLower(Vector<short> source)
		{
			Vector<int> result = default;
			for (int i = 0; i < Vector<int>.Count; i++) result.Set<int>(i, source.Get<short>(i));
			return result;
		}

		public static Vector<long> WidenLower(Vector<int> source)
		{
			Vector<long> result = default;
			for (int i = 0; i < Vector<long>.Count; i++) result.Set<long>(i, source.Get<int>(i));
			return result;
		}

		public static Vector<double> WidenLower(Vector<float> source)
		{
			Vector<double> result = default;
			for (int i = 0; i < Vector<double>.Count; i++) result.Set<double>(i, source.Get<float>(i));
			return result;
		}

		/// <summary>Converts the upper half of the elements to the type of twice the size.</summary>
		public static Vector<ushort> WidenUpper(Vector<byte> source)
		{
			Vector<ushort> result = default;
			for (int i = 0; i < Vector<ushort>.Count; i++) result.Set<ushort>(i, source.Get<byte>(i + Vector<ushort>.Count));
			return result;
		}

		public static Vector<uint> WidenUpper(Vector<ushort> source)
		{
			Vector<uint> result = default;
			for (int i = 0; i < Vector<uint>.Count; i++) result.Set<uint>(i, source.Get<ushort>(i + Vector<uint>.Count));
			return result;
		}

		public static Vector<ulong> WidenUpper(Vector<uint> source)
		{
			Vector<ulong> result = default;
			for (int i = 0; i < Vector<ulong>.Count; i++) result.Set<ulong>(i, source.Get<uint>(i + Vector<ulong>.Count));
			return result;
		}

		public static Vector<short> WidenUpper(Vector<sbyte> source)
		{
			Vector<short> result = default;
			for (int i = 0; i < Vector<short>.Count; i++) result.Set<short>(i, source.Get<sbyte>(i + Vector<short>.Count));
			return result;
		}

		public static Vector<int> WidenUpper(Vector<short> source)
		{
			Vector<int> result = default;
			for (int i = 0; i < Vector<int>.Count; i++) result.Set<int>(i, source.Get<short>(i + Vector<int>.Count));
			return result;
		}

		public static Vector<long> WidenUpper(Vector<int> source)
		{
			Vector<long> result = default;
			for (int i = 0; i < Vector<long>.Count; i++) result.Set<long>(i, source.Get<int>(i + Vector<long>.Count));
			return result;
		}

		public static Vector<double> WidenUpper(Vector<float> source)
		{
			Vector<double> result = default;
			for (int i = 0; i < Vector<double>.Count; i++) result.Set<double>(i, source.Get<float>(i + Vector<double>.Count));
			return result;
		}

		/// <summary>Converts every element to the type of half the size, like a cast does that is not checked: integers keep their low bits. The elements of low come first.</summary>
		public static Vector<float> Narrow(Vector<double> low, Vector<double> high)
		{
			Vector<float> result = default;
			for (int i = 0; i < Vector<double>.Count; i++)
			{
				result.Set<float>(i, (float)low.Get<double>(i));
				result.Set<float>(i + Vector<double>.Count, (float)high.Get<double>(i));
			}
			return result;
		}

		public static Vector<sbyte> Narrow(Vector<short> low, Vector<short> high)
		{
			Vector<sbyte> result = default;
			for (int i = 0; i < Vector<short>.Count; i++)
			{
				result.Set<sbyte>(i, (sbyte)low.Get<short>(i));
				result.Set<sbyte>(i + Vector<short>.Count, (sbyte)high.Get<short>(i));
			}
			return result;
		}

		public static Vector<short> Narrow(Vector<int> low, Vector<int> high)
		{
			Vector<short> result = default;
			for (int i = 0; i < Vector<int>.Count; i++)
			{
				result.Set<short>(i, (short)low.Get<int>(i));
				result.Set<short>(i + Vector<int>.Count, (short)high.Get<int>(i));
			}
			return result;
		}

		public static Vector<int> Narrow(Vector<long> low, Vector<long> high)
		{
			Vector<int> result = default;
			for (int i = 0; i < Vector<long>.Count; i++)
			{
				result.Set<int>(i, (int)low.Get<long>(i));
				result.Set<int>(i + Vector<long>.Count, (int)high.Get<long>(i));
			}
			return result;
		}

		public static Vector<byte> Narrow(Vector<ushort> low, Vector<ushort> high)
		{
			Vector<byte> result = default;
			for (int i = 0; i < Vector<ushort>.Count; i++)
			{
				result.Set<byte>(i, (byte)low.Get<ushort>(i));
				result.Set<byte>(i + Vector<ushort>.Count, (byte)high.Get<ushort>(i));
			}
			return result;
		}

		public static Vector<ushort> Narrow(Vector<uint> low, Vector<uint> high)
		{
			Vector<ushort> result = default;
			for (int i = 0; i < Vector<uint>.Count; i++)
			{
				result.Set<ushort>(i, (ushort)low.Get<uint>(i));
				result.Set<ushort>(i + Vector<uint>.Count, (ushort)high.Get<uint>(i));
			}
			return result;
		}

		public static Vector<uint> Narrow(Vector<ulong> low, Vector<ulong> high)
		{
			Vector<uint> result = default;
			for (int i = 0; i < Vector<ulong>.Count; i++)
			{
				result.Set<uint>(i, (uint)low.Get<ulong>(i));
				result.Set<uint>(i + Vector<ulong>.Count, (uint)high.Get<ulong>(i));
			}
			return result;
		}

		// ---- comparisons and selection with integer masks ----

		public static Vector<int> Equals(Vector<float> left, Vector<float> right) => Equals<float>(left, right).As<float, int>();

		public static Vector<long> Equals(Vector<double> left, Vector<double> right) => Equals<double>(left, right).As<double, long>();

		public static Vector<int> Equals(Vector<int> left, Vector<int> right) => Equals<int>(left, right);

		public static Vector<long> Equals(Vector<long> left, Vector<long> right) => Equals<long>(left, right);

		public static Vector<int> GreaterThan(Vector<float> left, Vector<float> right) => GreaterThan<float>(left, right).As<float, int>();

		public static Vector<long> GreaterThan(Vector<double> left, Vector<double> right) => GreaterThan<double>(left, right).As<double, long>();

		public static Vector<int> GreaterThan(Vector<int> left, Vector<int> right) => GreaterThan<int>(left, right);

		public static Vector<long> GreaterThan(Vector<long> left, Vector<long> right) => GreaterThan<long>(left, right);

		public static Vector<int> GreaterThanOrEqual(Vector<float> left, Vector<float> right) => GreaterThanOrEqual<float>(left, right).As<float, int>();

		public static Vector<long> GreaterThanOrEqual(Vector<double> left, Vector<double> right) => GreaterThanOrEqual<double>(left, right).As<double, long>();

		public static Vector<int> GreaterThanOrEqual(Vector<int> left, Vector<int> right) => GreaterThanOrEqual<int>(left, right);

		public static Vector<long> GreaterThanOrEqual(Vector<long> left, Vector<long> right) => GreaterThanOrEqual<long>(left, right);

		public static Vector<int> LessThan(Vector<float> left, Vector<float> right) => LessThan<float>(left, right).As<float, int>();

		public static Vector<long> LessThan(Vector<double> left, Vector<double> right) => LessThan<double>(left, right).As<double, long>();

		public static Vector<int> LessThan(Vector<int> left, Vector<int> right) => LessThan<int>(left, right);

		public static Vector<long> LessThan(Vector<long> left, Vector<long> right) => LessThan<long>(left, right);

		public static Vector<int> LessThanOrEqual(Vector<float> left, Vector<float> right) => LessThanOrEqual<float>(left, right).As<float, int>();

		public static Vector<long> LessThanOrEqual(Vector<double> left, Vector<double> right) => LessThanOrEqual<double>(left, right).As<double, long>();

		public static Vector<int> LessThanOrEqual(Vector<int> left, Vector<int> right) => LessThanOrEqual<int>(left, right);

		public static Vector<long> LessThanOrEqual(Vector<long> left, Vector<long> right) => LessThanOrEqual<long>(left, right);

		public static Vector<float> ConditionalSelect(Vector<int> condition, Vector<float> left, Vector<float> right) => ConditionalSelect(condition.As<int, float>(), left, right);

		public static Vector<double> ConditionalSelect(Vector<long> condition, Vector<double> left, Vector<double> right) => ConditionalSelect(condition.As<long, double>(), left, right);
	}
}
