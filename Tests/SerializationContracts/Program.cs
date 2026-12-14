using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters;

[Serializable]
[DataContract(Name = "point", Namespace = "urn:shapes", IsReference = true)]
public sealed class Point : ISerializable, IDeserializationCallback
{
	[DataMember(Name = "x", Order = 1, IsRequired = true)]
	public int X;

	[DataMember(Name = "y", Order = 2, EmitDefaultValue = false)]
	public int Y;

	[NonSerialized]
	[IgnoreDataMember]
	public string? Note;

	[OptionalField(VersionAdded = 2)]
	public double Weight;

	public Point(int x, int y)
	{
		X = x;
		Y = y;
	}

	private Point(SerializationInfo info, StreamingContext context)
	{
		X = info.GetInt32("x");
		Y = info.GetInt32("y");
		Weight = info.GetDouble("weight");
		Note = "read in " + context.State + " with " + (context.Context ?? "nothing");
	}

	public static Point Read(SerializationInfo info, StreamingContext context) => new Point(info, context);

	public void GetObjectData(SerializationInfo info, StreamingContext context)
	{
		info.AddValue("x", X);
		info.AddValue("y", Y);
		info.AddValue("weight", Weight);
	}

	[OnSerializing]
	public void Before(StreamingContext context) => Console.WriteLine("before writing");

	[OnSerialized]
	public void After(StreamingContext context) => Console.WriteLine("after writing");

	[OnDeserializing]
	public void BeforeRead(StreamingContext context) => Console.WriteLine("before reading");

	[OnDeserialized]
	public void AfterRead(StreamingContext context) => Console.WriteLine("after reading");

	public void OnDeserialization(object? sender) => Console.WriteLine("graph read by " + (sender ?? "nobody"));

	public override string ToString() => "(" + X + ", " + Y + ") weight " + Weight + " note " + (Note ?? "none");
}

public enum Suit
{
	[EnumMember(Value = "H")]
	Hearts,

	[EnumMember]
	Spades
}

[CollectionDataContract(Name = "points", ItemName = "point", KeyName = "k", ValueName = "v")]
public sealed class Points : List<Point>
{
}

public sealed class Singleton : IObjectReference
{
	public static readonly Singleton Instance = new Singleton();

	public object GetRealObject(StreamingContext context) => Instance;
}

public sealed class ShortNames : SerializationBinder
{
	public override Type? BindToType(string assemblyName, string typeName)
	{
		if (typeName == "point") return typeof(Point);
		if (typeName == "points") return typeof(Points);
		return null;
	}

	public override void BindToName(Type serializedType, out string? assemblyName, out string? typeName)
	{
		assemblyName = null;
		typeName = serializedType == typeof(Point) ? "point" : null;
	}
}

public sealed class Defaults : SerializationBinder
{
	public override Type? BindToType(string assemblyName, string typeName) => null;
}

/// <summary>A converter of the program: text for everything.</summary>
public sealed class Loud : IFormatterConverter
{
	public object Convert(object value, Type type) => "converted to " + type.Name;
	public object Convert(object value, TypeCode typeCode) => "converted to " + typeCode;
	public bool ToBoolean(object value) => true;
	public char ToChar(object value) => '!';
	public sbyte ToSByte(object value) => -1;
	public byte ToByte(object value) => 1;
	public short ToInt16(object value) => -2;
	public ushort ToUInt16(object value) => 2;
	public int ToInt32(object value) => -3;
	public uint ToUInt32(object value) => 3;
	public long ToInt64(object value) => -4;
	public ulong ToUInt64(object value) => 4;
	public float ToSingle(object value) => 0.5f;
	public double ToDouble(object value) => 0.25;
	public decimal ToDecimal(object value) => 0.125m;
	public DateTime ToDateTime(object value) => new DateTime(2000, 1, 1);
	public string? ToString(object value) => "loud " + value;
}

public static class Program
{
	private static void Try(string label, Func<object?> action)
	{
		try
		{
			Console.WriteLine(label + ": " + (action() ?? "null"));
		}
		catch (Exception e)
		{
			Console.WriteLine(label + ": " + e.GetType().Name);
		}
	}

	private static void Info()
	{
		Console.WriteLine("-- info --");
		var info = new SerializationInfo(typeof(Point), new FormatterConverter());
		Console.WriteLine(info.ObjectType.Name + " " + info.FullTypeName + " " + info.MemberCount);

		var point = new Point(3, -4) { Weight = 2.5 };
		point.GetObjectData(info, new StreamingContext(StreamingContextStates.File));
		info.AddValue("name", "corner");
		info.AddValue("flag", true);
		info.AddValue("letter", 'q');
		info.AddValue("small", (sbyte)-8);
		info.AddValue("byte", (byte)200);
		info.AddValue("short", (short)-300);
		info.AddValue("ushort", (ushort)60000);
		info.AddValue("uint", 4000000000u);
		info.AddValue("long", -5000000000L);
		info.AddValue("ulong", 18000000000000000000ul);
		info.AddValue("float", 1.5f);
		info.AddValue("price", 19.99m);
		info.AddValue("when", new DateTime(2024, 5, 17, 8, 30, 0));
		info.AddValue("nothing", null);
		info.AddValue("typed", "text", typeof(object));
		info.AddValue("list", new List<int> { 1, 2, 3 }, typeof(IList<int>));
		Console.WriteLine(info.MemberCount);

		SerializationInfoEnumerator entries = info.GetEnumerator();
		while (entries.MoveNext())
		{
			SerializationEntry entry = entries.Current;
			Console.WriteLine(entry.Name + " = " + (entry.Value is DateTime date ? date.ToString("yyyy-MM-dd HH:mm") : (entry.Value is List<int> list ? "list of " + list.Count : (entry.Value ?? "null"))) + " : " + entry.ObjectType.Name
				+ (entries.Name == entry.Name && entries.ObjectType == entry.ObjectType && Equals(entries.Value, entry.Value) ? "" : " (differs)"));
		}
		Console.WriteLine(entries.MoveNext());
		Try("current at the end", () => entries.Current.Name);
		entries.Reset();
		Try("current before the start", () => entries.Current.Name);
		Console.WriteLine(entries.MoveNext() + " " + entries.Name);

		Console.WriteLine(info.GetInt32("x") + " " + info.GetInt32("y") + " " + info.GetDouble("weight") + " " + info.GetString("name") + " " + info.GetBoolean("flag") + " " + info.GetChar("letter") + " " + info.GetSByte("small") + " " + info.GetByte("byte")
			+ " " + info.GetInt16("short") + " " + info.GetUInt16("ushort") + " " + info.GetUInt32("uint") + " " + info.GetInt64("long") + " " + info.GetUInt64("ulong") + " " + info.GetSingle("float") + " " + info.GetDecimal("price")
			+ " " + info.GetDateTime("when").ToString("yyyy-MM-dd") + " " + (info.GetString("nothing") ?? "null") + " " + (info.GetValue("nothing", typeof(Point)) ?? "null"));

		// values of another type are converted
		Console.WriteLine(info.GetInt64("x") + " " + info.GetDouble("x") + " " + info.GetString("x") + " " + info.GetBoolean("y") + " " + info.GetInt32("weight") + " " + info.GetDecimal("float") + " " + info.GetByte("flag") + " " + info.GetInt32("letter")
			+ " " + info.GetSingle("price") + " " + info.GetString("when") + " " + info.GetUInt16("byte") + " " + info.GetValue("x", typeof(string)) + " " + info.GetValue("price", typeof(int)) + " " + info.GetValue("name", typeof(object))
			+ " " + (info.GetValue("list", typeof(IEnumerable<int>)) is List<int>) + " " + info.GetValue("x", typeof(object))!.GetType().Name);
		Try("text as a number", () => info.GetInt32("name"));
		Try("too large", () => info.GetByte("short"));
		Try("date of a number", () => info.GetDateTime("x"));
		Try("a class of a number", () => info.GetValue("x", typeof(Point)));
		Try("missing", () => info.GetInt32("z"));
		Try("twice", () => { info.AddValue("x", 1); return "added"; });
		Try("null name", () => { info.AddValue(null!, 1); return "added"; });
		Try("null type", () => new SerializationInfo(null!, new FormatterConverter()));
		Try("null converter", () => new SerializationInfo(typeof(Point), null!));

		Point copy = Point.Read(info, new StreamingContext(StreamingContextStates.Clone | StreamingContextStates.File, "a test"));
		Console.WriteLine(copy);

		info.SetType(typeof(Points));
		Console.WriteLine(info.ObjectType.Name + " " + info.FullTypeName);

		var loud = new SerializationInfo(typeof(object), new Loud());
		loud.AddValue("value", new object(), typeof(object));
		loud.AddValue("number", 7);
		Console.WriteLine(loud.GetInt32("value") + " " + loud.GetString("number") + " " + loud.GetValue("number", typeof(Point)) + " " + loud.GetInt32("number") + " " + loud.GetDateTime("number").Year + " " + loud.GetDecimal("value") + " " + loud.GetChar("value")
			+ " " + loud.GetBoolean("value") + " " + loud.GetDouble("number") + " " + loud.GetValue("number", typeof(int)));
	}

	private static void Converter()
	{
		Console.WriteLine("-- converter --");
		IFormatterConverter converter = new FormatterConverter();
		Console.WriteLine(converter.ToBoolean(1) + " " + converter.ToChar(65) + " " + converter.ToSByte("-5") + " " + converter.ToByte(5.5) + " " + converter.ToInt16(true) + " " + converter.ToUInt16('a') + " " + converter.ToInt32(1.5m) + " " + converter.ToUInt32("7")
			+ " " + converter.ToInt64(1e10) + " " + converter.ToUInt64(5) + " " + converter.ToSingle("0.5") + " " + converter.ToDouble(3) + " " + converter.ToDecimal(0.1) + " " + converter.ToDateTime("2024-05-17").ToString("yyyy-MM-dd") + " " + converter.ToString(12.5));
		Console.WriteLine(converter.Convert("12", typeof(int)) + " " + converter.Convert(12, typeof(string)) + " " + converter.Convert(1, TypeCode.Boolean) + " " + converter.Convert("x", TypeCode.Char) + " " + converter.Convert(2.5, typeof(decimal)).GetType().Name);
		Try("null value", () => converter.ToInt32(null!));
		Try("null to a type", () => converter.Convert(null!, typeof(int)));
		Try("not a number", () => converter.ToInt32(new object()));
	}

	private static void Contracts()
	{
		Console.WriteLine("-- contracts --");
		var context = new StreamingContext(StreamingContextStates.Persistence | StreamingContextStates.Remoting, 42);
		Console.WriteLine(context.State + " " + context.Context + " " + new StreamingContext(StreamingContextStates.All).State + " " + (default(StreamingContext).Context ?? "null") + " " + (int)default(StreamingContext).State);

		SerializationBinder binder = new ShortNames();
		binder.BindToName(typeof(Point), out string? assembly, out string? name);
		Console.WriteLine((assembly ?? "null") + " " + (name ?? "null") + " " + binder.BindToType("", "point")!.Name + " " + binder.BindToType("", "points")!.Name + " " + (binder.BindToType("", "other") == null));
		binder = new Defaults();
		binder.BindToName(typeof(Point), out assembly, out name);
		Console.WriteLine((assembly ?? "null") + " " + (name ?? "null") + " " + (binder.BindToType("a", "b") == null));

		IObjectReference reference = new Singleton();
		Console.WriteLine(ReferenceEquals(reference.GetRealObject(context), Singleton.Instance));

		var point = new Point(1, 2);
		point.Before(context);
		point.After(context);
		point.BeforeRead(context);
		point.AfterRead(context);
		((IDeserializationCallback)point).OnDeserialization(null);
		((IDeserializationCallback)point).OnDeserialization("the test");
		Console.WriteLine(point is ISerializable);

		var contract = new DataContractAttribute();
		Console.WriteLine(contract.IsReference + " " + contract.IsReferenceSetExplicitly + " " + contract.IsNameSetExplicitly + " " + contract.IsNamespaceSetExplicitly + " " + (contract.Name ?? "null"));
		contract.IsReference = false;
		contract.Name = "n";
		contract.Namespace = "ns";
		Console.WriteLine(contract.IsReference + " " + contract.IsReferenceSetExplicitly + " " + contract.IsNameSetExplicitly + " " + contract.IsNamespaceSetExplicitly + " " + contract.Name + " " + contract.Namespace);

		var member = new DataMemberAttribute();
		Console.WriteLine(member.Order + " " + member.IsRequired + " " + member.EmitDefaultValue + " " + member.IsNameSetExplicitly);
		member.Order = 3;
		member.Name = "m";
		member.IsRequired = true;
		member.EmitDefaultValue = false;
		Console.WriteLine(member.Order + " " + member.IsRequired + " " + member.EmitDefaultValue + " " + member.IsNameSetExplicitly + " " + member.Name);
		Try("negative order", () => { member.Order = -1; return member.Order; });

		var enumMember = new EnumMemberAttribute();
		Console.WriteLine(enumMember.IsValueSetExplicitly + " " + (enumMember.Value ?? "null"));
		enumMember.Value = "v";
		Console.WriteLine(enumMember.IsValueSetExplicitly + " " + enumMember.Value);

		var collection = new CollectionDataContractAttribute { ItemName = "item", KeyName = "key" };
		Console.WriteLine(collection.IsItemNameSetExplicitly + " " + collection.IsKeyNameSetExplicitly + " " + collection.IsValueNameSetExplicitly + " " + collection.IsNameSetExplicitly + " " + collection.IsReferenceSetExplicitly + " " + collection.ItemName + " " + collection.KeyName);

		Console.WriteLine(new OptionalFieldAttribute().VersionAdded + " " + new OptionalFieldAttribute { VersionAdded = 3 }.VersionAdded);
		Console.WriteLine(new InvalidDataContractException("bad contract").Message + " | " + new InvalidDataContractException("outer", new Exception("inner")).InnerException!.Message + " | " + (new InvalidDataContractException() is Exception));
		Console.WriteLine(new SerializationException("bad data").Message + " | " + (new SerializationException() is SystemException));
		Console.WriteLine(FormatterAssemblyStyle.Simple + " " + (int)FormatterAssemblyStyle.Full + " " + TypeFilterLevel.Low + " " + (int)TypeFilterLevel.Full);
		Console.WriteLine(Suit.Hearts + " " + new Points().Count + " " + new SerializableAttribute().GetType().Name + " " + new NonSerializedAttribute().GetType().Name + " " + new IgnoreDataMemberAttribute().GetType().Name
			+ " " + new OnSerializingAttribute().GetType().Name + " " + new OnDeserializedAttribute().GetType().Name);
	}

	public static void Main()
	{
		Info();
		Converter();
		Contracts();
	}
}
