using System.Collections.Generic;

namespace System.Runtime.Serialization
{
	/// <summary>
	/// The named values of an object that is serialized.
	///
	/// Deviation from .NET: nothing serializes objects here (there are no formatters, and .NET itself has
	/// retired this way of serializing). The types exist so that classes with the serialization constructor
	/// and GetObjectData compile; the values are kept as they are added and are not converted when read.
	/// </summary>
	public sealed class SerializationInfo
	{
		private readonly Dictionary<string, object?> _values = new Dictionary<string, object?>();
		private readonly Type _objectType;

		public SerializationInfo(Type type, IFormatterConverter converter)
		{
			if (type == null) throw new ArgumentNullException("type");
			_objectType = type;
		}

		public Type ObjectType => _objectType;
		public int MemberCount => _values.Count;

		public void AddValue(string name, object? value)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (_values.ContainsKey(name)) throw new SerializationException("Cannot add the same member twice to a SerializationInfo object.");
			_values.Add(name, value);
		}

		public void AddValue(string name, object? value, Type type) => AddValue(name, value);
		public void AddValue(string name, bool value) => AddValue(name, (object)value);
		public void AddValue(string name, int value) => AddValue(name, (object)value);
		public void AddValue(string name, long value) => AddValue(name, (object)value);
		public void AddValue(string name, double value) => AddValue(name, (object)value);

		public object? GetValue(string name, Type type)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (!_values.TryGetValue(name, out object? value)) throw new SerializationException("Member '" + name + "' was not found.");
			return value;
		}

		public string? GetString(string name) => (string?)GetValue(name, typeof(string));
		public bool GetBoolean(string name) => (bool)GetValue(name, typeof(bool))!;
		public int GetInt32(string name) => (int)GetValue(name, typeof(int))!;
		public long GetInt64(string name) => (long)GetValue(name, typeof(long))!;
		public double GetDouble(string name) => (double)GetValue(name, typeof(double))!;
	}

	/// <summary>Converts values of a <see cref="SerializationInfo"/>; nothing implements it here.</summary>
	public interface IFormatterConverter
	{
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
