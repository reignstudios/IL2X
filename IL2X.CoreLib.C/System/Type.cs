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
					row = MemberNative.AnyReflectable() ? MemberNative.Find(_handle) : -1;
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

		/// <summary>The type is a generic type: an instantiation like List&lt;int&gt;, or one without type arguments (typeof(List&lt;&gt;)).</summary>
		public bool IsGenericType => (ReflectionNative.TypeFlags(_handle) & ReflectionNative.FlagGeneric) != 0;

		/// <summary>
		/// A generic type without type arguments: typeof(List&lt;&gt;), or what <see cref="GetGenericTypeDefinition"/> gives.
		/// Deviation from .NET: such a type is a name in a compiled program. It can be compared, asked what kind
		/// of type it is and used to find instantiations (<see cref="MakeGenericType"/>), but it has no base type,
		/// no interfaces and no members, nothing is assignable to it, and its type parameters have no Type objects.
		/// </summary>
		public bool IsGenericTypeDefinition => (ReflectionNative.TypeFlags(_handle) & ReflectionNative.FlagGenericDefinition) != 0;

		/// <summary>An instantiation of a generic type, like List&lt;int&gt;.</summary>
		public bool IsConstructedGenericType => (ReflectionNative.TypeFlags(_handle) & (ReflectionNative.FlagGeneric | ReflectionNative.FlagGenericDefinition)) == ReflectionNative.FlagGeneric;

		private int _genericRow = -2;

		/// <summary>The row of the type in the table of the instantiations of generic types; -1 for every other type.</summary>
		private int GenericRow
		{
			get
			{
				int row = _genericRow;
				if (row == -2)
				{
					row = GenericNative.Find(_handle);
					_genericRow = row;
				}
				return row;
			}
		}

		/// <summary>The generic type an instantiation was made of: typeof(List&lt;&gt;) for a List&lt;int&gt;. See <see cref="IsGenericTypeDefinition"/>.</summary>
		public Type GetGenericTypeDefinition()
		{
			if (IsGenericTypeDefinition) return this;
			int row = IsGenericType ? GenericRow : -1;
			if (row < 0) throw new InvalidOperationException("This operation is only valid on generic types.");
			return RuntimeType.FromHandle(GenericNative.Definition(row));
		}

		/// <summary>
		/// The type arguments of an instantiation of a generic type; none for a type that is not generic.
		/// Deviation from .NET: a generic type without type arguments throws NotSupportedException, because its
		/// type parameters have no Type objects; so does an instantiation with a pointer as a type argument.
		/// </summary>
		public Type[] GetGenericArguments()
		{
			if (!IsGenericType) return EmptyTypes;
			if (IsGenericTypeDefinition) throw new NotSupportedException("The type parameters of '" + FullName + "' have no Type objects in a compiled program.");

			int row = GenericRow;
			if (row < 0) return EmptyTypes;
			var arguments = new Type[GenericNative.ParameterCount(GenericNative.Definition(row))];
			for (int i = 0; i != arguments.Length; ++i)
			{
				void* argument = GenericNative.Argument(row, i);
				if (argument == null) throw new NotSupportedException("A type argument of '" + FullName + "' has no Type object in a compiled program.");
				arguments[i] = RuntimeType.FromHandle(argument);
			}
			return arguments;
		}

		/// <summary>The type arguments of an instantiation of a generic type; none for every other type.</summary>
		public Type[] GenericTypeArguments => IsConstructedGenericType ? GetGenericArguments() : EmptyTypes;

		/// <summary>
		/// The instantiation of this generic type with the given type arguments.
		/// Deviation from .NET: a compiled program only contains the instantiations it uses somewhere, so only
		/// those are found; for any other this throws NotSupportedException. Naming the instantiation anywhere
		/// in the program (a typeof is enough) makes it part of the program, and so does publishing the
		/// program with it as reflectable (--reflect).
		/// </summary>
		public Type MakeGenericType(params Type[] typeArguments)
		{
			if (typeArguments == null) throw new ArgumentNullException("typeArguments");
			if (!IsGenericTypeDefinition) throw new InvalidOperationException(FullName + " is not a GenericTypeDefinition. MakeGenericType may only be called on a type for which Type.IsGenericTypeDefinition is true.");
			if (typeArguments.Length != GenericNative.ParameterCount(_handle)) throw new ArgumentException("The number of generic arguments provided doesn't equal the arity of the generic type definition.", "typeArguments");

			void** handles = stackalloc void*[typeArguments.Length];
			for (int i = 0; i != typeArguments.Length; ++i)
			{
				Type argument = typeArguments[i];
				if (argument is null) throw new ArgumentNullException("typeArguments");
				handles[i] = argument._handle;
			}

			void* made = GenericNative.Make(_handle, handles);
			if (made != null) return RuntimeType.FromHandle(made);

			string name = FullName + "[";
			for (int i = 0; i != typeArguments.Length; ++i) name += (i != 0 ? "," : "") + typeArguments[i].FullName;
			throw new NotSupportedException("'" + name + "]' is not part of the compiled program: only the instantiations of a generic type that the program uses exist. "
				+ "Publishing the program with it as reflectable keeps it (--reflect \"" + name + "]\").");
		}

		/// <summary>
		/// The type of the arrays of this type: T[].
		/// Deviation from .NET: a compiled program only contains the array types it uses somewhere, so only
		/// those are found; for any other this throws NotSupportedException. Naming the array type anywhere in
		/// the program (a typeof is enough) makes it part of the program, and so does publishing the program
		/// with it as reflectable (--reflect).
		/// </summary>
		public Type MakeArrayType() => RuntimeType.FromHandle(ArrayTypeHandle(1));

		/// <summary>
		/// The type of the arrays of this type with that many dimensions: T[,] for 2. See <see cref="MakeArrayType()"/>.
		/// Deviation from .NET: 1 is the type T[]; .NET makes the type of the one dimensional arrays that can
		/// have a lower bound of it (T[*]), which do not exist here.
		/// </summary>
		public Type MakeArrayType(int rank)
		{
			if (rank <= 0) throw new IndexOutOfRangeException();
			return RuntimeType.FromHandle(ArrayTypeHandle(rank));
		}

		/// <summary>The runtime description of the type of the arrays of this type with that many dimensions; throws when the program does not contain it.</summary>
		internal void* ArrayTypeHandle(int rank)
		{
			void* arrayType = ArrayTypeNative.Find(_handle, rank);
			if (arrayType != null) return arrayType;

			string name = FullName + "[" + new string(',', rank - 1) + "]";
			throw new NotSupportedException("'" + name + "' is not part of the compiled program: only the array types that the program uses exist. "
				+ "Publishing the program with it as reflectable keeps it (--reflect \"" + name + "\").");
		}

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
		public bool ContainsGenericParameters => IsGenericTypeDefinition;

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
		/// A name that is a constant where the method is called is looked up by the compiler, which also makes
		/// the type part of the program. Any other name is looked up when the program runs, among the types
		/// the program has a runtime description of: see <see cref="TypeNames"/> for what is found and how
		/// that differs from .NET. Names of arrays and of instantiations of generic types are always looked up
		/// when the program runs.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.TypeGetType)]
		public static Type? GetType(string typeName) => TypeNames.Find(typeName, false, false, null);

		/// <summary>Like <see cref="GetType(string)"/>; a type that is not found throws TypeLoadException, an assembly that is not part of the program FileNotFoundException.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.TypeGetType)]
		public static Type? GetType(string typeName, bool throwOnError) => TypeNames.Find(typeName, throwOnError, false, null);

		[RuntimeIntrinsic(RuntimeIntrinsics.TypeGetType)]
		public static Type? GetType(string typeName, bool throwOnError, bool ignoreCase) => TypeNames.Find(typeName, throwOnError, ignoreCase, null);

		/// <summary>
		/// What the compiler calls in place of GetType where the name is not a constant, with the assembly of
		/// the code that makes the call; the name of this method is relied on by the compiler.
		/// </summary>
		internal static Type? GetTypeFrom(string typeName, bool throwOnError, bool ignoreCase, Assembly caller) => TypeNames.Find(typeName, throwOnError, ignoreCase, caller);

		/// <summary>
		/// The attributes of the type, with inherit also those its base classes pass on. See <see cref="MemberInfo"/>
		/// for which types have them: the ones the program was published with as reflectable.
		/// </summary>
		public override object[] GetCustomAttributes(bool inherit)
		{
			if (!MemberNative.AnyReflectable()) return base.GetCustomAttributes(inherit);
			return RuntimeAttributes.OfType(this, inherit);
		}

		// ---- properties ----

		/// <summary>The public properties of the type and of its base classes; see <see cref="GetProperties(BindingFlags)"/>.</summary>
		public PropertyInfo[] GetProperties() => GetProperties(PublicMembers);

		/// <summary>
		/// The properties of the type that a search with these flags finds, like in .NET: a property is public
		/// when one of its accessors is; properties of base classes are included unless they are private or
		/// the search is for declared properties only, static ones only with FlattenHierarchy. The properties
		/// of a type come in declaration order, the type itself first.
		///
		/// Deviation from .NET: only the types the program was published with as reflectable (--reflect) have
		/// their properties (see <see cref="PropertyInfo"/>), and a property of a base class is left out
		/// whenever a more derived class declares one with the same name.
		/// </summary>
		public PropertyInfo[] GetProperties(BindingFlags bindingAttr)
		{
			var found = FindProperties(bindingAttr, null);
			return found != null ? found.ToArray() : new PropertyInfo[0];
		}

		/// <summary>The public property with the name, or null; AmbiguousMatchException when there are several (indexers).</summary>
		public PropertyInfo? GetProperty(string name) => GetProperty(name, PublicMembers);

		public PropertyInfo? GetProperty(string name, BindingFlags bindingAttr)
		{
			if (name == null) throw new ArgumentNullException("name");
			var found = FindProperties(bindingAttr, name);
			if (found == null) return null;
			if (found.Count != 1) throw new AmbiguousMatchException();
			return found[0];
		}

		public PropertyInfo? GetProperty(string name, Type? returnType) => GetProperty(name, PublicMembers, null, returnType, EmptyTypes, null);

		public PropertyInfo? GetProperty(string name, Type[] types) => GetProperty(name, PublicMembers, null, null, types, null);

		public PropertyInfo? GetProperty(string name, Type? returnType, Type[] types) => GetProperty(name, PublicMembers, null, returnType, types, null);

		/// <summary>
		/// The property with the name, of the given type when one is given, whose indexer parameters have
		/// exactly these types (none for a property that is not an indexer), or null.
		/// Deviation from .NET: the binder is not used; see <see cref="GetProperties(BindingFlags)"/> for what there is to find.
		/// </summary>
		public PropertyInfo? GetProperty(string name, BindingFlags bindingAttr, Binder? binder, Type? returnType, Type[] types, ParameterModifier[]? modifiers)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (types == null) throw new ArgumentNullException("types");

			var found = FindProperties(bindingAttr, name);
			if (found == null) return null;
			for (int i = 0; i != found.Count; ++i)
			{
				PropertyInfo property = found[i];
				if (returnType is not null && !ReferenceEquals(property.PropertyType, returnType)) continue;

				ParameterInfo[] index = property.GetIndexParameters();
				if (index.Length != types.Length) continue;
				bool same = true;
				for (int p = 0; p != index.Length && same; ++p) same = ReferenceEquals(index[p].ParameterType, types[p]);
				if (same) return property;
			}
			return null;
		}

		/// <summary>The properties a search finds, the most derived type first; null when there are none.</summary>
		private System.Collections.Generic.List<PropertyInfo>? FindProperties(BindingFlags flags, string? name)
		{
			if ((flags & BindingFlags.IgnoreCase) != 0) throw new NotSupportedException("BindingFlags.IgnoreCase is not supported.");
			if (!MemberNative.AnyReflectable()) return null;

			bool instance = (flags & BindingFlags.Instance) != 0;
			bool statics = (flags & BindingFlags.Static) != 0;
			bool publics = (flags & BindingFlags.Public) != 0;
			bool nonPublics = (flags & BindingFlags.NonPublic) != 0;

			System.Collections.Generic.List<PropertyInfo>? found = null;
			for (Type? type = this; type is not null; type = type.BaseType)
			{
				bool inherited = !ReferenceEquals(type, this);
				if (inherited && (flags & BindingFlags.DeclaredOnly) != 0) break;

				int row = type.MemberRow;
				if (row < 0) continue;
				int count = MemberNative.PropertyCount(row);
				int inheritedFrom = found != null ? found.Count : 0;
				for (int i = 0; i != count; ++i)
				{
					// what the accessors are is what the property is
					int getter = MemberNative.PropertyGetter(row, i);
					int setter = MemberNative.PropertySetter(row, i);
					if (getter < 0 && setter < 0) continue;
					uint first = MethodNative.Flags(getter >= 0 ? getter : setter);
					uint second = getter >= 0 && setter >= 0 ? MethodNative.Flags(setter) : first;

					bool isStatic = (first & MethodNative.FlagStatic) != 0;
					if (isStatic ? !statics : !instance) continue;
					if (((first | second) & MethodNative.FlagPublic) != 0 ? !publics : !nonPublics) continue;
					if (inherited)
					{
						// private properties of base classes are never found; static ones only when asked for
						bool isPrivate = ((MethodAttributes)(int)(first >> 16) & MethodAttributes.MemberAccessMask) == MethodAttributes.Private
							&& ((MethodAttributes)(int)(second >> 16) & MethodAttributes.MemberAccessMask) == MethodAttributes.Private;
						if (isPrivate) continue;
						if (isStatic && (flags & BindingFlags.FlattenHierarchy) == 0) continue;
					}

					byte* utf8 = MemberNative.PropertyName(row, i);
					string propertyName = utf8 != null ? String.CreateFromUtf8(utf8) : string.Empty;
					if (name != null && propertyName != name) continue;

					// a property a more derived class declares again is that property
					bool hidden = false;
					for (int f = 0; f < inheritedFrom && !hidden; ++f) hidden = found![f].Name == propertyName;
					if (hidden) continue;

					found ??= new System.Collections.Generic.List<PropertyInfo>();
					found.Add(new RuntimePropertyInfo(type, row, i));
				}
			}
			return found;
		}

		// ---- events ----

		/// <summary>The public events of the type and of its base classes; see <see cref="GetEvents(BindingFlags)"/>.</summary>
		public EventInfo[] GetEvents() => GetEvents(PublicMembers);

		/// <summary>
		/// The events of the type that a search with these flags finds, like in .NET: an event is public when
		/// one of its methods is; events of base classes are included unless they are private or the search
		/// is for declared events only, static ones only with FlattenHierarchy. The events of a type come in
		/// declaration order, the type itself first.
		///
		/// Deviation from .NET: only the types the program was published with as reflectable (--reflect) have
		/// their events (see <see cref="EventInfo"/>).
		/// </summary>
		public EventInfo[] GetEvents(BindingFlags bindingAttr)
		{
			var found = FindEvents(bindingAttr, null);
			return found != null ? found.ToArray() : new EventInfo[0];
		}

		/// <summary>The public event with the name, or null.</summary>
		public EventInfo? GetEvent(string name) => GetEvent(name, PublicMembers);

		public EventInfo? GetEvent(string name, BindingFlags bindingAttr)
		{
			if (name == null) throw new ArgumentNullException("name");
			var found = FindEvents(bindingAttr, name);
			return found != null ? found[0] : null;
		}

		/// <summary>The events a search finds, the most derived type first; null when there are none.</summary>
		private System.Collections.Generic.List<EventInfo>? FindEvents(BindingFlags flags, string? name)
		{
			if ((flags & BindingFlags.IgnoreCase) != 0) throw new NotSupportedException("BindingFlags.IgnoreCase is not supported.");
			if (!MemberNative.AnyReflectable()) return null;

			bool instance = (flags & BindingFlags.Instance) != 0;
			bool statics = (flags & BindingFlags.Static) != 0;
			bool publics = (flags & BindingFlags.Public) != 0;
			bool nonPublics = (flags & BindingFlags.NonPublic) != 0;

			System.Collections.Generic.List<EventInfo>? found = null;
			for (Type? type = this; type is not null; type = type.BaseType)
			{
				bool inherited = !ReferenceEquals(type, this);
				if (inherited && (flags & BindingFlags.DeclaredOnly) != 0) break;

				int row = type.MemberRow;
				if (row < 0) continue;
				int count = EventNative.Count(row);
				int inheritedFrom = found != null ? found.Count : 0;
				for (int i = 0; i != count; ++i)
				{
					// what the methods of the event are is what the event is
					int adder = EventNative.Adder(row, i);
					int remover = EventNative.Remover(row, i);
					if (adder < 0 && remover < 0) continue;
					uint first = MethodNative.Flags(adder >= 0 ? adder : remover);
					uint second = adder >= 0 && remover >= 0 ? MethodNative.Flags(remover) : first;

					bool isStatic = (first & MethodNative.FlagStatic) != 0;
					if (isStatic ? !statics : !instance) continue;
					if (((first | second) & MethodNative.FlagPublic) != 0 ? !publics : !nonPublics) continue;
					if (inherited)
					{
						// private events of base classes are never found; static ones only when asked for
						bool isPrivate = ((MethodAttributes)(int)(first >> 16) & MethodAttributes.MemberAccessMask) == MethodAttributes.Private
							&& ((MethodAttributes)(int)(second >> 16) & MethodAttributes.MemberAccessMask) == MethodAttributes.Private;
						if (isPrivate) continue;
						if (isStatic && (flags & BindingFlags.FlattenHierarchy) == 0) continue;
					}

					byte* utf8 = EventNative.Name(row, i);
					string eventName = utf8 != null ? String.CreateFromUtf8(utf8) : string.Empty;
					if (name != null && eventName != name) continue;

					// an event a more derived class declares again is that event
					bool hidden = false;
					for (int f = 0; f < inheritedFrom && !hidden; ++f) hidden = found![f].Name == eventName;
					if (hidden) continue;

					found ??= new System.Collections.Generic.List<EventInfo>();
					found.Add(new RuntimeEventInfo(type, row, i));
				}
			}
			return found;
		}

		// ---- members of any kind ----

		/// <summary>The public members of the type; see <see cref="GetMembers(BindingFlags)"/>.</summary>
		public MemberInfo[] GetMembers() => GetMembers(PublicMembers);

		/// <summary>
		/// The constructors, methods, properties, events and fields a search with these flags finds. Deviation
		/// from .NET: nested types are not members a type can be asked for.
		/// </summary>
		public MemberInfo[] GetMembers(BindingFlags bindingAttr) => FindMembers(null, MemberTypes.All, bindingAttr);

		public MemberInfo[] GetMember(string name) => GetMember(name, MemberTypes.All, PublicMembers);

		public MemberInfo[] GetMember(string name, BindingFlags bindingAttr) => GetMember(name, MemberTypes.All, bindingAttr);

		/// <summary>The members of the given kinds with the name that a search with these flags finds; see <see cref="GetMembers(BindingFlags)"/>.</summary>
		public MemberInfo[] GetMember(string name, MemberTypes type, BindingFlags bindingAttr)
		{
			if (name == null) throw new ArgumentNullException("name");
			return FindMembers(name, type, bindingAttr);
		}

		private MemberInfo[] FindMembers(string? name, MemberTypes kinds, BindingFlags flags)
		{
			var members = new System.Collections.Generic.List<MemberInfo>();
			if ((kinds & MemberTypes.Constructor) != 0 && (name == null || name == ConstructorInfo.ConstructorName))
			{
				var constructors = FindMethods(flags, null, null, true);
				for (int i = 0; constructors != null && i != constructors.Count; ++i) members.Add(constructors[i]);
			}
			if ((kinds & MemberTypes.Method) != 0)
			{
				var methods = FindMethods(flags, name, null, false);
				for (int i = 0; methods != null && i != methods.Count; ++i) members.Add(methods[i]);
			}
			if ((kinds & MemberTypes.Property) != 0)
			{
				var properties = FindProperties(flags, name);
				for (int i = 0; properties != null && i != properties.Count; ++i) members.Add(properties[i]);
			}
			if ((kinds & MemberTypes.Event) != 0)
			{
				var events = FindEvents(flags, name);
				for (int i = 0; events != null && i != events.Count; ++i) members.Add(events[i]);
			}
			if ((kinds & MemberTypes.Field) != 0)
			{
				if (name == null)
				{
					FieldInfo[] fields = GetFields(flags);
					for (int i = 0; i != fields.Length; ++i) members.Add(fields[i]);
				}
				else if (GetField(name, flags) is { } field) members.Add(field);
			}
			return members.ToArray();
		}

		/// <summary>
		/// The static constructor of the type, or null when it has none.
		/// Deviation from .NET: only the types the program lists have theirs (see <see cref="Assembly.GetTypes"/>);
		/// for every other type this is null. Invoking it runs the static constructor if it has not run yet.
		/// </summary>
		public ConstructorInfo? TypeInitializer => ReflectionNative.TypeInitializer(_handle) != null ? new RuntimeTypeInitializerInfo(this) : null;

		// ---- methods and constructors ----

		private const BindingFlags PublicMembers = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

		/// <summary>The public constructors; see <see cref="GetConstructors(BindingFlags)"/>.</summary>
		public ConstructorInfo[] GetConstructors() => GetConstructors(BindingFlags.Public | BindingFlags.Instance);

		/// <summary>
		/// The constructors a search with these flags finds, in declaration order.
		/// Deviation from .NET: only the types the program was published with as reflectable (--reflect) have
		/// their constructors; for every other type there are none (see <see cref="MethodBase"/>). The static
		/// constructor, found with Static and NonPublic, is the one of <see cref="TypeInitializer"/>.
		/// </summary>
		public ConstructorInfo[] GetConstructors(BindingFlags bindingAttr)
		{
			var found = FindMethods(bindingAttr, null, null, true);
			ConstructorInfo? initializer = null;
			if ((bindingAttr & (BindingFlags.Static | BindingFlags.NonPublic)) == (BindingFlags.Static | BindingFlags.NonPublic)) initializer = TypeInitializer;

			int count = found != null ? found.Count : 0;
			var constructors = new ConstructorInfo[count + (initializer != null ? 1 : 0)];
			for (int i = 0; i != count; ++i) constructors[i] = (ConstructorInfo)found![i];
			if (initializer != null) constructors[count] = initializer;
			return constructors;
		}

		/// <summary>The public constructor with exactly these parameter types, or null.</summary>
		public ConstructorInfo? GetConstructor(Type[] types) => GetConstructor(BindingFlags.Public | BindingFlags.Instance, null, types, null);

		public ConstructorInfo? GetConstructor(BindingFlags bindingAttr, Type[] types) => GetConstructor(bindingAttr, null, types, null);

		/// <summary>
		/// The constructor with exactly these parameter types that a search with these flags finds, or null.
		/// Deviation from .NET: the binder is not used, and only reflectable types have constructors to find
		/// (see <see cref="GetConstructors(BindingFlags)"/>).
		/// </summary>
		public ConstructorInfo? GetConstructor(BindingFlags bindingAttr, Binder? binder, Type[] types, ParameterModifier[]? modifiers)
		{
			if (types == null) throw new ArgumentNullException("types");
			var found = FindMethods(bindingAttr, null, types, true);
			return found != null ? (ConstructorInfo)found[0] : null;
		}

		/// <summary>The public methods of the type and of its base classes; see <see cref="GetMethods(BindingFlags)"/>.</summary>
		public MethodInfo[] GetMethods() => GetMethods(PublicMembers);

		/// <summary>
		/// The methods of the type that a search with these flags finds, like in .NET: methods of base classes
		/// are included unless they are private or the search is for declared methods only; static methods of
		/// base classes only with FlattenHierarchy; a method a more derived class overrides is listed once.
		/// The methods of a type come in declaration order, the type itself first.
		///
		/// Deviation from .NET: only the types the program was published with as reflectable (--reflect) have
		/// their methods, and a base class that is not reflectable adds none: a reflectable class does not
		/// list ToString unless it declares one or System.Object is reflectable as well. Generic methods and
		/// methods with by-ref, pointer or ref struct parameters are not listed (see <see cref="MethodBase"/>).
		/// </summary>
		public MethodInfo[] GetMethods(BindingFlags bindingAttr)
		{
			var found = FindMethods(bindingAttr, null, null, false);
			if (found == null) return new MethodInfo[0];

			var methods = new MethodInfo[found.Count];
			for (int i = 0; i != methods.Length; ++i) methods[i] = (MethodInfo)found[i];
			return methods;
		}

		/// <summary>The public method with the name, or null; AmbiguousMatchException when there are several.</summary>
		public MethodInfo? GetMethod(string name) => GetMethod(name, PublicMembers);

		/// <summary>
		/// The method with the name that a search with these flags finds, or null; AmbiguousMatchException
		/// when methods with different parameters have the name. See <see cref="GetMethods(BindingFlags)"/> for what there is to find.
		/// </summary>
		public MethodInfo? GetMethod(string name, BindingFlags bindingAttr)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (!MemberNative.AnyReflectable()) return null;
			var found = FindMethods(bindingAttr, name, null, false);
			if (found == null) return null;

			// a method that hides one of a base class with the same parameters is the one that is found
			int first = ((RuntimeMethodInfo)found[0]).Index;
			for (int i = 1; i < found.Count; ++i)
			{
				if (!RuntimeMethodInfo.HaveSameParameters(first, ((RuntimeMethodInfo)found[i]).Index)) throw new AmbiguousMatchException();
			}
			return (MethodInfo)found[0];
		}

		/// <summary>The public method with the name and exactly these parameter types, or null.</summary>
		public MethodInfo? GetMethod(string name, Type[] types) => GetMethod(name, PublicMembers, null, types, null);

		public MethodInfo? GetMethod(string name, BindingFlags bindingAttr, Type[] types) => GetMethod(name, bindingAttr, null, types, null);

		/// <summary>
		/// The method with the name and exactly these parameter types that a search with these flags finds, or
		/// null. Deviation from .NET: the binder is not used, so the types have to be the types of the parameters.
		/// </summary>
		public MethodInfo? GetMethod(string name, BindingFlags bindingAttr, Binder? binder, Type[]? types, ParameterModifier[]? modifiers)
		{
			if (types == null) return GetMethod(name, bindingAttr);
			if (name == null) throw new ArgumentNullException("name");
			var found = FindMethods(bindingAttr, name, types, false);
			return found != null ? (MethodInfo)found[0] : null;
		}

		/// <summary>
		/// The methods or the constructors a search finds, the most derived type first; null when there are
		/// none. They are entries of the table of described methods the reflectable types name their rows of.
		/// </summary>
		private System.Collections.Generic.List<MethodBase>? FindMethods(BindingFlags flags, string? name, Type[]? types, bool constructors)
		{
			if ((flags & BindingFlags.IgnoreCase) != 0) throw new NotSupportedException("BindingFlags.IgnoreCase is not supported.");
			if (!MemberNative.AnyReflectable()) return null;

			bool instance = (flags & BindingFlags.Instance) != 0;
			bool statics = (flags & BindingFlags.Static) != 0;
			bool publics = (flags & BindingFlags.Public) != 0;
			bool nonPublics = (flags & BindingFlags.NonPublic) != 0;

			System.Collections.Generic.List<MethodBase>? found = null;
			for (Type? type = this; type is not null; type = type.BaseType)
			{
				bool inherited = !ReferenceEquals(type, this);
				if (inherited && (constructors || (flags & BindingFlags.DeclaredOnly) != 0)) break;

				int row = type.MemberRow;
				if (row < 0) continue;
				int first = MemberNative.FirstMethod(row);
				int end = first + MemberNative.MethodCount(row);
				for (int index = first; index < end; ++index)
				{
					uint method = MethodNative.Flags(index);
					if (((method & MethodNative.FlagConstructor) != 0) != constructors) continue;
					bool isStatic = (method & MethodNative.FlagStatic) != 0;
					if (isStatic ? !statics : !instance) continue;
					if ((method & MethodNative.FlagPublic) != 0 ? !publics : !nonPublics) continue;

					var attributes = (MethodAttributes)(int)(method >> 16);
					if (inherited)
					{
						// private methods of base classes are never found; static ones only when asked for
						if ((attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Private) continue;
						if (isStatic && (flags & BindingFlags.FlattenHierarchy) == 0) continue;
					}
					if (types != null && !RuntimeMethodInfo.HasParameters(index, types)) continue;

					string? methodName = name != null || (inherited && (attributes & MethodAttributes.Virtual) != 0) ? RuntimeMethodInfo.NameOf(index) : null;
					if (name != null && methodName != name) continue;

					// a virtual method of a base class that a more derived class overrides is that method
					if (inherited && found != null && (attributes & MethodAttributes.Virtual) != 0 && IsOverridden(found, index, methodName!)) continue;

					found ??= new System.Collections.Generic.List<MethodBase>();
					found.Add(RuntimeMethodInfo.OfIndex(index));
				}
			}
			return found;
		}

		private static bool IsOverridden(System.Collections.Generic.List<MethodBase> found, int index, string name)
		{
			for (int i = 0; i != found.Count; ++i)
			{
				if (found[i] is RuntimeMethodInfo method
					&& (method.Attributes & (MethodAttributes.Virtual | MethodAttributes.NewSlot)) == MethodAttributes.Virtual
					&& method.Name == name && RuntimeMethodInfo.HaveSameParameters(method.Index, index))
				{
					return true;
				}
			}
			return false;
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
		public bool IsAssignableFrom(Type? c)
		{
			if (c is null) return false;
			if (ReflectionNative.TypeIsAssignable(_handle, c._handle)) return true;
			return c.IsInterface && ReferenceEquals(this, typeof(object));
		}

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
