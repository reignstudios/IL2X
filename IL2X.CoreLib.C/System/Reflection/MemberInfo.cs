using IL2X;

namespace System.Reflection
{
	/// <summary>
	/// Base class of what describes a part of a program.
	/// Deviation from .NET: only types (<see cref="Type"/>), fields (<see cref="FieldInfo"/>) and the methods
	/// delegates are made of (<see cref="MethodInfo"/>) are described. IL2X keeps no metadata about properties,
	/// constructors and other methods; PropertyInfo and ConstructorInfo only exist so that code that names
	/// them compiles, and looking one up finds nothing.
	///
	/// Custom attributes are not part of a compiled program either, with two exceptions: the attributes of a
	/// described method and of its parameters (<see cref="GetCustomAttributes(bool)"/> of the method,
	/// <see cref="ParameterInfo.GetCustomAttributes(bool)"/>), and the attributes of an assembly the program
	/// was published with as reflectable (<see cref="Assembly.GetCustomAttributes(bool)"/>). Every other question about attributes compiles in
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
		/// All attributes of the member. Only a described method (<see cref="MethodBase"/>) has them; for every
		/// other member this throws NotSupportedException.
		/// </summary>
		public virtual object[] GetCustomAttributes(bool inherit)
		{
			throw new NotSupportedException("Custom attributes are not part of a compiled program; only the methods of delegates have theirs.");
		}

		/// <summary>The attributes of the given type; see the class for what is supported. The array is of the attribute type.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public extern object[] GetCustomAttributes(Type attributeType, bool inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public extern bool IsDefined(Type attributeType, bool inherit);
	}

	/// <summary>
	/// Deviation from .NET: properties are not described. The class exists so that code that names it compiles
	/// (the JSON source generator asks for the property of every member it writes code for);
	/// <see cref="Type.GetProperty(string, BindingFlags, Binder?, Type?, Type[], ParameterModifier[]?)"/> finds nothing.
	/// </summary>
	public abstract class PropertyInfo : MemberInfo
	{
		protected PropertyInfo() { }

		public override MemberTypes MemberType => MemberTypes.Property;

		public static bool operator ==(PropertyInfo? left, PropertyInfo? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(PropertyInfo? left, PropertyInfo? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();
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
	/// Deviation from .NET: constructors of instances are not described; see <see cref="PropertyInfo"/>. The
	/// one constructor a program can have a description of is the static constructor of a type it lists
	/// (<see cref="Type.TypeInitializer"/>).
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
