using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// The arithmetic the JVM has no instruction for: what throws OverflowException in .NET. The compiler
	/// calls these by the names of their attributes. An unsigned integer is passed as the signed one with
	/// the same bits, which is what it is in the code of the JVM.
	/// </summary>
	internal static class Arithmetic
	{
		// ---- division: the JVM gives int.MinValue / -1 as int.MinValue, .NET throws
		// (inside these methods the compiler writes the instruction of the JVM)

		[NativeExport(NativeTarget.Java, "divide.i4")]
		private static int Divide(int left, int right)
		{
			if (right == -1 && left == int.MinValue) throw new OverflowException();
			return left / right;
		}

		[NativeExport(NativeTarget.Java, "remainder.i4")]
		private static int Remainder(int left, int right)
		{
			if (right == -1 && left == int.MinValue) throw new OverflowException();
			return left % right;
		}

		[NativeExport(NativeTarget.Java, "divide.i8")]
		private static long Divide(long left, long right)
		{
			if (right == -1 && left == long.MinValue) throw new OverflowException();
			return left / right;
		}

		[NativeExport(NativeTarget.Java, "remainder.i8")]
		private static long Remainder(long left, long right)
		{
			if (right == -1 && left == long.MinValue) throw new OverflowException();
			return left % right;
		}

		// ---- checked addition, subtraction and multiplication

		[NativeExport(NativeTarget.Java, "checked.add.i4")]
		private static int Add(int left, int right)
		{
			long result = (long)left + right;
			if (result != (int)result) throw new OverflowException();
			return (int)result;
		}

		[NativeExport(NativeTarget.Java, "checked.sub.i4")]
		private static int Subtract(int left, int right)
		{
			long result = (long)left - right;
			if (result != (int)result) throw new OverflowException();
			return (int)result;
		}

		[NativeExport(NativeTarget.Java, "checked.mul.i4")]
		private static int Multiply(int left, int right)
		{
			long result = (long)left * right;
			if (result != (int)result) throw new OverflowException();
			return (int)result;
		}

		[NativeExport(NativeTarget.Java, "checked.add.u4")]
		private static int AddUnsigned(int left, int right)
		{
			long result = (left & 0xFFFFFFFFL) + (right & 0xFFFFFFFFL);
			if (result > 0xFFFFFFFFL) throw new OverflowException();
			return (int)result;
		}

		[NativeExport(NativeTarget.Java, "checked.sub.u4")]
		private static int SubtractUnsigned(int left, int right)
		{
			long result = (left & 0xFFFFFFFFL) - (right & 0xFFFFFFFFL);
			if (result < 0) throw new OverflowException();
			return (int)result;
		}

		[NativeExport(NativeTarget.Java, "checked.mul.u4")]
		private static int MultiplyUnsigned(int left, int right)
		{
			// both below 2^32, so the product is below 2^64: it has overflowed when it does not fit 32 bits
			ulong result = (ulong)(left & 0xFFFFFFFFL) * (ulong)(right & 0xFFFFFFFFL);
			if (result > 0xFFFFFFFFUL) throw new OverflowException();
			return (int)result;
		}

		[NativeExport(NativeTarget.Java, "checked.add.i8")]
		private static long Add(long left, long right)
		{
			long result = unchecked(left + right);
			// overflow: both operands have the sign the result does not have
			if (((left ^ result) & (right ^ result)) < 0) throw new OverflowException();
			return result;
		}

		[NativeExport(NativeTarget.Java, "checked.sub.i8")]
		private static long Subtract(long left, long right)
		{
			long result = unchecked(left - right);
			// overflow: the operands differ in sign, and the result has the sign of the right one
			if (((left ^ right) & (left ^ result)) < 0) throw new OverflowException();
			return result;
		}

		[NativeExport(NativeTarget.Java, "checked.mul.i8")]
		private static long Multiply(long left, long right)
		{
			long result = unchecked(left * right);
			// two numbers of at most 31 bits besides the sign have a product that fits
			if (((left ^ (left >> 63)) | (right ^ (right >> 63))) >> 31 != 0)
			{
				// otherwise the division says whether the product is the true one
				if (right != 0 && (left == long.MinValue && right == -1 || result / right != left)) throw new OverflowException();
			}
			return result;
		}

		[NativeExport(NativeTarget.Java, "checked.add.u8")]
		private static long AddUnsigned(long left, long right)
		{
			ulong result = unchecked((ulong)left + (ulong)right);
			if (result < (ulong)left) throw new OverflowException();
			return (long)result;
		}

		[NativeExport(NativeTarget.Java, "checked.sub.u8")]
		private static long SubtractUnsigned(long left, long right)
		{
			if ((ulong)left < (ulong)right) throw new OverflowException();
			return unchecked(left - right);
		}

		[NativeExport(NativeTarget.Java, "checked.mul.u8")]
		private static long MultiplyUnsigned(long left, long right)
		{
			ulong result = unchecked((ulong)left * (ulong)right);
			if (left != 0 && result / (ulong)left != (ulong)right) throw new OverflowException();
			return (long)result;
		}

		// ---- checked conversions. The source is a signed integer (an unsigned one of 32 bits fits a long as it
		// is), an unsigned integer of 64 bits, or a floating point number.

		private static int Small(long value, long least, long most)
		{
			if (value < least || value > most) throw new OverflowException();
			return (int)value;
		}

		// what is between the two is in the range of the type when its fraction is cut off
		private static int Small(double value, double below, double above)
		{
			if (!(value > below && value < above)) throw new OverflowException();
			return (int)(long)value;
		}

		[NativeExport(NativeTarget.Java, "checked.i8.i1")] private static int ToSByte(long value) => Small(value, -128, 127);
		[NativeExport(NativeTarget.Java, "checked.i8.u1")] private static int ToByte(long value) => Small(value, 0, 255);
		[NativeExport(NativeTarget.Java, "checked.i8.i2")] private static int ToInt16(long value) => Small(value, -32768, 32767);
		[NativeExport(NativeTarget.Java, "checked.i8.u2")] private static int ToUInt16(long value) => Small(value, 0, 65535);
		[NativeExport(NativeTarget.Java, "checked.i8.i4")] private static int ToInt32(long value) => Small(value, int.MinValue, int.MaxValue);
		[NativeExport(NativeTarget.Java, "checked.i8.u4")] private static int ToUInt32(long value) => Small(value, 0, uint.MaxValue);

		[NativeExport(NativeTarget.Java, "checked.i8.u8")]
		private static long ToUInt64(long value)
		{
			if (value < 0) throw new OverflowException();
			return value;
		}

		// an unsigned number that is negative as a signed one is above every range here
		[NativeExport(NativeTarget.Java, "checked.u8.i1")] private static int UnsignedToSByte(long value) => Small(value, 0, 127);
		[NativeExport(NativeTarget.Java, "checked.u8.u1")] private static int UnsignedToByte(long value) => Small(value, 0, 255);
		[NativeExport(NativeTarget.Java, "checked.u8.i2")] private static int UnsignedToInt16(long value) => Small(value, 0, 32767);
		[NativeExport(NativeTarget.Java, "checked.u8.u2")] private static int UnsignedToUInt16(long value) => Small(value, 0, 65535);
		[NativeExport(NativeTarget.Java, "checked.u8.i4")] private static int UnsignedToInt32(long value) => Small(value, 0, int.MaxValue);
		[NativeExport(NativeTarget.Java, "checked.u8.u4")] private static int UnsignedToUInt32(long value) => Small(value, 0, uint.MaxValue);

		[NativeExport(NativeTarget.Java, "checked.u8.i8")]
		private static long UnsignedToInt64(long value)
		{
			if (value < 0) throw new OverflowException();
			return value;
		}

		[NativeExport(NativeTarget.Java, "checked.r8.i1")] private static int ToSByte(double value) => Small(value, -129.0, 128.0);
		[NativeExport(NativeTarget.Java, "checked.r8.u1")] private static int ToByte(double value) => Small(value, -1.0, 256.0);
		[NativeExport(NativeTarget.Java, "checked.r8.i2")] private static int ToInt16(double value) => Small(value, -32769.0, 32768.0);
		[NativeExport(NativeTarget.Java, "checked.r8.u2")] private static int ToUInt16(double value) => Small(value, -1.0, 65536.0);
		[NativeExport(NativeTarget.Java, "checked.r8.i4")] private static int ToInt32(double value) => Small(value, -2147483649.0, 2147483648.0);
		[NativeExport(NativeTarget.Java, "checked.r8.u4")] private static int ToUInt32(double value) => Small(value, -1.0, 4294967296.0);

		[NativeExport(NativeTarget.Java, "checked.r8.i8")]
		private static long ToInt64(double value)
		{
			// -2^63 is a double, and the next one below it is too far away to round to it
			if (!(value >= -9223372036854775808.0 && value < 9223372036854775808.0)) throw new OverflowException();
			return (long)value;
		}

		[NativeExport(NativeTarget.Java, "checked.r8.u8")]
		private static long ToUInt64(double value)
		{
			if (!(value > -1.0 && value < 18446744073709551616.0)) throw new OverflowException();
			return (long)(ulong)value;
		}
	}
}
