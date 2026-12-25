namespace IL2X.Runtime
{
	/// <summary>
	/// The conversions the JVM has no instruction for: between a floating point number and an unsigned
	/// integer of 64 bits. The compiler calls them by the names of their attributes. The unsigned integer
	/// is passed as the long with the same bits, which is what it is in the code of the JVM.
	/// </summary>
	internal static class Conversions
	{
		private const double TwoTo63 = 9223372036854775808.0;
		private const double TwoTo64 = 18446744073709551616.0;

		[NativeExport(NativeTarget.Java, "convert.u8.r8")]
		private static double UInt64ToDouble(long bits)
		{
			if (bits >= 0) return bits;

			// halved, with the bit that falls out kept so that the result is rounded as the whole number would be
			long half = (long)((ulong)bits >> 1) | (bits & 1);
			return half * 2.0;
		}

		/// <summary>The nearest number of the type for a value that does not fit, and 0 for a NaN.</summary>
		[NativeExport(NativeTarget.Java, "convert.r8.u8")]
		private static long DoubleToUInt64(double value)
		{
			if (!(value > 0.0)) return 0;
			if (value < TwoTo63) return (long)value;
			if (value >= TwoTo64) return -1;
			return (long)(value - TwoTo63) + long.MinValue;
		}
	}
}
