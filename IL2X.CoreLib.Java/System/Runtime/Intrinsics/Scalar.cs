using System.Runtime.CompilerServices;
using IL2X.Runtime;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// Arithmetic on a value of one of the element types of vectors, for the code of the vector types, which is
	/// all element by element on the Java target.
	///
	/// 'typeof(T) == typeof(float)' is a constant in every instantiation, which the compiler evaluates while it
	/// lowers IL: only the line of the actual element type is compiled, and the casts through object on it cost
	/// nothing (boxing a value and unboxing it again as the same type is the value).
	///
	/// Deviation from .NET, which uses generic math (static abstract interface members) here.
	/// </summary>
	internal static class Scalar<T>
	{
		// ---- the bits of an element (the Java target: a vector is its bits, see Vector128<T>) ----

		/// <summary>The size of T in bytes.</summary>
		public static int Size
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return 1;
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return 2;
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return 4;
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return 8;
				if (typeof(T) == typeof(nint) || typeof(T) == typeof(nuint)) return 8;
				ThrowHelper.ThrowNotSupported();
				return 1;
			}
		}

		/// <summary>The size of T in bits.</summary>
		public static int Bits
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Size * 8;
		}

		/// <summary>A number with the lowest bits set, as many as T has.</summary>
		public static ulong Mask
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Size == 8 ? ulong.MaxValue : (1UL << Bits) - 1;
		}

		/// <summary>The bits of a value in the lowest bits of a number; the rest is zero.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ulong ToBits(T value)
		{
			if (typeof(T) == typeof(sbyte)) return (byte)(sbyte)(object)value!;
			if (typeof(T) == typeof(byte)) return (byte)(object)value!;
			if (typeof(T) == typeof(short)) return (ushort)(short)(object)value!;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)value!;
			if (typeof(T) == typeof(int)) return (uint)(int)(object)value!;
			if (typeof(T) == typeof(uint)) return (uint)(object)value!;
			if (typeof(T) == typeof(long)) return (ulong)(long)(object)value!;
			if (typeof(T) == typeof(ulong)) return (ulong)(object)value!;
			if (typeof(T) == typeof(float)) return BitConverter.SingleToUInt32Bits((float)(object)value!);
			if (typeof(T) == typeof(double)) return BitConverter.DoubleToUInt64Bits((double)(object)value!);
			if (typeof(T) == typeof(nint)) return (ulong)(nint)(object)value!;
			if (typeof(T) == typeof(nuint)) return (ulong)(nuint)(object)value!;
			ThrowHelper.ThrowNotSupported();
			return 0;
		}

		/// <summary>The value whose bits are the lowest bits of a number; the bits above them are not looked at.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T FromBits(ulong bits)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)bits;
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)bits;
			if (typeof(T) == typeof(short)) return (T)(object)(short)bits;
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)bits;
			if (typeof(T) == typeof(int)) return (T)(object)(int)bits;
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)bits;
			if (typeof(T) == typeof(long)) return (T)(object)(long)bits;
			if (typeof(T) == typeof(ulong)) return (T)(object)bits;
			if (typeof(T) == typeof(float)) return (T)(object)BitConverter.UInt32BitsToSingle((uint)bits);
			if (typeof(T) == typeof(double)) return (T)(object)BitConverter.UInt64BitsToDouble(bits);
			if (typeof(T) == typeof(nint)) return (T)(object)(nint)bits;
			if (typeof(T) == typeof(nuint)) return (T)(object)(nuint)bits;
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		// ---- arithmetic ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Add(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)((sbyte)(object)left! + (sbyte)(object)right!);
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)((byte)(object)left! + (byte)(object)right!);
			if (typeof(T) == typeof(short)) return (T)(object)(short)((short)(object)left! + (short)(object)right!);
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)((ushort)(object)left! + (ushort)(object)right!);
			if (typeof(T) == typeof(int)) return (T)(object)(int)((int)(object)left! + (int)(object)right!);
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)((uint)(object)left! + (uint)(object)right!);
			if (typeof(T) == typeof(long)) return (T)(object)(long)((long)(object)left! + (long)(object)right!);
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)((ulong)(object)left! + (ulong)(object)right!);
			if (typeof(T) == typeof(float)) return (T)(object)(float)((float)(object)left! + (float)(object)right!);
			if (typeof(T) == typeof(double)) return (T)(object)(double)((double)(object)left! + (double)(object)right!);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Subtract(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)((sbyte)(object)left! - (sbyte)(object)right!);
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)((byte)(object)left! - (byte)(object)right!);
			if (typeof(T) == typeof(short)) return (T)(object)(short)((short)(object)left! - (short)(object)right!);
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)((ushort)(object)left! - (ushort)(object)right!);
			if (typeof(T) == typeof(int)) return (T)(object)(int)((int)(object)left! - (int)(object)right!);
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)((uint)(object)left! - (uint)(object)right!);
			if (typeof(T) == typeof(long)) return (T)(object)(long)((long)(object)left! - (long)(object)right!);
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)((ulong)(object)left! - (ulong)(object)right!);
			if (typeof(T) == typeof(float)) return (T)(object)(float)((float)(object)left! - (float)(object)right!);
			if (typeof(T) == typeof(double)) return (T)(object)(double)((double)(object)left! - (double)(object)right!);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Multiply(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)((sbyte)(object)left! * (sbyte)(object)right!);
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)((byte)(object)left! * (byte)(object)right!);
			if (typeof(T) == typeof(short)) return (T)(object)(short)((short)(object)left! * (short)(object)right!);
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)((ushort)(object)left! * (ushort)(object)right!);
			if (typeof(T) == typeof(int)) return (T)(object)(int)((int)(object)left! * (int)(object)right!);
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)((uint)(object)left! * (uint)(object)right!);
			if (typeof(T) == typeof(long)) return (T)(object)(long)((long)(object)left! * (long)(object)right!);
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)((ulong)(object)left! * (ulong)(object)right!);
			if (typeof(T) == typeof(float)) return (T)(object)(float)((float)(object)left! * (float)(object)right!);
			if (typeof(T) == typeof(double)) return (T)(object)(double)((double)(object)left! * (double)(object)right!);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Divide(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)((sbyte)(object)left! / (sbyte)(object)right!);
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)((byte)(object)left! / (byte)(object)right!);
			if (typeof(T) == typeof(short)) return (T)(object)(short)((short)(object)left! / (short)(object)right!);
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)((ushort)(object)left! / (ushort)(object)right!);
			if (typeof(T) == typeof(int)) return (T)(object)(int)((int)(object)left! / (int)(object)right!);
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)((uint)(object)left! / (uint)(object)right!);
			if (typeof(T) == typeof(long)) return (T)(object)(long)((long)(object)left! / (long)(object)right!);
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)((ulong)(object)left! / (ulong)(object)right!);
			if (typeof(T) == typeof(float)) return (T)(object)(float)((float)(object)left! / (float)(object)right!);
			if (typeof(T) == typeof(double)) return (T)(object)(double)((double)(object)left! / (double)(object)right!);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Negate(T value)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)(0 - (sbyte)(object)value!);
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)(0 - (byte)(object)value!);
			if (typeof(T) == typeof(short)) return (T)(object)(short)(0 - (short)(object)value!);
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)(0 - (ushort)(object)value!);
			if (typeof(T) == typeof(int)) return (T)(object)(int)(0 - (int)(object)value!);
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)(0 - (uint)(object)value!);
			if (typeof(T) == typeof(long)) return (T)(object)(long)(0 - (long)(object)value!);
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)(0 - (ulong)(object)value!);
			if (typeof(T) == typeof(float)) return (T)(object)(-(float)(object)value!);
			if (typeof(T) == typeof(double)) return (T)(object)(-(double)(object)value!);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		/// <summary>The absolute value; like for vectors in .NET, the smallest value of a signed integer type stays what it is.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Abs(T value)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)((sbyte)(object)value! < 0 ? 0 - (sbyte)(object)value! : (sbyte)(object)value!);
			if (typeof(T) == typeof(byte)) return value;
			if (typeof(T) == typeof(short)) return (T)(object)(short)((short)(object)value! < 0 ? 0 - (short)(object)value! : (short)(object)value!);
			if (typeof(T) == typeof(ushort)) return value;
			if (typeof(T) == typeof(int)) return (T)(object)(int)((int)(object)value! < 0 ? 0 - (int)(object)value! : (int)(object)value!);
			if (typeof(T) == typeof(uint)) return value;
			if (typeof(T) == typeof(long)) return (T)(object)(long)((long)(object)value! < 0 ? 0 - (long)(object)value! : (long)(object)value!);
			if (typeof(T) == typeof(ulong)) return value;
			if (typeof(T) == typeof(float)) return (T)(object)MathF.Abs((float)(object)value!);
			if (typeof(T) == typeof(double)) return (T)(object)Math.Abs((double)(object)value!);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Sqrt(T value)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)(Math.Sqrt((double)(sbyte)(object)value!));
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)(Math.Sqrt((double)(byte)(object)value!));
			if (typeof(T) == typeof(short)) return (T)(object)(short)(Math.Sqrt((double)(short)(object)value!));
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)(Math.Sqrt((double)(ushort)(object)value!));
			if (typeof(T) == typeof(int)) return (T)(object)(int)(Math.Sqrt((double)(int)(object)value!));
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)(Math.Sqrt((double)(uint)(object)value!));
			if (typeof(T) == typeof(long)) return (T)(object)(long)(Math.Sqrt((double)(long)(object)value!));
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)(Math.Sqrt((double)(ulong)(object)value!));
			if (typeof(T) == typeof(float)) return (T)(object)MathF.Sqrt((float)(object)value!);
			if (typeof(T) == typeof(double)) return (T)(object)Math.Sqrt((double)(object)value!);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		// Min and Max of floating point numbers are the IEEE 754 minimum and maximum, like Math.Min and Math.Max.

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Min(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)left! < (sbyte)(object)right! ? left : right;
			if (typeof(T) == typeof(byte)) return (byte)(object)left! < (byte)(object)right! ? left : right;
			if (typeof(T) == typeof(short)) return (short)(object)left! < (short)(object)right! ? left : right;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)left! < (ushort)(object)right! ? left : right;
			if (typeof(T) == typeof(int)) return (int)(object)left! < (int)(object)right! ? left : right;
			if (typeof(T) == typeof(uint)) return (uint)(object)left! < (uint)(object)right! ? left : right;
			if (typeof(T) == typeof(long)) return (long)(object)left! < (long)(object)right! ? left : right;
			if (typeof(T) == typeof(ulong)) return (ulong)(object)left! < (ulong)(object)right! ? left : right;
			if (typeof(T) == typeof(float)) return (T)(object)Math.Min((float)(object)left!, (float)(object)right!);
			if (typeof(T) == typeof(double)) return (T)(object)Math.Min((double)(object)left!, (double)(object)right!);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Max(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)left! > (sbyte)(object)right! ? left : right;
			if (typeof(T) == typeof(byte)) return (byte)(object)left! > (byte)(object)right! ? left : right;
			if (typeof(T) == typeof(short)) return (short)(object)left! > (short)(object)right! ? left : right;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)left! > (ushort)(object)right! ? left : right;
			if (typeof(T) == typeof(int)) return (int)(object)left! > (int)(object)right! ? left : right;
			if (typeof(T) == typeof(uint)) return (uint)(object)left! > (uint)(object)right! ? left : right;
			if (typeof(T) == typeof(long)) return (long)(object)left! > (long)(object)right! ? left : right;
			if (typeof(T) == typeof(ulong)) return (ulong)(object)left! > (ulong)(object)right! ? left : right;
			if (typeof(T) == typeof(float)) return (T)(object)Math.Max((float)(object)left!, (float)(object)right!);
			if (typeof(T) == typeof(double)) return (T)(object)Math.Max((double)(object)left!, (double)(object)right!);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool Equals(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)left! == (sbyte)(object)right!;
			if (typeof(T) == typeof(byte)) return (byte)(object)left! == (byte)(object)right!;
			if (typeof(T) == typeof(short)) return (short)(object)left! == (short)(object)right!;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)left! == (ushort)(object)right!;
			if (typeof(T) == typeof(int)) return (int)(object)left! == (int)(object)right!;
			if (typeof(T) == typeof(uint)) return (uint)(object)left! == (uint)(object)right!;
			if (typeof(T) == typeof(long)) return (long)(object)left! == (long)(object)right!;
			if (typeof(T) == typeof(ulong)) return (ulong)(object)left! == (ulong)(object)right!;
			if (typeof(T) == typeof(float)) return (float)(object)left! == (float)(object)right!;
			if (typeof(T) == typeof(double)) return (double)(object)left! == (double)(object)right!;
			ThrowHelper.ThrowNotSupported();
			return false;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThan(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)left! < (sbyte)(object)right!;
			if (typeof(T) == typeof(byte)) return (byte)(object)left! < (byte)(object)right!;
			if (typeof(T) == typeof(short)) return (short)(object)left! < (short)(object)right!;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)left! < (ushort)(object)right!;
			if (typeof(T) == typeof(int)) return (int)(object)left! < (int)(object)right!;
			if (typeof(T) == typeof(uint)) return (uint)(object)left! < (uint)(object)right!;
			if (typeof(T) == typeof(long)) return (long)(object)left! < (long)(object)right!;
			if (typeof(T) == typeof(ulong)) return (ulong)(object)left! < (ulong)(object)right!;
			if (typeof(T) == typeof(float)) return (float)(object)left! < (float)(object)right!;
			if (typeof(T) == typeof(double)) return (double)(object)left! < (double)(object)right!;
			ThrowHelper.ThrowNotSupported();
			return false;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqual(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)left! <= (sbyte)(object)right!;
			if (typeof(T) == typeof(byte)) return (byte)(object)left! <= (byte)(object)right!;
			if (typeof(T) == typeof(short)) return (short)(object)left! <= (short)(object)right!;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)left! <= (ushort)(object)right!;
			if (typeof(T) == typeof(int)) return (int)(object)left! <= (int)(object)right!;
			if (typeof(T) == typeof(uint)) return (uint)(object)left! <= (uint)(object)right!;
			if (typeof(T) == typeof(long)) return (long)(object)left! <= (long)(object)right!;
			if (typeof(T) == typeof(ulong)) return (ulong)(object)left! <= (ulong)(object)right!;
			if (typeof(T) == typeof(float)) return (float)(object)left! <= (float)(object)right!;
			if (typeof(T) == typeof(double)) return (double)(object)left! <= (double)(object)right!;
			ThrowHelper.ThrowNotSupported();
			return false;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThan(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)left! > (sbyte)(object)right!;
			if (typeof(T) == typeof(byte)) return (byte)(object)left! > (byte)(object)right!;
			if (typeof(T) == typeof(short)) return (short)(object)left! > (short)(object)right!;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)left! > (ushort)(object)right!;
			if (typeof(T) == typeof(int)) return (int)(object)left! > (int)(object)right!;
			if (typeof(T) == typeof(uint)) return (uint)(object)left! > (uint)(object)right!;
			if (typeof(T) == typeof(long)) return (long)(object)left! > (long)(object)right!;
			if (typeof(T) == typeof(ulong)) return (ulong)(object)left! > (ulong)(object)right!;
			if (typeof(T) == typeof(float)) return (float)(object)left! > (float)(object)right!;
			if (typeof(T) == typeof(double)) return (double)(object)left! > (double)(object)right!;
			ThrowHelper.ThrowNotSupported();
			return false;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqual(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)left! >= (sbyte)(object)right!;
			if (typeof(T) == typeof(byte)) return (byte)(object)left! >= (byte)(object)right!;
			if (typeof(T) == typeof(short)) return (short)(object)left! >= (short)(object)right!;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)left! >= (ushort)(object)right!;
			if (typeof(T) == typeof(int)) return (int)(object)left! >= (int)(object)right!;
			if (typeof(T) == typeof(uint)) return (uint)(object)left! >= (uint)(object)right!;
			if (typeof(T) == typeof(long)) return (long)(object)left! >= (long)(object)right!;
			if (typeof(T) == typeof(ulong)) return (ulong)(object)left! >= (ulong)(object)right!;
			if (typeof(T) == typeof(float)) return (float)(object)left! >= (float)(object)right!;
			if (typeof(T) == typeof(double)) return (double)(object)left! >= (double)(object)right!;
			ThrowHelper.ThrowNotSupported();
			return false;
		}

		/// <summary>Equality as Object.Equals defines it: unlike with ==, a NaN equals a NaN.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool ObjectEquals(T left, T right)
		{
			if (typeof(T) == typeof(sbyte)) return ((sbyte)(object)left!).Equals((sbyte)(object)right!);
			if (typeof(T) == typeof(byte)) return ((byte)(object)left!).Equals((byte)(object)right!);
			if (typeof(T) == typeof(short)) return ((short)(object)left!).Equals((short)(object)right!);
			if (typeof(T) == typeof(ushort)) return ((ushort)(object)left!).Equals((ushort)(object)right!);
			if (typeof(T) == typeof(int)) return ((int)(object)left!).Equals((int)(object)right!);
			if (typeof(T) == typeof(uint)) return ((uint)(object)left!).Equals((uint)(object)right!);
			if (typeof(T) == typeof(long)) return ((long)(object)left!).Equals((long)(object)right!);
			if (typeof(T) == typeof(ulong)) return ((ulong)(object)left!).Equals((ulong)(object)right!);
			if (typeof(T) == typeof(float)) return ((float)(object)left!).Equals((float)(object)right!);
			if (typeof(T) == typeof(double)) return ((double)(object)left!).Equals((double)(object)right!);
			ThrowHelper.ThrowNotSupported();
			return false;
		}

		// Shifts work on the bits of a value, also for floating point numbers. The count is expected to be in range.

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T ShiftLeft(T value, int shiftCount)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)((sbyte)(object)value! << shiftCount);
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)((byte)(object)value! << shiftCount);
			if (typeof(T) == typeof(short)) return (T)(object)(short)((short)(object)value! << shiftCount);
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)((ushort)(object)value! << shiftCount);
			if (typeof(T) == typeof(int)) return (T)(object)(int)((int)(object)value! << shiftCount);
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)((uint)(object)value! << shiftCount);
			if (typeof(T) == typeof(long)) return (T)(object)(long)((long)(object)value! << shiftCount);
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)((ulong)(object)value! << shiftCount);
			if (typeof(T) == typeof(float)) return (T)(object)BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits((float)(object)value!) << shiftCount);
			if (typeof(T) == typeof(double)) return (T)(object)BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits((double)(object)value!) << shiftCount);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T ShiftRightArithmetic(T value, int shiftCount)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)((sbyte)(object)value! >> shiftCount);
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)((byte)(object)value! >> shiftCount);
			if (typeof(T) == typeof(short)) return (T)(object)(short)((short)(object)value! >> shiftCount);
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)((ushort)(object)value! >> shiftCount);
			if (typeof(T) == typeof(int)) return (T)(object)(int)((int)(object)value! >> shiftCount);
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)((uint)(object)value! >> shiftCount);
			if (typeof(T) == typeof(long)) return (T)(object)(long)((long)(object)value! >> shiftCount);
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)((ulong)(object)value! >> shiftCount);
			if (typeof(T) == typeof(float)) return (T)(object)BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits((float)(object)value!) >> shiftCount);
			if (typeof(T) == typeof(double)) return (T)(object)BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits((double)(object)value!) >> shiftCount);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T ShiftRightLogical(T value, int shiftCount)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)((byte)(sbyte)(object)value! >> shiftCount);
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)((byte)(object)value! >> shiftCount);
			if (typeof(T) == typeof(short)) return (T)(object)(short)((ushort)(short)(object)value! >> shiftCount);
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)((ushort)(object)value! >> shiftCount);
			if (typeof(T) == typeof(int)) return (T)(object)(int)((uint)(int)(object)value! >> shiftCount);
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)((uint)(object)value! >> shiftCount);
			if (typeof(T) == typeof(long)) return (T)(object)(long)((ulong)(long)(object)value! >> shiftCount);
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)((ulong)(object)value! >> shiftCount);
			if (typeof(T) == typeof(float)) return (T)(object)BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits((float)(object)value!) >>> shiftCount);
			if (typeof(T) == typeof(double)) return (T)(object)BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits((double)(object)value!) >>> shiftCount);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		/// <summary>The most significant bit of the value is set, whatever its type makes of it.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsSignBitSet(T value)
		{
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)value! < 0;
			if (typeof(T) == typeof(byte)) return (sbyte)(byte)(object)value! < 0;
			if (typeof(T) == typeof(short)) return (short)(object)value! < 0;
			if (typeof(T) == typeof(ushort)) return (short)(ushort)(object)value! < 0;
			if (typeof(T) == typeof(int)) return (int)(object)value! < 0;
			if (typeof(T) == typeof(uint)) return (int)(uint)(object)value! < 0;
			if (typeof(T) == typeof(long)) return (long)(object)value! < 0;
			if (typeof(T) == typeof(ulong)) return (long)(ulong)(object)value! < 0;
			if (typeof(T) == typeof(float)) return float.IsNegative((float)(object)value!);
			if (typeof(T) == typeof(double)) return double.IsNegative((double)(object)value!);
			ThrowHelper.ThrowNotSupported();
			return false;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T FromInt32(int value)
		{
			if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)(value);
			if (typeof(T) == typeof(byte)) return (T)(object)(byte)(value);
			if (typeof(T) == typeof(short)) return (T)(object)(short)(value);
			if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)(value);
			if (typeof(T) == typeof(int)) return (T)(object)(int)(value);
			if (typeof(T) == typeof(uint)) return (T)(object)(uint)(value);
			if (typeof(T) == typeof(long)) return (T)(object)(long)(value);
			if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)(value);
			if (typeof(T) == typeof(float)) return (T)(object)(float)(value);
			if (typeof(T) == typeof(double)) return (T)(object)(double)(value);
			ThrowHelper.ThrowNotSupported();
			return default!;
		}

		public static T One
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)(1);
				if (typeof(T) == typeof(byte)) return (T)(object)(byte)(1);
				if (typeof(T) == typeof(short)) return (T)(object)(short)(1);
				if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)(1);
				if (typeof(T) == typeof(int)) return (T)(object)(int)(1);
				if (typeof(T) == typeof(uint)) return (T)(object)(uint)(1);
				if (typeof(T) == typeof(long)) return (T)(object)(long)(1);
				if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)(1);
				if (typeof(T) == typeof(float)) return (T)(object)(float)(1);
				if (typeof(T) == typeof(double)) return (T)(object)(double)(1);
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		public static T AllBitsSet
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)(-1);
				if (typeof(T) == typeof(byte)) return (T)(object)byte.MaxValue;
				if (typeof(T) == typeof(short)) return (T)(object)(short)(-1);
				if (typeof(T) == typeof(ushort)) return (T)(object)ushort.MaxValue;
				if (typeof(T) == typeof(int)) return (T)(object)(int)(-1);
				if (typeof(T) == typeof(uint)) return (T)(object)uint.MaxValue;
				if (typeof(T) == typeof(long)) return (T)(object)(long)(-1);
				if (typeof(T) == typeof(ulong)) return (T)(object)ulong.MaxValue;
				if (typeof(T) == typeof(float)) return (T)(object)BitConverter.Int32BitsToSingle(-1);
				if (typeof(T) == typeof(double)) return (T)(object)BitConverter.Int64BitsToDouble(-1);
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		/// <summary>The value multiplied with itself as often as the exponent says; 1 for the exponent 0. Floating point numbers go through the Pow function, as in .NET.</summary>
		public static T Power(T value, int exponent)
		{
			if (typeof(T) == typeof(float)) return (T)(object)MathF.Pow((float)(object)value!, exponent);
			if (typeof(T) == typeof(double)) return (T)(object)Math.Pow((double)(object)value!, exponent);
			T result = One;
			for (int i = 0; i < exponent; i++) result = Multiply(result, value);
			return result;
		}

		// ---- the constants of the vector types; .NET has them for the element types that have the constant, here the others throw ----

		/// <summary>-1, for the signed types.</summary>
		public static T NegativeOne
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)(-1);
				if (typeof(T) == typeof(short)) return (T)(object)(short)(-1);
				if (typeof(T) == typeof(int)) return (T)(object)(int)(-1);
				if (typeof(T) == typeof(long)) return (T)(object)(long)(-1);
				if (typeof(T) == typeof(float)) return (T)(object)-1.0f;
				if (typeof(T) == typeof(double)) return (T)(object)-1.0;
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		/// <summary>e, for the floating point types.</summary>
		public static T E
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(float)) return (T)(object)MathF.E;
				if (typeof(T) == typeof(double)) return (T)(object)Math.E;
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		/// <summary>pi, for the floating point types.</summary>
		public static T Pi
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(float)) return (T)(object)MathF.PI;
				if (typeof(T) == typeof(double)) return (T)(object)Math.PI;
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		/// <summary>Two times pi, for the floating point types.</summary>
		public static T Tau
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(float)) return (T)(object)MathF.Tau;
				if (typeof(T) == typeof(double)) return (T)(object)Math.Tau;
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		/// <summary>The smallest number above zero, for the floating point types.</summary>
		public static T Epsilon
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(float)) return (T)(object)float.Epsilon;
				if (typeof(T) == typeof(double)) return (T)(object)double.Epsilon;
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		/// <summary>Not a number, for the floating point types.</summary>
		public static T NaN
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(float)) return (T)(object)float.NaN;
				if (typeof(T) == typeof(double)) return (T)(object)double.NaN;
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		/// <summary>For the floating point types.</summary>
		public static T PositiveInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(float)) return (T)(object)float.PositiveInfinity;
				if (typeof(T) == typeof(double)) return (T)(object)double.PositiveInfinity;
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		/// <summary>For the floating point types.</summary>
		public static T NegativeInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(float)) return (T)(object)float.NegativeInfinity;
				if (typeof(T) == typeof(double)) return (T)(object)double.NegativeInfinity;
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}

		/// <summary>For the floating point types.</summary>
		public static T NegativeZero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				if (typeof(T) == typeof(float)) return (T)(object)-0.0f;
				if (typeof(T) == typeof(double)) return (T)(object)-0.0;
				ThrowHelper.ThrowNotSupported();
				return default!;
			}
		}
	}

	/// <summary>
	/// Conversions of floating point numbers to integers the way .NET defines them: a value out of the range of
	/// the integer type becomes the closest value of the type, and NaN becomes 0.
	/// </summary>
	internal static class Saturating
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int ToInt32(float value)
		{
			if (value >= 2147483648f) return int.MaxValue;
			if (value >= -2147483648f) return (int)value;
			return float.IsNaN(value) ? 0 : int.MinValue;
		}

		/// <summary>What the conversion instruction of x86 gives: int.MinValue for values out of range and NaN.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int ToInt32Native(float value) => value >= -2147483648f && value < 2147483648f ? (int)value : int.MinValue;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint ToUInt32(float value)
		{
			if (value >= 4294967296f) return uint.MaxValue;
			return value >= 0f ? (uint)value : 0u;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static long ToInt64(double value)
		{
			if (value >= 9223372036854775808.0) return long.MaxValue;
			if (value >= -9223372036854775808.0) return (long)value;
			return double.IsNaN(value) ? 0L : long.MinValue;
		}

		/// <summary>What the conversion instruction of x86 gives: long.MinValue for values out of range and NaN.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static long ToInt64Native(double value) => value >= -9223372036854775808.0 && value < 9223372036854775808.0 ? (long)value : long.MinValue;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ulong ToUInt64(double value)
		{
			if (value >= 18446744073709551616.0) return ulong.MaxValue;
			return value >= 0.0 ? (ulong)value : 0ul;
		}
	}
}
