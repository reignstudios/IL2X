using IL2X;

#pragma warning disable CS1718 // a NaN is the one value that is not equal to itself

namespace System
{
	// The primitive types. A value of one is the value itself for the JVM (an int is an int); what is here
	// are the members the type has in .NET. Formatting and parsing are those of Java so far.

	public readonly struct Boolean : IComparable, IComparable<bool>, IEquatable<bool>
	{
		public int CompareTo(bool value) => m_value == value ? 0 : m_value ? 1 : -1;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is bool other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Boolean.");
		}

		public override bool Equals(object? obj) => obj is bool other && Equals(other);

		private readonly bool m_value;

		public static readonly string TrueString = "True";
		public static readonly string FalseString = "False";

		public override string ToString() => m_value ? "True" : "False";
		public override int GetHashCode() => m_value ? 1 : 0;
		public bool Equals(bool obj) => m_value == obj;
	}

	public readonly partial struct Char : IComparable, IComparable<char>, IEquatable<char>
	{
		public int CompareTo(char value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is char other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Char.");
		}

		public override bool Equals(object? obj) => obj is char other && Equals(other);

		private readonly char m_value;

		public const char MaxValue = (char)0xFFFF;
		public const char MinValue = (char)0;

		[NativeExtern(NativeTarget.Java, "java/lang/String.valueOf(C)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value | (m_value << 16);
		public bool Equals(char obj) => m_value == obj;
	}

	public readonly struct SByte : IComparable, IComparable<sbyte>, IEquatable<sbyte>
	{
		public int CompareTo(sbyte value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is sbyte other) return CompareTo(other);
			throw new ArgumentException("Object must be of type SByte.");
		}

		public override bool Equals(object? obj) => obj is sbyte other && Equals(other);

		private readonly sbyte m_value;

		public const sbyte MaxValue = 127;
		public const sbyte MinValue = -128;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(sbyte obj) => m_value == obj;
	}

	public readonly struct Byte : IComparable, IComparable<byte>, IEquatable<byte>
	{
		public int CompareTo(byte value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is byte other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Byte.");
		}

		public override bool Equals(object? obj) => obj is byte other && Equals(other);

		private readonly byte m_value;

		public const byte MaxValue = 255;
		public const byte MinValue = 0;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(byte obj) => m_value == obj;
	}

	public readonly struct Int16 : IComparable, IComparable<short>, IEquatable<short>
	{
		public int CompareTo(short value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is short other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Int16.");
		}

		public override bool Equals(object? obj) => obj is short other && Equals(other);

		private readonly short m_value;

		public const short MaxValue = 32767;
		public const short MinValue = -32768;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(short obj) => m_value == obj;
	}

	public readonly struct UInt16 : IComparable, IComparable<ushort>, IEquatable<ushort>
	{
		public int CompareTo(ushort value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is ushort other) return CompareTo(other);
			throw new ArgumentException("Object must be of type UInt16.");
		}

		public override bool Equals(object? obj) => obj is ushort other && Equals(other);

		private readonly ushort m_value;

		public const ushort MaxValue = 65535;
		public const ushort MinValue = 0;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(ushort obj) => m_value == obj;
	}

	public readonly struct Int32 : IComparable, IComparable<int>, IEquatable<int>
	{
		public int CompareTo(int value) => m_value < value ? -1 : m_value > value ? 1 : 0;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is int other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Int32.");
		}

		public override bool Equals(object? obj) => obj is int other && Equals(other);

		private readonly int m_value;

		public const int MaxValue = 0x7FFFFFFF;
		public const int MinValue = unchecked((int)0x80000000);

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(int obj) => m_value == obj;
	}

	public readonly struct UInt32 : IComparable, IComparable<uint>, IEquatable<uint>
	{
		public int CompareTo(uint value) => m_value < value ? -1 : m_value > value ? 1 : 0;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is uint other) return CompareTo(other);
			throw new ArgumentException("Object must be of type UInt32.");
		}

		public override bool Equals(object? obj) => obj is uint other && Equals(other);

		private readonly uint m_value;

		public const uint MaxValue = 0xFFFFFFFF;
		public const uint MinValue = 0;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toUnsignedString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value;
		public bool Equals(uint obj) => m_value == obj;
	}

	public readonly struct Int64 : IComparable, IComparable<long>, IEquatable<long>
	{
		public int CompareTo(long value) => m_value < value ? -1 : m_value > value ? 1 : 0;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is long other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Int64.");
		}

		public override bool Equals(object? obj) => obj is long other && Equals(other);

		private readonly long m_value;

		public const long MaxValue = 0x7FFFFFFFFFFFFFFFL;
		public const long MinValue = unchecked((long)0x8000000000000000L);

		[NativeExtern(NativeTarget.Java, "java/lang/Long.toString(J)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value ^ (int)(m_value >> 32);
		public bool Equals(long obj) => m_value == obj;
	}

	public readonly struct UInt64 : IComparable, IComparable<ulong>, IEquatable<ulong>
	{
		public int CompareTo(ulong value) => m_value < value ? -1 : m_value > value ? 1 : 0;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is ulong other) return CompareTo(other);
			throw new ArgumentException("Object must be of type UInt64.");
		}

		public override bool Equals(object? obj) => obj is ulong other && Equals(other);

		private readonly ulong m_value;

		public const ulong MaxValue = 0xFFFFFFFFFFFFFFFFL;
		public const ulong MinValue = 0;

		[NativeExtern(NativeTarget.Java, "java/lang/Long.toUnsignedString(J)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value ^ (int)(m_value >> 32);
		public bool Equals(ulong obj) => m_value == obj;
	}

	/// <summary>A native integer is 64 bits wide on this target, on every JVM.</summary>
	public readonly struct IntPtr : IComparable, IComparable<nint>, IEquatable<nint>
	{
		public int CompareTo(nint value) => m_value < value ? -1 : m_value > value ? 1 : 0;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is nint other) return CompareTo(other);
			throw new ArgumentException("Object must be of type IntPtr.");
		}

		public override bool Equals(object? obj) => obj is nint other && Equals(other);

		private readonly nint m_value;

		public static readonly nint Zero = 0;
		public static int Size => 8;

		[NativeExtern(NativeTarget.Java, "java/lang/Long.toString(J)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value ^ (int)((long)m_value >> 32);
		public bool Equals(nint other) => m_value == other;
	}

	public readonly struct UIntPtr : IComparable, IComparable<nuint>, IEquatable<nuint>
	{
		public int CompareTo(nuint value) => m_value < value ? -1 : m_value > value ? 1 : 0;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is nuint other) return CompareTo(other);
			throw new ArgumentException("Object must be of type UIntPtr.");
		}

		public override bool Equals(object? obj) => obj is nuint other && Equals(other);

		private readonly nuint m_value;

		public static readonly nuint Zero = 0;
		public static int Size => 8;

		[NativeExtern(NativeTarget.Java, "java/lang/Long.toUnsignedString(J)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value ^ (int)((ulong)m_value >> 32);
		public bool Equals(nuint other) => m_value == other;
	}

	public readonly struct Single : IComparable, IComparable<float>, IEquatable<float>
	{
		public int CompareTo(float value) => m_value < value ? -1 : m_value > value ? 1 : m_value == value ? 0 : IsNaN(m_value) ? (IsNaN(value) ? 0 : -1) : 1;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is float other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Single.");
		}

		public override bool Equals(object? obj) => obj is float other && Equals(other);

		private readonly float m_value;

		public const float MinValue = -3.40282346638528859e+38f;
		public const float MaxValue = 3.40282346638528859e+38f;
		public const float Epsilon = 1.4e-45f;
		public const float PositiveInfinity = 1.0f / 0.0f;
		public const float NegativeInfinity = -1.0f / 0.0f;
		public const float NaN = 0.0f / 0.0f;

		public static bool IsNaN(float f) => f != f;
		public static bool IsInfinity(float f) => f == PositiveInfinity || f == NegativeInfinity;
		public static bool IsPositiveInfinity(float f) => f == PositiveInfinity;
		public static bool IsNegativeInfinity(float f) => f == NegativeInfinity;
		public static bool IsFinite(float f) => f - f == 0;

		public bool Equals(float obj) => m_value == obj || (IsNaN(m_value) && IsNaN(obj));

		public override string ToString() => Number.Format(m_value);

		public override int GetHashCode()
		{
			// 0 and -0 are equal, and so are all NaNs
			if (m_value == 0) return 0;
			if (IsNaN(m_value)) return unchecked((int)0xFFC00000);
			return IL2X.Java.Lang.JavaNumbers.SingleToInt32Bits(m_value);
		}
	}

	public readonly struct Double : IComparable, IComparable<double>, IEquatable<double>
	{
		public int CompareTo(double value) => m_value < value ? -1 : m_value > value ? 1 : m_value == value ? 0 : IsNaN(m_value) ? (IsNaN(value) ? 0 : -1) : 1;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is double other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Double.");
		}

		public override bool Equals(object? obj) => obj is double other && Equals(other);

		private readonly double m_value;

		public const double MinValue = -1.7976931348623157E+308;
		public const double MaxValue = 1.7976931348623157E+308;
		public const double Epsilon = 4.9406564584124654E-324;
		public const double PositiveInfinity = 1.0 / 0.0;
		public const double NegativeInfinity = -1.0 / 0.0;
		public const double NaN = 0.0 / 0.0;

		public static bool IsNaN(double d) => d != d;
		public static bool IsInfinity(double d) => d == PositiveInfinity || d == NegativeInfinity;
		public static bool IsPositiveInfinity(double d) => d == PositiveInfinity;
		public static bool IsNegativeInfinity(double d) => d == NegativeInfinity;
		public static bool IsFinite(double d) => d - d == 0;

		public bool Equals(double obj) => m_value == obj || (IsNaN(m_value) && IsNaN(obj));

		public override string ToString() => Number.Format(m_value);

		public override int GetHashCode()
		{
			// 0 and -0 are equal, and so are all NaNs
			if (m_value == 0) return 0;
			long bits = IsNaN(m_value) ? unchecked((long)0xFFF8000000000000) : IL2X.Java.Lang.JavaNumbers.DoubleToInt64Bits(m_value);
			return (int)bits ^ (int)(bits >> 32);
		}
	}
}
