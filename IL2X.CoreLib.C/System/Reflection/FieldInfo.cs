using IL2X.Runtime;

namespace System.Reflection
{
	/// <summary>Which members a search like <see cref="Type.GetFields(BindingFlags)"/> looks at.</summary>
	[Flags]
	public enum BindingFlags
	{
		Default = 0,
		IgnoreCase = 0x1,
		DeclaredOnly = 0x2,
		Instance = 0x4,
		Static = 0x8,
		Public = 0x10,
		NonPublic = 0x20,
		FlattenHierarchy = 0x40,
		InvokeMethod = 0x100,
		CreateInstance = 0x200,
		GetField = 0x400,
		SetField = 0x800,
		GetProperty = 0x1000,
		SetProperty = 0x2000,
		PutDispProperty = 0x4000,
		PutRefDispProperty = 0x8000,
		ExactBinding = 0x10000,
		SuppressChangeType = 0x20000,
		OptionalParamBinding = 0x40000,
		IgnoreReturn = 0x1000000,
		DoNotWrapExceptions = 0x2000000
	}

	/// <summary>
	/// A field of a type.
	/// Deviation from .NET: a field is described (name, type, visibility), but its value cannot be read or
	/// written through this class, and it has no attributes. The descriptions are only part of a program
	/// that lists fields (<see cref="Type.GetFields(BindingFlags)"/>), and the names are missing when type
	/// names are stripped from the build. The types of the base class library have the fields of
	/// IL2X.CoreLib.C, which are not those of .NET where they are private; primitive types have none.
	/// </summary>
	public abstract class FieldInfo : MemberInfo
	{
		protected FieldInfo() { }

		public override MemberTypes MemberType => MemberTypes.Field;

		/// <summary>
		/// The type of the field. Deviation from .NET: pointer types have no Type object; asking for the type
		/// of a field that is a pointer throws NotSupportedException.
		/// </summary>
		public abstract Type FieldType { get; }

		public abstract bool IsPublic { get; }
		public abstract bool IsPrivate { get; }
		public abstract bool IsStatic { get; }

		/// <summary>The field is readonly.</summary>
		public abstract bool IsInitOnly { get; }

		/// <summary>The field is a constant.</summary>
		public abstract bool IsLiteral { get; }

		public override Module Module => DeclaringType!.Module;

		public static bool operator ==(FieldInfo? left, FieldInfo? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(FieldInfo? left, FieldInfo? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();
	}

	/// <summary>The one implementation of <see cref="FieldInfo"/>: an entry of the field table of a type.</summary>
	internal sealed unsafe class RuntimeFieldInfo : FieldInfo
	{
		private readonly Type _declaringType;
		private readonly int _index;

		internal RuntimeFieldInfo(Type declaringType, int index)
		{
			_declaringType = declaringType;
			_index = index;
		}

		private uint Flags => ReflectionNative.FieldFlags(_declaringType._handle, _index);

		public override string Name => String.CreateFromUtf8(ReflectionNative.FieldName(_declaringType._handle, _index));
		public override Type DeclaringType => _declaringType;

		public override Type FieldType
		{
			get
			{
				void* type = ReflectionNative.FieldType(_declaringType._handle, _index);
				if (type == null) throw new NotSupportedException("The type of field '" + Name + "' of '" + _declaringType.FullName + "' has no Type object (pointer types have none).");
				return RuntimeType.FromHandle(type);
			}
		}

		public override bool IsPublic => (Flags & ReflectionNative.FieldPublic) != 0;
		public override bool IsPrivate => (Flags & ReflectionNative.FieldPrivate) != 0;
		public override bool IsStatic => (Flags & ReflectionNative.FieldStatic) != 0;
		public override bool IsInitOnly => (Flags & ReflectionNative.FieldInitOnly) != 0;
		public override bool IsLiteral => (Flags & ReflectionNative.FieldLiteral) != 0;

		public override bool Equals(object? obj) => obj is RuntimeFieldInfo other && ReferenceEquals(other._declaringType, _declaringType) && other._index == _index;
		public override int GetHashCode() => _declaringType.GetHashCode() * 31 + _index;

		/// <summary>Like .NET: "Int32 Count", "System.String Name".</summary>
		public override string ToString()
		{
			void* type = ReflectionNative.FieldType(_declaringType._handle, _index);
			if (type == null) return Name;

			Type fieldType = RuntimeType.FromHandle(type);
			return (fieldType.IsPrimitive ? fieldType.Name : fieldType.ToString()) + " " + Name;
		}
	}

	/// <summary>Reflection methods that are extension methods in the first versions of .NET Standard.</summary>
	public static class TypeExtensions
	{
		public static FieldInfo[] GetFields(this Type type)
		{
			if (type == null) throw new ArgumentNullException("type");
			return type.GetFields();
		}

		public static FieldInfo[] GetFields(this Type type, BindingFlags bindingAttr)
		{
			if (type == null) throw new ArgumentNullException("type");
			return type.GetFields(bindingAttr);
		}

		public static FieldInfo? GetField(this Type type, string name)
		{
			if (type == null) throw new ArgumentNullException("type");
			return type.GetField(name);
		}

		public static FieldInfo? GetField(this Type type, string name, BindingFlags bindingAttr)
		{
			if (type == null) throw new ArgumentNullException("type");
			return type.GetField(name, bindingAttr);
		}
	}
}
