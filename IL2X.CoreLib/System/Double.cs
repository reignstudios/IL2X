namespace System
{
#pragma warning disable CS1718 // comparing a value to itself is how NaN is detected

	public readonly struct Single : IEquatable<float>, IComparable<float>
	{
		private readonly float m_value;

		public const float MaxValue = 3.40282347E+38F;
		public const float MinValue = -3.40282347E+38F;
		public const float Epsilon = 1.401298E-45F;
		public const float PositiveInfinity = 1.0F / 0.0F;
		public const float NegativeInfinity = -1.0F / 0.0F;
		public const float NaN = 0.0F / 0.0F;

		public static bool IsNaN(float f) => f != f;
		public static bool IsInfinity(float f) => f == PositiveInfinity || f == NegativeInfinity;
		public static bool IsPositiveInfinity(float f) => f == PositiveInfinity;
		public static bool IsNegativeInfinity(float f) => f == NegativeInfinity;
		public static bool IsFinite(float f) => f - f == 0;

		/// <summary>The sign bit is set, which is also the case for -0 and can be for NaN.</summary>
		public static bool IsNegative(float f) => BitConverter.SingleToInt32Bits(f) < 0;

		/// <summary>The shortest text that reads back as the same value, like in .NET; always culture invariant.</summary>
		public override string ToString() => Number.SingleToString(m_value);

		public override int GetHashCode() => (int)m_value;
		public override bool Equals(object? obj) => obj is float other && Equals(other);
		public bool Equals(float other) => m_value == other || (IsNaN(m_value) && IsNaN(other));
		public int CompareTo(float other) => m_value < other ? -1 : (m_value > other ? 1 : 0);
	}

	public readonly struct Double : IEquatable<double>, IComparable<double>
	{
		private readonly double m_value;

		public const double MaxValue = 1.7976931348623157E+308;
		public const double MinValue = -1.7976931348623157E+308;
		public const double Epsilon = 4.9406564584124654E-324;
		public const double PositiveInfinity = 1.0 / 0.0;
		public const double NegativeInfinity = -1.0 / 0.0;
		public const double NaN = 0.0 / 0.0;

		public static bool IsNaN(double d) => d != d;
		public static bool IsInfinity(double d) => d == PositiveInfinity || d == NegativeInfinity;
		public static bool IsPositiveInfinity(double d) => d == PositiveInfinity;
		public static bool IsNegativeInfinity(double d) => d == NegativeInfinity;
		public static bool IsFinite(double d) => d - d == 0;

		/// <summary>The sign bit is set, which is also the case for -0 and can be for NaN.</summary>
		public static bool IsNegative(double d) => BitConverter.DoubleToInt64Bits(d) < 0;

		/// <summary>The shortest text that reads back as the same value, like in .NET; always culture invariant.</summary>
		public override string ToString() => Number.DoubleToString(m_value);

		public override int GetHashCode() => (int)m_value;
		public override bool Equals(object? obj) => obj is double other && Equals(other);
		public bool Equals(double other) => m_value == other || (IsNaN(m_value) && IsNaN(other));
		public int CompareTo(double other) => m_value < other ? -1 : (m_value > other ? 1 : 0);
	}
}
