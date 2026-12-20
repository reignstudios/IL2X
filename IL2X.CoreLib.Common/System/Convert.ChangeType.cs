namespace System
{
	public static unsafe partial class Convert
	{
		/// <summary>The type code of a value: Empty for null, Object for a value that is not <see cref="IConvertible"/>.</summary>
		public static TypeCode GetTypeCode(object? value)
		{
			if (value == null) return TypeCode.Empty;
			return value is IConvertible convertible ? convertible.GetTypeCode() : TypeCode.Object;
		}

		public static bool IsDBNull(object? value) => value is DBNull;

		public static object? ChangeType(object? value, Type conversionType) => ChangeType(value, conversionType, null);

		/// <summary>
		/// Converts a value to a type: one of the base types through the methods of <see cref="IConvertible"/>,
		/// any other type through <see cref="IConvertible.ToType"/>.
		/// </summary>
		public static object? ChangeType(object? value, Type conversionType, IFormatProvider? provider)
		{
			if (conversionType is null) throw new ArgumentNullException("conversionType");

			if (value == null)
			{
				if (conversionType.IsValueType) throw new InvalidCastException("Null object cannot be converted to a value type.");
				return null;
			}

			if (!(value is IConvertible convertible))
			{
				if (value.GetType() == conversionType) return value;
				throw new InvalidCastException("Object must implement IConvertible.");
			}

			if (conversionType == typeof(bool)) return convertible.ToBoolean(provider);
			if (conversionType == typeof(char)) return convertible.ToChar(provider);
			if (conversionType == typeof(sbyte)) return convertible.ToSByte(provider);
			if (conversionType == typeof(byte)) return convertible.ToByte(provider);
			if (conversionType == typeof(short)) return convertible.ToInt16(provider);
			if (conversionType == typeof(ushort)) return convertible.ToUInt16(provider);
			if (conversionType == typeof(int)) return convertible.ToInt32(provider);
			if (conversionType == typeof(uint)) return convertible.ToUInt32(provider);
			if (conversionType == typeof(long)) return convertible.ToInt64(provider);
			if (conversionType == typeof(ulong)) return convertible.ToUInt64(provider);
			if (conversionType == typeof(float)) return convertible.ToSingle(provider);
			if (conversionType == typeof(double)) return convertible.ToDouble(provider);
			if (conversionType == typeof(decimal)) return convertible.ToDecimal(provider);
			if (conversionType == typeof(DateTime)) return convertible.ToDateTime(provider);
			if (conversionType == typeof(string)) return convertible.ToString(provider);
			if (conversionType == typeof(object)) return value;
			return convertible.ToType(conversionType, provider);
		}

		public static object? ChangeType(object? value, TypeCode typeCode) => ChangeType(value, typeCode, null);

		public static object? ChangeType(object? value, TypeCode typeCode, IFormatProvider? provider)
		{
			if (value == null && (typeCode == TypeCode.Empty || typeCode == TypeCode.String || typeCode == TypeCode.Object)) return null;
			if (!(value is IConvertible convertible)) throw new InvalidCastException("Object must implement IConvertible.");

			switch (typeCode)
			{
				case TypeCode.Boolean: return convertible.ToBoolean(provider);
				case TypeCode.Char: return convertible.ToChar(provider);
				case TypeCode.SByte: return convertible.ToSByte(provider);
				case TypeCode.Byte: return convertible.ToByte(provider);
				case TypeCode.Int16: return convertible.ToInt16(provider);
				case TypeCode.UInt16: return convertible.ToUInt16(provider);
				case TypeCode.Int32: return convertible.ToInt32(provider);
				case TypeCode.UInt32: return convertible.ToUInt32(provider);
				case TypeCode.Int64: return convertible.ToInt64(provider);
				case TypeCode.UInt64: return convertible.ToUInt64(provider);
				case TypeCode.Single: return convertible.ToSingle(provider);
				case TypeCode.Double: return convertible.ToDouble(provider);
				case TypeCode.Decimal: return convertible.ToDecimal(provider);
				case TypeCode.DateTime: return convertible.ToDateTime(provider);
				case TypeCode.String: return convertible.ToString(provider);
				case TypeCode.Object: return value;
				case TypeCode.DBNull: throw new InvalidCastException("Object cannot be cast to DBNull.");
				case TypeCode.Empty: throw new InvalidCastException("Object cannot be cast to Empty.");
				default: throw new ArgumentException("Unknown TypeCode value.");
			}
		}

		/// <summary>What <see cref="IConvertible.ToType"/> of the base types does: the conversions between themselves.</summary>
		internal static object DefaultToType(IConvertible value, Type targetType, IFormatProvider? provider)
		{
			if (targetType is null) throw new ArgumentNullException("targetType");

			if (value.GetType() == targetType) return value;
			if (targetType == typeof(bool)) return value.ToBoolean(provider);
			if (targetType == typeof(char)) return value.ToChar(provider);
			if (targetType == typeof(sbyte)) return value.ToSByte(provider);
			if (targetType == typeof(byte)) return value.ToByte(provider);
			if (targetType == typeof(short)) return value.ToInt16(provider);
			if (targetType == typeof(ushort)) return value.ToUInt16(provider);
			if (targetType == typeof(int)) return value.ToInt32(provider);
			if (targetType == typeof(uint)) return value.ToUInt32(provider);
			if (targetType == typeof(long)) return value.ToInt64(provider);
			if (targetType == typeof(ulong)) return value.ToUInt64(provider);
			if (targetType == typeof(float)) return value.ToSingle(provider);
			if (targetType == typeof(double)) return value.ToDouble(provider);
			if (targetType == typeof(decimal)) return value.ToDecimal(provider);
			if (targetType == typeof(DateTime)) return value.ToDateTime(provider);
			if (targetType == typeof(string)) return value.ToString(provider);
			if (targetType == typeof(object)) return value;
			if (targetType == typeof(DBNull)) throw new InvalidCastException("Object cannot be cast to DBNull.");

			throw new InvalidCastException("Invalid cast from '" + value.GetType().FullName + "' to '" + targetType.FullName + "'.");
		}

		public static DateTime ToDateTime(DateTime value) => value;

		/// <summary>Reads what <see cref="DateTime.Parse(string)"/> reads; null is the smallest date.</summary>
		public static DateTime ToDateTime(string? value) => value == null ? DateTime.MinValue : DateTime.Parse(value);

		public static DateTime ToDateTime(string? value, IFormatProvider? provider) => ToDateTime(value);

		public static DateTime ToDateTime(object? value)
		{
			if (value == null) return DateTime.MinValue;
			if (value is DateTime) return (DateTime)value;
			if (value is string) return ToDateTime((string)value);
			if (value is IConvertible convertible) return convertible.ToDateTime(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static DateTime ToDateTime(object? value, IFormatProvider? provider) => ToDateTime(value);
	}
}
