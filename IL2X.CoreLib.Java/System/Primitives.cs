using IL2X;

#pragma warning disable CS1718 // a NaN is the one value that is not equal to itself

namespace System
{
	// The primitive types. A value of one is the value itself for the JVM (an int is an int); what is here
	// are the members the type has in .NET. Formatting and parsing are those of Java so far.

	public readonly struct Boolean
	{
		private readonly bool m_value;

		public static readonly string TrueString = "True";
		public static readonly string FalseString = "False";

		public override string ToString() => m_value ? "True" : "False";
		public override int GetHashCode() => m_value ? 1 : 0;
		public bool Equals(bool obj) => m_value == obj;
	}

	public readonly struct Char
	{
		private readonly char m_value;

		public const char MaxValue = (char)0xFFFF;
		public const char MinValue = (char)0;

		[NativeExtern(NativeTarget.Java, "java/lang/String.valueOf(C)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value | (m_value << 16);
		public bool Equals(char obj) => m_value == obj;
	}

	public readonly struct SByte
	{
		private readonly sbyte m_value;

		public const sbyte MaxValue = 127;
		public const sbyte MinValue = -128;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(sbyte obj) => m_value == obj;
	}

	public readonly struct Byte
	{
		private readonly byte m_value;

		public const byte MaxValue = 255;
		public const byte MinValue = 0;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(byte obj) => m_value == obj;
	}

	public readonly struct Int16
	{
		private readonly short m_value;

		public const short MaxValue = 32767;
		public const short MinValue = -32768;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(short obj) => m_value == obj;
	}

	public readonly struct UInt16
	{
		private readonly ushort m_value;

		public const ushort MaxValue = 65535;
		public const ushort MinValue = 0;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(ushort obj) => m_value == obj;
	}

	public readonly struct Int32
	{
		private readonly int m_value;

		public const int MaxValue = 0x7FFFFFFF;
		public const int MinValue = unchecked((int)0x80000000);

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value;
		public bool Equals(int obj) => m_value == obj;
	}

	public readonly struct UInt32
	{
		private readonly uint m_value;

		public const uint MaxValue = 0xFFFFFFFF;
		public const uint MinValue = 0;

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.toUnsignedString(I)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value;
		public bool Equals(uint obj) => m_value == obj;
	}

	public readonly struct Int64
	{
		private readonly long m_value;

		public const long MaxValue = 0x7FFFFFFFFFFFFFFFL;
		public const long MinValue = unchecked((long)0x8000000000000000L);

		[NativeExtern(NativeTarget.Java, "java/lang/Long.toString(J)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value ^ (int)(m_value >> 32);
		public bool Equals(long obj) => m_value == obj;
	}

	public readonly struct UInt64
	{
		private readonly ulong m_value;

		public const ulong MaxValue = 0xFFFFFFFFFFFFFFFFL;
		public const ulong MinValue = 0;

		[NativeExtern(NativeTarget.Java, "java/lang/Long.toUnsignedString(J)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value ^ (int)(m_value >> 32);
		public bool Equals(ulong obj) => m_value == obj;
	}

	/// <summary>A native integer is 64 bits wide on this target, on every JVM.</summary>
	public readonly struct IntPtr
	{
		private readonly nint m_value;

		public static readonly nint Zero = 0;
		public static int Size => 8;

		[NativeExtern(NativeTarget.Java, "java/lang/Long.toString(J)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value ^ (int)((long)m_value >> 32);
		public bool Equals(nint other) => m_value == other;
	}

	public readonly struct UIntPtr
	{
		private readonly nuint m_value;

		public static readonly nuint Zero = 0;
		public static int Size => 8;

		[NativeExtern(NativeTarget.Java, "java/lang/Long.toUnsignedString(J)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => (int)m_value ^ (int)((ulong)m_value >> 32);
		public bool Equals(nuint other) => m_value == other;
	}

	public readonly struct Single
	{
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
	}

	public readonly struct Double
	{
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
	}
}
