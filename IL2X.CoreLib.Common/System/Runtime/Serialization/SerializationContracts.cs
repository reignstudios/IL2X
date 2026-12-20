using System.Collections;
using System.Collections.Generic;

namespace System
{
	/// <summary>
	/// Marks a type as one the serialization of .NET may write. Deviation from .NET: nothing serializes
	/// objects that way here, and reflection does not report the attribute.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Delegate, Inherited = false)]
	public sealed class SerializableAttribute : Attribute
	{
	}

	/// <summary>Marks a field the serialization of .NET leaves out; see <see cref="SerializableAttribute"/>.</summary>
	[AttributeUsage(AttributeTargets.Field, Inherited = false)]
	public sealed class NonSerializedAttribute : Attribute
	{
	}
}

namespace System.Runtime.Serialization
{
	/// <summary>Decides which type a serialized object is read as, and under which names a type is written.</summary>
	public abstract class SerializationBinder
	{
		protected SerializationBinder()
		{
		}

		public abstract Type? BindToType(string assemblyName, string typeName);

		public virtual void BindToName(Type serializedType, out string? assemblyName, out string? typeName)
		{
			assemblyName = null;
			typeName = null;
		}
	}

	/// <summary>A value of a <see cref="SerializationInfo"/> with its name and the type it was added as.</summary>
	public readonly struct SerializationEntry
	{
		private readonly string _name;
		private readonly object? _value;
		private readonly Type? _type;

		internal SerializationEntry(string name, object? value, Type? type)
		{
			_name = name;
			_value = value;
			_type = type;
		}

		public string Name => _name;
		public object? Value => _value;
		public Type ObjectType => _type ?? (_value != null ? _value.GetType() : typeof(object));
	}

	/// <summary>Goes through the values of a <see cref="SerializationInfo"/> in the order they were added.</summary>
	public sealed class SerializationInfoEnumerator : IEnumerator
	{
		private readonly List<SerializationEntry> _entries;
		private int _index = -1;

		internal SerializationInfoEnumerator(List<SerializationEntry> entries)
		{
			_entries = entries;
		}

		public bool MoveNext()
		{
			if (_index + 1 >= _entries.Count)
			{
				_index = _entries.Count;
				return false;
			}
			++_index;
			return true;
		}

		public void Reset() => _index = -1;

		public SerializationEntry Current
		{
			get
			{
				if (_index < 0 || _index >= _entries.Count) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
				return _entries[_index];
			}
		}

		object IEnumerator.Current => Current;

		public string Name => Current.Name;
		public object? Value => Current.Value;
		public Type ObjectType => Current.ObjectType;
	}

	/// <summary>An object that stands for another one, which takes its place when the data is read.</summary>
	public interface IObjectReference
	{
		object GetRealObject(StreamingContext context);
	}

	/// <summary>Told when a whole graph of objects was read.</summary>
	public interface IDeserializationCallback
	{
		void OnDeserialization(object? sender);
	}

	/// <summary>A type whose members are written when they are marked with <see cref="DataMemberAttribute"/>.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum, Inherited = false, AllowMultiple = false)]
	public sealed class DataContractAttribute : Attribute
	{
		private bool _isReference;

		public bool IsReference
		{
			get => _isReference;
			set
			{
				_isReference = value;
				IsReferenceSetExplicitly = true;
			}
		}

		public bool IsReferenceSetExplicitly { get; private set; }
		public string? Namespace { get; set; }
		public string? Name { get; set; }
		public bool IsNamespaceSetExplicitly => Namespace != null;
		public bool IsNameSetExplicitly => Name != null;
	}

	/// <summary>A member of a data contract, with the name and order it is written with.</summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
	public sealed class DataMemberAttribute : Attribute
	{
		private int _order = -1;
		private bool _emitDefaultValue = true;

		public string? Name { get; set; }
		public bool IsNameSetExplicitly => Name != null;

		public int Order
		{
			get => _order;
			set
			{
				if (value < 0) throw new InvalidDataContractException("Property 'Order' in DataMemberAttribute attribute cannot be a negative number.");
				_order = value;
			}
		}

		public bool IsRequired { get; set; }

		public bool EmitDefaultValue
		{
			get => _emitDefaultValue;
			set => _emitDefaultValue = value;
		}
	}

	/// <summary>A member of an enum with the text it is written as.</summary>
	[AttributeUsage(AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
	public sealed class EnumMemberAttribute : Attribute
	{
		public string? Value { get; set; }
		public bool IsValueSetExplicitly => Value != null;
	}

	/// <summary>A member that is not written.</summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
	public sealed class IgnoreDataMemberAttribute : Attribute
	{
	}

	/// <summary>A collection type with the names its items are written with.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false, AllowMultiple = false)]
	public sealed class CollectionDataContractAttribute : Attribute
	{
		private bool _isReference;

		public bool IsReference
		{
			get => _isReference;
			set
			{
				_isReference = value;
				IsReferenceSetExplicitly = true;
			}
		}

		public bool IsReferenceSetExplicitly { get; private set; }
		public string? Namespace { get; set; }
		public string? Name { get; set; }
		public string? ItemName { get; set; }
		public string? KeyName { get; set; }
		public string? ValueName { get; set; }
		public bool IsNamespaceSetExplicitly => Namespace != null;
		public bool IsNameSetExplicitly => Name != null;
		public bool IsItemNameSetExplicitly => ItemName != null;
		public bool IsKeyNameSetExplicitly => KeyName != null;
		public bool IsValueNameSetExplicitly => ValueName != null;
	}

	/// <summary>A method that is called before an object is written.</summary>
	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class OnSerializingAttribute : Attribute
	{
	}

	/// <summary>A method that is called after an object was written.</summary>
	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class OnSerializedAttribute : Attribute
	{
	}

	/// <summary>A method that is called before an object is read.</summary>
	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class OnDeserializingAttribute : Attribute
	{
	}

	/// <summary>A method that is called after an object was read.</summary>
	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class OnDeserializedAttribute : Attribute
	{
	}

	/// <summary>A field that may be missing in data written by an earlier version of the type.</summary>
	[AttributeUsage(AttributeTargets.Field, Inherited = false)]
	public sealed class OptionalFieldAttribute : Attribute
	{
		public int VersionAdded { get; set; } = 1;
	}

	/// <summary>A data contract that is not valid.</summary>
	public class InvalidDataContractException : Exception
	{
		public InvalidDataContractException() { }
		public InvalidDataContractException(string? message) : base(message) { }
		public InvalidDataContractException(string? message, Exception? innerException) : base(message, innerException) { }
	}
}

namespace System.Runtime.Serialization.Formatters
{
	/// <summary>How much of the name of an assembly is written with a type.</summary>
	public enum FormatterAssemblyStyle
	{
		Simple = 0,
		Full = 1
	}

	/// <summary>How much a formatter may read.</summary>
	public enum TypeFilterLevel
	{
		Low = 2,
		Full = 3
	}
}