// [DefaultValue]: the values the attribute is created with, the ones it converts from text, and a program
// that reads them from the members of a type it was published with as reflectable (--reflect).
using System;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace Model
{
	public enum Shade { Light, Dark }

	public sealed class StepAttribute : DefaultValueAttribute
	{
		public StepAttribute(int steps) : base(0)
		{
			SetValue(steps * 10);
		}
	}

	public class Options
	{
		[DefaultValue(5)] public int Count { get; set; }
		[DefaultValue("none")] public string Name { get; set; } = "";
		[DefaultValue(true)] public bool Enabled { get; set; }
		[DefaultValue(1.5)] public double Ratio { get; set; }
		[DefaultValue(Shade.Dark)] public Shade Shade { get; set; }
		[DefaultValue(typeof(TimeSpan), "01:30:00")] public TimeSpan Wait { get; set; }
		[DefaultValue(null)] public string? Nothing { get; set; } = "something";
		[Step(3)] public int Steps { get; set; }
		public int Unmarked { get; set; }

		[DefaultValue(2.5f)] public float Scale;
		[DefaultValue('x')] public char Mark;
		[DefaultValue((byte)7)] public byte Small;
		[DefaultValue((short)-3)] public short Short;
		[DefaultValue(123456789012L)] public long Big;
		[DefaultValue((sbyte)-1)] public sbyte Signed;
		[DefaultValue((ushort)65535)] public ushort Word;
		[DefaultValue(4000000000u)] public uint Unsigned;
		[DefaultValue(18000000000000000000ul)] public ulong Huge;
		[DefaultValue(typeof(Shade), "dark")] public Shade Parsed;
		[DefaultValue(typeof(int), "42")] public int Number;
		[DefaultValue(typeof(int), "many")] public int NotANumber;
		[DefaultValue(typeof(decimal), "1.25")] public decimal Price;
		[DefaultValue(typeof(Guid), "6f9619ff-8b86-d011-b42d-00c04fc964ff")] public Guid Id;
		[DefaultValue(typeof(DateTime), "2024-07-01")] public DateTime Day;
		[DefaultValue(typeof(bool), "TRUE")] public bool Flag;
		[DefaultValue(typeof(Options), "x")] public Options? Other;
		[DefaultValue(typeof(string), null)] public string? Text;
		[DefaultValue(typeof(long), null)] public long NoLong;

		public void Run([DefaultValue(3)] int times, string where) { }
	}
}

internal static class Program
{
	private static string Text(object? value)
	{
		if (value == null) return "null";
		string text = value is DateTime date ? date.ToString("o") : value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : value.ToString()!;
		return text + " (" + value.GetType().Name + ")";
	}

	private static void Main()
	{
		Created();
		Read();
		Applied();
	}

	private static void Created()
	{
		Console.WriteLine("-- created");
		Console.WriteLine(Text(new DefaultValueAttribute(1).Value) + ", " + Text(new DefaultValueAttribute("a").Value) + ", " + Text(new DefaultValueAttribute((object?)null).Value)
			+ ", " + Text(new DefaultValueAttribute((object)Model.Shade.Dark).Value) + ", " + Text(new DefaultValueAttribute(0.25).Value) + ", " + Text(new Model.StepAttribute(2).Value));
		Console.WriteLine(Text(new DefaultValueAttribute(typeof(double), "1.5").Value) + ", " + Text(new DefaultValueAttribute(typeof(Model.Shade), "LIGHT").Value)
			+ ", " + Text(new DefaultValueAttribute(typeof(TimeSpan), "1.02:03:04").Value) + ", " + Text(new DefaultValueAttribute(typeof(char), "c").Value)
			+ ", " + Text(new DefaultValueAttribute(typeof(Model.Shade), "none").Value) + ", " + Text(new DefaultValueAttribute(null!, "1").Value)
			+ ", " + Text(new DefaultValueAttribute(typeof(Version), "1.2.3").Value) + ", " + Text(new DefaultValueAttribute(typeof(Uri), "http://localhost/a").Value)
			+ ", " + Text(new DefaultValueAttribute(typeof(int?), "8").Value) + ", " + Text(new DefaultValueAttribute(typeof(object), "o").Value));

		var five = new DefaultValueAttribute(5);
		Console.WriteLine("equal: " + five.Equals(new DefaultValueAttribute(5)) + " " + five.Equals(new DefaultValueAttribute(5L)) + " " + five.Equals(new DefaultValueAttribute(6)) + " " + five.Equals(five)
			+ " " + five.Equals(5) + " " + five.Equals(null) + " " + new DefaultValueAttribute((string?)null).Equals(new DefaultValueAttribute((object?)null))
			+ " " + new DefaultValueAttribute((string?)null).Equals(five) + " " + new DefaultValueAttribute("a").Equals(new DefaultValueAttribute("a"))
			+ " " + new Model.StepAttribute(1).Equals(new DefaultValueAttribute(10)));
		Console.WriteLine("type id: " + ((object)five.TypeId == typeof(DefaultValueAttribute)) + ", is an attribute: " + (five is Attribute));
	}

	private static void Read()
	{
		Console.WriteLine("-- read");
		Type options = typeof(Model.Options);
		foreach (string name in new[] { "Count", "Name", "Enabled", "Ratio", "Shade", "Wait", "Nothing", "Steps", "Unmarked" })
		{
			DefaultValueAttribute? attribute = options.GetProperty(name)!.GetCustomAttribute<DefaultValueAttribute>();
			Console.WriteLine(name + ": " + (attribute == null ? "none" : Text(attribute.Value)));
		}
		foreach (string name in new[] { "Scale", "Mark", "Small", "Short", "Big", "Signed", "Word", "Unsigned", "Huge", "Parsed", "Number", "NotANumber", "Price", "Id", "Day", "Flag", "Other", "Text", "NoLong" })
		{
			object[] attributes = options.GetField(name)!.GetCustomAttributes(typeof(DefaultValueAttribute), false);
			Console.WriteLine(name + ": " + (attributes.Length == 0 ? "none" : Text(((DefaultValueAttribute)attributes[0]).Value)));
		}

		ParameterInfo[] parameters = options.GetMethod("Run")!.GetParameters();
		Console.WriteLine("times: " + Text(((DefaultValueAttribute)parameters[0].GetCustomAttributes(typeof(DefaultValueAttribute), false)[0]).Value)
			+ ", where: " + (parameters[1].GetCustomAttributes(typeof(DefaultValueAttribute), false).Length == 0 ? "none" : "?"));
		Console.WriteLine("Steps as its own type: " + (options.GetProperty("Steps")!.GetCustomAttribute<DefaultValueAttribute>() is Model.StepAttribute)
			+ ", defined: " + options.GetProperty("Count")!.IsDefined(typeof(DefaultValueAttribute), false) + " " + options.GetProperty("Unmarked")!.IsDefined(typeof(DefaultValueAttribute), false));
	}

	// what a serializer does with the attribute: properties that hold their default value are left out
	private static void Applied()
	{
		Console.WriteLine("-- applied");
		var options = new Model.Options { Count = 5, Name = "custom", Enabled = true, Ratio = 2, Wait = TimeSpan.FromMinutes(90), Nothing = null, Steps = 30, Unmarked = 1 };
		Console.WriteLine("changed: " + Changed(options));

		foreach (PropertyInfo property in typeof(Model.Options).GetProperties())
		{
			DefaultValueAttribute? attribute = property.GetCustomAttribute<DefaultValueAttribute>();
			if (attribute != null) property.SetValue(options, attribute.Value);
		}
		Console.WriteLine("reset: " + options.Count + " " + options.Name + " " + options.Enabled + " " + options.Ratio.ToString(CultureInfo.InvariantCulture) + " " + options.Shade + " " + options.Wait
			+ " " + (options.Nothing ?? "null") + " " + options.Steps + " " + options.Unmarked);
		Console.WriteLine("changed: " + Changed(options));
	}

	private static string Changed(Model.Options options)
	{
		string names = "";
		foreach (PropertyInfo property in typeof(Model.Options).GetProperties())
		{
			DefaultValueAttribute? attribute = property.GetCustomAttribute<DefaultValueAttribute>();
			if (attribute == null || Equals(property.GetValue(options), attribute.Value)) continue;
			names += (names.Length == 0 ? "" : ", ") + property.Name;
		}
		return names.Length == 0 ? "nothing" : names;
	}
}
