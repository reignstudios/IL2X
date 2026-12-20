using System.Globalization;

namespace System.ComponentModel
{
	/// <summary>
	/// What a converter is told about where a conversion happens.
	/// Deviation from .NET: Container is missing; there are no components.
	/// </summary>
	public interface ITypeDescriptorContext : IServiceProvider
	{
		/// <summary>The object the conversion is done for.</summary>
		object? Instance { get; }

		/// <summary>The property whose value is converted, or null.</summary>
		PropertyDescriptor? PropertyDescriptor { get; }

		bool OnComponentChanging();

		void OnComponentChanged();
	}

	/// <summary>Names the converter of a type: the class that turns its values into other types, text above all, and back.</summary>
	[AttributeUsage(AttributeTargets.All)]
	public sealed class TypeConverterAttribute : Attribute
	{
		public static readonly TypeConverterAttribute Default = new TypeConverterAttribute();

		public TypeConverterAttribute()
		{
			ConverterTypeName = string.Empty;
		}

		public TypeConverterAttribute(Type type)
		{
			if (type == null) throw new ArgumentNullException("type");
			ConverterType = type;
			ConverterTypeName = type.AssemblyQualifiedName!;
		}

		public TypeConverterAttribute(string typeName)
		{
			if (typeName == null) throw new ArgumentNullException("typeName");
			ConverterTypeName = typeName;
		}

		/// <summary>The assembly qualified name of the converter class.</summary>
		public string ConverterTypeName { get; }

		/// <summary>The converter class when the attribute names it with typeof.</summary>
		internal Type? ConverterType { get; }

		public override bool Equals(object? obj) => obj is TypeConverterAttribute other && other.ConverterTypeName == ConverterTypeName;

		public override int GetHashCode() => ConverterTypeName.GetHashCode();
	}

	/// <summary>
	/// Converts the values of a type to other types and back; as it is, a value to its text with ToString and
	/// nothing else. See <see cref="TypeDescriptor.GetConverter(Type)"/> for the converter of a type.
	///
	/// Deviation from .NET: standard values and the creation of instances from property values (parts
	/// design tools use) are missing, and so are conversions to InstanceDescriptor.
	/// </summary>
	public class TypeConverter
	{
		public bool CanConvertFrom(Type sourceType) => CanConvertFrom(null, sourceType);

		/// <summary>Whether <see cref="ConvertFrom(ITypeDescriptorContext, CultureInfo, object)"/> takes values of the type.</summary>
		public virtual bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => false;

		public bool CanConvertTo(Type? destinationType) => CanConvertTo(null, destinationType);

		/// <summary>Whether <see cref="ConvertTo(ITypeDescriptorContext, CultureInfo, object, Type)"/> produces values of the type.</summary>
		public virtual bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);

		public object? ConvertFrom(object value) => ConvertFrom(null, CultureInfo.CurrentCulture, value);

		/// <summary>The value of the type of this converter that the given value stands for.</summary>
		public virtual object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			throw GetConvertFromException(value);
		}

		public object? ConvertFromInvariantString(string text) => ConvertFromString(null, CultureInfo.InvariantCulture, text);

		public object? ConvertFromInvariantString(ITypeDescriptorContext? context, string text) => ConvertFromString(context, CultureInfo.InvariantCulture, text);

		public object? ConvertFromString(string text) => ConvertFrom(null, null, text);

		public object? ConvertFromString(ITypeDescriptorContext? context, string text) => ConvertFrom(context, CultureInfo.CurrentCulture, text);

		public object? ConvertFromString(ITypeDescriptorContext? context, CultureInfo? culture, string text) => ConvertFrom(context, culture, text);

		public object? ConvertTo(object? value, Type destinationType) => ConvertTo(null, null, value, destinationType);

		/// <summary>The value as one of the destination type.</summary>
		public virtual object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == null) throw new ArgumentNullException("destinationType");

			if (destinationType == typeof(string))
			{
				if (value == null) return string.Empty;
				if (culture != null && culture != CultureInfo.CurrentCulture && value is IFormattable formattable) return formattable.ToString(null, culture);
				return value.ToString();
			}

			throw GetConvertToException(value, destinationType);
		}

		public string? ConvertToInvariantString(object? value) => ConvertToString(null, CultureInfo.InvariantCulture, value);

		public string? ConvertToInvariantString(ITypeDescriptorContext? context, object? value) => ConvertToString(context, CultureInfo.InvariantCulture, value);

		public string? ConvertToString(object? value) => (string?)ConvertTo(null, CultureInfo.CurrentCulture, value, typeof(string));

		public string? ConvertToString(ITypeDescriptorContext? context, object? value) => (string?)ConvertTo(context, CultureInfo.CurrentCulture, value, typeof(string));

		public string? ConvertToString(ITypeDescriptorContext? context, CultureInfo? culture, object? value) => (string?)ConvertTo(context, culture, value, typeof(string));

		public PropertyDescriptorCollection? GetProperties(object value) => GetProperties(null, value);

		public PropertyDescriptorCollection? GetProperties(ITypeDescriptorContext? context, object value) => GetProperties(context, value, new Attribute[] { BrowsableAttribute.Yes });

		/// <summary>The properties a value of the type of this converter has for the user, or null: see <see cref="GetPropertiesSupported(ITypeDescriptorContext)"/>.</summary>
		public virtual PropertyDescriptorCollection? GetProperties(ITypeDescriptorContext? context, object value, Attribute[]? attributes) => null;

		public bool GetPropertiesSupported() => GetPropertiesSupported(null);

		/// <summary>Whether the values of the type of this converter have properties to show.</summary>
		public virtual bool GetPropertiesSupported(ITypeDescriptorContext? context) => false;

		public bool IsValid(object? value) => IsValid(null, value);

		/// <summary>Whether the value is one this converter turns into a value of its type.</summary>
		public virtual bool IsValid(ITypeDescriptorContext? context, object? value)
		{
			try
			{
				if (value != null && !CanConvertFrom(context, value.GetType())) return false;
				ConvertFrom(context, CultureInfo.InvariantCulture, value!);
				return true;
			}
			catch
			{
				return false;
			}
		}

		/// <summary>The exception for a value this converter does not convert from; it is returned to be thrown.</summary>
		protected Exception GetConvertFromException(object? value)
		{
			string? valueType = value == null ? "(null)" : value.GetType().FullName;
			throw new NotSupportedException(GetType().Name + " cannot convert from " + valueType + ".");
		}

		/// <summary>The exception for a type this converter does not convert to; it is returned to be thrown.</summary>
		protected Exception GetConvertToException(object? value, Type destinationType)
		{
			string? valueType = value == null ? "(null)" : value.GetType().FullName;
			throw new NotSupportedException("'" + GetType().Name + "' is unable to convert '" + valueType + "' to '" + destinationType.FullName + "'.");
		}

		/// <summary>The message of the converters for text that is not a value of the type.</summary>
		internal static string InvalidPrimitive(string text, string typeName) => text + " is not a valid value for " + typeName + ".";
	}
}
