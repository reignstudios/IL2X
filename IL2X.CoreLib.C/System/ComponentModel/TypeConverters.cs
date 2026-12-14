using System.Collections;
using System.Globalization;

namespace System.ComponentModel
{
	/// <summary>Converts strings from text: the text itself.</summary>
	public class StringConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string) return value;
			if (value == null) return string.Empty;
			return base.ConvertFrom(context, culture, value);
		}
	}

	/// <summary>Converts bool values from and to text.</summary>
	public class BooleanConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text)
			{
				try
				{
					return bool.Parse(text.Trim());
				}
				catch (FormatException e)
				{
					throw new FormatException(InvalidPrimitive(text, "Boolean"), e);
				}
			}
			return base.ConvertFrom(context, culture, value);
		}
	}

	/// <summary>Converts char values from and to text; the character with the value 0 is the empty text.</summary>
	public class CharConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == typeof(string) && value is char character && character == '\0') return string.Empty;
			return base.ConvertTo(context, culture, value, destinationType);
		}

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text)
			{
				if (text.Length > 1) text = text.Trim();
				if (text.Length == 0) return '\0';
				if (text.Length != 1) throw new FormatException(InvalidPrimitive(text, "Char"));
				return text[0];
			}
			return base.ConvertFrom(context, culture, value);
		}
	}

	/// <summary>
	/// Base of the converters of the numeric types: from text, for the integers also hexadecimal after '#',
	/// "0x" or "&amp;h", and to text and to the other primitive types.
	/// </summary>
	public abstract class BaseNumberConverter : TypeConverter
	{
		internal BaseNumberConverter() { }

		internal virtual bool AllowHex => true;

		internal abstract Type TargetType { get; }

		internal abstract object FromString(string value, int radix);

		internal abstract object FromString(string value, IFormatProvider? provider);

		internal abstract string ToString(object value, IFormatProvider? provider);

		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => base.CanConvertTo(context, destinationType) || (destinationType != null && destinationType.IsPrimitive);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text)
			{
				text = text.Trim();
				try
				{
					if (AllowHex && text[0] == '#') return FromString(text.Substring(1), 16);
					if (AllowHex && (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) || text.StartsWith("&h", StringComparison.OrdinalIgnoreCase))) return FromString(text.Substring(2), 16);
					return FromString(text, culture ?? CultureInfo.CurrentCulture);
				}
				catch (Exception e)
				{
					throw new ArgumentException(InvalidPrimitive(text, TargetType.Name), "value", e);
				}
			}
			return base.ConvertFrom(context, culture, value);
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == null) throw new ArgumentNullException("destinationType");
			if (destinationType == typeof(string) && value != null && TargetType.IsInstanceOfType(value)) return ToString(value, culture ?? CultureInfo.CurrentCulture);
			if (destinationType.IsPrimitive) return Convert.ChangeType(value, destinationType, culture);
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}

	public class ByteConverter : BaseNumberConverter
	{
		internal override Type TargetType => typeof(byte);
		internal override object FromString(string value, int radix) => Convert.ToByte(value, radix);
		internal override object FromString(string value, IFormatProvider? provider) => byte.Parse(value, NumberStyles.Integer, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((byte)value).ToString("G", provider);
	}

	public class SByteConverter : BaseNumberConverter
	{
		internal override Type TargetType => typeof(sbyte);
		internal override object FromString(string value, int radix) => Convert.ToSByte(value, radix);
		internal override object FromString(string value, IFormatProvider? provider) => sbyte.Parse(value, NumberStyles.Integer, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((sbyte)value).ToString("G", provider);
	}

	public class Int16Converter : BaseNumberConverter
	{
		internal override Type TargetType => typeof(short);
		internal override object FromString(string value, int radix) => Convert.ToInt16(value, radix);
		internal override object FromString(string value, IFormatProvider? provider) => short.Parse(value, NumberStyles.Integer, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((short)value).ToString("G", provider);
	}

	public class UInt16Converter : BaseNumberConverter
	{
		internal override Type TargetType => typeof(ushort);
		internal override object FromString(string value, int radix) => Convert.ToUInt16(value, radix);
		internal override object FromString(string value, IFormatProvider? provider) => ushort.Parse(value, NumberStyles.Integer, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((ushort)value).ToString("G", provider);
	}

	public class Int32Converter : BaseNumberConverter
	{
		internal override Type TargetType => typeof(int);
		internal override object FromString(string value, int radix) => Convert.ToInt32(value, radix);
		internal override object FromString(string value, IFormatProvider? provider) => int.Parse(value, NumberStyles.Integer, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((int)value).ToString("G", provider);
	}

	public class UInt32Converter : BaseNumberConverter
	{
		internal override Type TargetType => typeof(uint);
		internal override object FromString(string value, int radix) => Convert.ToUInt32(value, radix);
		internal override object FromString(string value, IFormatProvider? provider) => uint.Parse(value, NumberStyles.Integer, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((uint)value).ToString("G", provider);
	}

	public class Int64Converter : BaseNumberConverter
	{
		internal override Type TargetType => typeof(long);
		internal override object FromString(string value, int radix) => Convert.ToInt64(value, radix);
		internal override object FromString(string value, IFormatProvider? provider) => long.Parse(value, NumberStyles.Integer, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((long)value).ToString("G", provider);
	}

	public class UInt64Converter : BaseNumberConverter
	{
		internal override Type TargetType => typeof(ulong);
		internal override object FromString(string value, int radix) => Convert.ToUInt64(value, radix);
		internal override object FromString(string value, IFormatProvider? provider) => ulong.Parse(value, NumberStyles.Integer, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((ulong)value).ToString("G", provider);
	}

	public class SingleConverter : BaseNumberConverter
	{
		internal override bool AllowHex => false;
		internal override Type TargetType => typeof(float);
		internal override object FromString(string value, int radix) => float.Parse(value, NumberStyles.Float, CultureInfo.CurrentCulture);
		internal override object FromString(string value, IFormatProvider? provider) => float.Parse(value, NumberStyles.Float, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((float)value).ToString("R", provider);
	}

	public class DoubleConverter : BaseNumberConverter
	{
		internal override bool AllowHex => false;
		internal override Type TargetType => typeof(double);
		internal override object FromString(string value, int radix) => double.Parse(value, NumberStyles.Float, CultureInfo.CurrentCulture);
		internal override object FromString(string value, IFormatProvider? provider) => double.Parse(value, NumberStyles.Float, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((double)value).ToString("R", provider);
	}

	public class DecimalConverter : BaseNumberConverter
	{
		internal override bool AllowHex => false;
		internal override Type TargetType => typeof(decimal);
		internal override object FromString(string value, int radix) => decimal.Parse(value, NumberStyles.Float, CultureInfo.CurrentCulture);
		internal override object FromString(string value, IFormatProvider? provider) => decimal.Parse(value, NumberStyles.Float, provider);
		internal override string ToString(object value, IFormatProvider? provider) => ((decimal)value).ToString("G", provider);
	}

	/// <summary>Converts Guid values from and to text.</summary>
	public class GuidConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text) return new Guid(text.Trim());
			return base.ConvertFrom(context, culture, value);
		}
	}

	/// <summary>
	/// Converts DateTime values from and to text. The smallest value is the empty text; a value without a time
	/// of day is written as its date only.
	/// Deviation from .NET: every culture writes and reads dates like the invariant one.
	/// </summary>
	public class DateTimeConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text)
			{
				string trimmed = text.Trim();
				if (trimmed.Length == 0) return DateTime.MinValue;
				try
				{
					return DateTime.Parse(trimmed, culture);
				}
				catch (FormatException e)
				{
					throw new FormatException(InvalidPrimitive(text, "DateTime"), e);
				}
			}
			return base.ConvertFrom(context, culture, value);
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == typeof(string) && value is DateTime date)
			{
				if (date == DateTime.MinValue) return string.Empty;
				bool dateOnly = date.TimeOfDay.Ticks == 0;
				if (culture == CultureInfo.InvariantCulture) return dateOnly ? date.ToString("yyyy-MM-dd", culture) : date.ToString(culture);
				return date.ToString(dateOnly ? "MM/dd/yyyy" : "MM/dd/yyyy HH:mm", culture);
			}
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}

	/// <summary>
	/// Converts DateTimeOffset values from and to text, like <see cref="DateTimeConverter"/> with the offset
	/// from UTC at the end.
	/// </summary>
	public class DateTimeOffsetConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text)
			{
				string trimmed = text.Trim();
				if (trimmed.Length == 0) return DateTimeOffset.MinValue;
				try
				{
					return DateTimeOffset.Parse(trimmed, culture);
				}
				catch (FormatException e)
				{
					throw new FormatException(InvalidPrimitive(text, "DateTimeOffset"), e);
				}
			}
			return base.ConvertFrom(context, culture, value);
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == typeof(string) && value is DateTimeOffset date)
			{
				if (date == DateTimeOffset.MinValue) return string.Empty;
				bool dateOnly = date.TimeOfDay.Ticks == 0;
				if (culture == CultureInfo.InvariantCulture) return dateOnly ? date.ToString("yyyy-MM-dd zzz", culture) : date.ToString(culture);
				return date.ToString(dateOnly ? "MM/dd/yyyy zzz" : "MM/dd/yyyy HH:mm zzz", culture);
			}
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}

	/// <summary>Converts TimeSpan values from and to text.</summary>
	public class TimeSpanConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text)
			{
				try
				{
					return TimeSpan.Parse(text.Trim(), culture);
				}
				catch (FormatException e)
				{
					throw new FormatException(InvalidPrimitive(text, "TimeSpan"), e);
				}
			}
			return base.ConvertFrom(context, culture, value);
		}
	}

	/// <summary>Converts Version values from and to text.</summary>
	public class VersionConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || sourceType == typeof(Version);

		public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string) || destinationType == typeof(Version);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text)
			{
				try
				{
					return Version.Parse(text);
				}
				catch (Exception e)
				{
					throw new FormatException(InvalidPrimitive(text, "Version"), e);
				}
			}
			if (value is Version version) return new Version(version.Major, version.Minor, version.Build, version.Revision);
			return base.ConvertFrom(context, culture, value);
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == null) throw new ArgumentNullException("destinationType");
			if (value is Version version)
			{
				if (destinationType == typeof(string)) return version.ToString();
				if (destinationType == typeof(Version)) return new Version(version.Major, version.Minor, version.Build, version.Revision);
			}
			return base.ConvertTo(context, culture, value, destinationType);
		}

		public override bool IsValid(ITypeDescriptorContext? context, object? value)
		{
			if (value is string text) return Version.TryParse(text, out _);
			return value is Version;
		}
	}

	/// <summary>
	/// Converts the values of an enum from and to text: the names of its members, several of them separated
	/// by commas, or the number.
	/// Deviation from .NET: conversions from and to arrays of enum values (Enum[]) are missing.
	/// </summary>
	public class EnumConverter : TypeConverter
	{
		public EnumConverter(Type type)
		{
			EnumType = type;
		}

		protected Type EnumType { get; }

		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text)
			{
				try
				{
					if (text.IndexOf(',') < 0) return Enum.Parse(EnumType, text, true);

					long bits = 0;
					string[] parts = text.Split(',');
					bool unsigned64 = Enum.GetUnderlyingType(EnumType) == typeof(ulong);
					for (int i = 0; i != parts.Length; ++i)
					{
						object part = Enum.Parse(EnumType, parts[i], true);
						bits |= unsigned64 ? (long)Convert.ToUInt64(part, culture) : Convert.ToInt64(part, culture);
					}
					return Enum.ToObject(EnumType, bits);
				}
				catch (Exception e)
				{
					throw new FormatException(InvalidPrimitive(text, EnumType.Name), e);
				}
			}
			return base.ConvertFrom(context, culture, value);
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == null) throw new ArgumentNullException("destinationType");
			if (destinationType == typeof(string) && value != null)
			{
				if (!Enum.IsFlags(EnumType) && !Enum.IsDefined(EnumType, value))
				{
					throw new ArgumentException("The value '" + value.ToString() + "' is not a valid value for the enum '" + EnumType.Name + "'.");
				}
				return Enum.ToObject(EnumType, value).ToString();
			}
			return base.ConvertTo(context, culture, value, destinationType);
		}

		public override bool IsValid(ITypeDescriptorContext? context, object? value) => Enum.IsDefined(EnumType, value!);
	}

	/// <summary>
	/// Converts the values of a nullable value type with the converter of the type underneath; no value is
	/// the empty text.
	/// </summary>
	public class NullableConverter : TypeConverter
	{
		public NullableConverter(Type type)
		{
			NullableType = type;
			UnderlyingType = Nullable.GetUnderlyingType(type) ?? throw new ArgumentException("The specified type is not a nullable type.", "type");
			UnderlyingTypeConverter = TypeDescriptor.GetConverter(UnderlyingType);
		}

		public Type NullableType { get; }

		public Type UnderlyingType { get; }

		public TypeConverter UnderlyingTypeConverter { get; }

		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == UnderlyingType || UnderlyingTypeConverter.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value == null || value.GetType() == UnderlyingType) return value;
			if (value is string text && text.Length == 0) return null;
			return UnderlyingTypeConverter.ConvertFrom(context, culture, value);
		}

		public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == UnderlyingType || UnderlyingTypeConverter.CanConvertTo(context, destinationType);

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == null) throw new ArgumentNullException("destinationType");
			if (destinationType == UnderlyingType && value != null && value.GetType() == UnderlyingType) return value;
			if (value == null)
			{
				if (destinationType == typeof(string)) return string.Empty;
				return base.ConvertTo(context, culture, value, destinationType);
			}
			return UnderlyingTypeConverter.ConvertTo(context, culture, value, destinationType);
		}

		public override bool IsValid(ITypeDescriptorContext? context, object? value) => value == null || UnderlyingTypeConverter.IsValid(context, value);
	}

	/// <summary>The converter of collections: their text is "(Collection)".</summary>
	public class CollectionConverter : TypeConverter
	{
		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == typeof(string) && value is ICollection) return "(Collection)";
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}

	/// <summary>The converter of arrays: their text is the name of the array type and "Array".</summary>
	public class ArrayConverter : CollectionConverter
	{
		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == null) throw new ArgumentNullException("destinationType");
			if (destinationType == typeof(string) && value is Array) return value.GetType().Name + " Array";
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}

	/// <summary>
	/// The converter of interface types, which in .NET turns the names of the components of a designer into
	/// the components.
	/// Deviation from .NET: there are no components and no reference service, so no name stands for an object:
	/// text converts to null, an object to the empty text and null to "(none)".
	/// </summary>
	public class ExpandableObjectConverter : TypeConverter
	{
		public override PropertyDescriptorCollection? GetProperties(ITypeDescriptorContext? context, object value, Attribute[]? attributes) => TypeDescriptor.GetProperties(value, attributes);

		public override bool GetPropertiesSupported(ITypeDescriptorContext? context) => true;
	}

	public class ReferenceConverter : TypeConverter
	{
		public ReferenceConverter(Type type) { }

		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => (sourceType == typeof(string) && context != null) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string) return null;
			return base.ConvertFrom(context, culture, value);
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == null) throw new ArgumentNullException("destinationType");
			if (destinationType == typeof(string)) return value != null ? string.Empty : "(none)";
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}
}

namespace System
{
	using System.ComponentModel;

	/// <summary>Converts Uri values from and to text.</summary>
	public class UriTypeConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || sourceType == typeof(Uri) || base.CanConvertFrom(context, sourceType);

		public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(Uri) || base.CanConvertTo(context, destinationType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text) return text.Length == 0 ? null : new Uri(text, UriKind.RelativeOrAbsolute);
			if (value is Uri uri) return Copy(uri);
			throw GetConvertFromException(value);
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == null) throw new ArgumentNullException("destinationType");
			if (value is Uri uri)
			{
				if (destinationType == typeof(string)) return uri.OriginalString;
				if (destinationType == typeof(Uri)) return Copy(uri);
			}
			throw GetConvertToException(value, destinationType);
		}

		public override bool IsValid(ITypeDescriptorContext? context, object? value)
		{
			if (value is string text) return Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out _);
			return value is Uri;
		}

		private static Uri Copy(Uri uri) => new Uri(uri.OriginalString, uri.IsAbsoluteUri ? UriKind.Absolute : UriKind.Relative);
	}
}
