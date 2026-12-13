using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

namespace System.Numerics
{
	/// <summary>
	/// Operations on the bits of integers.
	///
	/// Each one is the instruction of the CPU where the SIMD permutation being compiled has it (the IsSupported
	/// tests are constants, see <see cref="Vector"/>) and a few shifts and additions otherwise. The fallbacks do
	/// not branch and use no tables, which C compilers turn into the instruction where they know the target has it.
	/// The results are the same either way, and the same as in .NET.
	/// </summary>
	public static unsafe class BitOperations
	{
		// ---- powers of two ----

		/// <summary>True for the values with exactly one bit set, which zero and the negative values are not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsPow2(int value) => (value & (value - 1)) == 0 && value > 0;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsPow2(uint value) => (value & (value - 1)) == 0 && value != 0;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsPow2(long value) => (value & (value - 1)) == 0 && value > 0;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsPow2(ulong value) => (value & (value - 1)) == 0 && value != 0;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsPow2(nint value) => (value & (value - 1)) == 0 && value > 0;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsPow2(nuint value) => (value & (value - 1)) == 0 && value != 0;

		/// <summary>The smallest power of two that is not below the value. 0 for 0 and for values above the largest power of two of the type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint RoundUpToPowerOf2(uint value)
		{
			// set all bits below the highest one of value - 1
			--value;
			value |= value >> 1;
			value |= value >> 2;
			value |= value >> 4;
			value |= value >> 8;
			value |= value >> 16;
			return value + 1;
		}

		/// <summary>The smallest power of two that is not below the value. 0 for 0 and for values above the largest power of two of the type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ulong RoundUpToPowerOf2(ulong value)
		{
			--value;
			value |= value >> 1;
			value |= value >> 2;
			value |= value >> 4;
			value |= value >> 8;
			value |= value >> 16;
			value |= value >> 32;
			return value + 1;
		}

		/// <summary>The smallest power of two that is not below the value. 0 for 0 and for values above the largest power of two of the type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static nuint RoundUpToPowerOf2(nuint value)
		{
			if (sizeof(nuint) == 8) return (nuint)RoundUpToPowerOf2((ulong)value);
			return (nuint)RoundUpToPowerOf2((uint)value);
		}

		// ---- counting bits ----

		/// <summary>The number of bits that are set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int PopCount(uint value)
		{
			if (Popcnt.IsSupported) return (int)Popcnt.PopCount(value);

			// the counts of 2, 4 and 8 bits next to each other, then the sum of the four bytes in the top byte
			value -= (value >> 1) & 0x55555555u;
			value = (value & 0x33333333u) + ((value >> 2) & 0x33333333u);
			value = (((value + (value >> 4)) & 0x0F0F0F0Fu) * 0x01010101u) >> 24;
			return (int)value;
		}

		/// <summary>The number of bits that are set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int PopCount(ulong value)
		{
			if (Popcnt.X64.IsSupported) return (int)Popcnt.X64.PopCount(value);

			value -= (value >> 1) & 0x5555555555555555UL;
			value = (value & 0x3333333333333333UL) + ((value >> 2) & 0x3333333333333333UL);
			value = (((value + (value >> 4)) & 0x0F0F0F0F0F0F0F0FUL) * 0x0101010101010101UL) >> 56;
			return (int)value;
		}

		/// <summary>The number of bits that are set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int PopCount(nuint value)
		{
			if (sizeof(nuint) == 8) return PopCount((ulong)value);
			return PopCount((uint)value);
		}

		/// <summary>The number of zero bits above the highest bit that is set: 32 for 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LeadingZeroCount(uint value)
		{
			if (Lzcnt.IsSupported) return (int)Lzcnt.LeadingZeroCount(value);
			if (ArmBase.IsSupported) return ArmBase.LeadingZeroCount(value);

			// set all bits below the highest one: what is not set then are the leading zeros
			value |= value >> 1;
			value |= value >> 2;
			value |= value >> 4;
			value |= value >> 8;
			value |= value >> 16;
			return 32 - PopCount(value);
		}

		/// <summary>The number of zero bits above the highest bit that is set: 64 for 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LeadingZeroCount(ulong value)
		{
			if (Lzcnt.X64.IsSupported) return (int)Lzcnt.X64.LeadingZeroCount(value);
			if (ArmBase.Arm64.IsSupported) return ArmBase.Arm64.LeadingZeroCount(value);

			value |= value >> 1;
			value |= value >> 2;
			value |= value >> 4;
			value |= value >> 8;
			value |= value >> 16;
			value |= value >> 32;
			return 64 - PopCount(value);
		}

		/// <summary>The number of zero bits above the highest bit that is set: the number of bits of the type for 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LeadingZeroCount(nuint value)
		{
			if (sizeof(nuint) == 8) return LeadingZeroCount((ulong)value);
			return LeadingZeroCount((uint)value);
		}

		/// <summary>The number of zero bits below the lowest bit that is set: 32 for 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int TrailingZeroCount(int value) => TrailingZeroCount((uint)value);

		/// <summary>The number of zero bits below the lowest bit that is set: 32 for 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int TrailingZeroCount(uint value)
		{
			if (Bmi1.IsSupported) return (int)Bmi1.TrailingZeroCount(value);

			// the lowest bit that is set, minus one: exactly the trailing zeros are set (all bits for 0)
			return PopCount((value & (0u - value)) - 1u);
		}

		/// <summary>The number of zero bits below the lowest bit that is set: 64 for 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int TrailingZeroCount(long value) => TrailingZeroCount((ulong)value);

		/// <summary>The number of zero bits below the lowest bit that is set: 64 for 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int TrailingZeroCount(ulong value)
		{
			if (Bmi1.X64.IsSupported) return (int)Bmi1.X64.TrailingZeroCount(value);
			return PopCount((value & (0UL - value)) - 1UL);
		}

		/// <summary>The number of zero bits below the lowest bit that is set: the number of bits of the type for 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int TrailingZeroCount(nint value) => TrailingZeroCount((nuint)value);

		/// <summary>The number of zero bits below the lowest bit that is set: the number of bits of the type for 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int TrailingZeroCount(nuint value)
		{
			if (sizeof(nuint) == 8) return TrailingZeroCount((ulong)value);
			return TrailingZeroCount((uint)value);
		}

		/// <summary>The logarithm to the base 2, rounded down: the index of the highest bit that is set. 0 for 0, like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int Log2(uint value) => 31 ^ LeadingZeroCount(value | 1u);

		/// <summary>The logarithm to the base 2, rounded down: the index of the highest bit that is set. 0 for 0, like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int Log2(ulong value) => 63 ^ LeadingZeroCount(value | 1UL);

		/// <summary>The logarithm to the base 2, rounded down: the index of the highest bit that is set. 0 for 0, like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int Log2(nuint value) => Log2((ulong)value);

		// ---- rotation ----

		/// <summary>Rotates the bits to the left; any offset is valid, only its lowest 5 bits count.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint RotateLeft(uint value, int offset) => (value << (offset & 31)) | (value >> ((32 - offset) & 31));

		/// <summary>Rotates the bits to the left; any offset is valid, only its lowest 6 bits count.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ulong RotateLeft(ulong value, int offset) => (value << (offset & 63)) | (value >> ((64 - offset) & 63));

		/// <summary>Rotates the bits to the left; any offset is valid.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static nuint RotateLeft(nuint value, int offset)
		{
			if (sizeof(nuint) == 8) return (nuint)RotateLeft((ulong)value, offset);
			return (nuint)RotateLeft((uint)value, offset);
		}

		/// <summary>Rotates the bits to the right; any offset is valid, only its lowest 5 bits count.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint RotateRight(uint value, int offset) => (value >> (offset & 31)) | (value << ((32 - offset) & 31));

		/// <summary>Rotates the bits to the right; any offset is valid, only its lowest 6 bits count.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ulong RotateRight(ulong value, int offset) => (value >> (offset & 63)) | (value << ((64 - offset) & 63));

		/// <summary>Rotates the bits to the right; any offset is valid.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static nuint RotateRight(nuint value, int offset)
		{
			if (sizeof(nuint) == 8) return (nuint)RotateRight((ulong)value, offset);
			return (nuint)RotateRight((uint)value, offset);
		}

		// ---- CRC-32C ----

		/// <summary>Adds a byte to a CRC-32C checksum (the Castagnoli polynomial, as iSCSI and the crc32 instruction of SSE4.2 use it).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint Crc32C(uint crc, byte data)
		{
			if (Sse42.IsSupported) return Sse42.Crc32(crc, data);
			return Crc32CSoftware(crc ^ data, 8);
		}

		/// <summary>Adds two bytes, in little endian order, to a CRC-32C checksum.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint Crc32C(uint crc, ushort data)
		{
			if (Sse42.IsSupported) return Sse42.Crc32(crc, data);
			return Crc32CSoftware(crc ^ data, 16);
		}

		/// <summary>Adds four bytes, in little endian order, to a CRC-32C checksum.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint Crc32C(uint crc, uint data)
		{
			if (Sse42.IsSupported) return Sse42.Crc32(crc, data);
			return Crc32CSoftware(crc ^ data, 32);
		}

		/// <summary>Adds eight bytes, in little endian order, to a CRC-32C checksum.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint Crc32C(uint crc, ulong data)
		{
			if (Sse42.X64.IsSupported) return (uint)Sse42.X64.Crc32(crc, data);
			return Crc32C(Crc32C(crc, (uint)data), (uint)(data >> 32));
		}

		/// <summary>The checksum bit by bit: the data has been combined with the low bits of the checksum, which are divided by the (reflected) polynomial.</summary>
		private static uint Crc32CSoftware(uint crc, int bits)
		{
			for (int i = 0; i != bits; ++i) crc = (crc >> 1) ^ (0x82F63B78u & (0u - (crc & 1u)));
			return crc;
		}
	}
}
