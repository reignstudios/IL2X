namespace System.Text
{
	/// <summary>
	/// Formats the values of interpolated strings ($"{value:F2}"). The method is specialized for every type it
	/// is used with, and typeof comparisons are decided when the program is compiled, so the numeric types are
	/// formatted without being boxed and without an interface call. Other value types are boxed for the test
	/// for IFormattable.
	/// </summary>
	internal static class ValueFormatter
	{
		/// <summary>The text of a value: with its format when the type is formattable, otherwise what ToString() returns.</summary>
		internal static string? Format<T>(T value, string? format, IFormatProvider? provider)
		{
			if (typeof(T) == typeof(int)) return Number.FormatInt32((int)(object)value!, ~0, format);
			if (typeof(T) == typeof(float)) return Number.FormatSingle((float)(object)value!, format);
			if (typeof(T) == typeof(double)) return Number.FormatDouble((double)(object)value!, format);
			if (typeof(T) == typeof(long)) return Number.FormatInt64((long)(object)value!, format);
			if (typeof(T) == typeof(uint)) return Number.FormatUInt32((uint)(object)value!, format);
			if (typeof(T) == typeof(ulong)) return Number.FormatUInt64((ulong)(object)value!, format);
			if (typeof(T) == typeof(short)) return Number.FormatInt32((short)(object)value!, 0xFFFF, format);
			if (typeof(T) == typeof(ushort)) return Number.FormatUInt32((ushort)(object)value!, format);
			if (typeof(T) == typeof(sbyte)) return Number.FormatInt32((sbyte)(object)value!, 0xFF, format);
			if (typeof(T) == typeof(byte)) return Number.FormatUInt32((byte)(object)value!, format);

			// types without formats
			if (typeof(T) == typeof(string) || typeof(T) == typeof(char) || typeof(T) == typeof(bool)) return value?.ToString();

			// Boxing a Nullable<T> boxes the struct itself in IL2X (see System.Nullable), so the test for the
			// interface below would not find the value inside. The nullable forms of the types of this library
			// that have formats are unwrapped here instead; other nullable values are formatted by ToString().
			if (typeof(T) == typeof(int?)) return Unwrap((int?)(object?)value, format, provider);
			if (typeof(T) == typeof(float?)) return Unwrap((float?)(object?)value, format, provider);
			if (typeof(T) == typeof(double?)) return Unwrap((double?)(object?)value, format, provider);
			if (typeof(T) == typeof(long?)) return Unwrap((long?)(object?)value, format, provider);
			if (typeof(T) == typeof(uint?)) return Unwrap((uint?)(object?)value, format, provider);
			if (typeof(T) == typeof(ulong?)) return Unwrap((ulong?)(object?)value, format, provider);
			if (typeof(T) == typeof(short?)) return Unwrap((short?)(object?)value, format, provider);
			if (typeof(T) == typeof(ushort?)) return Unwrap((ushort?)(object?)value, format, provider);
			if (typeof(T) == typeof(sbyte?)) return Unwrap((sbyte?)(object?)value, format, provider);
			if (typeof(T) == typeof(byte?)) return Unwrap((byte?)(object?)value, format, provider);
			if (typeof(T) == typeof(DateTime?)) return Unwrap((DateTime?)(object?)value, format, provider);
			if (typeof(T) == typeof(TimeSpan?)) return Unwrap((TimeSpan?)(object?)value, format, provider);
			if (typeof(T) == typeof(Guid?)) return Unwrap((Guid?)(object?)value, format, provider);

			if (value is IFormattable) return ((IFormattable)value).ToString(format, provider);
			return value?.ToString();
		}

		/// <summary>The formatted value of a nullable value, or null when it has none.</summary>
		private static string? Unwrap<TValue>(TValue? value, string? format, IFormatProvider? provider) where TValue : struct
		{
			return value.HasValue ? Format(value.GetValueOrDefault(), format, provider) : null;
		}
	}
}
