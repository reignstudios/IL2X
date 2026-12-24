using System.Collections.Generic;

namespace System.Runtime.Serialization
{
	/// <summary>
	/// The named values of an object that is serialized.
	///
	/// Deviation from .NET: nothing serializes objects here (there are no formatters, and .NET itself has
	/// retired this way of serializing). The types exist for classes with the serialization constructor and
	/// GetObjectData, and for libraries that go through the values themselves.
	/// </summary>
	public sealed class SerializationInfo
	{
		private readonly Dictionary<string, object?> _values = new Dictionary<string, object?>();
		private readonly List<SerializationEntry> _entries = new List<SerializationEntry>();
		private readonly IFormatterConverter _converter;
		private Type _objectType;

		public SerializationInfo(Type type, IFormatterConverter converter)
		{
			if (type == null) throw new ArgumentNullException("type");
			if (converter == null) throw new ArgumentNullException("converter");
			_objectType = type;
			_converter = converter;
		}

		public Type ObjectType => _objectType;
		public int MemberCount => _values.Count;

		public string FullTypeName => _objectType.FullName;
		public string AssemblyName => throw new PlatformNotSupportedException("A program for the JVM does not know the assemblies of its types yet.");

		public void SetType(Type type)
		{
			if (type == null) throw new ArgumentNullException("type");
			_objectType = type;
		}

		/// <summary>The values in the order they were added.</summary>
		public SerializationInfoEnumerator GetEnumerator() => new SerializationInfoEnumerator(_entries);

		public void AddValue(string name, object? value) => Add(name, value, null);

		public void AddValue(string name, object? value, Type type)
		{
			if (type == null) throw new ArgumentNullException("type");
			Add(name, value, type);
		}

		private void Add(string name, object? value, Type? type)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (_values.ContainsKey(name)) throw new SerializationException("Cannot add the same member twice to a SerializationInfo object.");
			_values.Add(name, value);
			_entries.Add(new SerializationEntry(name, value, type));
		}

		public void AddValue(string name, bool value) => AddValue(name, (object)value);
		public void AddValue(string name, char value) => AddValue(name, (object)value);
		public void AddValue(string name, sbyte value) => AddValue(name, (object)value);
		public void AddValue(string name, byte value) => AddValue(name, (object)value);
		public void AddValue(string name, short value) => AddValue(name, (object)value);
		public void AddValue(string name, ushort value) => AddValue(name, (object)value);
		public void AddValue(string name, int value) => AddValue(name, (object)value);
		public void AddValue(string name, uint value) => AddValue(name, (object)value);
		public void AddValue(string name, long value) => AddValue(name, (object)value);
		public void AddValue(string name, ulong value) => AddValue(name, (object)value);
		public void AddValue(string name, float value) => AddValue(name, (object)value);
		public void AddValue(string name, double value) => AddValue(name, (object)value);
		public void AddValue(string name, decimal value) => AddValue(name, (object)value);
		public void AddValue(string name, DateTime value) => AddValue(name, (object)value);

		private object? Find(string name)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (!_values.TryGetValue(name, out object? value)) throw new SerializationException("Member '" + name + "' was not found.");
			return value;
		}

		/// <summary>A value as the given type: itself when it is of that type, converted by the converter otherwise.</summary>
		public object? GetValue(string name, Type type)
		{
			if (type == null) throw new ArgumentNullException("type");
			object? value = Find(name);
			if (value == null || type.IsInstanceOfType(value)) return value;
			return _converter.Convert(value, type);
		}

		public string? GetString(string name)
		{
			object? value = Find(name);
			return value == null || value is string ? (string?)value : _converter.ToString(value);
		}

		public bool GetBoolean(string name)
		{
			object? value = Find(name);
			return value is bool ? (bool)value : _converter.ToBoolean(value!);
		}

		public char GetChar(string name)
		{
			object? value = Find(name);
			return value is char ? (char)value : _converter.ToChar(value!);
		}

		public sbyte GetSByte(string name)
		{
			object? value = Find(name);
			return value is sbyte ? (sbyte)value : _converter.ToSByte(value!);
		}

		public byte GetByte(string name)
		{
			object? value = Find(name);
			return value is byte ? (byte)value : _converter.ToByte(value!);
		}

		public short GetInt16(string name)
		{
			object? value = Find(name);
			return value is short ? (short)value : _converter.ToInt16(value!);
		}

		public ushort GetUInt16(string name)
		{
			object? value = Find(name);
			return value is ushort ? (ushort)value : _converter.ToUInt16(value!);
		}

		public int GetInt32(string name)
		{
			object? value = Find(name);
			return value is int ? (int)value : _converter.ToInt32(value!);
		}

		public uint GetUInt32(string name)
		{
			object? value = Find(name);
			return value is uint ? (uint)value : _converter.ToUInt32(value!);
		}

		public long GetInt64(string name)
		{
			object? value = Find(name);
			return value is long ? (long)value : _converter.ToInt64(value!);
		}

		public ulong GetUInt64(string name)
		{
			object? value = Find(name);
			return value is ulong ? (ulong)value : _converter.ToUInt64(value!);
		}

		public float GetSingle(string name)
		{
			object? value = Find(name);
			return value is float ? (float)value : _converter.ToSingle(value!);
		}

		public double GetDouble(string name)
		{
			object? value = Find(name);
			return value is double ? (double)value : _converter.ToDouble(value!);
		}

		public decimal GetDecimal(string name)
		{
			object? value = Find(name);
			return value is decimal ? (decimal)value : _converter.ToDecimal(value!);
		}

		public DateTime GetDateTime(string name)
		{
			object? value = Find(name);
			return value is DateTime ? (DateTime)value : _converter.ToDateTime(value!);
		}
	}

	/// <summary>Converts the values of a <see cref="SerializationInfo"/> to the types they are read as.</summary>
	public interface IFormatterConverter
	{
		object Convert(object value, Type type);
		object Convert(object value, TypeCode typeCode);
		bool ToBoolean(object value);
		char ToChar(object value);
		sbyte ToSByte(object value);
		byte ToByte(object value);
		short ToInt16(object value);
		ushort ToUInt16(object value);
		int ToInt32(object value);
		uint ToUInt32(object value);
		long ToInt64(object value);
		ulong ToUInt64(object value);
		float ToSingle(object value);
		double ToDouble(object value);
		decimal ToDecimal(object value);
		DateTime ToDateTime(object value);
		string? ToString(object value);
	}

	/// <summary>Converts with <see cref="System.Convert"/>.</summary>
	public class FormatterConverter : IFormatterConverter
	{
		public object Convert(object value, Type type)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ChangeType(value, type)!;
		}

		public object Convert(object value, TypeCode typeCode)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ChangeType(value, typeCode)!;
		}

		public bool ToBoolean(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToBoolean(value);
		}

		public char ToChar(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToChar(value);
		}

		public sbyte ToSByte(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToSByte(value);
		}

		public byte ToByte(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToByte(value);
		}

		public short ToInt16(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToInt16(value);
		}

		public ushort ToUInt16(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToUInt16(value);
		}

		public int ToInt32(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToInt32(value);
		}

		public uint ToUInt32(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToUInt32(value);
		}

		public long ToInt64(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToInt64(value);
		}

		public ulong ToUInt64(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToUInt64(value);
		}

		public float ToSingle(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToSingle(value);
		}

		public double ToDouble(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToDouble(value);
		}

		public decimal ToDecimal(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToDecimal(value);
		}

		public DateTime ToDateTime(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToDateTime(value);
		}

		public string? ToString(object value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return System.Convert.ToString(value);
		}
	}

	/// <summary>Where serialized data comes from or goes to.</summary>
	public readonly struct StreamingContext
	{
		private readonly object? _additionalContext;
		private readonly StreamingContextStates _state;

		public StreamingContext(StreamingContextStates state)
		{
			_state = state;
			_additionalContext = null;
		}

		public StreamingContext(StreamingContextStates state, object? additional)
		{
			_state = state;
			_additionalContext = additional;
		}

		public object? Context => _additionalContext;
		public StreamingContextStates State => _state;
	}

	[Flags]
	public enum StreamingContextStates
	{
		CrossProcess = 0x01,
		CrossMachine = 0x02,
		File = 0x04,
		Persistence = 0x08,
		Remoting = 0x10,
		Other = 0x20,
		Clone = 0x40,
		CrossAppDomain = 0x80,
		All = 0xFF
	}

	public interface ISerializable
	{
		void GetObjectData(SerializationInfo info, StreamingContext context);
	}

	public class SerializationException : SystemException
	{
		public SerializationException() : base("Serialization error.") { }
		public SerializationException(string? message) : base(message) { }
		public SerializationException(string? message, Exception? innerException) : base(message, innerException) { }
	}
}
