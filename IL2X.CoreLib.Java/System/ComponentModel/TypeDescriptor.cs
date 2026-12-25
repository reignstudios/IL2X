using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using IL2X.Runtime;

namespace System.ComponentModel
{
	/// <summary>
	/// What is known about types beyond their members: the converter of a type, and its properties, events
	/// and attributes as descriptors.
	///
	/// Deviations from .NET: there are no type description providers, no editors, no default property or
	/// event, no extender properties and no associated objects; what a type has is what reflection finds,
	/// and what an object has is what it says itself (ICustomTypeDescriptor) or what its type has.
	/// </summary>
	public sealed partial class TypeDescriptor
	{
		private static readonly Dictionary<Type, TypeConverter> s_converters = new Dictionary<Type, TypeConverter>();

		private TypeDescriptor() { }

		/// <summary>The converter of an object: the one it names when it describes itself (ICustomTypeDescriptor), otherwise that of its type.</summary>
		public static TypeConverter GetConverter(object component) => GetConverter(component, false);

		/// <summary>
		/// The converter of a type, the same object every time: the one its [TypeConverter] attribute or that
		/// of a base class names, otherwise the built-in one of the type (numbers, bool, char, string, Guid,
		/// dates and times, Version, Uri, enums, nullable value types, arrays, collections, interfaces), and
		/// for every other type a <see cref="TypeConverter"/> that only turns values into text with ToString.
		///
		/// Deviation from .NET: the attribute is only seen on the types the program was published with as
		/// reflectable (--reflect), and the converter class it names has to be reflectable as well; a compiled
		/// program does not keep the attributes of other types.
		/// </summary>
		public static TypeConverter GetConverter(Type type)
		{
			if (type == null) throw new ArgumentNullException("type");

			lock (s_converters)
			{
				if (s_converters.TryGetValue(type, out TypeConverter? known)) return known;
			}

			TypeConverter converter = Named(type) ?? BuiltIn(type);

			lock (s_converters)
			{
				if (s_converters.TryGetValue(type, out TypeConverter? known)) return known;
				s_converters.Add(type, converter);
			}
			return converter;
		}

		/// <summary>The converter the [TypeConverter] attribute of a reflectable type names, or null.</summary>
		private static TypeConverter? Named(Type type)
		{
			if (!MemberNative.AnyReflectable()) return null;

			object[] attributes = type.GetCustomAttributes(typeof(TypeConverterAttribute), true);
			if (attributes.Length == 0) return null;

			var attribute = (TypeConverterAttribute)attributes[0];
			Type? converterType = attribute.ConverterType ?? Find(attribute.ConverterTypeName, type);
			if (converterType is null || !typeof(TypeConverter).IsAssignableFrom(converterType)) return null;
			return (TypeConverter)CreateFor(converterType, type)!;
		}

		/// <summary>
		/// The reflectable type with an assembly qualified name, or with the name of a type of the assembly
		/// of the type that names it; null when there is none. Only the simple name of the assembly counts.
		/// </summary>
		internal static Type? Find(string name, Type from)
		{
			if (!MemberNative.AnyReflectable()) return null;

			string? assemblyName = null;
			int comma = name.IndexOf(',');
			if (comma >= 0)
			{
				assemblyName = name.Substring(comma + 1);
				int end = assemblyName.IndexOf(',');
				if (end >= 0) assemblyName = assemblyName.Substring(0, end);
				assemblyName = assemblyName.Trim();
				name = name.Substring(0, comma).Trim();
			}
			if (name.Length == 0) return null;

			int count = MemberNative.TypeCount();
			for (int i = 0; i != count; ++i)
			{
				// a row is the number of a type, and only the reflectable ones count
				int handle = MemberNative.TypeOf(i);
				if (handle < 0) continue;
				Type type = RuntimeType.FromHandle(handle);
				if (type.FullName != name) continue;
				if (assemblyName == null ? type.Assembly == from.Assembly : string.Equals(type.Assembly.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase)) return type;
			}
			return null;
		}

		private static TypeConverter BuiltIn(Type type)
		{
			if (type == typeof(string)) return new StringConverter();
			if (type == typeof(int)) return new Int32Converter();
			if (type == typeof(bool)) return new BooleanConverter();
			if (type == typeof(double)) return new DoubleConverter();
			if (type == typeof(long)) return new Int64Converter();
			if (type == typeof(float)) return new SingleConverter();
			if (type == typeof(byte)) return new ByteConverter();
			if (type == typeof(sbyte)) return new SByteConverter();
			if (type == typeof(short)) return new Int16Converter();
			if (type == typeof(ushort)) return new UInt16Converter();
			if (type == typeof(uint)) return new UInt32Converter();
			if (type == typeof(ulong)) return new UInt64Converter();
			if (type == typeof(char)) return new CharConverter();
			if (type == typeof(decimal)) return new DecimalConverter();
			if (type == typeof(DateTime)) return new DateTimeConverter();
			if (type == typeof(DateTimeOffset)) return new DateTimeOffsetConverter();
			if (type == typeof(TimeSpan)) return new TimeSpanConverter();
			if (type == typeof(Guid)) return new GuidConverter();
			if (type == typeof(Version)) return new VersionConverter();
			if (type == typeof(Uri)) return new UriTypeConverter();
			if (type == typeof(object)) return new TypeConverter();
			if (type == typeof(Array)) return new ArrayConverter();
			if (type == typeof(ICollection)) return new CollectionConverter();
			if (type == typeof(Enum)) return new EnumConverter(type);

			if (type.IsEnum) return new EnumConverter(type);
			if (type.IsArray) return new ArrayConverter();
			if (Nullable.GetUnderlyingType(type) is not null) return new NullableConverter(type);
			if (typeof(ICollection).IsAssignableFrom(type)) return new CollectionConverter();
			if (type.IsInterface) return new ReferenceConverter(type);
			if (type.IsSubclassOf(typeof(Uri))) return new UriTypeConverter();
			return new TypeConverter();
		}
	}
}
