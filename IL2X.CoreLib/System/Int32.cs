namespace System
{
	public readonly struct Int32 : IEquatable<int>, IComparable<int>
	{
		private readonly int m_value;

		public const int MaxValue = 0x7FFFFFFF;
		public const int MinValue = unchecked((int)0x80000000);

		public override string ToString() => Number.Int32ToString(m_value);
		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is int other && other == m_value;
		public bool Equals(int other) => m_value == other;
		public int CompareTo(int other) => m_value < other ? -1 : (m_value > other ? 1 : 0);
	}

	public readonly struct UInt32 : IEquatable<uint>, IComparable<uint>
	{
		private readonly uint m_value;

		public const uint MaxValue = 0xFFFFFFFF;
		public const uint MinValue = 0;

		public override string ToString() => Number.UInt32ToString(m_value);
		public override int GetHashCode() => (int)m_value;
		public override bool Equals(object? obj) => obj is uint other && other == m_value;
		public bool Equals(uint other) => m_value == other;
		public int CompareTo(uint other) => m_value < other ? -1 : (m_value > other ? 1 : 0);
	}

	public readonly struct Int16 : IEquatable<short>, IComparable<short>
	{
		private readonly short m_value;

		public const short MaxValue = 0x7FFF;
		public const short MinValue = unchecked((short)0x8000);

		public override string ToString() => Number.Int32ToString(m_value);
		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is short other && other == m_value;
		public bool Equals(short other) => m_value == other;
		public int CompareTo(short other) => m_value - other;
	}

	public readonly struct UInt16 : IEquatable<ushort>, IComparable<ushort>
	{
		private readonly ushort m_value;

		public const ushort MaxValue = 0xFFFF;
		public const ushort MinValue = 0;

		public override string ToString() => Number.UInt32ToString(m_value);
		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is ushort other && other == m_value;
		public bool Equals(ushort other) => m_value == other;
		public int CompareTo(ushort other) => m_value - other;
	}

	public readonly struct SByte : IEquatable<sbyte>, IComparable<sbyte>
	{
		private readonly sbyte m_value;

		public const sbyte MaxValue = 0x7F;
		public const sbyte MinValue = unchecked((sbyte)0x80);

		public override string ToString() => Number.Int32ToString(m_value);
		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is sbyte other && other == m_value;
		public bool Equals(sbyte other) => m_value == other;
		public int CompareTo(sbyte other) => m_value - other;
	}

	public readonly struct Byte : IEquatable<byte>, IComparable<byte>
	{
		private readonly byte m_value;

		public const byte MaxValue = 0xFF;
		public const byte MinValue = 0;

		public override string ToString() => Number.UInt32ToString(m_value);
		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is byte other && other == m_value;
		public bool Equals(byte other) => m_value == other;
		public int CompareTo(byte other) => m_value - other;
	}
}
