using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using IL2X;
using IL2X.Runtime;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Numerics
{
	/// <summary>
	/// Operations on <see cref="Vector{T}"/>. They are the operations of <see cref="Vector256"/> in a build
	/// where Vector&lt;T&gt; has 256 bits and those of <see cref="Vector128"/> in all others. Every operation
	/// picks the one of the two by the size of Vector&lt;T&gt; ('Vector&lt;byte&gt;.Count == 32'), not by
	/// <c>Vector256.IsHardwareAccelerated</c>: a build can put Vector256 on 256 bit instructions and leave
	/// Vector&lt;T&gt; at 128 bits.
	///
	/// How vector code is compiled (the model of .NET Native AOT):
	///  - <c>IsHardwareAccelerated</c>, the <c>IsSupported</c> of the hardware intrinsics classes, <c>Count</c> and
	///    'typeof(T) == typeof(float)' are constants of the SIMD level a program is compiled for
	///    (--simd-level on the command line). The compiler evaluates them while it lowers IL, and the side of a
	///    branch that is not taken is never compiled. Nothing is tested when the program runs.
	///  - What is left of a method is the one path for its element type and level: a hardware intrinsic
	///    where the level has one, and plain element by element code otherwise (always with --simd-level none).
	///  - The results are the same in every level; where .NET leaves a result to the CPU, the documentation
	///    of the member says what it is here.
	/// </summary>
	public static unsafe partial class Vector
	{
		/// <summary>Operations on Vector&lt;T&gt; use vector instructions in this build.</summary>
		public static extern bool IsHardwareAccelerated { [RuntimeIntrinsic(RuntimeIntrinsics.VectorIsHardwareAccelerated)] get; }

		// ---- reinterpretation ----

		/// <summary>The same bits as a vector of another element type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<TTo> As<TFrom, TTo>(this Vector<TFrom> vector) => *(Vector<TTo>*)&vector;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<sbyte> AsVectorSByte<T>(Vector<T> value) => *(Vector<sbyte>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<byte> AsVectorByte<T>(Vector<T> value) => *(Vector<byte>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<short> AsVectorInt16<T>(Vector<T> value) => *(Vector<short>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ushort> AsVectorUInt16<T>(Vector<T> value) => *(Vector<ushort>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> AsVectorInt32<T>(Vector<T> value) => *(Vector<int>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> AsVectorUInt32<T>(Vector<T> value) => *(Vector<uint>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> AsVectorInt64<T>(Vector<T> value) => *(Vector<long>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ulong> AsVectorUInt64<T>(Vector<T> value) => *(Vector<ulong>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> AsVectorSingle<T>(Vector<T> value) => *(Vector<float>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> AsVectorDouble<T>(Vector<T> value) => *(Vector<double>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<nint> AsVectorNInt<T>(Vector<T> value) => *(Vector<nint>*)&value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<nuint> AsVectorNUInt<T>(Vector<T> value) => *(Vector<nuint>*)&value;

		// ---- creation ----

		/// <summary>A vector with all elements set to the same value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Create<T>(T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Create(value).AsVector();
			return Vector128.Create(value).AsVector();
		}

		/// <summary>A vector whose elements are start, start + step, start + 2 * step and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> CreateSequence<T>(T start, T step)
		{
			Vector<T> result = default;
			for (int i = 0; i < Vector<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Add(start, Scalar<T>.Multiply(Scalar<T>.FromInt32(i), step));
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Create<T>(ReadOnlySpan<T> values)
		{
			if (values.Length < Vector<T>.Count) throw new ArgumentOutOfRangeException("values");
			return LoadUnsafe(in values[0]);
		}

		// ---- elements ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T GetElement<T>(this Vector<T> vector, int index)
		{
			if ((uint)index >= (uint)Vector<T>.Count) throw new ArgumentOutOfRangeException("index");
			return ((T*)&vector)[index];
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> WithElement<T>(this Vector<T> vector, int index, T value)
		{
			if ((uint)index >= (uint)Vector<T>.Count) throw new ArgumentOutOfRangeException("index");
			Vector<T> result = vector;
			((T*)&result)[index] = value;
			return result;
		}

		/// <summary>The first element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T ToScalar<T>(this Vector<T> vector) => *(T*)&vector;

		// ---- memory ----
		// Load, LoadUnsafe, Store and StoreUnsafe work for any address, so they copy the bytes: a read or write
		// through a pointer to the vector would let the C compiler rely on an aligned address, and on asm.js such
		// a read gives the bytes at the address rounded down.

		/// <summary>Reads a vector from memory, which does not have to be aligned.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Load<T>(T* source)
		{
			// RISC-V: Vector<T> is Vector128 there, or Vector256 where it has 256 bits (the extension zvl256b), which
			// read and write their bytes with one instruction. By the size of Vector<T>, not by what the build has:
			// --simd-vector can leave it at 128 bits in a build with registers of 256.
			if (RiscVVector.IsSupported) return Vector<byte>.Count == 32 ? Vector256.Load(source).AsVector() : Vector128.Load(source).AsVector();
			return Unsafe.ReadUnaligned<Vector<T>>(source);
		}

		/// <summary>Deviation from .NET: the alignment of the address is not checked; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> LoadAligned<T>(T* source) => *(Vector<T>*)source;

		/// <summary>Deviation from .NET: the alignment of the address is not checked and the read is an ordinary one; the vector is read like <see cref="Load{T}(T*)"/> reads it.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> LoadAlignedNonTemporal<T>(T* source) => *(Vector<T>*)source;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> LoadUnsafe<T>(ref readonly T source)
		{
			if (RiscVVector.IsSupported) return Vector<byte>.Count == 32 ? Vector256.LoadUnsafe(in source).AsVector() : Vector128.LoadUnsafe(in source).AsVector();
			fixed (T* pointer = &source) return Unsafe.ReadUnaligned<Vector<T>>(pointer);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> LoadUnsafe<T>(ref readonly T source, nuint elementOffset)
		{
			if (RiscVVector.IsSupported) return Vector<byte>.Count == 32 ? Vector256.LoadUnsafe(in source, elementOffset).AsVector() : Vector128.LoadUnsafe(in source, elementOffset).AsVector();
			fixed (T* pointer = &source) return Unsafe.ReadUnaligned<Vector<T>>(pointer + elementOffset);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Store<T>(this Vector<T> source, T* destination)
		{
			if (RiscVVector.IsSupported)
			{
				if (Vector<byte>.Count == 32) source.AsVector256().Store(destination);
				else source.AsVector128().Store(destination);
				return;
			}
			Unsafe.WriteUnaligned(destination, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreAligned<T>(this Vector<T> source, T* destination)
		{
			*(Vector<T>*)destination = source;
		}

		/// <summary>Deviation from .NET: the alignment of the address is not checked and the write is an ordinary one that goes through the cache.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreAlignedNonTemporal<T>(this Vector<T> source, T* destination)
		{
			*(Vector<T>*)destination = source;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreUnsafe<T>(this Vector<T> source, ref T destination)
		{
			if (RiscVVector.IsSupported)
			{
				if (Vector<byte>.Count == 32) source.AsVector256().StoreUnsafe(ref destination);
				else source.AsVector128().StoreUnsafe(ref destination);
				return;
			}
			fixed (T* pointer = &destination) Unsafe.WriteUnaligned(pointer, source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreUnsafe<T>(this Vector<T> source, ref T destination, nuint elementOffset)
		{
			if (RiscVVector.IsSupported)
			{
				if (Vector<byte>.Count == 32) source.AsVector256().StoreUnsafe(ref destination, elementOffset);
				else source.AsVector128().StoreUnsafe(ref destination, elementOffset);
				return;
			}
			fixed (T* pointer = &destination) Unsafe.WriteUnaligned(pointer + elementOffset, source);
		}

		// ---- arithmetic ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Add<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Add(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Add(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Subtract<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Subtract(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Subtract(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Multiply<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Multiply(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Multiply(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Multiply<T>(Vector<T> left, T right) => Multiply(left, Create(right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Multiply<T>(T left, Vector<T> right) => Multiply(Create(left), right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Divide<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Divide(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Divide(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Divide<T>(Vector<T> left, T right) => Divide(left, Create(right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Negate<T>(Vector<T> value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Negate(value.AsVector256()).AsVector();
			return Vector128.Negate(value.AsVector128()).AsVector();
		}

		/// <summary>The absolute values; like in .NET, the smallest value of a signed integer type stays what it is.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Abs<T>(Vector<T> value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Abs(value.AsVector256()).AsVector();
			return Vector128.Abs(value.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> SquareRoot<T>(Vector<T> value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Sqrt(value.AsVector256()).AsVector();
			return Vector128.Sqrt(value.AsVector128()).AsVector();
		}

		/// <summary>The sum of all elements. The elements are added in pairs, (e0 + e1) + (e2 + e3), with the halves of wider vectors added last: the order in which .NET adds them on the CPUs it has vector instructions for. It is the same in every SIMD level, so the rounding of floating point sums does not depend on the level.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Sum<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Sum(vector.AsVector256());
			return Vector128.Sum(vector.AsVector128());
		}

		/// <summary>The sum of the products of the elements, added in the order of <see cref="Sum{T}(Vector{T})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Dot<T>(Vector<T> left, Vector<T> right) => Sum(Multiply(left, right));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements. For floating point numbers this is the IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Min<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Min(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Min(left.AsVector128(), right.AsVector128()).AsVector();
		}

		/// <summary>The larger elements. For floating point numbers this is the IEEE 754 maximum, like Math.Max: NaN wins and +0 is larger than -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Max<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Max(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Max(left.AsVector128(), right.AsVector128()).AsVector();
		}

		/// <summary>'left &lt; right ? left : right' for every element, which is what the minimum instruction of x86 computes. Deviation from .NET, where the result for NaN and zeros of different sign depends on the CPU: it is the same on every target here.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> MinNative<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MinNative(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MinNative(left.AsVector128(), right.AsVector128()).AsVector();
		}

		/// <summary>'left &gt; right ? left : right' for every element; see <see cref="MinNative{T}(Vector{T}, Vector{T})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> MaxNative<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MaxNative(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MaxNative(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Clamp<T>(Vector<T> value, Vector<T> min, Vector<T> max) => Min(Max(value, min), max);

		// ---- bits ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> BitwiseAnd<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.BitwiseAnd(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.BitwiseAnd(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> BitwiseOr<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.BitwiseOr(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.BitwiseOr(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Xor<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Xor(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Xor(left.AsVector128(), right.AsVector128()).AsVector();
		}

		/// <summary>left &amp; ~right</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> AndNot<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.AndNot(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.AndNot(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> OnesComplement<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.OnesComplement(vector.AsVector256()).AsVector();
			return Vector128.OnesComplement(vector.AsVector128()).AsVector();
		}

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ConditionalSelect<T>(Vector<T> condition, Vector<T> left, Vector<T> right) => BitwiseOr(BitwiseAnd(left, condition), AndNot(right, condition));

		/// <summary>Shifts the bits of every element; like in .NET, only as many bits of the count are used as it takes to shift an element.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ShiftLeft<T>(Vector<T> value, int shiftCount)
		{
			if (Vector<byte>.Count == 32) return Vector256.ShiftLeft(value.AsVector256(), shiftCount).AsVector();
			return Vector128.ShiftLeft(value.AsVector128(), shiftCount).AsVector();
		}

		/// <summary>Shifts like the &gt;&gt; operator of the element type does: signed elements keep their sign.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ShiftRightArithmetic<T>(Vector<T> value, int shiftCount)
		{
			if (Vector<byte>.Count == 32) return Vector256.ShiftRightArithmetic(value.AsVector256(), shiftCount).AsVector();
			return Vector128.ShiftRightArithmetic(value.AsVector128(), shiftCount).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ShiftRightLogical<T>(Vector<T> value, int shiftCount)
		{
			if (Vector<byte>.Count == 32) return Vector256.ShiftRightLogical(value.AsVector256(), shiftCount).AsVector();
			return Vector128.ShiftRightLogical(value.AsVector128(), shiftCount).AsVector();
		}

		// The overloads .NET has for every element type. The pointer sized types are shifted as the integers of their size.

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<byte> ShiftLeft(Vector<byte> value, int shiftCount) => ShiftLeft<byte>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<short> ShiftLeft(Vector<short> value, int shiftCount) => ShiftLeft<short>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> ShiftLeft(Vector<int> value, int shiftCount) => ShiftLeft<int>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> ShiftLeft(Vector<long> value, int shiftCount) => ShiftLeft<long>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<nint> ShiftLeft(Vector<nint> value, int shiftCount)
		{
			if (sizeof(nint) == 8) return ShiftLeft<long>(value.As<nint, long>(), shiftCount).As<long, nint>();
			return ShiftLeft<int>(value.As<nint, int>(), shiftCount).As<int, nint>();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<nuint> ShiftLeft(Vector<nuint> value, int shiftCount)
		{
			if (sizeof(nuint) == 8) return ShiftLeft<ulong>(value.As<nuint, ulong>(), shiftCount).As<ulong, nuint>();
			return ShiftLeft<uint>(value.As<nuint, uint>(), shiftCount).As<uint, nuint>();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<sbyte> ShiftLeft(Vector<sbyte> value, int shiftCount) => ShiftLeft<sbyte>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ushort> ShiftLeft(Vector<ushort> value, int shiftCount) => ShiftLeft<ushort>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> ShiftLeft(Vector<uint> value, int shiftCount) => ShiftLeft<uint>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ulong> ShiftLeft(Vector<ulong> value, int shiftCount) => ShiftLeft<ulong>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<short> ShiftRightArithmetic(Vector<short> value, int shiftCount) => ShiftRightArithmetic<short>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> ShiftRightArithmetic(Vector<int> value, int shiftCount) => ShiftRightArithmetic<int>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> ShiftRightArithmetic(Vector<long> value, int shiftCount) => ShiftRightArithmetic<long>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<nint> ShiftRightArithmetic(Vector<nint> value, int shiftCount)
		{
			if (sizeof(nint) == 8) return ShiftRightArithmetic<long>(value.As<nint, long>(), shiftCount).As<long, nint>();
			return ShiftRightArithmetic<int>(value.As<nint, int>(), shiftCount).As<int, nint>();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<sbyte> ShiftRightArithmetic(Vector<sbyte> value, int shiftCount) => ShiftRightArithmetic<sbyte>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<byte> ShiftRightLogical(Vector<byte> value, int shiftCount) => ShiftRightLogical<byte>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<short> ShiftRightLogical(Vector<short> value, int shiftCount) => ShiftRightLogical<short>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> ShiftRightLogical(Vector<int> value, int shiftCount) => ShiftRightLogical<int>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> ShiftRightLogical(Vector<long> value, int shiftCount) => ShiftRightLogical<long>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<nint> ShiftRightLogical(Vector<nint> value, int shiftCount)
		{
			if (sizeof(nint) == 8) return ShiftRightLogical<long>(value.As<nint, long>(), shiftCount).As<long, nint>();
			return ShiftRightLogical<int>(value.As<nint, int>(), shiftCount).As<int, nint>();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<nuint> ShiftRightLogical(Vector<nuint> value, int shiftCount)
		{
			if (sizeof(nuint) == 8) return ShiftRightLogical<ulong>(value.As<nuint, ulong>(), shiftCount).As<ulong, nuint>();
			return ShiftRightLogical<uint>(value.As<nuint, uint>(), shiftCount).As<uint, nuint>();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<sbyte> ShiftRightLogical(Vector<sbyte> value, int shiftCount) => ShiftRightLogical<sbyte>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ushort> ShiftRightLogical(Vector<ushort> value, int shiftCount) => ShiftRightLogical<ushort>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> ShiftRightLogical(Vector<uint> value, int shiftCount) => ShiftRightLogical<uint>(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ulong> ShiftRightLogical(Vector<ulong> value, int shiftCount) => ShiftRightLogical<ulong>(value, shiftCount);

		// ---- comparison ----

		/// <summary>Compares element by element: all bits of an element of the result are set where the comparison holds, and none where it does not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Equals<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.Equals(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.Equals(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> GreaterThan<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThan(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.GreaterThan(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> GreaterThanOrEqual<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanOrEqual(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.GreaterThanOrEqual(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> LessThan<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThan(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.LessThan(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> LessThanOrEqual<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanOrEqual(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.LessThanOrEqual(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsNaN<T>(Vector<T> vector)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return OnesComplement(Equals(vector, vector));
			return default;
		}

		/// <summary>All bits set for the elements whose sign bit is set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsNegative<T>(Vector<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(AsVectorInt32(vector), default).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(AsVectorInt64(vector), default).As<long, T>();
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return default;
			return LessThan(vector, default);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.EqualsAll(left.AsVector256(), right.AsVector256());
			return Vector128.EqualsAll(left.AsVector128(), right.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.EqualsAny(left.AsVector256(), right.AsVector256());
			return Vector128.EqualsAny(left.AsVector128(), right.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanAll(left.AsVector256(), right.AsVector256());
			return Vector128.GreaterThanAll(left.AsVector128(), right.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanAny(left.AsVector256(), right.AsVector256());
			return Vector128.GreaterThanAny(left.AsVector128(), right.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanOrEqualAll(left.AsVector256(), right.AsVector256());
			return Vector128.GreaterThanOrEqualAll(left.AsVector128(), right.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.GreaterThanOrEqualAny(left.AsVector256(), right.AsVector256());
			return Vector128.GreaterThanOrEqualAny(left.AsVector128(), right.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanAll(left.AsVector256(), right.AsVector256());
			return Vector128.LessThanAll(left.AsVector128(), right.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanAny(left.AsVector256(), right.AsVector256());
			return Vector128.LessThanAny(left.AsVector128(), right.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAll<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanOrEqualAll(left.AsVector256(), right.AsVector256());
			return Vector128.LessThanOrEqualAll(left.AsVector128(), right.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAny<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.LessThanOrEqualAny(left.AsVector256(), right.AsVector256());
			return Vector128.LessThanOrEqualAny(left.AsVector128(), right.AsVector128());
		}

		// ---- rounding and conversion ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Floor(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Floor(vector.AsVector256()).AsVector();
			return Vector128.Floor(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Floor(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Floor(vector.AsVector256()).AsVector();
			return Vector128.Floor(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Ceiling(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Ceiling(vector.AsVector256()).AsVector();
			return Vector128.Ceiling(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Ceiling(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Ceiling(vector.AsVector256()).AsVector();
			return Vector128.Ceiling(vector.AsVector128()).AsVector();
		}

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Round(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Round(vector.AsVector256()).AsVector();
			return Vector128.Round(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Round(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Round(vector.AsVector256()).AsVector();
			return Vector128.Round(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Truncate(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Truncate(vector.AsVector256()).AsVector();
			return Vector128.Truncate(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Truncate(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Truncate(vector.AsVector256()).AsVector();
			return Vector128.Truncate(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> ConvertToInt32(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToInt32(vector.AsVector256()).AsVector();
			return Vector128.ConvertToInt32(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts with the instruction of the CPU, which is faster than <see cref="ConvertToInt32(Vector{float})"/> and differs from it for values out of range and NaN: on x86 they become int.MinValue. Deviation from .NET: that is also the result where no instruction is used.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> ConvertToInt32Native(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToInt32Native(vector.AsVector256()).AsVector();
			return Vector128.ConvertToInt32Native(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> ConvertToUInt32(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToUInt32(vector.AsVector256()).AsVector();
			return Vector128.ConvertToUInt32(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> ConvertToInt64(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToInt64(vector.AsVector256()).AsVector();
			return Vector128.ConvertToInt64(vector.AsVector128()).AsVector();
		}

		/// <summary>Converts like a cast does in .NET: values out of range become the closest value of the type and NaN becomes 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ulong> ConvertToUInt64(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToUInt64(vector.AsVector256()).AsVector();
			return Vector128.ConvertToUInt64(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> ConvertToSingle(Vector<int> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToSingle(vector.AsVector256()).AsVector();
			return Vector128.ConvertToSingle(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> ConvertToSingle(Vector<uint> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToSingle(vector.AsVector256()).AsVector();
			return Vector128.ConvertToSingle(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> ConvertToDouble(Vector<long> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToDouble(vector.AsVector256()).AsVector();
			return Vector128.ConvertToDouble(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> ConvertToDouble(Vector<ulong> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToDouble(vector.AsVector256()).AsVector();
			return Vector128.ConvertToDouble(vector.AsVector128()).AsVector();
		}

		// ---- widening and narrowing ----

		// These are loops over the elements in every SIMD level: the number of elements is a constant, which
		// lets the C compiler unroll them and use the vector instructions of the target.

		/// <summary>Converts every element to the type of twice the size: the lower half of the elements goes to low and the upper half to high.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Widen(Vector<byte> source, out Vector<ushort> low, out Vector<ushort> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Widen(Vector<ushort> source, out Vector<uint> low, out Vector<uint> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Widen(Vector<uint> source, out Vector<ulong> low, out Vector<ulong> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Widen(Vector<sbyte> source, out Vector<short> low, out Vector<short> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Widen(Vector<short> source, out Vector<int> low, out Vector<int> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Widen(Vector<int> source, out Vector<long> low, out Vector<long> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Widen(Vector<float> source, out Vector<double> low, out Vector<double> high)
		{
			low = WidenLower(source);
			high = WidenUpper(source);
		}

		/// <summary>Converts the lower half of the elements to the type of twice the size.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ushort> WidenLower(Vector<byte> source)
		{
			Vector<ushort> result = default;
			for (int i = 0; i < Vector<ushort>.Count; i++) ((ushort*)&result)[i] = ((byte*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> WidenLower(Vector<ushort> source)
		{
			Vector<uint> result = default;
			for (int i = 0; i < Vector<uint>.Count; i++) ((uint*)&result)[i] = ((ushort*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ulong> WidenLower(Vector<uint> source)
		{
			Vector<ulong> result = default;
			for (int i = 0; i < Vector<ulong>.Count; i++) ((ulong*)&result)[i] = ((uint*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<short> WidenLower(Vector<sbyte> source)
		{
			Vector<short> result = default;
			for (int i = 0; i < Vector<short>.Count; i++) ((short*)&result)[i] = ((sbyte*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> WidenLower(Vector<short> source)
		{
			Vector<int> result = default;
			for (int i = 0; i < Vector<int>.Count; i++) ((int*)&result)[i] = ((short*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> WidenLower(Vector<int> source)
		{
			Vector<long> result = default;
			for (int i = 0; i < Vector<long>.Count; i++) ((long*)&result)[i] = ((int*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> WidenLower(Vector<float> source)
		{
			Vector<double> result = default;
			for (int i = 0; i < Vector<double>.Count; i++) ((double*)&result)[i] = ((float*)&source)[i];
			return result;
		}

		/// <summary>Converts the upper half of the elements to the type of twice the size.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ushort> WidenUpper(Vector<byte> source)
		{
			Vector<ushort> result = default;
			for (int i = 0; i < Vector<ushort>.Count; i++) ((ushort*)&result)[i] = ((byte*)&source)[i + Vector<ushort>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> WidenUpper(Vector<ushort> source)
		{
			Vector<uint> result = default;
			for (int i = 0; i < Vector<uint>.Count; i++) ((uint*)&result)[i] = ((ushort*)&source)[i + Vector<uint>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ulong> WidenUpper(Vector<uint> source)
		{
			Vector<ulong> result = default;
			for (int i = 0; i < Vector<ulong>.Count; i++) ((ulong*)&result)[i] = ((uint*)&source)[i + Vector<ulong>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<short> WidenUpper(Vector<sbyte> source)
		{
			Vector<short> result = default;
			for (int i = 0; i < Vector<short>.Count; i++) ((short*)&result)[i] = ((sbyte*)&source)[i + Vector<short>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> WidenUpper(Vector<short> source)
		{
			Vector<int> result = default;
			for (int i = 0; i < Vector<int>.Count; i++) ((int*)&result)[i] = ((short*)&source)[i + Vector<int>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> WidenUpper(Vector<int> source)
		{
			Vector<long> result = default;
			for (int i = 0; i < Vector<long>.Count; i++) ((long*)&result)[i] = ((int*)&source)[i + Vector<long>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> WidenUpper(Vector<float> source)
		{
			Vector<double> result = default;
			for (int i = 0; i < Vector<double>.Count; i++) ((double*)&result)[i] = ((float*)&source)[i + Vector<double>.Count];
			return result;
		}

		/// <summary>Converts every element to the type of half the size, like a cast does that is not checked: integers keep their low bits. The elements of low come first.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Narrow(Vector<double> low, Vector<double> high)
		{
			Vector<float> result = default;
			for (int i = 0; i < Vector<double>.Count; i++)
			{
				((float*)&result)[i] = (float)((double*)&low)[i];
				((float*)&result)[i + Vector<double>.Count] = (float)((double*)&high)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<sbyte> Narrow(Vector<short> low, Vector<short> high)
		{
			Vector<sbyte> result = default;
			for (int i = 0; i < Vector<short>.Count; i++)
			{
				((sbyte*)&result)[i] = (sbyte)((short*)&low)[i];
				((sbyte*)&result)[i + Vector<short>.Count] = (sbyte)((short*)&high)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<short> Narrow(Vector<int> low, Vector<int> high)
		{
			Vector<short> result = default;
			for (int i = 0; i < Vector<int>.Count; i++)
			{
				((short*)&result)[i] = (short)((int*)&low)[i];
				((short*)&result)[i + Vector<int>.Count] = (short)((int*)&high)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> Narrow(Vector<long> low, Vector<long> high)
		{
			Vector<int> result = default;
			for (int i = 0; i < Vector<long>.Count; i++)
			{
				((int*)&result)[i] = (int)((long*)&low)[i];
				((int*)&result)[i + Vector<long>.Count] = (int)((long*)&high)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<byte> Narrow(Vector<ushort> low, Vector<ushort> high)
		{
			Vector<byte> result = default;
			for (int i = 0; i < Vector<ushort>.Count; i++)
			{
				((byte*)&result)[i] = (byte)((ushort*)&low)[i];
				((byte*)&result)[i + Vector<ushort>.Count] = (byte)((ushort*)&high)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ushort> Narrow(Vector<uint> low, Vector<uint> high)
		{
			Vector<ushort> result = default;
			for (int i = 0; i < Vector<uint>.Count; i++)
			{
				((ushort*)&result)[i] = (ushort)((uint*)&low)[i];
				((ushort*)&result)[i + Vector<uint>.Count] = (ushort)((uint*)&high)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> Narrow(Vector<ulong> low, Vector<ulong> high)
		{
			Vector<uint> result = default;
			for (int i = 0; i < Vector<ulong>.Count; i++)
			{
				((uint*)&result)[i] = (uint)((ulong*)&low)[i];
				((uint*)&result)[i + Vector<ulong>.Count] = (uint)((ulong*)&high)[i];
			}
			return result;
		}

		// ---- comparisons and selection with integer masks ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> Equals(Vector<float> left, Vector<float> right) => Equals<float>(left, right).As<float, int>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> Equals(Vector<double> left, Vector<double> right) => Equals<double>(left, right).As<double, long>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> Equals(Vector<int> left, Vector<int> right) => Equals<int>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> Equals(Vector<long> left, Vector<long> right) => Equals<long>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> GreaterThan(Vector<float> left, Vector<float> right) => GreaterThan<float>(left, right).As<float, int>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> GreaterThan(Vector<double> left, Vector<double> right) => GreaterThan<double>(left, right).As<double, long>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> GreaterThan(Vector<int> left, Vector<int> right) => GreaterThan<int>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> GreaterThan(Vector<long> left, Vector<long> right) => GreaterThan<long>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> GreaterThanOrEqual(Vector<float> left, Vector<float> right) => GreaterThanOrEqual<float>(left, right).As<float, int>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> GreaterThanOrEqual(Vector<double> left, Vector<double> right) => GreaterThanOrEqual<double>(left, right).As<double, long>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> GreaterThanOrEqual(Vector<int> left, Vector<int> right) => GreaterThanOrEqual<int>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> GreaterThanOrEqual(Vector<long> left, Vector<long> right) => GreaterThanOrEqual<long>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> LessThan(Vector<float> left, Vector<float> right) => LessThan<float>(left, right).As<float, int>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> LessThan(Vector<double> left, Vector<double> right) => LessThan<double>(left, right).As<double, long>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> LessThan(Vector<int> left, Vector<int> right) => LessThan<int>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> LessThan(Vector<long> left, Vector<long> right) => LessThan<long>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> LessThanOrEqual(Vector<float> left, Vector<float> right) => LessThanOrEqual<float>(left, right).As<float, int>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> LessThanOrEqual(Vector<double> left, Vector<double> right) => LessThanOrEqual<double>(left, right).As<double, long>();

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> LessThanOrEqual(Vector<int> left, Vector<int> right) => LessThanOrEqual<int>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> LessThanOrEqual(Vector<long> left, Vector<long> right) => LessThanOrEqual<long>(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> ConditionalSelect(Vector<int> condition, Vector<float> left, Vector<float> right) => ConditionalSelect(condition.As<int, float>(), left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> ConditionalSelect(Vector<long> condition, Vector<double> left, Vector<double> right) => ConditionalSelect(condition.As<long, double>(), left, right);
	}
}
