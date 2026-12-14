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
	/// Deviation from .NET: every field is described (name, type, visibility), but its value can only be read
	/// and written for the types the program was published with as reflectable (--reflect) and for the
	/// members of enums, and it has no attributes. The descriptions are only part of a program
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

		/// <summary>
		/// The value of the field in an object; a static field is read with null. A value of a value type comes in a box.
		/// Deviation from .NET: only the fields of the types the program was published with as reflectable
		/// (--reflect) and the members of enums can be read; for every other type this throws NotSupportedException.
		/// </summary>
		public abstract object? GetValue(object? obj);

		/// <summary>
		/// Stores a value in the field of an object; a static field is written with null as the object. Like
		/// .NET: null stands for the default value of a value type, a number is widened to the type of the
		/// field, a value of any other type than the field is refused with ArgumentException, and constants
		/// and static readonly fields cannot be written. A field of a struct is written in the box that is passed.
		/// Deviation from .NET: only for the types the program was published with as reflectable, see <see cref="GetValue"/>.
		/// </summary>
		public abstract void SetValue(object? obj, object? value);

		/// <summary>The value of a constant; for a constant of an enum type the number, not the enum value.</summary>
		public virtual object? GetRawConstantValue() => throw new InvalidOperationException("Operation is not valid due to the current state of the object.");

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

		public override object? GetValue(object? obj)
		{
			uint flags = Flags;
			bool isStatic = (flags & ReflectionNative.FieldStatic) != 0;
			if (_declaringType.IsEnum)
			{
				// the members of an enum are in its tables; its one instance field is the number
				if (isStatic) return Enum.Parse(_declaringType, Name);
				CheckTarget(obj);
				return Convert.ChangeType(obj, Enum.GetUnderlyingType(_declaringType));
			}

			if (!isStatic) CheckTarget(obj);
			if (!MemberNative.AnyReflectable()) throw NotReflectable();
			int row = _declaringType.MemberRow;
			delegate*<object?, int, object?> getter = row >= 0 ? MemberNative.FieldGetter(row) : null;
			if (getter == null) throw NotReflectable();
			return getter(obj, _index);
		}

		public override void SetValue(object? obj, object? value)
		{
			uint flags = Flags;
			bool isStatic = (flags & ReflectionNative.FieldStatic) != 0;
			if ((flags & ReflectionNative.FieldLiteral) != 0) throw new FieldAccessException("Cannot set a constant field.");
			if (!isStatic) CheckTarget(obj);
			else if ((flags & ReflectionNative.FieldInitOnly) != 0)
			{
				throw new FieldAccessException("Cannot set initonly static field '" + Name + "' after type '" + _declaringType.FullName + "' is initialized.");
			}

			if (!MemberNative.AnyReflectable()) throw NotReflectable();
			int row = _declaringType.MemberRow;
			delegate*<object?, int, object?, void> setter = row >= 0 && !_declaringType.IsEnum ? MemberNative.FieldSetter(row) : null;
			if (setter == null) throw NotReflectable();
			setter(obj, _index, RuntimeMethodInfo.ConvertArgument(value, FieldType));
		}

		public override object? GetRawConstantValue()
		{
			if (!IsLiteral) throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
			object? value = GetValue(null);
			return value is Enum ? Convert.ChangeType(value, Enum.GetUnderlyingType(value.GetType())) : value;
		}

		public override object[] GetCustomAttributes(bool inherit)
		{
			if (!MemberNative.AnyReflectable()) return base.GetCustomAttributes(inherit);
			return RuntimeAttributes.Of(_declaringType, MemberNative.AttributesOfField, _index);
		}

		private void CheckTarget(object? obj)
		{
			if (obj == null) throw new TargetException("Non-static field requires a target.");
			if (!_declaringType.IsInstanceOfType(obj))
			{
				throw new ArgumentException("Field '" + Name + "' defined on type '" + _declaringType.FullName + "' is not a field on the target object which is of type '" + obj.GetType().FullName + "'.");
			}
		}

		private NotSupportedException NotReflectable()
		{
			return new NotSupportedException("The value of field '" + Name + "' of '" + _declaringType.FullName
				+ "' cannot be accessed: the program was not published with the type as reflectable (--reflect).");
		}

		/// <summary>Called by the code the compiler generates for a field whose value cannot be an object (a pointer or a ref struct) or cannot be written.</summary>
		internal static void ThrowNoAccess()
		{
			throw new NotSupportedException("The value of this field cannot be accessed by reflection: it is a pointer, a ref struct or a field that cannot be written.");
		}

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
