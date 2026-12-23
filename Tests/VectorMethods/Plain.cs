using System;

/// <summary>
/// What the methods of the vector types do with one element, as plain code. Under .NET the methods of .NET itself are
/// compared with it, so every line here is what .NET does and not what IL2X happens to do.
/// </summary>
internal static class Plain
{
	// ---- sbyte ----

	public static bool IsZero(sbyte value) => value == 0;
	public static bool IsPositive(sbyte value) => value >= 0;
	public static bool IsFinite(sbyte value) => true;
	public static bool IsInfinity(sbyte value) => false;
	public static bool IsPositiveInfinity(sbyte value) => false;
	public static bool IsNegativeInfinity(sbyte value) => false;
	public static bool IsNormal(sbyte value) => value != 0;
	public static bool IsSubnormal(sbyte value) => false;
	public static bool IsInteger(sbyte value) => true;
	public static bool IsEvenInteger(sbyte value) => (value & 1) == 0;
	public static bool IsOddInteger(sbyte value) => (value & 1) != 0;
	public static sbyte MaxNumber(sbyte left, sbyte right) => left > right ? left : right;
	public static sbyte MinNumber(sbyte left, sbyte right) => left < right ? left : right;

	/// <summary>The distance from zero, which a signed type cannot hold for its smallest number.</summary>
	private static ulong Magnitude(sbyte value) => value < 0 ? 0UL - (ulong)(long)value : (ulong)(long)value;

	public static sbyte MaxMagnitude(sbyte left, sbyte right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? right : left;
		return right;
	}

	public static sbyte MaxMagnitudeNumber(sbyte left, sbyte right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? right : left;
		return right;
	}

	public static sbyte MinMagnitude(sbyte left, sbyte right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? left : right;
		return right;
	}

	public static sbyte MinMagnitudeNumber(sbyte left, sbyte right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? left : right;
		return right;
	}

	public static sbyte ClampNative(sbyte value, sbyte min, sbyte max)
	{
		sbyte result = value > min ? value : min;
		return result < max ? result : max;
	}

	/// <summary>The value with the sign of the other number; the smallest number stays what it is, since the type has no positive number of that size.</summary>
	public static sbyte CopySign(sbyte value, sbyte sign)
	{
		sbyte size = (sbyte)(value < 0 ? -value : value);
		return (sbyte)(sign < 0 ? -size : size);
	}

	public static sbyte AddSaturate(sbyte left, sbyte right)
	{
		long result = (long)left + right;
		return result < sbyte.MinValue ? sbyte.MinValue : result > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)result;
	}

	public static sbyte SubtractSaturate(sbyte left, sbyte right)
	{
		long result = (long)left - right;
		return result < sbyte.MinValue ? sbyte.MinValue : result > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)result;
	}

	public static sbyte Geometric(sbyte initial, sbyte multiplier, int index)
	{
		sbyte result = initial;
		for (int i = 0; i < index; i++) result = (sbyte)(result * multiplier);
		return result;
	}

	// ---- byte ----

	public static bool IsZero(byte value) => value == 0;
	public static bool IsPositive(byte value) => true;
	public static bool IsFinite(byte value) => true;
	public static bool IsInfinity(byte value) => false;
	public static bool IsPositiveInfinity(byte value) => false;
	public static bool IsNegativeInfinity(byte value) => false;
	public static bool IsNormal(byte value) => value != 0;
	public static bool IsSubnormal(byte value) => false;
	public static bool IsInteger(byte value) => true;
	public static bool IsEvenInteger(byte value) => (value & 1) == 0;
	public static bool IsOddInteger(byte value) => (value & 1) != 0;
	public static byte MaxNumber(byte left, byte right) => left > right ? left : right;
	public static byte MinNumber(byte left, byte right) => left < right ? left : right;
	private static ulong Magnitude(byte value) => value;

	public static byte MaxMagnitude(byte left, byte right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return false ? right : left;
		return right;
	}

	public static byte MaxMagnitudeNumber(byte left, byte right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return false ? right : left;
		return right;
	}

	public static byte MinMagnitude(byte left, byte right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return false ? left : right;
		return right;
	}

	public static byte MinMagnitudeNumber(byte left, byte right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return false ? left : right;
		return right;
	}

	public static byte ClampNative(byte value, byte min, byte max)
	{
		byte result = value > min ? value : min;
		return result < max ? result : max;
	}

	public static byte CopySign(byte value, byte sign) => value;

	public static byte AddSaturate(byte left, byte right)
	{
		long result = (long)left + right;
		return result < byte.MinValue ? byte.MinValue : result > byte.MaxValue ? byte.MaxValue : (byte)result;
	}

	public static byte SubtractSaturate(byte left, byte right)
	{
		long result = (long)left - right;
		return result < byte.MinValue ? byte.MinValue : result > byte.MaxValue ? byte.MaxValue : (byte)result;
	}

	public static byte Geometric(byte initial, byte multiplier, int index)
	{
		byte result = initial;
		for (int i = 0; i < index; i++) result = (byte)(result * multiplier);
		return result;
	}

	// ---- short ----

	public static bool IsZero(short value) => value == 0;
	public static bool IsPositive(short value) => value >= 0;
	public static bool IsFinite(short value) => true;
	public static bool IsInfinity(short value) => false;
	public static bool IsPositiveInfinity(short value) => false;
	public static bool IsNegativeInfinity(short value) => false;
	public static bool IsNormal(short value) => value != 0;
	public static bool IsSubnormal(short value) => false;
	public static bool IsInteger(short value) => true;
	public static bool IsEvenInteger(short value) => (value & 1) == 0;
	public static bool IsOddInteger(short value) => (value & 1) != 0;
	public static short MaxNumber(short left, short right) => left > right ? left : right;
	public static short MinNumber(short left, short right) => left < right ? left : right;

	/// <summary>The distance from zero, which a signed type cannot hold for its smallest number.</summary>
	private static ulong Magnitude(short value) => value < 0 ? 0UL - (ulong)(long)value : (ulong)(long)value;

	public static short MaxMagnitude(short left, short right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? right : left;
		return right;
	}

	public static short MaxMagnitudeNumber(short left, short right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? right : left;
		return right;
	}

	public static short MinMagnitude(short left, short right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? left : right;
		return right;
	}

	public static short MinMagnitudeNumber(short left, short right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? left : right;
		return right;
	}

	public static short ClampNative(short value, short min, short max)
	{
		short result = value > min ? value : min;
		return result < max ? result : max;
	}

	/// <summary>The value with the sign of the other number; the smallest number stays what it is, since the type has no positive number of that size.</summary>
	public static short CopySign(short value, short sign)
	{
		short size = (short)(value < 0 ? -value : value);
		return (short)(sign < 0 ? -size : size);
	}

	public static short AddSaturate(short left, short right)
	{
		long result = (long)left + right;
		return result < short.MinValue ? short.MinValue : result > short.MaxValue ? short.MaxValue : (short)result;
	}

	public static short SubtractSaturate(short left, short right)
	{
		long result = (long)left - right;
		return result < short.MinValue ? short.MinValue : result > short.MaxValue ? short.MaxValue : (short)result;
	}

	public static short Geometric(short initial, short multiplier, int index)
	{
		short result = initial;
		for (int i = 0; i < index; i++) result = (short)(result * multiplier);
		return result;
	}

	// ---- ushort ----

	public static bool IsZero(ushort value) => value == 0;
	public static bool IsPositive(ushort value) => true;
	public static bool IsFinite(ushort value) => true;
	public static bool IsInfinity(ushort value) => false;
	public static bool IsPositiveInfinity(ushort value) => false;
	public static bool IsNegativeInfinity(ushort value) => false;
	public static bool IsNormal(ushort value) => value != 0;
	public static bool IsSubnormal(ushort value) => false;
	public static bool IsInteger(ushort value) => true;
	public static bool IsEvenInteger(ushort value) => (value & 1) == 0;
	public static bool IsOddInteger(ushort value) => (value & 1) != 0;
	public static ushort MaxNumber(ushort left, ushort right) => left > right ? left : right;
	public static ushort MinNumber(ushort left, ushort right) => left < right ? left : right;
	private static ulong Magnitude(ushort value) => value;

	public static ushort MaxMagnitude(ushort left, ushort right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return false ? right : left;
		return right;
	}

	public static ushort MaxMagnitudeNumber(ushort left, ushort right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return false ? right : left;
		return right;
	}

	public static ushort MinMagnitude(ushort left, ushort right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return false ? left : right;
		return right;
	}

	public static ushort MinMagnitudeNumber(ushort left, ushort right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return false ? left : right;
		return right;
	}

	public static ushort ClampNative(ushort value, ushort min, ushort max)
	{
		ushort result = value > min ? value : min;
		return result < max ? result : max;
	}

	public static ushort CopySign(ushort value, ushort sign) => value;

	public static ushort AddSaturate(ushort left, ushort right)
	{
		long result = (long)left + right;
		return result < ushort.MinValue ? ushort.MinValue : result > ushort.MaxValue ? ushort.MaxValue : (ushort)result;
	}

	public static ushort SubtractSaturate(ushort left, ushort right)
	{
		long result = (long)left - right;
		return result < ushort.MinValue ? ushort.MinValue : result > ushort.MaxValue ? ushort.MaxValue : (ushort)result;
	}

	public static ushort Geometric(ushort initial, ushort multiplier, int index)
	{
		ushort result = initial;
		for (int i = 0; i < index; i++) result = (ushort)(result * multiplier);
		return result;
	}

	// ---- int ----

	public static bool IsZero(int value) => value == 0;
	public static bool IsPositive(int value) => value >= 0;
	public static bool IsFinite(int value) => true;
	public static bool IsInfinity(int value) => false;
	public static bool IsPositiveInfinity(int value) => false;
	public static bool IsNegativeInfinity(int value) => false;
	public static bool IsNormal(int value) => value != 0;
	public static bool IsSubnormal(int value) => false;
	public static bool IsInteger(int value) => true;
	public static bool IsEvenInteger(int value) => (value & 1) == 0;
	public static bool IsOddInteger(int value) => (value & 1) != 0;
	public static int MaxNumber(int left, int right) => left > right ? left : right;
	public static int MinNumber(int left, int right) => left < right ? left : right;

	/// <summary>The distance from zero, which a signed type cannot hold for its smallest number.</summary>
	private static ulong Magnitude(int value) => value < 0 ? 0UL - (ulong)(long)value : (ulong)(long)value;

	public static int MaxMagnitude(int left, int right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? right : left;
		return right;
	}

	public static int MaxMagnitudeNumber(int left, int right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? right : left;
		return right;
	}

	public static int MinMagnitude(int left, int right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? left : right;
		return right;
	}

	public static int MinMagnitudeNumber(int left, int right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? left : right;
		return right;
	}

	public static int ClampNative(int value, int min, int max)
	{
		int result = value > min ? value : min;
		return result < max ? result : max;
	}

	/// <summary>The value with the sign of the other number; the smallest number stays what it is, since the type has no positive number of that size.</summary>
	public static int CopySign(int value, int sign)
	{
		int size = (int)(value < 0 ? -value : value);
		return (int)(sign < 0 ? -size : size);
	}

	public static int AddSaturate(int left, int right)
	{
		long result = (long)left + right;
		return result < int.MinValue ? int.MinValue : result > int.MaxValue ? int.MaxValue : (int)result;
	}

	public static int SubtractSaturate(int left, int right)
	{
		long result = (long)left - right;
		return result < int.MinValue ? int.MinValue : result > int.MaxValue ? int.MaxValue : (int)result;
	}

	public static int Geometric(int initial, int multiplier, int index)
	{
		int result = initial;
		for (int i = 0; i < index; i++) result = (int)(result * multiplier);
		return result;
	}

	// ---- uint ----

	public static bool IsZero(uint value) => value == 0;
	public static bool IsPositive(uint value) => true;
	public static bool IsFinite(uint value) => true;
	public static bool IsInfinity(uint value) => false;
	public static bool IsPositiveInfinity(uint value) => false;
	public static bool IsNegativeInfinity(uint value) => false;
	public static bool IsNormal(uint value) => value != 0;
	public static bool IsSubnormal(uint value) => false;
	public static bool IsInteger(uint value) => true;
	public static bool IsEvenInteger(uint value) => (value & 1) == 0;
	public static bool IsOddInteger(uint value) => (value & 1) != 0;
	public static uint MaxNumber(uint left, uint right) => left > right ? left : right;
	public static uint MinNumber(uint left, uint right) => left < right ? left : right;
	private static ulong Magnitude(uint value) => value;

	public static uint MaxMagnitude(uint left, uint right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return false ? right : left;
		return right;
	}

	public static uint MaxMagnitudeNumber(uint left, uint right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return false ? right : left;
		return right;
	}

	public static uint MinMagnitude(uint left, uint right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return false ? left : right;
		return right;
	}

	public static uint MinMagnitudeNumber(uint left, uint right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return false ? left : right;
		return right;
	}

	public static uint ClampNative(uint value, uint min, uint max)
	{
		uint result = value > min ? value : min;
		return result < max ? result : max;
	}

	public static uint CopySign(uint value, uint sign) => value;

	public static uint AddSaturate(uint left, uint right)
	{
		long result = (long)left + right;
		return result < uint.MinValue ? uint.MinValue : result > uint.MaxValue ? uint.MaxValue : (uint)result;
	}

	public static uint SubtractSaturate(uint left, uint right)
	{
		long result = (long)left - right;
		return result < uint.MinValue ? uint.MinValue : result > uint.MaxValue ? uint.MaxValue : (uint)result;
	}

	public static uint Geometric(uint initial, uint multiplier, int index)
	{
		uint result = initial;
		for (int i = 0; i < index; i++) result = (uint)(result * multiplier);
		return result;
	}

	// ---- long ----

	public static bool IsZero(long value) => value == 0;
	public static bool IsPositive(long value) => value >= 0;
	public static bool IsFinite(long value) => true;
	public static bool IsInfinity(long value) => false;
	public static bool IsPositiveInfinity(long value) => false;
	public static bool IsNegativeInfinity(long value) => false;
	public static bool IsNormal(long value) => value != 0;
	public static bool IsSubnormal(long value) => false;
	public static bool IsInteger(long value) => true;
	public static bool IsEvenInteger(long value) => (value & 1) == 0;
	public static bool IsOddInteger(long value) => (value & 1) != 0;
	public static long MaxNumber(long left, long right) => left > right ? left : right;
	public static long MinNumber(long left, long right) => left < right ? left : right;

	/// <summary>The distance from zero, which a signed type cannot hold for its smallest number.</summary>
	private static ulong Magnitude(long value) => value < 0 ? 0UL - (ulong)(long)value : (ulong)(long)value;

	public static long MaxMagnitude(long left, long right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? right : left;
		return right;
	}

	public static long MaxMagnitudeNumber(long left, long right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? right : left;
		return right;
	}

	public static long MinMagnitude(long left, long right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? left : right;
		return right;
	}

	public static long MinMagnitudeNumber(long left, long right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return left < 0 ? left : right;
		return right;
	}

	public static long ClampNative(long value, long min, long max)
	{
		long result = value > min ? value : min;
		return result < max ? result : max;
	}

	/// <summary>The value with the sign of the other number; the smallest number stays what it is, since the type has no positive number of that size.</summary>
	public static long CopySign(long value, long sign)
	{
		long size = (long)(value < 0 ? -value : value);
		return (long)(sign < 0 ? -size : size);
	}

	public static long AddSaturate(long left, long right)
	{
		long sum = left + right;

		// the sum is wrong when both numbers have the sign it does not have
		if (((left ^ sum) & (right ^ sum)) < 0) return left < 0 ? long.MinValue : long.MaxValue;
		return sum;
	}

	public static long SubtractSaturate(long left, long right)
	{
		long difference = left - right;
		if (((left ^ right) & (left ^ difference)) < 0) return left < 0 ? long.MinValue : long.MaxValue;
		return difference;
	}

	public static long Geometric(long initial, long multiplier, int index)
	{
		long result = initial;
		for (int i = 0; i < index; i++) result = (long)(result * multiplier);
		return result;
	}

	// ---- ulong ----

	public static bool IsZero(ulong value) => value == 0;
	public static bool IsPositive(ulong value) => true;
	public static bool IsFinite(ulong value) => true;
	public static bool IsInfinity(ulong value) => false;
	public static bool IsPositiveInfinity(ulong value) => false;
	public static bool IsNegativeInfinity(ulong value) => false;
	public static bool IsNormal(ulong value) => value != 0;
	public static bool IsSubnormal(ulong value) => false;
	public static bool IsInteger(ulong value) => true;
	public static bool IsEvenInteger(ulong value) => (value & 1) == 0;
	public static bool IsOddInteger(ulong value) => (value & 1) != 0;
	public static ulong MaxNumber(ulong left, ulong right) => left > right ? left : right;
	public static ulong MinNumber(ulong left, ulong right) => left < right ? left : right;
	private static ulong Magnitude(ulong value) => value;

	public static ulong MaxMagnitude(ulong left, ulong right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return false ? right : left;
		return right;
	}

	public static ulong MaxMagnitudeNumber(ulong left, ulong right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize > rightSize) return left;
		if (leftSize == rightSize) return false ? right : left;
		return right;
	}

	public static ulong MinMagnitude(ulong left, ulong right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return false ? left : right;
		return right;
	}

	public static ulong MinMagnitudeNumber(ulong left, ulong right)
	{
		ulong leftSize = Magnitude(left), rightSize = Magnitude(right);
		if (leftSize < rightSize) return left;
		if (leftSize == rightSize) return false ? left : right;
		return right;
	}

	public static ulong ClampNative(ulong value, ulong min, ulong max)
	{
		ulong result = value > min ? value : min;
		return result < max ? result : max;
	}

	public static ulong CopySign(ulong value, ulong sign) => value;

	public static ulong AddSaturate(ulong left, ulong right)
	{
		ulong sum = left + right;
		return sum < left ? ulong.MaxValue : sum;
	}

	public static ulong SubtractSaturate(ulong left, ulong right) => left < right ? 0 : left - right;

	public static ulong Geometric(ulong initial, ulong multiplier, int index)
	{
		ulong result = initial;
		for (int i = 0; i < index; i++) result = (ulong)(result * multiplier);
		return result;
	}

	// ---- float ----

	/// <summary>The exponent as it is stored: 0 for zero and the numbers below the normal ones, all bits set for the infinities and NaN.</summary>
	private static int Exponent(float value)
	{
		int bits = BitConverter.SingleToInt32Bits(value);
		return (bits >> 23) & 0xFF;
	}

	private static bool HasSign(float value) => BitConverter.SingleToInt32Bits(value) < 0;
	public static bool IsZero(float value) => value == 0;
	public static bool IsPositive(float value) => !HasSign(value);
	public static bool IsFinite(float value) => Exponent(value) != 0xFF;
	public static bool IsInfinity(float value) => value == float.PositiveInfinity || value == float.NegativeInfinity;
	public static bool IsPositiveInfinity(float value) => value == float.PositiveInfinity;
	public static bool IsNegativeInfinity(float value) => value == float.NegativeInfinity;
	public static bool IsNormal(float value) => Exponent(value) != 0 && Exponent(value) != 0xFF;
	public static bool IsSubnormal(float value) => Exponent(value) == 0 && value != 0;
	public static bool IsInteger(float value) => IsFinite(value) && value == MathF.Truncate(value);
	public static bool IsEvenInteger(float value) => IsInteger(value) && MathF.Abs(value % 2) == 0;
	public static bool IsOddInteger(float value) => IsInteger(value) && MathF.Abs(value % 2) == 1;

	/// <summary>The larger number; a number wins over NaN, and +0 over -0.</summary>
	public static float MaxNumber(float left, float right)
	{
		if (float.IsNaN(right)) return left;
		if (float.IsNaN(left)) return right;
		if (left == right) return HasSign(right) ? left : right;
		return left > right ? left : right;
	}

	/// <summary>The smaller number; a number wins over NaN, and -0 over +0.</summary>
	public static float MinNumber(float left, float right)
	{
		if (float.IsNaN(right)) return left;
		if (float.IsNaN(left)) return right;
		if (left == right) return HasSign(left) ? left : right;
		return left < right ? left : right;
	}

	/// <summary>The number further from zero; NaN when one of them is, and the positive one of two that are as far.</summary>
	public static float MaxMagnitude(float left, float right)
	{
		float leftSize = MathF.Abs(left), rightSize = MathF.Abs(right);
		if (leftSize > rightSize || float.IsNaN(leftSize)) return left;
		if (leftSize == rightSize) return HasSign(left) ? right : left;
		return right;
	}

	/// <summary>The number further from zero; a number wins over NaN.</summary>
	public static float MaxMagnitudeNumber(float left, float right)
	{
		float leftSize = MathF.Abs(left), rightSize = MathF.Abs(right);
		if (leftSize > rightSize || float.IsNaN(rightSize)) return left;
		if (leftSize == rightSize) return HasSign(left) ? right : left;
		return right;
	}

	/// <summary>The number nearer to zero; NaN when one of them is, and the negative one of two that are as near.</summary>
	public static float MinMagnitude(float left, float right)
	{
		float leftSize = MathF.Abs(left), rightSize = MathF.Abs(right);
		if (leftSize < rightSize || float.IsNaN(leftSize)) return left;
		if (leftSize == rightSize) return HasSign(left) ? left : right;
		return right;
	}

	/// <summary>The number nearer to zero; a number wins over NaN.</summary>
	public static float MinMagnitudeNumber(float left, float right)
	{
		float leftSize = MathF.Abs(left), rightSize = MathF.Abs(right);
		if (leftSize < rightSize || float.IsNaN(rightSize)) return left;
		if (leftSize == rightSize) return HasSign(left) ? left : right;
		return right;
	}

	/// <summary>What the instructions for the maximum and the minimum of x86 give, one after the other: the second operand when one of the two is NaN.</summary>
	public static float ClampNative(float value, float min, float max)
	{
		float result = value > min ? value : min;
		return result < max ? result : max;
	}

	public static float CopySign(float value, float sign) => BitConverter.Int32BitsToSingle((BitConverter.SingleToInt32Bits(value) & ~int.MinValue) | (BitConverter.SingleToInt32Bits(sign) & int.MinValue));
	public static float AddSaturate(float left, float right) => left + right;
	public static float SubtractSaturate(float left, float right) => left - right;
	public static float FusedMultiplyAdd(float left, float right, float addend) => MathF.FusedMultiplyAdd(left, right, addend);
	public static float Lerp(float x, float y, float amount) => MathF.FusedMultiplyAdd(x, 1 - amount, y * amount);
	public static float DegreesToRadians(float degrees) => (degrees * MathF.PI) / 180;
	public static float RadiansToDegrees(float radians) => (radians * 180) / MathF.PI;
	public static float Geometric(float initial, float multiplier, int index) => initial * MathF.Pow(multiplier, index);

	/// <summary>The length of the hypotenuse; an infinity wins over NaN.</summary>
	public static float Hypot(float x, float y)
	{
		if (float.IsInfinity(x) || float.IsInfinity(y)) return float.PositiveInfinity;
		return (float)Math.Sqrt((double)x * x + (double)y * y);
	}

	// ---- double ----

	/// <summary>The exponent as it is stored: 0 for zero and the numbers below the normal ones, all bits set for the infinities and NaN.</summary>
	private static long Exponent(double value)
	{
		long bits = BitConverter.DoubleToInt64Bits(value);
		return (bits >> 52) & 0x7FF;
	}

	private static bool HasSign(double value) => BitConverter.DoubleToInt64Bits(value) < 0;
	public static bool IsZero(double value) => value == 0;
	public static bool IsPositive(double value) => !HasSign(value);
	public static bool IsFinite(double value) => Exponent(value) != 0x7FF;
	public static bool IsInfinity(double value) => value == double.PositiveInfinity || value == double.NegativeInfinity;
	public static bool IsPositiveInfinity(double value) => value == double.PositiveInfinity;
	public static bool IsNegativeInfinity(double value) => value == double.NegativeInfinity;
	public static bool IsNormal(double value) => Exponent(value) != 0 && Exponent(value) != 0x7FF;
	public static bool IsSubnormal(double value) => Exponent(value) == 0 && value != 0;
	public static bool IsInteger(double value) => IsFinite(value) && value == Math.Truncate(value);
	public static bool IsEvenInteger(double value) => IsInteger(value) && Math.Abs(value % 2) == 0;
	public static bool IsOddInteger(double value) => IsInteger(value) && Math.Abs(value % 2) == 1;

	/// <summary>The larger number; a number wins over NaN, and +0 over -0.</summary>
	public static double MaxNumber(double left, double right)
	{
		if (double.IsNaN(right)) return left;
		if (double.IsNaN(left)) return right;
		if (left == right) return HasSign(right) ? left : right;
		return left > right ? left : right;
	}

	/// <summary>The smaller number; a number wins over NaN, and -0 over +0.</summary>
	public static double MinNumber(double left, double right)
	{
		if (double.IsNaN(right)) return left;
		if (double.IsNaN(left)) return right;
		if (left == right) return HasSign(left) ? left : right;
		return left < right ? left : right;
	}

	/// <summary>The number further from zero; NaN when one of them is, and the positive one of two that are as far.</summary>
	public static double MaxMagnitude(double left, double right)
	{
		double leftSize = Math.Abs(left), rightSize = Math.Abs(right);
		if (leftSize > rightSize || double.IsNaN(leftSize)) return left;
		if (leftSize == rightSize) return HasSign(left) ? right : left;
		return right;
	}

	/// <summary>The number further from zero; a number wins over NaN.</summary>
	public static double MaxMagnitudeNumber(double left, double right)
	{
		double leftSize = Math.Abs(left), rightSize = Math.Abs(right);
		if (leftSize > rightSize || double.IsNaN(rightSize)) return left;
		if (leftSize == rightSize) return HasSign(left) ? right : left;
		return right;
	}

	/// <summary>The number nearer to zero; NaN when one of them is, and the negative one of two that are as near.</summary>
	public static double MinMagnitude(double left, double right)
	{
		double leftSize = Math.Abs(left), rightSize = Math.Abs(right);
		if (leftSize < rightSize || double.IsNaN(leftSize)) return left;
		if (leftSize == rightSize) return HasSign(left) ? left : right;
		return right;
	}

	/// <summary>The number nearer to zero; a number wins over NaN.</summary>
	public static double MinMagnitudeNumber(double left, double right)
	{
		double leftSize = Math.Abs(left), rightSize = Math.Abs(right);
		if (leftSize < rightSize || double.IsNaN(rightSize)) return left;
		if (leftSize == rightSize) return HasSign(left) ? left : right;
		return right;
	}

	/// <summary>What the instructions for the maximum and the minimum of x86 give, one after the other: the second operand when one of the two is NaN.</summary>
	public static double ClampNative(double value, double min, double max)
	{
		double result = value > min ? value : min;
		return result < max ? result : max;
	}

	public static double CopySign(double value, double sign) => BitConverter.Int64BitsToDouble((BitConverter.DoubleToInt64Bits(value) & ~long.MinValue) | (BitConverter.DoubleToInt64Bits(sign) & long.MinValue));
	public static double AddSaturate(double left, double right) => left + right;
	public static double SubtractSaturate(double left, double right) => left - right;
	public static double FusedMultiplyAdd(double left, double right, double addend) => Math.FusedMultiplyAdd(left, right, addend);
	public static double Lerp(double x, double y, double amount) => Math.FusedMultiplyAdd(x, 1 - amount, y * amount);
	public static double DegreesToRadians(double degrees) => (degrees * Math.PI) / 180;
	public static double RadiansToDegrees(double radians) => (radians * 180) / Math.PI;
	public static double Geometric(double initial, double multiplier, int index) => initial * Math.Pow(multiplier, index);

	/// <summary>The length of the hypotenuse of numbers whose squares are neither too large nor too small for a double.</summary>
	public static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);
}
