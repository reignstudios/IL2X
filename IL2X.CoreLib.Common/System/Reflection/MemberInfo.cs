using IL2X;

namespace System.Reflection
{
	/// <summary>
	/// Base class of what describes a part of a program.
	/// Deviation from .NET: only types (<see cref="Type"/>), fields (<see cref="FieldInfo"/>), the methods
	/// delegates are made of and the methods and constructors of the types a program was published with as
	/// reflectable (<see cref="MethodBase"/>, <see cref="PropertyInfo"/>, <see cref="EventInfo"/>) are
	/// described. IL2X keeps no metadata about the methods, properties and events of other types: looking
	/// one up finds nothing.
	///
	/// Custom attributes are not part of a compiled program either, with these exceptions: the attributes of a
	/// described method and of its parameters (<see cref="GetCustomAttributes(bool)"/> of the method,
	/// <see cref="ParameterInfo.GetCustomAttributes(bool)"/>), the attributes of an assembly the program
	/// was published with as reflectable (<see cref="Assembly.GetCustomAttributes(bool)"/>), and the
	/// attributes of the types it was published with as reflectable and of their fields, properties and events. In a
	/// program that was published with anything as reflectable, a type that is not reflectable and its
	/// members answer that they have no attributes, whatever they have in .NET. Attributes of the namespaces
	/// compilers use for themselves (System.Runtime.CompilerServices, System.Diagnostics) are never there, and
	/// with inherit a type has the attributes of its base classes, but an overriding method or property does
	/// not have those of what it overrides. Every other question about attributes compiles in
	/// one case: the attribute type is known where the question is asked (typeof(A) or a type argument), and
	/// no attribute of that type or of a type derived from it is applied to anything in any assembly of the
	/// program. The answer is empty then, like it is in .NET. Everything else is reported when the program is
	/// compiled, and throws NotSupportedException when it is reached. (The types of the base class library
	/// are those of IL2X.CoreLib.C here, which do not carry every attribute their .NET counterparts have.)
	/// </summary>
	public abstract class MemberInfo : ICustomAttributeProvider
	{
		protected MemberInfo() { }

		// Asked through the interface the attribute type is not known where the question is asked, which is
		// what the compiler needs to answer it (see the class): only the attributes of a described method are there.
		object[] ICustomAttributeProvider.GetCustomAttributes(bool inherit) => GetCustomAttributes(inherit);

		object[] ICustomAttributeProvider.GetCustomAttributes(Type attributeType, bool inherit)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");

			object[] all = GetCustomAttributes(inherit);
			int count = 0;
			foreach (object attribute in all)
			{
				if (attributeType.IsInstanceOfType(attribute)) ++count;
			}

			var matching = new object[count];
			count = 0;
			foreach (object attribute in all)
			{
				if (attributeType.IsInstanceOfType(attribute)) matching[count++] = attribute;
			}
			return matching;
		}

		bool ICustomAttributeProvider.IsDefined(Type attributeType, bool inherit)
		{
			return ((ICustomAttributeProvider)this).GetCustomAttributes(attributeType, inherit).Length != 0;
		}

		public abstract string Name { get; }

		/// <summary>The module that defines the member.</summary>
		public abstract Module Module { get; }

		/// <summary>The type that declares the member.</summary>
		public abstract Type? DeclaringType { get; }

		/// <summary>The type the member was asked of. Deviation from .NET: always the type that declares it.</summary>
		public virtual Type? ReflectedType => DeclaringType;

		/// <summary>What kind of member this is.</summary>
		public abstract MemberTypes MemberType { get; }

		// Like in .NET, members are compared with Equals: two objects can describe the same member.
		public static bool operator ==(MemberInfo? left, MemberInfo? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(MemberInfo? left, MemberInfo? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();

		/// <summary>
		/// All attributes of the member; see the class for which members have them. In a program that was not
		/// published with anything as reflectable, only a described method (<see cref="MethodBase"/>) answers;
		/// for every other member this throws NotSupportedException.
		/// </summary>
		public virtual object[] GetCustomAttributes(bool inherit)
		{
			throw new NotSupportedException("Custom attributes are not part of a compiled program; only the methods of delegates have theirs.");
		}

		/// <summary>
		/// The attributes of the given type; see the class for what is supported. Deviation from .NET: where the
		/// question is answered at run time the array is an Attribute[] for every attribute type.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public object[] GetCustomAttributes(Type attributeType, bool inherit)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");
			return Attribute.Matching(GetCustomAttributes(inherit), attributeType);
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public bool IsDefined(Type attributeType, bool inherit)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");
			return Attribute.Matching(GetCustomAttributes(inherit), attributeType).Length != 0;
		}
	}

	/// <summary>
	/// The custom attributes of the types a program was published with as reflectable, and of their fields,
	/// properties and events: created by code the compiler generates for each of those types.
	/// </summary>
	internal static unsafe class RuntimeAttributes
	{
		/// <summary>The attributes of a type (kind 0), of a field, of a property or of an event of it (see IL2X.Runtime.MemberNative.Attributes); none for a type that is not reflectable.</summary>
		internal static object[] Of(Type type, int kind, int index)
		{
			int row = type.MemberRow;
			if (row >= 0)
			{
				delegate*<int, int, object?[]?> create = IL2X.Runtime.MemberNative.Attributes(row);
				if (create != null)
				{
					object?[]? attributes = create(kind, index);
					if (attributes != null) return (object[])attributes;
				}
			}
			return new object[0];
		}

		/// <summary>The attributes of a type, with those its base classes pass on when asked for.</summary>
		internal static object[] OfType(Type type, bool inherit)
		{
			object[] own = Of(type, IL2X.Runtime.MemberNative.AttributesOfType, 0);
			if (!inherit) return own;

			System.Collections.Generic.List<object>? all = null;
			for (Type? ancestor = type.BaseType; ancestor is not null; ancestor = ancestor.BaseType)
			{
				object[] inherited = Of(ancestor, IL2X.Runtime.MemberNative.AttributesInherited, 0);
				for (int i = 0; i != inherited.Length; ++i)
				{
					// an attribute of a type a more derived class has itself is not inherited again
					Type kind = inherited[i].GetType();
					bool present = false;
					if (all != null)
					{
						for (int k = 0; k != all.Count && !present; ++k) present = ReferenceEquals(all[k].GetType(), kind);
					}
					else
					{
						for (int k = 0; k != own.Length && !present; ++k) present = ReferenceEquals(own[k].GetType(), kind);
					}
					if (present) continue;

					all ??= new System.Collections.Generic.List<object>(own);
					all.Add(inherited[i]);
				}
			}
			return all != null ? all.ToArray() : own;
		}
	}

	/// <summary>
	/// A property of a type.
	/// Deviation from .NET: only the types a program was published with as reflectable (--reflect) have their
	/// properties, in a program that asks a type for them (<see cref="Type.GetProperties(BindingFlags)"/> and
	/// the searches by name); such a program keeps the methods of those types as well, which the accessors
	/// are (see <see cref="MethodBase"/>). A type that is not reflectable has no properties to find, and a
	/// property whose accessors are not described (a ref return, a pointer) is not listed.
	/// </summary>
	public abstract class PropertyInfo : MemberInfo
	{
		protected PropertyInfo() { }

		public override MemberTypes MemberType => MemberTypes.Property;

		public abstract Type PropertyType { get; }
		public abstract bool CanRead { get; }
		public abstract bool CanWrite { get; }

		/// <summary>Always None: IL2X keeps no attributes of the metadata of properties.</summary>
		public virtual PropertyAttributes Attributes => PropertyAttributes.None;

		/// <summary>The method that reads the property, or null; one that is not public only when asked for.</summary>
		public abstract MethodInfo? GetGetMethod(bool nonPublic);

		/// <summary>The method that writes the property, or null; one that is not public only when asked for.</summary>
		public abstract MethodInfo? GetSetMethod(bool nonPublic);

		public MethodInfo? GetGetMethod() => GetGetMethod(false);
		public MethodInfo? GetSetMethod() => GetSetMethod(false);
		public virtual MethodInfo? GetMethod => GetGetMethod(true);
		public virtual MethodInfo? SetMethod => GetSetMethod(true);

		public MethodInfo[] GetAccessors() => GetAccessors(false);

		public virtual MethodInfo[] GetAccessors(bool nonPublic)
		{
			MethodInfo? getter = GetGetMethod(nonPublic);
			MethodInfo? setter = GetSetMethod(nonPublic);
			if (getter is null) return setter is null ? new MethodInfo[0] : new MethodInfo[] { setter };
			return setter is null ? new MethodInfo[] { getter } : new MethodInfo[] { getter, setter };
		}

		/// <summary>The parameters of an indexer; none for every other property.</summary>
		public abstract ParameterInfo[] GetIndexParameters();

		/// <summary>The value of the property of an object; a static property is read with null.</summary>
		public object? GetValue(object? obj) => GetValue(obj, null);

		/// <summary>The value of the property, read with the arguments of an indexer. It calls the method that reads it: see <see cref="MethodBase.Invoke(object, object[])"/>.</summary>
		public abstract object? GetValue(object? obj, object?[]? index);

		public void SetValue(object? obj, object? value) => SetValue(obj, value, null);

		/// <summary>Stores a value in the property, with the arguments of an indexer. It calls the method that writes it.</summary>
		public abstract void SetValue(object? obj, object? value, object?[]? index);

		public override Module Module => DeclaringType!.Module;

		public static bool operator ==(PropertyInfo? left, PropertyInfo? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(PropertyInfo? left, PropertyInfo? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();
	}

	[Flags]
	public enum PropertyAttributes
	{
		None = 0x0000,
		SpecialName = 0x0200,
		RTSpecialName = 0x0400,
		HasDefault = 0x1000
	}

	/// <summary>The one implementation of <see cref="PropertyInfo"/>: an entry of the properties of a reflectable type.</summary>
	internal sealed unsafe class RuntimePropertyInfo : PropertyInfo
	{
		private readonly Type _declaringType;
		private readonly int _row;
		private readonly int _index;

		internal RuntimePropertyInfo(Type declaringType, int row, int index)
		{
			_declaringType = declaringType;
			_row = row;
			_index = index;
		}

		private MethodInfo? Getter
		{
			get
			{
				int method = IL2X.Runtime.MemberNative.PropertyGetter(_row, _index);
				return method >= 0 ? (MethodInfo)RuntimeMethodInfo.OfIndex(method) : null;
			}
		}

		private MethodInfo? Setter
		{
			get
			{
				int method = IL2X.Runtime.MemberNative.PropertySetter(_row, _index);
				return method >= 0 ? (MethodInfo)RuntimeMethodInfo.OfIndex(method) : null;
			}
		}

		public override string Name
		{
			get
			{
				byte* name = IL2X.Runtime.MemberNative.PropertyName(_row, _index);
				return name != null ? String.CreateFromUtf8(name) : string.Empty;
			}
		}

		public override Type DeclaringType => _declaringType;

		public override Type PropertyType
		{
			get
			{
				MethodInfo? getter = Getter;
				if (getter is not null) return getter.ReturnType;

				// the value is the last parameter of the method that writes it
				ParameterInfo[] parameters = Setter!.GetParameters();
				return parameters[parameters.Length - 1].ParameterType;
			}
		}

		public override bool CanRead => IL2X.Runtime.MemberNative.PropertyGetter(_row, _index) >= 0;
		public override bool CanWrite => IL2X.Runtime.MemberNative.PropertySetter(_row, _index) >= 0;

		public override MethodInfo? GetGetMethod(bool nonPublic)
		{
			MethodInfo? getter = Getter;
			return getter is not null && (nonPublic || getter.IsPublic) ? getter : null;
		}

		public override MethodInfo? GetSetMethod(bool nonPublic)
		{
			MethodInfo? setter = Setter;
			return setter is not null && (nonPublic || setter.IsPublic) ? setter : null;
		}

		public override ParameterInfo[] GetIndexParameters()
		{
			MethodInfo? getter = Getter;
			if (getter is not null) return getter.GetParameters();

			ParameterInfo[] parameters = Setter!.GetParameters();
			var index = new ParameterInfo[parameters.Length - 1];
			for (int i = 0; i != index.Length; ++i) index[i] = parameters[i];
			return index;
		}

		public override object? GetValue(object? obj, object?[]? index)
		{
			MethodInfo? getter = Getter;
			if (getter is null) throw new ArgumentException("Property Get method was not found.");
			return getter.Invoke(obj, index);
		}

		public override void SetValue(object? obj, object? value, object?[]? index)
		{
			MethodInfo? setter = Setter;
			if (setter is null) throw new ArgumentException("Property set method not found.");

			int count = index != null ? index.Length : 0;
			var arguments = new object?[count + 1];
			for (int i = 0; i != count; ++i) arguments[i] = index![i];
			arguments[count] = value;
			setter.Invoke(obj, arguments);
		}

		public override object[] GetCustomAttributes(bool inherit) => RuntimeAttributes.Of(_declaringType, IL2X.Runtime.MemberNative.AttributesOfProperty, _index);

		public override bool Equals(object? obj) => obj is RuntimePropertyInfo other && ReferenceEquals(other._declaringType, _declaringType) && other._index == _index;
		public override int GetHashCode() => _declaringType.GetHashCode() * 31 + _index;

		/// <summary>Like .NET: "System.String Name", "Int32 Item [Int32]".</summary>
		public override string ToString()
		{
			string text = ParameterInfo.TypeText(PropertyType) + " " + Name;
			ParameterInfo[] index = GetIndexParameters();
			if (index.Length == 0) return text;

			text += " [";
			for (int i = 0; i != index.Length; ++i) text += (i != 0 ? ", " : "") + ParameterInfo.TypeText(index[i].ParameterType);
			return text + "]";
		}
	}

	/// <summary>The kinds of members, as flags for searches.</summary>
	[Flags]
	public enum MemberTypes
	{
		Constructor = 0x01,
		Event = 0x02,
		Field = 0x04,
		Method = 0x08,
		Property = 0x10,
		TypeInfo = 0x20,
		Custom = 0x40,
		NestedType = 0x80,
		All = 0xBF
	}

	/// <summary>
	/// Deviation from .NET: only the types a program was published with as reflectable (--reflect) have their
	/// constructors of instances (<see cref="Type.GetConstructors(BindingFlags)"/>, see <see cref="MethodBase"/>).
	/// The other constructor a program can have a description of is the static constructor of a type it
	/// lists (<see cref="Type.TypeInitializer"/>).
	/// </summary>
	public abstract class ConstructorInfo : MethodBase
	{
		public static readonly string ConstructorName = ".ctor";
		public static readonly string TypeConstructorName = ".cctor";

		protected ConstructorInfo() { }

		public override MemberTypes MemberType => MemberTypes.Constructor;

		/// <summary>Creates an instance with the constructor. A static constructor cannot be called like this, as in .NET.</summary>
		public abstract object Invoke(object?[]? parameters);

		public static bool operator ==(ConstructorInfo? left, ConstructorInfo? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(ConstructorInfo? left, ConstructorInfo? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();
	}

	/// <summary>The static constructor of a type.</summary>
	internal sealed unsafe class RuntimeTypeInitializerInfo : ConstructorInfo
	{
		private readonly Type _type;

		internal RuntimeTypeInitializerInfo(Type type)
		{
			_type = type;
		}

		public override string Name => TypeConstructorName;
		public override Type? DeclaringType => _type;
		public override bool IsStatic => true;
		public override bool IsPublic => false;

		public override ParameterInfo[] GetParameters() => new ParameterInfo[0];

		public override object[] GetCustomAttributes(bool inherit) => new object[0];

		/// <summary>Like in .NET, this does not call the constructor as a method: it runs once, here or where the program first uses the type.</summary>
		public override object? Invoke(object? obj, object?[]? parameters)
		{
			if (parameters != null && parameters.Length != 0) throw new TargetParameterCountException();

			// what the constructor throws is not wrapped in a TargetInvocationException, as in .NET
			delegate*<void> initializer = IL2X.Runtime.ReflectionNative.TypeInitializer(_type._handle);
			if (initializer != null) initializer();
			return null;
		}

		public override object Invoke(object?[]? parameters) => throw new MemberAccessException("Type initializer was not callable.");

		public override bool Equals(object? obj) => obj is RuntimeTypeInitializerInfo other && ReferenceEquals(other._type, _type);
		public override int GetHashCode() => _type.GetHashCode();
		public override string ToString() => "Void .cctor()";
	}

	/// <summary>Selects members by rules of its own. Never used by IL2X; it exists for the signatures that name it.</summary>
	public abstract class Binder
	{
		protected Binder() { }
	}

	public struct ParameterModifier
	{
	}

	/// <summary>What custom attributes can be asked of; see <see cref="MemberInfo"/> for which attributes there are.</summary>
	public interface ICustomAttributeProvider
	{
		object[] GetCustomAttributes(bool inherit);
		object[] GetCustomAttributes(Type attributeType, bool inherit);
		bool IsDefined(Type attributeType, bool inherit);
	}
}
