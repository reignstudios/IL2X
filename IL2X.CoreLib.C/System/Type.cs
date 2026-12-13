using System.Reflection;
using IL2X;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// A type of the program.
	///
	/// Deviations from .NET: IL2X keeps no metadata about members, so a Type only knows what the runtime needs
	/// about a type anyway (name, base type, interfaces, kind, the assembly that defined it) plus the members
	/// of enums and the GUID. There is no way to list or invoke fields, properties, methods or constructors or
	/// to read custom attributes, and a type can only be looked up by a name that is a constant of the program
	/// (<see cref="GetType(string)"/>).
	/// <see cref="FullName"/> writes generic arguments like the compiler names them
	/// (<c>System.Collections.Generic.List`1[System.Int32]</c>, without assembly names).
	///
	/// <c>typeof(A) == typeof(B)</c> (and <c>!=</c>) is evaluated by the compiler when both sides are typeof
	/// expressions, where both types are known even in generic code. Like in .NET, this is how generic code is
	/// specialized per type argument: the branches for all other types are not compiled at all. The same is
	/// true for <c>typeof(T).IsValueType</c>.
	/// </summary>
	public abstract unsafe class Type : MemberInfo
	{
		/// <summary>The runtime description of the type (il2x_type); there is one Type object per description.</summary>
		internal void* _handle;

		internal Type() { }

		private int _memberRow = -2;

		/// <summary>The row of the type in the table of the reflectable types (--reflect) of the program; -1 for every other type.</summary>
		internal int MemberRow
		{
			get
			{
				int row = _memberRow;
				if (row == -2)
				{
					row = MemberNative.Find(_handle);
					_memberRow = row;
				}
				return row;
			}
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.TypeFromHandle)]
		public static Type GetTypeFromHandle(RuntimeTypeHandle handle) => RuntimeType.FromHandle(handle.Value.ToPointer());

		[RuntimeIntrinsic(RuntimeIntrinsics.TypeEquals)]
		public static bool operator ==(Type? left, Type? right) => ReferenceEquals(left, right);

		[RuntimeIntrinsic(RuntimeIntrinsics.TypeNotEquals)]
		public static bool operator !=(Type? left, Type? right) => !ReferenceEquals(left, right);

		public RuntimeTypeHandle TypeHandle
		{
			[RuntimeIntrinsic(RuntimeIntrinsics.TypeGetTypeHandle)]
			get => new RuntimeTypeHandle(new IntPtr(_handle));
		}

		/// <summary>The name with namespace, enclosing types and generic arguments; empty when type names are stripped from the build.</summary>
		public string FullName => String.CreateFromUtf8(ReflectionNative.TypeName(_handle));

		/// <summary>The name without namespace, enclosing types and generic arguments.</summary>
		public override string Name
		{
			get
			{
				string fullName = FullName;
				int argumentsStart = GenericArgumentsStart(fullName);
				int headEnd = argumentsStart >= 0 ? argumentsStart : fullName.Length;

				int start = 0;
				for (int i = 0; i != headEnd; ++i)
				{
					char c = fullName[i];
					if (c == '.' || c == '+') start = i + 1;
				}

				string name = fullName.Substring(start, headEnd - start);
				if (argumentsStart < 0) return name;

				// what follows the generic arguments says what is made of the type: "[]" of an array
				int argumentsEnd = GenericArgumentsEnd(fullName, argumentsStart);
				return argumentsEnd < fullName.Length ? name + fullName.Substring(argumentsEnd) : name;
			}
		}

		public string? Namespace
		{
			get
			{
				string fullName = FullName;
				int argumentsStart = GenericArgumentsStart(fullName);
				int headEnd = argumentsStart >= 0 ? argumentsStart : fullName.Length;

				// the namespace ends where the name of the outermost type starts
				int end = -1;
				for (int i = 0; i != headEnd; ++i)
				{
					char c = fullName[i];
					if (c == '+') break;
					if (c == '.') end = i;
				}
				return end < 0 ? null : fullName.Substring(0, end);
			}
		}

		/// <summary>Index of the '[' that starts the generic arguments in a full name, or -1. "[]" and "[,]" belong to arrays.</summary>
		private static int GenericArgumentsStart(string fullName)
		{
			for (int i = 0; i + 1 < fullName.Length; ++i)
			{
				if (fullName[i] != '[') continue;
				char next = fullName[i + 1];
				if (next != ']' && next != ',') return i;
			}
			return -1;
		}

		/// <summary>Index after the ']' that closes the generic arguments.</summary>
		private static int GenericArgumentsEnd(string fullName, int start)
		{
			int depth = 0;
			for (int i = start; i != fullName.Length; ++i)
			{
				char c = fullName[i];
				if (c == '[') ++depth;
				else if (c == ']' && --depth == 0) return i + 1;
			}
			return fullName.Length;
		}

		public bool IsValueType
		{
			[RuntimeIntrinsic(RuntimeIntrinsics.TypeIsValueType)]
			get => (ReflectionNative.TypeFlags(_handle) & ReflectionNative.FlagValueType) != 0;
		}

		public bool IsEnum => (ReflectionNative.TypeFlags(_handle) & ReflectionNative.FlagEnum) != 0;
		public bool IsInterface => (ReflectionNative.TypeFlags(_handle) & ReflectionNative.FlagInterface) != 0;
		public bool IsArray => (ReflectionNative.TypeFlags(_handle) & ReflectionNative.FlagArray) != 0;
		public bool IsAbstract => (ReflectionNative.TypeFlags(_handle) & (ReflectionNative.FlagAbstract | ReflectionNative.FlagInterface)) != 0;
		public bool IsClass => (ReflectionNative.TypeFlags(_handle) & (ReflectionNative.FlagValueType | ReflectionNative.FlagInterface)) == 0;

		/// <summary>The type is an instantiation of a generic type, like List&lt;int&gt;. (Generic types without arguments do not exist in a compiled program.)</summary>
		public bool IsGenericType => (ReflectionNative.TypeFlags(_handle) & ReflectionNative.FlagGeneric) != 0;

		/// <summary>bool, char, the integers of fixed and native size, float or double.</summary>
		public bool IsPrimitive => (ReflectionNative.TypeFlags(_handle) & ReflectionNative.FlagPrimitive) != 0;

		/// <summary>No type can derive from this one: a sealed or static class, a value type or an array.</summary>
		public bool IsSealed => (ReflectionNative.TypeFlagsWithSealed(_handle) & ReflectionNative.FlagSealed) != 0;

		/// <summary>An array without elements, for the methods that take the types of parameters.</summary>
		public static readonly Type[] EmptyTypes = new Type[0];

		// Types that only exist in signatures have no Type object in a compiled program.
		public bool IsByRef => false;
		public bool IsPointer => false;
		public bool IsGenericParameter => false;
		public bool ContainsGenericParameters => false;

		public override MemberTypes MemberType => MemberTypes.TypeInfo;

		/// <summary>Deviation from .NET: null for a nested type as well; its <see cref="FullName"/> names the types around it.</summary>
		public override Type? DeclaringType => null;

		/// <summary>
		/// The interfaces the type implements, the ones of its base classes and the ones those interfaces
		/// derive from included. Deviation from .NET: in no particular order.
		/// </summary>
		public Type[] GetInterfaces()
		{
			var interfaces = new Type[ReflectionNative.InterfaceCount(_handle)];
			for (int i = 0; i != interfaces.Length; ++i) interfaces[i] = RuntimeType.FromHandle(ReflectionNative.Interface(_handle, i));
			return interfaces;
		}

		/// <summary>
		/// The GUID of the GuidAttribute of the type.
		/// Deviation from .NET: a type without the attribute has the empty GUID; .NET makes one up from the name.
		/// </summary>
		public Guid GUID
		{
			get
			{
				byte* text = ReflectionNative.TypeGuid(_handle);
				return text != null ? new Guid(String.CreateFromUtf8(text)) : Guid.Empty;
			}
		}

		/// <summary>The assembly that defined the type; for an array, the assembly of its elements.</summary>
		public Assembly Assembly
		{
			[RuntimeIntrinsic(RuntimeIntrinsics.TypeGetAssembly)]
			get => RuntimeAssembly.Get(AssemblyNative.OfType(_handle));
		}

		public override Module Module => Assembly.ManifestModule;

		public string? AssemblyQualifiedName => FullName + ", " + Assembly.FullName;

		/// <summary>
		/// The type with the given name ("Namespace.Name" or "Namespace.Name, Assembly"; nested types as
		/// "Outer+Inner"), or null when there is none.
		///
		/// Deviation from .NET: only names that are constants where the method is called are supported; the
		/// compiler looks them up, which also makes the type part of the program. A name that is computed at
		/// run time throws NotSupportedException: a compiled program has no list of its types and only
		/// contains the types it uses. Names of generic instantiations and arrays are not supported.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.TypeGetType)]
		public static Type? GetType(string typeName)
		{
			if (typeName == null) throw new ArgumentNullException("typeName");
			throw new NotSupportedException("Type.GetType is only supported with a name that is a constant where it is called: '" + typeName + "'");
		}

		// ---- members that are not described ----

		/// <summary>Deviation from .NET: properties are not described, so none is found. See <see cref="PropertyInfo"/>.</summary>
		public PropertyInfo? GetProperty(string name, BindingFlags bindingAttr, Binder? binder, Type? returnType, Type[] types, ParameterModifier[]? modifiers) => null;

		/// <summary>Deviation from .NET: constructors of instances are not described, so none is found. See <see cref="ConstructorInfo"/>.</summary>
		public ConstructorInfo? GetConstructor(BindingFlags bindingAttr, Binder? binder, Type[] types, ParameterModifier[]? modifiers) => null;

		/// <summary>
		/// The static constructor of the type, or null when it has none.
		/// Deviation from .NET: only the types the program lists have theirs (see <see cref="Assembly.GetTypes"/>);
		/// for every other type this is null. Invoking it runs the static constructor if it has not run yet.
		/// </summary>
		public ConstructorInfo? TypeInitializer => ReflectionNative.TypeInitializer(_handle) != null ? new RuntimeTypeInitializerInfo(this) : null;

		/// <summary>The public constructors. Deviation from .NET: constructors of instances are not described, so there are none.</summary>
		public ConstructorInfo[] GetConstructors() => new ConstructorInfo[0];

		/// <summary>
		/// The constructors a search with these flags finds.
		/// Deviation from .NET: constructors of instances are not described. What can be found is the static
		/// constructor, with Static and NonPublic, of a type that has one: see <see cref="TypeInitializer"/>.
		/// </summary>
		public ConstructorInfo[] GetConstructors(BindingFlags bindingAttr)
		{
			if ((bindingAttr & (BindingFlags.Static | BindingFlags.NonPublic)) == (BindingFlags.Static | BindingFlags.NonPublic))
			{
				ConstructorInfo? initializer = TypeInitializer;
				if (initializer != null) return new ConstructorInfo[] { initializer };
			}
			return new ConstructorInfo[0];
		}

		// ---- fields ----

		/// <summary>The public fields of the type and of its base classes (static fields only of the type itself).</summary>
		public FieldInfo[] GetFields() => GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);

		/// <summary>
		/// The fields of the type that a search with these flags finds, like in .NET: fields of base classes are
		/// included unless they are private or the search is for declared fields only; static fields of base
		/// classes only with FlattenHierarchy. The fields of a type come in declaration order, the type itself first.
		/// See <see cref="FieldInfo"/> for what a field tells.
		/// </summary>
		public FieldInfo[] GetFields(BindingFlags bindingAttr)
		{
			FieldInfo[] fields = new FieldInfo[FindFields(bindingAttr, null, null)];
			FindFields(bindingAttr, null, fields);
			return fields;
		}

		public FieldInfo? GetField(string name) => GetField(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);

		/// <summary>The field with the name that a search with these flags finds, or null. The most derived type wins.</summary>
		public FieldInfo? GetField(string name, BindingFlags bindingAttr)
		{
			if (name == null) throw new ArgumentNullException("name");
			if ((bindingAttr & BindingFlags.IgnoreCase) != 0) throw new NotSupportedException("BindingFlags.IgnoreCase is not supported.");

			FieldInfo[] fields = new FieldInfo[1];
			return FindFields(bindingAttr, name, fields) != 0 ? fields[0] : null;
		}

		/// <summary>Counts the fields a search finds and stores as many of them as the array has room for.</summary>
		private int FindFields(BindingFlags flags, string? name, FieldInfo[]? result)
		{
			bool instance = (flags & BindingFlags.Instance) != 0;
			bool statics = (flags & BindingFlags.Static) != 0;
			bool publics = (flags & BindingFlags.Public) != 0;
			bool nonPublics = (flags & BindingFlags.NonPublic) != 0;

			int found = 0;
			for (void* type = _handle; type != null; type = ReflectionNative.TypeBase(type))
			{
				bool inherited = type != _handle;
				if (inherited && (flags & BindingFlags.DeclaredOnly) != 0) break;

				int count = ReflectionNative.FieldCount(type);
				Type? declaring = null;
				for (int i = 0; i != count; ++i)
				{
					uint field = ReflectionNative.FieldFlags(type, i);
					bool isStatic = (field & ReflectionNative.FieldStatic) != 0;
					if (isStatic ? !statics : !instance) continue;
					if ((field & ReflectionNative.FieldPublic) != 0 ? !publics : !nonPublics) continue;
					if (inherited)
					{
						// private fields of base classes are never found; static ones only when asked for
						if ((field & ReflectionNative.FieldPrivate) != 0) continue;
						if (isStatic && (flags & BindingFlags.FlattenHierarchy) == 0) continue;
					}
					if (name != null && String.CreateFromUtf8(ReflectionNative.FieldName(type, i)) != name) continue;

					if (result != null && found < result.Length)
					{
						declaring ??= inherited ? RuntimeType.FromHandle(type) : this;
						result[found] = new RuntimeFieldInfo(declaring, i);
					}
					++found;
				}
			}
			return found;
		}

		/// <summary>The class this one derives from; null for System.Object and interfaces.</summary>
		public Type? BaseType
		{
			get
			{
				void* baseType = ReflectionNative.TypeBase(_handle);
				return baseType != null ? RuntimeType.FromHandle(baseType) : null;
			}
		}

		/// <summary>The element type of an array; null for every other type.</summary>
		public Type? GetElementType()
		{
			if (!IsArray) return null;
			void* element = ReflectionNative.TypeElement(_handle);
			return element != null ? RuntimeType.FromHandle(element) : null;
		}

		/// <summary>The type code of a type: the one of the underlying type for an enum, Object for a type that is none of the base types.</summary>
		public static TypeCode GetTypeCode(Type? type)
		{
			if (type is null) return TypeCode.Empty;
			if (type.IsEnum) type = Enum.GetUnderlyingType(type);

			if (type == typeof(bool)) return TypeCode.Boolean;
			if (type == typeof(char)) return TypeCode.Char;
			if (type == typeof(sbyte)) return TypeCode.SByte;
			if (type == typeof(byte)) return TypeCode.Byte;
			if (type == typeof(short)) return TypeCode.Int16;
			if (type == typeof(ushort)) return TypeCode.UInt16;
			if (type == typeof(int)) return TypeCode.Int32;
			if (type == typeof(uint)) return TypeCode.UInt32;
			if (type == typeof(long)) return TypeCode.Int64;
			if (type == typeof(ulong)) return TypeCode.UInt64;
			if (type == typeof(float)) return TypeCode.Single;
			if (type == typeof(double)) return TypeCode.Double;
			if (type == typeof(decimal)) return TypeCode.Decimal;
			if (type == typeof(DateTime)) return TypeCode.DateTime;
			if (type == typeof(string)) return TypeCode.String;
			if (type == typeof(DBNull)) return TypeCode.DBNull;
			return TypeCode.Object;
		}

		/// <summary>The integer type the values of this enum are stored as; see <see cref="Enum"/> for the limits.</summary>
		public Type GetEnumUnderlyingType() => Enum.GetUnderlyingType(this);

		/// <summary>The T of a Nullable&lt;T&gt;; null for every other type.</summary>
		internal Type? NullableUnderlyingType
		{
			get
			{
				if ((ReflectionNative.TypeFlags(_handle) & ReflectionNative.FlagNullable) == 0) return null;
				void* element = ReflectionNative.TypeElement(_handle);
				return element != null ? RuntimeType.FromHandle(element) : null;
			}
		}

		/// <summary>The number of dimensions of an array type: 1 for T[], 2 for T[,], ...</summary>
		public int GetArrayRank()
		{
			uint flags = ReflectionNative.TypeFlags(_handle);
			if ((flags & ReflectionNative.FlagArray) == 0) throw new ArgumentException("Must be an array type.");

			// the description of a multi-dimensional array type has the number of dimensions in the highest byte of its flags
			int rank = (int)(flags >> 24);
			return rank != 0 ? rank : 1;
		}

		/// <summary>The type is a single dimensional, zero based array (T[]), not a multi-dimensional one (T[,]).</summary>
		public bool IsSZArray => IsArray && (ReflectionNative.TypeFlags(_handle) >> 24) == 0;

		/// <summary>A variable of this type can hold an instance of the other type.</summary>
		public bool IsAssignableFrom(Type? c) => c != null && ReflectionNative.TypeIsAssignable(_handle, c._handle);

		public bool IsAssignableTo(Type? targetType) => targetType != null && targetType.IsAssignableFrom(this);

		public bool IsSubclassOf(Type c)
		{
			if (c == null) throw new ArgumentNullException(nameof(c));
			return !ReferenceEquals(this, c) && !c.IsInterface && ReflectionNative.TypeIsAssignable(c._handle, _handle);
		}

		public bool IsInstanceOfType(object? o) => o != null && ReflectionNative.TypeIsAssignable(_handle, RuntimeNative.ObjectType(o));

		public override string ToString() => FullName;
		public override bool Equals(object? o) => ReferenceEquals(this, o);
		public bool Equals(Type? o) => ReferenceEquals(this, o);
		public override int GetHashCode() => base.GetHashCode();
	}

	/// <summary>The one implementation of <see cref="Type"/>.</summary>
	internal sealed unsafe class RuntimeType : TypeInfo
	{
		private RuntimeType(void* handle)
		{
			_handle = handle;
		}

		/// <summary>
		/// The Type object of a runtime type description. Called by compiled code for typeof(X); the name is
		/// relied on by the compiler.
		/// </summary>
		internal static Type FromHandle(void* handle)
		{
			object? existing = ReflectionNative.TypeObjectGet(handle);
			if (existing != null) return (Type)existing;

			// when another thread was faster, its object is the one every caller gets
			return (Type)ReflectionNative.TypeObjectAdd(handle, new RuntimeType(handle));
		}
	}

	public unsafe struct RuntimeTypeHandle
	{
		private IntPtr _value;

		internal RuntimeTypeHandle(IntPtr value)
		{
			_value = value;
		}

		public IntPtr Value => _value;

		public override bool Equals(object? obj) => obj is RuntimeTypeHandle other && other._value == _value;
		public bool Equals(RuntimeTypeHandle handle) => handle._value == _value;
		public override int GetHashCode() => _value.GetHashCode();
	}

	public struct RuntimeFieldHandle
	{
		private IntPtr _value;
	}

	public struct RuntimeMethodHandle
	{
		private IntPtr _value;
	}
}
