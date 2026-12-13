using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using Model;

// System.ComponentModel type converters: the converter TypeDescriptor.GetConverter gives for a type, and
// what the built-in ones convert from and to text. The types of Model with a [TypeConverter] attribute are
// published as reflectable (see the project file); everything else is not.
internal static class Program
{
	private static int Main()
	{
		Converters();
		Numbers();
		Text();
		DatesAndTimes();
		Enums();
		Nullables();
		Collections();
		Plain();
		Named();
		return 0;
	}

	private static void Converters()
	{
		Console.WriteLine("-- converters --");
		Type[] types =
		{
			typeof(string), typeof(bool), typeof(char), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort),
			typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal),
			typeof(Guid), typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan), typeof(Version), typeof(Uri),
			typeof(object), typeof(Array), typeof(Enum), typeof(Shade), typeof(Access), typeof(int?), typeof(Shade?),
			typeof(int[]), typeof(string[,]), typeof(List<int>), typeof(Dictionary<string, int>), typeof(HashSet<int>),
			typeof(ICollection), typeof(IList), typeof(IEnumerable<int>), typeof(IDisposable), typeof(Item), typeof(Pair),
			typeof(Exception), typeof(Type)
		};

		foreach (Type type in types)
		{
			TypeConverter converter = TypeDescriptor.GetConverter(type);
			Console.WriteLine(Name(type) + ": " + converter.GetType().FullName
				+ ", from string " + converter.CanConvertFrom(typeof(string))
				+ ", to string " + converter.CanConvertTo(typeof(string))
				+ ", to int " + converter.CanConvertTo(typeof(int)));
		}

		Console.WriteLine("the same converter again: " + ReferenceEquals(TypeDescriptor.GetConverter(typeof(int)), TypeDescriptor.GetConverter(typeof(int))));
		Console.WriteLine("of an object: " + TypeDescriptor.GetConverter(12.5).GetType().Name + ", " + TypeDescriptor.GetConverter("text").GetType().Name
			+ ", " + TypeDescriptor.GetConverter(Shade.Dark).GetType().Name + ", " + TypeDescriptor.GetConverter(new Item("a")).GetType().Name);
		Console.WriteLine("no type: " + Try(() => TypeDescriptor.GetConverter((Type)null!)));
	}

	private static void Numbers()
	{
		Console.WriteLine("-- numbers --");
		TypeConverter ints = TypeDescriptor.GetConverter(typeof(int));
		Console.WriteLine(Show(ints.ConvertFromInvariantString(" 42 ")) + ", " + Show(ints.ConvertFromInvariantString("-7")) + ", " + Show(ints.ConvertFromInvariantString("0x1F"))
			+ ", " + Show(ints.ConvertFromInvariantString("#ff")) + ", " + Show(ints.ConvertFromInvariantString("&h10")) + ", " + Show(ints.ConvertFromString("12")));
		Console.WriteLine(ints.ConvertToInvariantString(1234567) + ", " + ints.ConvertToString(-5) + ", " + Show(ints.ConvertTo(42, typeof(long))) + ", " + Show(ints.ConvertTo(65, typeof(char)))
			+ ", " + Show(ints.ConvertTo(3, typeof(double))) + ", to long " + ints.CanConvertTo(typeof(long)) + ", to decimal " + ints.CanConvertTo(typeof(decimal)) + ", from int " + ints.CanConvertFrom(typeof(int)));
		Console.WriteLine(Try(() => ints.ConvertFromInvariantString("12x")));
		Console.WriteLine(Try(() => ints.ConvertFromInvariantString("")));
		Console.WriteLine(Try(() => ints.ConvertFromInvariantString("99999999999")));
		Console.WriteLine(Try(() => ints.ConvertFrom(12.5)));
		Console.WriteLine(Try(() => ints.ConvertTo(42, typeof(decimal))));
		Console.WriteLine(Try(() => ints.ConvertTo(42, null!)));
		Console.WriteLine("valid: " + ints.IsValid("12") + " " + ints.IsValid("twelve") + " " + ints.IsValid(12) + " " + ints.IsValid(null));

		Console.WriteLine(Show(TypeDescriptor.GetConverter(typeof(byte)).ConvertFromInvariantString("0xFF")) + ", " + Show(TypeDescriptor.GetConverter(typeof(sbyte)).ConvertFromInvariantString("-128"))
			+ ", " + Show(TypeDescriptor.GetConverter(typeof(short)).ConvertFromInvariantString("0x7fff")) + ", " + Show(TypeDescriptor.GetConverter(typeof(ushort)).ConvertFromInvariantString("65535"))
			+ ", " + Show(TypeDescriptor.GetConverter(typeof(uint)).ConvertFromInvariantString("#FFFFFFFF")) + ", " + Show(TypeDescriptor.GetConverter(typeof(long)).ConvertFromInvariantString("-9000000000"))
			+ ", " + Show(TypeDescriptor.GetConverter(typeof(ulong)).ConvertFromInvariantString("18446744073709551615")));
		Console.WriteLine(Try(() => TypeDescriptor.GetConverter(typeof(byte)).ConvertFromInvariantString("300")));
		Console.WriteLine(Try(() => TypeDescriptor.GetConverter(typeof(uint)).ConvertFromInvariantString("-1")));

		TypeConverter doubles = TypeDescriptor.GetConverter(typeof(double));
		Console.WriteLine(Show(doubles.ConvertFromInvariantString("-2.25e2")) + ", " + Show(TypeDescriptor.GetConverter(typeof(float)).ConvertFromInvariantString(" 1.5 "))
			+ ", " + Show(TypeDescriptor.GetConverter(typeof(decimal)).ConvertFromInvariantString("12.50")) + ", " + doubles.ConvertToInvariantString(0.1) + ", " + doubles.ConvertToInvariantString(-1234.5)
			+ ", " + TypeDescriptor.GetConverter(typeof(float)).ConvertToInvariantString(2.5f) + ", " + TypeDescriptor.GetConverter(typeof(decimal)).ConvertToInvariantString(12.50m));
		Console.WriteLine(Try(() => doubles.ConvertFromInvariantString("0x10")));
		Console.WriteLine(Try(() => TypeDescriptor.GetConverter(typeof(decimal)).ConvertFromInvariantString("ten")));
	}

	private static void Text()
	{
		Console.WriteLine("-- text --");
		TypeConverter strings = TypeDescriptor.GetConverter(typeof(string));
		Console.WriteLine("[" + strings.ConvertFromInvariantString(" kept ") + "] [" + strings.ConvertFrom(null!) + "] [" + strings.ConvertToInvariantString("as it is") + "] [" + strings.ConvertToInvariantString(null) + "]");
		Console.WriteLine(Try(() => strings.ConvertFrom(5)));

		TypeConverter bools = TypeDescriptor.GetConverter(typeof(bool));
		Console.WriteLine(Show(bools.ConvertFromInvariantString(" True ")) + ", " + Show(bools.ConvertFromInvariantString("false")) + ", " + bools.ConvertToInvariantString(true) + ", valid: " + bools.IsValid("TRUE") + " " + bools.IsValid("yes"));
		Console.WriteLine(Try(() => bools.ConvertFromInvariantString(" yes ")));

		TypeConverter chars = TypeDescriptor.GetConverter(typeof(char));
		Console.WriteLine(Show(chars.ConvertFromInvariantString("x")) + ", " + Show(chars.ConvertFromInvariantString(" y ")) + ", " + Show(chars.ConvertFromInvariantString(" ")) + ", " + (int)(char)chars.ConvertFromInvariantString("")!
			+ ", [" + chars.ConvertToInvariantString('z') + "] [" + chars.ConvertToInvariantString('\0') + "]");
		Console.WriteLine(Try(() => chars.ConvertFromInvariantString("xy")));

		TypeConverter guids = TypeDescriptor.GetConverter(typeof(Guid));
		var guid = (Guid)guids.ConvertFromInvariantString(" 01234567-89ab-cdef-0123-456789abcdef ")!;
		Console.WriteLine(guid.ToString("N") + ", " + guids.ConvertToInvariantString(guid) + ", valid: " + guids.IsValid("{01234567-89ab-cdef-0123-456789abcdef}") + " " + guids.IsValid("0123"));
		Console.WriteLine(TryType(() => guids.ConvertFromInvariantString("not one")));

		TypeConverter versions = TypeDescriptor.GetConverter(typeof(Version));
		var version = (Version)versions.ConvertFromInvariantString("1.2.3.4")!;
		Console.WriteLine(version.Major + " " + version.Minor + " " + version.Build + " " + version.Revision + ", " + versions.ConvertToInvariantString(version) + ", " + Show(versions.ConvertTo(version, typeof(Version)))
			+ ", " + Show(versions.ConvertFrom(version)) + ", from version " + versions.CanConvertFrom(typeof(Version)) + ", to version " + versions.CanConvertTo(typeof(Version))
			+ ", valid: " + versions.IsValid("2.0") + " " + versions.IsValid("2") + " " + versions.IsValid(version) + " " + versions.IsValid(2));
		Console.WriteLine(Try(() => versions.ConvertFromInvariantString("1.x")));
		Console.WriteLine(Try(() => versions.ConvertFrom(12)));

		TypeConverter uris = TypeDescriptor.GetConverter(typeof(Uri));
		var uri = (Uri)uris.ConvertFromInvariantString("http://example.com/some path?q=1")!;
		var relative = (Uri)uris.ConvertFromInvariantString("folder/file.txt")!;
		Console.WriteLine(uri.Host + " " + uri.IsAbsoluteUri + ", " + uris.ConvertToInvariantString(uri) + ", " + relative.IsAbsoluteUri + " " + uris.ConvertToInvariantString(relative)
			+ ", " + Show(uris.ConvertFromInvariantString("")) + ", " + ((Uri)uris.ConvertTo(uri, typeof(Uri))!).OriginalString + ", " + ((Uri)uris.ConvertFrom(relative)!).OriginalString
			+ ", from uri " + uris.CanConvertFrom(typeof(Uri)) + ", to uri " + uris.CanConvertTo(typeof(Uri)) + ", valid: " + uris.IsValid("a/b") + " " + uris.IsValid(uri) + " " + uris.IsValid(5));
		Console.WriteLine(Try(() => uris.ConvertFrom(5)));
		Console.WriteLine(Try(() => uris.ConvertTo(uri, typeof(int))));
		Console.WriteLine(Try(() => uris.ConvertToInvariantString("text")));
	}

	private static void DatesAndTimes()
	{
		Console.WriteLine("-- dates and times --");
		TypeConverter dates = TypeDescriptor.GetConverter(typeof(DateTime));
		var date = (DateTime)dates.ConvertFromInvariantString(" 2024-05-06T07:08:09 ")!;
		var day = (DateTime)dates.ConvertFromInvariantString("2024-05-06")!;
		Console.WriteLine(date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + date.Kind + ", " + dates.ConvertToInvariantString(date) + ", " + dates.ConvertToInvariantString(day)
			+ ", [" + dates.ConvertToInvariantString(DateTime.MinValue) + "] " + ((DateTime)dates.ConvertFromInvariantString("  ")! == DateTime.MinValue) + ", valid: " + dates.IsValid("2024-01-31") + " " + dates.IsValid("2024-02-31"));
		Console.WriteLine(Try(() => dates.ConvertFromInvariantString("nope")));
		Console.WriteLine(Try(() => dates.ConvertTo(date, typeof(long))));

		TypeConverter offsets = TypeDescriptor.GetConverter(typeof(DateTimeOffset));
		var offset = (DateTimeOffset)offsets.ConvertFromInvariantString("2024-05-06T07:08:09+02:00")!;
		var offsetDay = (DateTimeOffset)offsets.ConvertFromInvariantString(" 2024-05-06T00:00:00-05:00 ")!;
		Console.WriteLine(offset.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + offset.Offset.TotalMinutes.ToString(CultureInfo.InvariantCulture) + ", " + offsets.ConvertToInvariantString(offset)
			+ ", " + offsets.ConvertToInvariantString(offsetDay) + ", [" + offsets.ConvertToInvariantString(DateTimeOffset.MinValue) + "] " + ((DateTimeOffset)offsets.ConvertFromInvariantString("")! == DateTimeOffset.MinValue));
		Console.WriteLine(Try(() => offsets.ConvertFromInvariantString("nope")));

		TypeConverter spans = TypeDescriptor.GetConverter(typeof(TimeSpan));
		var span = (TimeSpan)spans.ConvertFromInvariantString(" 1.02:03:04 ")!;
		Console.WriteLine(span.TotalSeconds.ToString(CultureInfo.InvariantCulture) + ", " + spans.ConvertToInvariantString(span) + ", " + spans.ConvertToInvariantString(TimeSpan.FromMilliseconds(1500)) + ", " + Show(spans.ConvertFromInvariantString("5"))
			+ ", valid: " + spans.IsValid("00:00:01") + " " + spans.IsValid("1:99:00"));
		Console.WriteLine(Try(() => spans.ConvertFromInvariantString("abc")));
	}

	private static void Enums()
	{
		Console.WriteLine("-- enums --");
		TypeConverter shades = TypeDescriptor.GetConverter(typeof(Shade));
		Console.WriteLine(Show(shades.ConvertFromInvariantString("Dark")) + ", " + Show(shades.ConvertFromInvariantString("light")) + ", " + Show(shades.ConvertFromInvariantString(" 1 ")) + ", " + Show(shades.ConvertFromInvariantString("9"))
			+ ", " + shades.ConvertToInvariantString(Shade.Medium) + ", " + shades.ConvertToInvariantString(2) + ", valid: " + shades.IsValid(Shade.Dark) + " " + shades.IsValid((Shade)9) + " " + shades.IsValid("Light") + " " + shades.IsValid("Bright"));
		Console.WriteLine(Try(() => shades.ConvertFromInvariantString("Bright")));
		Console.WriteLine(Try(() => shades.ConvertFromInvariantString("")));
		Console.WriteLine(Try(() => shades.ConvertToInvariantString((Shade)42)));
		Console.WriteLine(Try(() => shades.ConvertFrom(1)));
		Console.WriteLine(Try(() => shades.ConvertTo(Shade.Dark, typeof(int))));

		TypeConverter access = TypeDescriptor.GetConverter(typeof(Access));
		Console.WriteLine(Show(access.ConvertFromInvariantString("Read, Write")) + ", " + Show(access.ConvertFromInvariantString("execute,READ")) + ", " + Show(access.ConvertFromInvariantString("7")) + ", " + Show(access.ConvertFromInvariantString("None"))
			+ ", " + access.ConvertToInvariantString(Access.Read | Access.Execute) + ", " + access.ConvertToInvariantString((Access)64) + ", " + access.ConvertToInvariantString(Access.None));
		Console.WriteLine(Try(() => access.ConvertFromInvariantString("Read, Delete")));

		TypeConverter large = TypeDescriptor.GetConverter(typeof(Large));
		Console.WriteLine(Show(large.ConvertFromInvariantString("Top,Low")) + ", " + large.ConvertToInvariantString(Large.Top));
	}

	private static void Nullables()
	{
		Console.WriteLine("-- nullable --");
		var ints = (NullableConverter)TypeDescriptor.GetConverter(typeof(int?));
		Console.WriteLine(Name(ints.NullableType) + " over " + ints.UnderlyingType.Name + " with " + ints.UnderlyingTypeConverter.GetType().Name + ", from int " + ints.CanConvertFrom(typeof(int)) + ", to int " + ints.CanConvertTo(typeof(int))
			+ ", to long " + ints.CanConvertTo(typeof(long)) + ", to Guid " + ints.CanConvertTo(typeof(Guid)));
		Console.WriteLine(Show(ints.ConvertFromInvariantString("42")) + ", " + Show(ints.ConvertFromInvariantString("")) + ", " + Show(ints.ConvertFrom(7)) + ", " + Show(ints.ConvertFrom(null!)) + ", [" + ints.ConvertToInvariantString(null) + "] ["
			+ ints.ConvertToInvariantString(5) + "], " + Show(ints.ConvertTo(5, typeof(int))) + ", " + Show(ints.ConvertTo(5, typeof(long))) + ", valid: " + ints.IsValid(null) + " " + ints.IsValid("5") + " " + ints.IsValid("five"));
		Console.WriteLine(Try(() => ints.ConvertFromInvariantString("x")));
		Console.WriteLine(Try(() => ints.ConvertTo(null, typeof(int))));
		Console.WriteLine(Try(() => new NullableConverter(typeof(int))));

		TypeConverter shades = TypeDescriptor.GetConverter(typeof(Shade?));
		Console.WriteLine(Show(shades.ConvertFromInvariantString("Medium")) + ", " + Show(shades.ConvertFromInvariantString("")) + ", [" + shades.ConvertToInvariantString(Shade.Light) + "] [" + shades.ConvertToInvariantString(null) + "]");

		TypeConverter points = TypeDescriptor.GetConverter(typeof(Point?));
		Console.WriteLine(Show(points.ConvertFromInvariantString("3,4")) + ", " + Show(points.ConvertFromInvariantString("")) + ", " + points.ConvertToInvariantString(new Point(5, 6)));
	}

	private static void Collections()
	{
		Console.WriteLine("-- arrays and collections --");
		Console.WriteLine(TypeDescriptor.GetConverter(typeof(int[])).ConvertToInvariantString(new int[3]) + ", " + TypeDescriptor.GetConverter(typeof(string[,])).ConvertToInvariantString(new string[1, 2])
			+ ", " + TypeDescriptor.GetConverter(typeof(Array)).ConvertToInvariantString(new Item[0]) + ", " + TypeDescriptor.GetConverter(typeof(int[])).ConvertToInvariantString(new List<int>())
			+ ", [" + TypeDescriptor.GetConverter(typeof(int[])).ConvertToInvariantString(null) + "], " + TypeDescriptor.GetConverter(typeof(int[])).ConvertToInvariantString("text"));
		Console.WriteLine(TypeDescriptor.GetConverter(typeof(List<int>)).ConvertToInvariantString(new List<int> { 1, 2 }) + ", " + TypeDescriptor.GetConverter(typeof(Dictionary<string, int>)).ConvertToInvariantString(new Dictionary<string, int>())
			+ ", " + TypeDescriptor.GetConverter(typeof(IList)).ConvertToInvariantString(new int[1]) + ", " + TypeDescriptor.GetConverter(typeof(List<int>)).ConvertToInvariantString(12));
		Console.WriteLine(Try(() => TypeDescriptor.GetConverter(typeof(List<int>)).ConvertFromInvariantString("1,2")));
		Console.WriteLine(Try(() => TypeDescriptor.GetConverter(typeof(int[])).ConvertTo(new int[1], typeof(int))));

		TypeConverter reference = TypeDescriptor.GetConverter(typeof(IDisposable));
		Console.WriteLine("[" + reference.ConvertToInvariantString(null) + "] [" + reference.ConvertToInvariantString(new Item("a")) + "], " + Show(reference.ConvertFromInvariantString("(none)")) + ", " + Show(reference.ConvertFromInvariantString("name")));
	}

	private static void Plain()
	{
		Console.WriteLine("-- no converter of their own --");
		TypeConverter items = TypeDescriptor.GetConverter(typeof(Item));
		Console.WriteLine(items.ConvertToInvariantString(new Item("first")) + ", " + items.ConvertToString(new Item("second")) + ", " + items.ConvertTo(new Item("third"), typeof(string)) + ", [" + items.ConvertToInvariantString(null) + "], "
			+ TypeDescriptor.GetConverter(typeof(Pair)).ConvertToInvariantString(new Pair { Left = 1, Right = 2 }) + ", " + items.ConvertToInvariantString(12.5) + ", valid: " + items.IsValid("text") + " " + items.IsValid(null));
		Console.WriteLine(Try(() => items.ConvertFromInvariantString("text")));
		Console.WriteLine(Try(() => items.ConvertFrom(null!)));
		Console.WriteLine(Try(() => items.ConvertTo(new Item("a"), typeof(int))));
		Console.WriteLine(Try(() => items.ConvertTo(null, typeof(Item))));
		Console.WriteLine(Try(() => items.ConvertTo(new Item("a"), null!)));
	}

	private static void Named()
	{
		Console.WriteLine("-- named with an attribute --");
		TypeConverter points = TypeDescriptor.GetConverter(typeof(Point));
		Console.WriteLine(points.GetType().FullName + ": " + Show(points.ConvertFromInvariantString(" 1, 2 ")) + ", " + points.ConvertToInvariantString(new Point(3, 4)) + ", from string " + points.CanConvertFrom(typeof(string))
			+ ", valid: " + points.IsValid("5,6") + " " + points.IsValid("5") + " " + points.IsValid(5) + ", the same again: " + ReferenceEquals(points, TypeDescriptor.GetConverter(new Point(0, 0))));
		Console.WriteLine(Try(() => points.ConvertFromInvariantString("1;2")));
		Console.WriteLine(Try(() => points.ConvertFrom(12)));

		TypeConverter tagged = TypeDescriptor.GetConverter(typeof(Tagged));
		TypeConverter special = TypeDescriptor.GetConverter(typeof(Special));
		Console.WriteLine(tagged.GetType().Name + ": " + tagged.ConvertToInvariantString(new Tagged { Tag = "one" }) + ", " + special.GetType().Name + ": " + special.ConvertToInvariantString(new Special { Tag = "two" })
			+ ", different converters: " + !ReferenceEquals(tagged, special));

		Console.WriteLine("by name: " + TypeDescriptor.GetConverter(typeof(ByName)).GetType().Name + ", by a name that is not there: " + TypeDescriptor.GetConverter(typeof(Missing)).GetType().Name
			+ ", not a converter: " + TypeDescriptor.GetConverter(typeof(Wrong)).GetType().Name);

		var attribute = new TypeConverterAttribute(typeof(PointConverter));
		Console.WriteLine(attribute.ConverterTypeName.Substring(0, attribute.ConverterTypeName.IndexOf(", Version", StringComparison.Ordinal)) + ", " + new TypeConverterAttribute("Some.Name").ConverterTypeName
			+ ", [" + TypeConverterAttribute.Default.ConverterTypeName + "], " + attribute.Equals(new TypeConverterAttribute(typeof(PointConverter))) + " " + attribute.Equals(TypeConverterAttribute.Default));
	}

	private static string Name(Type type)
	{
		Type? underlying = Nullable.GetUnderlyingType(type);
		return underlying is null ? type.Name : underlying.Name + "?";
	}

	private static string Show(object? value)
	{
		if (value == null) return "null";
		return value.GetType().Name + " " + Convert.ToString(value, CultureInfo.InvariantCulture);
	}

	private static string Try(Func<object?> action)
	{
		try
		{
			return "no exception: " + Show(action());
		}
		catch (Exception e)
		{
			return e.GetType().Name + ": " + e.Message + (e.InnerException != null ? " [" + e.InnerException.GetType().Name + "]" : "");
		}
	}

	private static string TryType(Func<object?> action)
	{
		try
		{
			return "no exception: " + Show(action());
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}
}

namespace Model
{
	public enum Shade { Light, Medium, Dark }

	[Flags]
	public enum Access { None = 0, Read = 1, Write = 2, Execute = 4 }

	[Flags]
	public enum Large : ulong { Low = 1, Top = 0x8000000000000000 }

	public sealed class Item
	{
		private readonly string _name;

		public Item(string name)
		{
			_name = name;
		}

		public override string ToString() => "item " + _name;
	}

	public struct Pair
	{
		public int Left;
		public int Right;

		public override string ToString() => Left.ToString(CultureInfo.InvariantCulture) + "|" + Right.ToString(CultureInfo.InvariantCulture);
	}

	[TypeConverter(typeof(PointConverter))]
	public struct Point
	{
		public int X;
		public int Y;

		public Point(int x, int y)
		{
			X = x;
			Y = y;
		}

		public override string ToString() => "(" + X.ToString(CultureInfo.InvariantCulture) + " " + Y.ToString(CultureInfo.InvariantCulture) + ")";
	}

	public sealed class PointConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is string text)
			{
				string[] parts = text.Split(',');
				if (parts.Length != 2) throw new FormatException("A point is two numbers: '" + text + "'");
				return new Point(int.Parse(parts[0], NumberStyles.Integer, culture), int.Parse(parts[1], NumberStyles.Integer, culture));
			}
			return base.ConvertFrom(context, culture, value);
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == typeof(string) && value is Point point) return point.X.ToString(culture) + "," + point.Y.ToString(culture);
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}

	[TypeConverter(typeof(TaggedConverter))]
	public class Tagged
	{
		public string Tag = "";
	}

	public sealed class Special : Tagged
	{
	}

	/// <summary>A converter that is told which type it is the converter of.</summary>
	public sealed class TaggedConverter : TypeConverter
	{
		private readonly Type _type;

		public TaggedConverter(Type type)
		{
			_type = type;
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		{
			if (destinationType == typeof(string) && value is Tagged tagged) return _type.Name + ":" + tagged.Tag;
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}

	[TypeConverter("Model.PointConverter, TypeConverters")]
	public sealed class ByName
	{
	}

	[TypeConverter("Model.Nowhere, TypeConverters")]
	public sealed class Missing
	{
	}

	[TypeConverter(typeof(Item))]
	public sealed class Wrong
	{
	}
}
