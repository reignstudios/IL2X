namespace System
{
	/// <summary>Culture invariant number formatting.</summary>
	internal static class Number
	{
		internal static string Int32ToString(int value)
		{
			if (value >= 0) return UInt32ToString((uint)value, false);
			// -(value + 1) + 1 avoids overflowing on Int32.MinValue
			return UInt32ToString((uint)(-(value + 1)) + 1u, true);
		}

		internal static string UInt32ToString(uint value) => UInt32ToString(value, false);

		// Kept separate from the 64 bit path so 32 bit targets don't pay for 64 bit division.
		private static string UInt32ToString(uint value, bool negative)
		{
			char[] buffer = new char[11];
			int position = buffer.Length;
			do
			{
				buffer[--position] = (char)('0' + (int)(value % 10u));
				value /= 10u;
			}
			while (value != 0u);
			if (negative) buffer[--position] = '-';
			return new string(buffer, position, buffer.Length - position);
		}

		internal static string Int64ToString(long value)
		{
			if (value >= 0) return UInt64ToString((ulong)value, false);
			return UInt64ToString((ulong)(-(value + 1)) + 1ul, true);
		}

		internal static string UInt64ToString(ulong value, bool negative)
		{
			char[] buffer = new char[21];
			int position = buffer.Length;
			do
			{
				buffer[--position] = (char)('0' + (int)(value % 10ul));
				value /= 10ul;
			}
			while (value != 0ul);
			if (negative) buffer[--position] = '-';
			return new string(buffer, position, buffer.Length - position);
		}
	}
}
