namespace System
{
	public readonly struct Int64 : IEquatable<long>, IComparable<long>
	{
		private readonly long m_value;

		public const long MaxValue = 0x7FFFFFFFFFFFFFFFL;
		public const long MinValue = unchecked((long)0x8000000000000000L);

		public override string ToString() => Number.Int64ToString(m_value);
		public override int GetHashCode() => (int)m_value ^ (int)(m_value >> 32);
		public override bool Equals(object? obj) => obj is long other && other == m_value;
		public bool Equals(long other) => m_value == other;
		public int CompareTo(long other) => m_value < other ? -1 : (m_value > other ? 1 : 0);
	}

	public readonly struct UInt64 : IEquatable<ulong>, IComparable<ulong>
	{
		private readonly ulong m_value;

		public const ulong MaxValue = 0xFFFFFFFFFFFFFFFFUL;
		public const ulong MinValue = 0;

		public override string ToString() => Number.UInt64ToString(m_value, false);
		public override int GetHashCode() => (int)m_value ^ (int)(m_value >> 32);
		public override bool Equals(object? obj) => obj is ulong other && other == m_value;
		public bool Equals(ulong other) => m_value == other;
		public int CompareTo(ulong other) => m_value < other ? -1 : (m_value > other ? 1 : 0);
	}

	public readonly unsafe struct IntPtr : IEquatable<nint>
	{
		private readonly nint m_value;

		public static readonly nint Zero;

		public static int Size => sizeof(nint);

		public IntPtr(int value) { m_value = value; }
		public IntPtr(long value) { m_value = (nint)value; }
		public IntPtr(void* value) { m_value = (nint)value; }

		public int ToInt32() => (int)m_value;
		public long ToInt64() => m_value;
		public void* ToPointer() => (void*)m_value;

		public override string ToString() => Number.Int64ToString(m_value);
		public override int GetHashCode() => (int)m_value;
		public override bool Equals(object? obj) => obj is nint other && other == m_value;
		public bool Equals(nint other) => m_value == other;
	}

	public readonly unsafe struct UIntPtr : IEquatable<nuint>
	{
		private readonly nuint m_value;

		public static readonly nuint Zero;

		public static int Size => sizeof(nuint);

		public UIntPtr(uint value) { m_value = value; }
		public UIntPtr(ulong value) { m_value = (nuint)value; }
		public UIntPtr(void* value) { m_value = (nuint)value; }

		public uint ToUInt32() => (uint)m_value;
		public ulong ToUInt64() => m_value;
		public void* ToPointer() => (void*)m_value;

		public override string ToString() => Number.UInt64ToString(m_value, false);
		public override int GetHashCode() => (int)m_value;
		public override bool Equals(object? obj) => obj is nuint other && other == m_value;
		public bool Equals(nuint other) => m_value == other;
	}
}
