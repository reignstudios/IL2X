using System;
using System.Globalization;

public enum Color : byte
{
	Red = 1,
	Green = 2,
	Blue = 200
}

public enum Level : long
{
	Low = -5,
	High = 5000000000
}

/// <summary>A value of the program that converts itself.</summary>
public sealed class Celsius : IConvertible
{
	private readonly double _degrees;

	public Celsius(double degrees)
	{
		_degrees = degrees;
	}

	public TypeCode GetTypeCode() => TypeCode.Object;
	public bool ToBoolean(IFormatProvider? provider) => _degrees != 0;
	public char ToChar(IFormatProvider? provider) => throw new InvalidCastException("no character");
	public sbyte ToSByte(IFormatProvider? provider) => Convert.ToSByte(_degrees);
	public byte ToByte(IFormatProvider? provider) => Convert.ToByte(_degrees);
	public short ToInt16(IFormatProvider? provider) => Convert.ToInt16(_degrees);
	public ushort ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(_degrees);
	public int ToInt32(IFormatProvider? provider) => Convert.ToInt32(_degrees);
	public uint ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(_degrees);
	public long ToInt64(IFormatProvider? provider) => Convert.ToInt64(_degrees);
	public ulong ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(_degrees);
	public float ToSingle(IFormatProvider? provider) => (float)_degrees;
	public double ToDouble(IFormatProvider? provider) => _degrees;
	public decimal ToDecimal(IFormatProvider? provider) => (decimal)_degrees;
	public DateTime ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("no date");
	public string ToString(IFormatProvider? provider) => _degrees.ToString() + " C";

	public object ToType(Type conversionType, IFormatProvider? provider)
	{
		if (conversionType == typeof(Kelvin)) return new Kelvin(_degrees + 273.15);
		throw new InvalidCastException("Celsius cannot become " + conversionType.Name);
	}
}

public sealed class Kelvin
{
	public readonly double Degrees;

	public Kelvin(double degrees)
	{
		Degrees = degrees;
	}

	public override string ToString() => Degrees.ToString() + " K";
}

public static class Program
{
	private static readonly Type[] s_types =
	{
		typeof(bool), typeof(char), typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong),
		typeof(float), typeof(double), typeof(decimal), typeof(DateTime), typeof(string), typeof(object)
	};

	private static string Show(object? value)
	{
		if (value == null) return "null";
		if (value is DateTime date) return "DateTime " + date.ToString("yyyy-MM-dd HH:mm:ss") + " " + date.Kind;
		return value.GetType().Name + " " + value;
	}

	private static string Change(object? value, Type type)
	{
		try
		{
			return Show(Convert.ChangeType(value, type));
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}

	private static void Try(string label, Func<object?> action)
	{
		try
		{
			Console.WriteLine(label + ": " + Show(action()));
		}
		catch (Exception e)
		{
			Console.WriteLine(label + ": " + e.GetType().Name + ": " + e.Message);
		}
	}

	private static T To<T>(object? value) => (T)Convert.ChangeType(value, typeof(T))!;

	private static void TypeCodes()
	{
		Console.WriteLine("-- type codes --");
		object[] values = { true, 'x', (sbyte)-1, (byte)2, (short)-3, (ushort)4, -5, 6u, -7L, 8ul, 1.5f, 2.5, 3.5m, new DateTime(2024, 5, 17), "text", Color.Green, Level.High, DBNull.Value, new object(), new Celsius(20) };
		foreach (object value in values)
		{
			Console.WriteLine(value.GetType().Name + ": " + Convert.GetTypeCode(value) + " " + Type.GetTypeCode(value.GetType()) + " " + (value is IConvertible) + " " + Convert.IsDBNull(value));
		}
		Console.WriteLine(Convert.GetTypeCode(null) + " " + Type.GetTypeCode(null) + " " + Type.GetTypeCode(typeof(int[])) + " " + Type.GetTypeCode(typeof(Program)) + " " + Type.GetTypeCode(typeof(Color)) + " " + Type.GetTypeCode(typeof(Level)));
		Console.WriteLine(5.GetTypeCode() + " " + "a".GetTypeCode() + " " + 1.5.GetTypeCode() + " " + true.GetTypeCode() + " " + Color.Red.GetTypeCode() + " " + DateTime.MinValue.GetTypeCode() + " " + 1m.GetTypeCode() + " " + DBNull.Value.GetTypeCode());
		Console.WriteLine((int)TypeCode.Empty + " " + (int)TypeCode.Object + " " + (int)TypeCode.DBNull + " " + (int)TypeCode.Boolean + " " + (int)TypeCode.Decimal + " " + (int)TypeCode.DateTime + " " + (int)TypeCode.String);
	}

	private static void Interface()
	{
		Console.WriteLine("-- interface --");
		IConvertible[] values = { true, 'A', (sbyte)-8, (byte)200, (short)-300, (ushort)60000, 123456, 4000000000u, -5000000000L, 18000000000000000000ul, 2.5f, -3.5, 79.99m, "42", Color.Blue, Level.Low };
		foreach (IConvertible value in values)
		{
			string line = value.GetType().Name + ":";
			line += " " + Get(() => value.ToBoolean(null));
			line += " " + Get(() => value.ToChar(null));
			line += " " + Get(() => value.ToSByte(null));
			line += " " + Get(() => value.ToByte(null));
			line += " " + Get(() => value.ToInt16(null));
			line += " " + Get(() => value.ToUInt16(null));
			line += " " + Get(() => value.ToInt32(null));
			line += " " + Get(() => value.ToUInt32(null));
			line += " " + Get(() => value.ToInt64(null));
			line += " " + Get(() => value.ToUInt64(null));
			line += " " + Get(() => value.ToSingle(null));
			line += " " + Get(() => value.ToDouble(null));
			line += " " + Get(() => value.ToDecimal(null));
			line += " " + Get(() => value.ToDateTime(null));
			line += " " + Get(() => value.ToString(CultureInfo.InvariantCulture));
			line += " " + Get(() => value.ToType(typeof(long), null));
			Console.WriteLine(line);
		}

		IConvertible date = new DateTime(2024, 5, 17, 8, 30, 0);
		Console.WriteLine(Get(() => date.ToInt32(null)) + " " + Get(() => date.ToBoolean(null)) + " " + Get(() => date.ToDouble(null)) + " " + Show(date.ToDateTime(null)) + " " + Show(date.ToType(typeof(DateTime), null)) + " " + Get(() => date.ToType(typeof(int), null)));

		IConvertible nothing = DBNull.Value;
		Console.WriteLine(Get(() => nothing.ToInt32(null)) + " " + Get(() => nothing.ToBoolean(null)) + " [" + nothing.ToString(null) + "] " + Get(() => nothing.ToType(typeof(string), null)) + " " + Show(nothing.ToType(typeof(DBNull), null)).Length);
	}

	private static string Get<T>(Func<T> action)
	{
		try
		{
			object? value = action();
			return value is DateTime date ? date.ToString("yyyy-MM-dd") : (value?.ToString() ?? "null");
		}
		catch (InvalidCastException)
		{
			return "cast";
		}
		catch (OverflowException)
		{
			return "overflow";
		}
		catch (FormatException)
		{
			return "format";
		}
	}

	private static void ChangeTypes()
	{
		Console.WriteLine("-- ChangeType --");
		object?[] values = { true, 'A', (byte)200, -300, 5000000000L, 2.5f, -3.5, 79.99m, "42", "-1.5", "true", "x", "2024-05-17T08:30:00", new DateTime(2024, 5, 17), Color.Blue, DBNull.Value, new Celsius(21.5), new Kelvin(1), null };
		foreach (object? value in values)
		{
			string line = (value == null ? "null" : value.GetType().Name + " " + (value is DateTime ? "date" : value.ToString())) + ":";
			foreach (Type type in s_types) line += " | " + Change(value, type);
			Console.WriteLine(line);
		}

		Console.WriteLine(To<int>("123") + " " + To<double>(7) + " " + To<string>(1.25) + " " + To<long>(Color.Green) + " " + To<bool>(1) + " " + To<decimal>("0.10") + " " + To<byte>(255.4) + " " + To<char>(65) + " " + To<float>("2.5"));
		Console.WriteLine(Show(Convert.ChangeType(42, TypeCode.Double)) + " " + Show(Convert.ChangeType("7", TypeCode.Int16)) + " " + Show(Convert.ChangeType(null, TypeCode.String)) + " " + Show(Convert.ChangeType(1.9, TypeCode.Int32, CultureInfo.InvariantCulture))
			+ " " + Show(Convert.ChangeType(5, TypeCode.Object)) + " " + Show(Convert.ChangeType('c', TypeCode.String)));

		Try("to a class of the program", () => Convert.ChangeType(new Celsius(0), typeof(Kelvin)));
		Try("to a class it does not know", () => Convert.ChangeType(new Celsius(0), typeof(Program)));
		Try("the same type", () => Convert.ChangeType(new Kelvin(3), typeof(Kelvin)));
		Try("not convertible", () => Convert.ChangeType(new Kelvin(3), typeof(int)));
		Try("null to a value type", () => Convert.ChangeType(null, typeof(int)));
		Try("null to a class", () => Convert.ChangeType(null, typeof(Kelvin)));
		Try("null type", () => Convert.ChangeType(1, (Type)null!));
		Try("int to an enum", () => Convert.ChangeType(1, typeof(Color)));
		Try("enum to its type", () => Convert.ChangeType(Color.Red, typeof(Color)));
		Try("int to int[]", () => Convert.ChangeType(1, typeof(int[])));
		Try("to DBNull", () => Convert.ChangeType(1, TypeCode.DBNull));
		Try("to Empty", () => Convert.ChangeType(1, TypeCode.Empty));
		Try("null by code", () => Convert.ChangeType(null, TypeCode.Int32));
		Try("overflow", () => Convert.ChangeType(300, typeof(byte)));
		Try("format", () => Convert.ChangeType("12x", typeof(int)));
	}

	private static void ObjectOverloads()
	{
		Console.WriteLine("-- Convert with objects --");
		object celsius = new Celsius(36.6);
		Console.WriteLine(Convert.ToInt32(celsius) + " " + Convert.ToDouble(celsius) + " " + Convert.ToBoolean(celsius) + " " + Convert.ToInt64(celsius) + " " + Convert.ToByte(celsius) + " " + Convert.ToSingle(celsius) + " " + Convert.ToDecimal(celsius)
			+ " " + Convert.ToUInt16(celsius) + " " + Convert.ToInt16(celsius) + " " + Convert.ToSByte(celsius) + " " + Convert.ToUInt32(celsius) + " " + Convert.ToUInt64(celsius));
		Console.WriteLine(Convert.ToInt32((object)Color.Blue) + " " + Convert.ToInt64((object)Level.High) + " " + Convert.ToDouble((object)Level.Low) + " " + Convert.ToBoolean((object)Color.Red) + " " + Convert.ToDecimal((object)Color.Green) + " " + Convert.ToByte((object)Color.Blue));
		Try("char of a class", () => Convert.ToChar(celsius));
		Console.WriteLine("int of an object: " + Get(() => Convert.ToInt32(new object())));
		Try("int of DBNull", () => Convert.ToInt32(DBNull.Value));
		Try("sbyte of an enum", () => Convert.ToSByte((object)Color.Blue));

		Console.WriteLine(Show(Convert.ToDateTime("2024-05-17T08:30:15")) + " | " + Show(Convert.ToDateTime((object)"2024-05-17")) + " | " + Show(Convert.ToDateTime(new DateTime(2000, 1, 2))) + " | " + Show(Convert.ToDateTime((object)new DateTime(2000, 1, 2, 3, 4, 5, DateTimeKind.Utc)))
			+ " | " + Show(Convert.ToDateTime((string?)null)) + " | " + Show(Convert.ToDateTime((object?)null)) + " | " + Show(Convert.ToDateTime("2024-05-17T08:30:15Z").ToUniversalTime()) + " | " + Show(Convert.ToDateTime("2024-05-17T08:30:15+02:00", CultureInfo.InvariantCulture).ToUniversalTime()));
		Console.WriteLine(Show(DateTime.Parse(" 2024-12-31T23:59:59.5 ")) + " | " + DateTime.TryParse("2024-02-30", out DateTime bad) + " " + bad.Ticks + " | " + DateTime.TryParse((string?)null, out bad) + " | " + DateTime.TryParse("1999-01-01T00:00:00Z", out DateTime utc) + " " + Show(utc.ToUniversalTime())
			+ " " + utc.Kind);
		Try("date of a number", () => Convert.ToDateTime((object)5));
		Console.WriteLine("date of an object: " + Get(() => Convert.ToDateTime(new object())));
		Console.WriteLine("date of text: " + Get(() => Convert.ToDateTime("yesterday")));
		Try("parse null", () => DateTime.Parse(null!));
	}

	public static void Main()
	{
		TypeCodes();
		Interface();
		ChangeTypes();
		ObjectOverloads();
	}
}
