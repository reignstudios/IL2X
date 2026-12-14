using System.Collections.Generic;
using IL2X.Runtime;

namespace System.Reflection
{
	/// <summary>
	/// A method or a constructor.
	///
	/// Deviation from .NET: IL2X keeps no metadata about the methods of types. The methods a program can have
	/// a description of are the ones it makes delegates of: <see cref="Delegate.Method"/> returns it (the
	/// name, the return type, the parameters with their names, types, default values and attributes, and the
	/// attributes of the method), and <see cref="Invoke(object, object[])"/> calls the method. A program that
	/// never asks a delegate for its method carries none of this.
	///
	/// The types a program was published with as reflectable (--reflect) are the other ones: a program that
	/// asks a type for its methods or constructors (<see cref="Type.GetMethods(BindingFlags)"/>,
	/// <see cref="Type.GetConstructors(BindingFlags)"/> and the searches by name) keeps every method and
	/// constructor those types declare, with the same description. A type that is not reflectable has none
	/// to find.
	///
	/// Not described, so that asking a delegate of them for its method throws NotSupportedException and a
	/// type does not list them: methods with by-ref, pointer or ref struct parameters and, for delegates,
	/// generic methods and methods of generic types. Attributes of the namespaces compilers use for themselves
	/// (System.Runtime.CompilerServices, System.Diagnostics) are not part of the description.
	///
	/// Generic methods: a reflectable type lists its generic methods only in a program that calls
	/// <see cref="MethodInfo.MakeGenericMethod"/>, which finds the instantiations that are part of the
	/// program (see there). A generic method without type arguments tells its name, its attributes and its
	/// parameters, and cannot be called. Deviation from .NET: its type parameters have no Type objects, so
	/// <see cref="GetGenericArguments"/> throws NotSupportedException for it, and so does asking for the
	/// type of a parameter or of the return value when a type parameter is part of that type. Generic
	/// methods without code (abstract ones and those of interfaces) are not listed.
	/// </summary>
	public abstract class MethodBase : MemberInfo
	{
		protected MethodBase() { }

		public static bool operator ==(MethodBase? left, MethodBase? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(MethodBase? left, MethodBase? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();

		public abstract bool IsStatic { get; }
		public abstract bool IsPublic { get; }

		/// <summary>
		/// The attributes of the metadata. Deviation from .NET: complete for the members of reflectable types;
		/// the method of a delegate of any other type only tells whether it is static and whether it is public.
		/// </summary>
		public virtual MethodAttributes Attributes => (IsStatic ? MethodAttributes.Static : 0) | (IsPublic ? MethodAttributes.Public : MethodAttributes.Private);

		public bool IsPrivate => (Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Private;
		public bool IsFamily => (Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Family;
		public bool IsAssembly => (Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Assembly;
		public bool IsFamilyOrAssembly => (Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.FamORAssem;
		public bool IsFamilyAndAssembly => (Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.FamANDAssem;
		public bool IsVirtual => (Attributes & MethodAttributes.Virtual) != 0;
		public bool IsAbstract => (Attributes & MethodAttributes.Abstract) != 0;
		public bool IsFinal => (Attributes & MethodAttributes.Final) != 0;
		public bool IsHideBySig => (Attributes & MethodAttributes.HideBySig) != 0;
		public bool IsSpecialName => (Attributes & MethodAttributes.SpecialName) != 0;
		public bool IsConstructor => this is ConstructorInfo && !IsStatic;

		/// <summary>Whether this is a generic method, with or without type arguments.</summary>
		public virtual bool IsGenericMethod => false;

		/// <summary>Whether this is a generic method without type arguments: what a type lists, and what <see cref="MethodInfo.MakeGenericMethod"/> is called on.</summary>
		public virtual bool IsGenericMethodDefinition => false;

		/// <summary>Deviation from .NET: only tells whether the method itself is without its type arguments; a type without its type arguments has no methods here.</summary>
		public virtual bool ContainsGenericParameters => false;

		/// <summary>
		/// The type arguments of an instantiation of a generic method; no types for any other method.
		/// Deviation from .NET: throws NotSupportedException for a generic method without type arguments
		/// (see <see cref="MethodBase"/>).
		/// </summary>
		public virtual Type[] GetGenericArguments() => Type.EmptyTypes;

		public abstract ParameterInfo[] GetParameters();

		/// <summary>
		/// Calls the method. Like .NET: null stands for the default value of a parameter of a value type, a
		/// number or enum value is widened to a parameter that is a larger number or an enum of one (an int
		/// for a long, a double or an enum of int), any other argument of another type than its parameter is
		/// refused with ArgumentException, and an exception of the method arrives in a TargetInvocationException.
		/// </summary>
		public abstract object? Invoke(object? obj, object?[]? parameters);

		/// <summary>Deviation from .NET: the flags, the binder and the culture are not used.</summary>
		public object? Invoke(object? obj, BindingFlags invokeAttr, Binder? binder, object?[]? parameters, System.Globalization.CultureInfo? culture) => Invoke(obj, parameters);

		public override Module Module => DeclaringType!.Module;
	}

	/// <summary>The attributes of a method in the metadata.</summary>
	[Flags]
	public enum MethodAttributes
	{
		MemberAccessMask = 0x0007,
		PrivateScope = 0x0000,
		Private = 0x0001,
		FamANDAssem = 0x0002,
		Assembly = 0x0003,
		Family = 0x0004,
		FamORAssem = 0x0005,
		Public = 0x0006,
		Static = 0x0010,
		Final = 0x0020,
		Virtual = 0x0040,
		HideBySig = 0x0080,
		CheckAccessOnOverride = 0x0200,
		VtableLayoutMask = 0x0100,
		ReuseSlot = 0x0000,
		NewSlot = 0x0100,
		Abstract = 0x0400,
		SpecialName = 0x0800,
		PinvokeImpl = 0x2000,
		UnmanagedExport = 0x0008,
		RTSpecialName = 0x1000,
		HasSecurity = 0x4000,
		RequireSecObject = 0x8000,
		ReservedMask = 0xd000
	}

	public abstract class MethodInfo : MethodBase
	{
		protected MethodInfo() { }

		public override MemberTypes MemberType => MemberTypes.Method;

		/// <summary>The type of what the method returns; typeof(void) when it returns nothing.</summary>
		public abstract Type ReturnType { get; }

		/// <summary>Deviation from .NET: the method itself; which method of a base class it overrides is not known.</summary>
		public virtual MethodInfo GetBaseDefinition() => this;

		/// <summary>The generic method an instantiation was made of.</summary>
		public virtual MethodInfo GetGenericMethodDefinition() => throw new InvalidOperationException();

		/// <summary>
		/// The instantiation of this generic method with these type arguments.
		/// Deviation from .NET: a compiled program only contains the instantiations of generic methods it
		/// calls somewhere, so only those are found, and the ones the program was published with as
		/// reflectable (--reflect "App.Util::Convert&lt;System.Int32&gt;"); for any other this throws
		/// NotSupportedException with the name to publish it with. Whether the type arguments are ones the
		/// constraints of the method allow is not checked.
		/// </summary>
		public virtual MethodInfo MakeGenericMethod(params Type[] typeArguments) => throw new NotSupportedException();

		public static bool operator ==(MethodInfo? left, MethodInfo? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(MethodInfo? left, MethodInfo? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();
	}

	/// <summary>A parameter of a described method (see <see cref="MethodBase"/>).</summary>
	public class ParameterInfo
	{
		protected ParameterInfo() { }

		/// <summary>The name; null when names are stripped from the build.</summary>
		public virtual string? Name => null;

		public virtual Type ParameterType => throw new NotSupportedException();

		/// <summary>The index of the parameter: 0 for the first one.</summary>
		public virtual int Position => 0;

		public virtual MemberInfo Member => throw new NotSupportedException();

		public virtual bool IsOptional => false;

		public virtual bool HasDefaultValue => false;

		/// <summary>The default value, or DBNull.Value when the parameter has none.</summary>
		public virtual object? DefaultValue => DBNull.Value;

		/// <summary>All attributes of the parameter.</summary>
		public virtual object[] GetCustomAttributes(bool inherit) => new object[0];

		/// <summary>The attributes of the given type or of a type derived from it. Deviation from .NET: the array is an object[] for every attribute type.</summary>
		public virtual object[] GetCustomAttributes(Type attributeType, bool inherit)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");

			object[] all = GetCustomAttributes(inherit);
			int count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (attributeType.IsInstanceOfType(all[i])) ++count;
			}
			if (count == all.Length) return all;

			var result = new object[count];
			count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (attributeType.IsInstanceOfType(all[i])) result[count++] = all[i];
			}
			return result;
		}

		public virtual bool IsDefined(Type attributeType, bool inherit) => GetCustomAttributes(attributeType, inherit).Length != 0;

		/// <summary>Like .NET: "Int32 count", "System.String name".</summary>
		public override string ToString() => TypeText(ParameterType) + " " + Name;

		/// <summary>A type as signatures show it: the numbers and void by their short names.</summary>
		internal static string TypeText(Type type)
		{
			if (type.IsArray && type.GetArrayRank() == 1 && type.GetElementType() is { } element) return TypeText(element) + "[]";
			return type.IsPrimitive || type == typeof(void) ? type.Name : type.ToString();
		}
	}
}

namespace System
{
	/// <summary>The value that stands for "no value" where null is a value: the default value of a parameter that has none.</summary>
	public sealed partial class DBNull
	{
		public static readonly DBNull Value = new DBNull();

		private DBNull() { }

		public override string ToString() => string.Empty;
	}
}

namespace System.Reflection
{
	/// <summary>Thrown by <see cref="MethodBase.Invoke"/> and <see cref="Delegate.DynamicInvoke"/> around the exception of the called method.</summary>
	public sealed class TargetInvocationException : Exception
	{
		public TargetInvocationException(Exception? inner) : base("Exception has been thrown by the target of an invocation.", inner) { }
		public TargetInvocationException(string? message, Exception? inner) : base(message, inner) { }
	}

	public sealed class TargetParameterCountException : Exception
	{
		public TargetParameterCountException() : base("Parameter count mismatch.") { }
		public TargetParameterCountException(string? message) : base(message) { }
	}

	public sealed class TargetException : Exception
	{
		public TargetException() : base("Non-static method requires a target.") { }
		public TargetException(string? message) : base(message) { }
	}

	/// <summary>What the nullable annotations of C# say about a value.</summary>
	public enum NullabilityState
	{
		Unknown = 0,
		NotNull = 1,
		Nullable = 2
	}

	public sealed class NullabilityInfo
	{
		internal NullabilityInfo(Type type, NullabilityState state)
		{
			Type = type;
			ReadState = state;
			WriteState = state;
		}

		public Type Type { get; }
		public NullabilityState ReadState { get; }
		public NullabilityState WriteState { get; }
	}

	/// <summary>
	/// Reads nullable annotations. Deviation from .NET: only parameters of described methods can be asked
	/// about (see <see cref="MethodBase"/>), and only the parameter itself is described, not its type arguments.
	/// </summary>
	public sealed class NullabilityInfoContext
	{
		public NullabilityInfo Create(ParameterInfo parameterInfo)
		{
			if (parameterInfo == null) throw new ArgumentNullException("parameterInfo");

			Type type = parameterInfo.ParameterType;
			NullabilityState state;
			if (type.IsValueType) state = type.NullableUnderlyingType != null ? NullabilityState.Nullable : NullabilityState.NotNull;
			else if (parameterInfo is RuntimeParameterInfo described) state = described.Annotation;
			else state = NullabilityState.Unknown;
			return new NullabilityInfo(type, state);
		}
	}

	/// <summary>The one implementation of <see cref="MethodInfo"/>: an entry of the table of described methods.</summary>
	internal sealed unsafe class RuntimeMethodInfo : MethodInfo
	{
		private static readonly object s_lock = new object();
		private static Dictionary<int, MethodBase>? s_methods;

		private readonly int _index;
		private ParameterInfo[]? _parameters;

		private RuntimeMethodInfo(int index)
		{
			_index = index;
		}

		/// <summary>The description of the method a delegate with this function is made of; there is one object per method.</summary>
		internal static RuntimeMethodInfo OfFunction(delegate*<void> function)
		{
			int index = MethodNative.Find(function);
			if (index < 0)
			{
				throw new NotSupportedException("The method of this delegate is not described: it is a method of a generic type, a generic method, "
					+ "or a method with by-ref, pointer or ref struct parameters.");
			}
			return (RuntimeMethodInfo)OfIndex(index);
		}

		/// <summary>The description of an entry of the table: a method or a constructor. There is one object per entry.</summary>
		internal static MethodBase OfIndex(int index)
		{
			lock (s_lock)
			{
				s_methods ??= new Dictionary<int, MethodBase>();
				if (!s_methods.TryGetValue(index, out MethodBase? method))
				{
					if ((MethodNative.Flags(index) & MethodNative.FlagConstructor) != 0) method = new RuntimeConstructorInfo(index);
					else method = new RuntimeMethodInfo(index);
					s_methods.Add(index, method);
				}
				return method;
			}
		}

		internal int Index => _index;

		public override string Name => NameOf(_index);
		public override Type? DeclaringType => RuntimeType.FromHandle(MethodNative.DeclaringType(_index));
		public override bool IsStatic => (MethodNative.Flags(_index) & MethodNative.FlagStatic) != 0;
		public override bool IsPublic => (MethodNative.Flags(_index) & MethodNative.FlagPublic) != 0;
		public override MethodAttributes Attributes => AttributesOf(_index, base.Attributes);

		public override Type ReturnType
		{
			get
			{
				void* type = MethodNative.ReturnType(_index);
				if (type == null) throw OpenType();
				return RuntimeType.FromHandle(type);
			}
		}

		/// <summary>What asking for a type that has a type parameter of a generic method in it throws.</summary>
		internal static Exception OpenType()
		{
			return new NotSupportedException("A type with a type parameter of a generic method in it has no Type object: "
				+ "the method MakeGenericMethod returns tells the types of its parameters and of what it returns.");
		}

		public override bool IsGenericMethod => (MethodNative.Flags(_index) & (MethodNative.FlagGenericDefinition | MethodNative.FlagGeneric)) != 0;
		public override bool IsGenericMethodDefinition => (MethodNative.Flags(_index) & MethodNative.FlagGenericDefinition) != 0;
		public override bool ContainsGenericParameters => IsGenericMethodDefinition;

		public override Type[] GetGenericArguments()
		{
			uint flags = MethodNative.Flags(_index);
			if ((flags & MethodNative.FlagGenericDefinition) != 0)
			{
				throw new NotSupportedException("The type parameters of a generic method have no Type objects: the method MakeGenericMethod returns tells its type arguments.");
			}
			if ((flags & MethodNative.FlagGeneric) == 0) return Type.EmptyTypes;

			int row = GenericMethodNative.Row(_index);
			var arguments = new Type[MethodNative.TypeParameterCount(flags)];
			for (int i = 0; i != arguments.Length; ++i) arguments[i] = RuntimeType.FromHandle(GenericMethodNative.Argument(row, i));
			return arguments;
		}

		public override MethodInfo GetGenericMethodDefinition()
		{
			uint flags = MethodNative.Flags(_index);
			if ((flags & MethodNative.FlagGenericDefinition) != 0) return this;
			if ((flags & MethodNative.FlagGeneric) == 0) throw new InvalidOperationException();
			return (MethodInfo)OfIndex(GenericMethodNative.Definition(GenericMethodNative.Row(_index)));
		}

		public override MethodInfo MakeGenericMethod(params Type[] typeArguments)
		{
			if (typeArguments == null) throw new ArgumentNullException("typeArguments");
			uint flags = MethodNative.Flags(_index);
			if ((flags & MethodNative.FlagGenericDefinition) == 0)
			{
				throw new InvalidOperationException(ToString() + " is not a GenericMethodDefinition. MakeGenericMethod may only be called on a method for which MethodBase.IsGenericMethodDefinition is true.");
			}
			int count = MethodNative.TypeParameterCount(flags);
			if (typeArguments.Length != count)
			{
				throw new ArgumentException("The type or method has " + count + " generic parameter(s), but " + typeArguments.Length
					+ " generic argument(s) were provided. A generic argument must be provided for each generic parameter.");
			}

			void** handles = stackalloc void*[count];
			for (int i = 0; i != count; ++i)
			{
				Type argument = typeArguments[i];
				if (argument is null) throw new ArgumentNullException("typeArguments");
				handles[i] = argument._handle;
			}

			int made = GenericMethodNative.Find(_index, handles);
			if (made >= 0) return (MethodInfo)OfIndex(made);

			string name = DeclaringType!.ToString() + "::" + Name + "<";
			for (int i = 0; i != count; ++i) name += (i != 0 ? "," : "") + typeArguments[i].ToString();
			throw new NotSupportedException("'" + name + ">' is not part of the compiled program: only the instantiations of a generic method that the program calls exist. "
				+ "Publishing the program with it as reflectable keeps it (--reflect \"" + name + ">\").");
		}

		internal static string NameOf(int index)
		{
			byte* name = MethodNative.Name(index);
			return name != null ? String.CreateFromUtf8(name) : string.Empty;
		}

		internal static MethodAttributes AttributesOf(int index, MethodAttributes known)
		{
			uint flags = MethodNative.Flags(index);
			return (flags & MethodNative.FlagMember) != 0 ? (MethodAttributes)(int)(flags >> 16) : known;
		}

		/// <summary>
		/// The attributes of the method (row 0), of each parameter (rows 1..n) and the default values (row n + 1);
		/// null without any. Like in .NET, every question gets attribute objects of its own.
		/// </summary>
		private static object?[]?[]? Details(int index)
		{
			delegate*<object?[]?[]> create = MethodNative.Details(index);
			return create != null ? create() : null;
		}

		internal static object[] Row(int index, int row)
		{
			object?[]?[]? details = Details(index);
			object?[]? content = details != null ? details[row] : null;
			return content != null ? (object[])content : new object[0];
		}

		internal static object? DefaultValue(int index, int parameter)
		{
			object?[]?[]? details = Details(index);
			object?[]? defaults = details != null ? details[details.Length - 1] : null;
			return defaults != null ? defaults[parameter] : null;
		}

		/// <summary>All attributes of the method. (The attributes of one type cannot be asked for through MemberInfo; see there.)</summary>
		public override object[] GetCustomAttributes(bool inherit) => Row(_index, 0);

		public override ParameterInfo[] GetParameters()
		{
			_parameters ??= Parameters(this, _index);
			return (ParameterInfo[])_parameters.Clone();
		}

		internal static ParameterInfo[] Parameters(MethodBase member, int index)
		{
			var parameters = new ParameterInfo[MethodNative.ParameterCount(index)];
			for (int i = 0; i != parameters.Length; ++i) parameters[i] = new RuntimeParameterInfo(member, index, i);
			return parameters;
		}

		/// <summary>Whether the method has exactly these parameter types.</summary>
		internal static bool HasParameters(int index, Type[] types)
		{
			if (MethodNative.ParameterCount(index) != types.Length) return false;
			for (int i = 0; i != types.Length; ++i)
			{
				if (types[i] is null || MethodNative.ParameterType(index, i) != types[i]._handle) return false;
			}
			return true;
		}

		/// <summary>Whether two entries of the table have the same parameter types.</summary>
		internal static bool HaveSameParameters(int index, int other)
		{
			int count = MethodNative.ParameterCount(index);
			if (MethodNative.ParameterCount(other) != count) return false;
			for (int i = 0; i != count; ++i)
			{
				if (MethodNative.ParameterType(index, i) != MethodNative.ParameterType(other, i)) return false;
			}
			return true;
		}

		public override object? Invoke(object? obj, object?[]? parameters)
		{
			if (IsGenericMethodDefinition) throw new InvalidOperationException("Late bound operations cannot be performed on types or methods for which ContainsGenericParameters is true.");
			if (!IsStatic)
			{
				if (obj == null) throw new TargetException();
				if (!DeclaringType!.IsInstanceOfType(obj)) throw new TargetException("Object does not match target type.");
			}
			return Call(_index, obj, parameters);
		}

		/// <summary>Calls the generated function of an entry of the table with the arguments as the method takes them.</summary>
		internal static object? Call(int index, object? obj, object?[]? parameters)
		{
			int count = MethodNative.ParameterCount(index);
			if ((parameters != null ? parameters.Length : 0) != count) throw new TargetParameterCountException();

			// the array of the caller stays as it is
			var arguments = new object?[count];
			for (int i = 0; i != count; ++i)
			{
				arguments[i] = ConvertArgument(parameters![i], RuntimeType.FromHandle(MethodNative.ParameterType(index, i)));
			}

			delegate*<object?, object?[], object?> invoker = MethodNative.Invoker(index);
			try
			{
				return invoker(obj, arguments);
			}
			catch (Exception exception)
			{
				throw new TargetInvocationException(exception);
			}
		}

		/// <summary>The parameter types as signatures show them: "(Int32, System.String)".</summary>
		internal static string ParameterText(int index)
		{
			var text = new System.Text.StringBuilder();
			text.Append('(');
			int count = MethodNative.ParameterCount(index);
			for (int i = 0; i != count; ++i)
			{
				if (i != 0) text.Append(", ");
				text.Append(TypeText(MethodNative.ParameterType(index, i)));
			}
			return text.Append(')').ToString();
		}

		/// <summary>A type as signatures show it; "?" for one with a type parameter of a generic method in it, which .NET shows by the name of that parameter.</summary>
		internal static string TypeText(void* type) => type != null ? ParameterInfo.TypeText(RuntimeType.FromHandle(type)) : "?";

		/// <summary>The type arguments as signatures show them, "[Int32,String]", behind the name of a generic method; "[?]" without type arguments.</summary>
		private string TypeArgumentText()
		{
			uint flags = MethodNative.Flags(_index);
			if ((flags & (MethodNative.FlagGenericDefinition | MethodNative.FlagGeneric)) == 0) return string.Empty;

			int row = (flags & MethodNative.FlagGeneric) != 0 ? GenericMethodNative.Row(_index) : -1;
			var text = new System.Text.StringBuilder();
			text.Append('[');
			int count = MethodNative.TypeParameterCount(flags);
			for (int i = 0; i != count; ++i)
			{
				if (i != 0) text.Append(',');
				text.Append(row >= 0 ? RuntimeType.FromHandle(GenericMethodNative.Argument(row, i)).Name : "?");
			}
			return text.Append(']').ToString();
		}

		/// <summary>
		/// A value as a parameter or field of the type takes it, like .NET reflection converts it: null is the
		/// default value of a value type, a number or enum value is widened; anything else of another type is refused.
		/// </summary>
		internal static object? ConvertArgument(object? argument, Type type)
		{
			Type? underlying = type.NullableUnderlyingType;
			if (argument == null) return type.IsValueType && underlying == null ? ZeroedValue(type) : null;
			if ((underlying ?? type).IsInstanceOfType(argument)) return argument;

			object? widened = underlying == null ? Widen(argument, type) : null;
			if (widened == null) throw new ArgumentException("Object of type '" + argument.GetType().FullName + "' cannot be converted to type '" + type.FullName + "'.");
			return widened;
		}

		// kinds of numbers, in the order of the table below
		private const int KindBoolean = 1, KindChar = 2, KindSByte = 3, KindByte = 4, KindInt16 = 5, KindUInt16 = 6, KindInt32 = 7, KindUInt32 = 8,
			KindInt64 = 9, KindUInt64 = 10, KindSingle = 11, KindDouble = 12;

		/// <summary>For each kind, the kinds a value of it widens to (bit n: kind n). The table of .NET reflection.</summary>
		private static readonly int[] s_widenings =
		{
			0,
			1 << KindBoolean,
			1 << KindChar | 1 << KindUInt16 | 1 << KindUInt32 | 1 << KindInt32 | 1 << KindUInt64 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindSByte | 1 << KindInt16 | 1 << KindInt32 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindByte | 1 << KindChar | 1 << KindUInt16 | 1 << KindInt16 | 1 << KindUInt32 | 1 << KindInt32 | 1 << KindUInt64 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindInt16 | 1 << KindInt32 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindUInt16 | 1 << KindChar | 1 << KindUInt32 | 1 << KindInt32 | 1 << KindUInt64 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindInt32 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindUInt32 | 1 << KindUInt64 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindUInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindSingle | 1 << KindDouble,
			1 << KindDouble
		};

		/// <summary>The kind of number a type or the values of an enum are; 0 for every other type (and the numbers of native size).</summary>
		private static int NumberKind(Type type)
		{
			if (type.IsEnum) type = Enum.GetUnderlyingType(type);
			else if (!type.IsPrimitive) return 0;

			if (type == typeof(int)) return KindInt32;
			if (type == typeof(long)) return KindInt64;
			if (type == typeof(double)) return KindDouble;
			if (type == typeof(bool)) return KindBoolean;
			if (type == typeof(byte)) return KindByte;
			if (type == typeof(char)) return KindChar;
			if (type == typeof(short)) return KindInt16;
			if (type == typeof(uint)) return KindUInt32;
			if (type == typeof(ulong)) return KindUInt64;
			if (type == typeof(float)) return KindSingle;
			if (type == typeof(sbyte)) return KindSByte;
			if (type == typeof(ushort)) return KindUInt16;
			return 0;
		}

		/// <summary>The value as one of a wider type of numbers or of an enum of them, in a box; null when .NET does not convert it either.</summary>
		private static object? Widen(object value, Type target)
		{
			int from = NumberKind(value.GetType());
			int to = NumberKind(target);
			if (from == 0 || to == 0 || (s_widenings[from] & 1 << to) == 0) return null;

			bool isUnsigned = from == KindBoolean || from == KindChar || from == KindByte || from == KindUInt16 || from == KindUInt32 || from == KindUInt64;
			long bits = 0;
			double number;
			if (from == KindSingle) number = (float)value;
			else if (from == KindDouble) number = (double)value;
			else
			{
				bits = ReflectionNative.BoxedIntegerValue(value, !isUnsigned);
				number = isUnsigned ? (double)(ulong)bits : (double)bits;
			}

			// a number of 8 bytes holds every kind
			ulong memory = 0;
			void* address = &memory;
			switch (to)
			{
				case KindBoolean:
				case KindSByte:
				case KindByte:
					*(byte*)address = (byte)bits;
					break;
				case KindChar:
				case KindInt16:
				case KindUInt16:
					*(ushort*)address = (ushort)bits;
					break;
				case KindInt32:
				case KindUInt32:
					*(uint*)address = (uint)bits;
					break;
				case KindInt64:
				case KindUInt64:
					*(long*)address = bits;
					break;
				case KindSingle:
					*(float*)address = from == KindSingle ? (float)value : isUnsigned ? (float)(ulong)bits : (float)bits;
					break;
				default:
					*(double*)address = number;
					break;
			}
			return ReflectionNative.BoxBytes(target._handle, address, ReflectionNative.TypeValueSize(target._handle));
		}

		/// <summary>The default value of a value type in a box.</summary>
		private static object ZeroedValue(Type type)
		{
			int size = ReflectionNative.TypeValueSize(type._handle);
			byte* zeros = stackalloc byte[size > 0 ? size : 1];
			for (int i = 0; i < size; ++i) zeros[i] = 0;
			return ReflectionNative.BoxBytes(type._handle, zeros, size);
		}

		public override bool Equals(object? obj) => ReferenceEquals(this, obj);
		public override int GetHashCode() => _index;

		/// <summary>
		/// Like .NET: "System.String Greet(Int32, System.String)", and "Int32 Pick[Int32](Int32, Int32)" for an
		/// instantiation of a generic method. Deviation from .NET: a generic method without type arguments
		/// shows "?" where .NET shows the name of a type parameter.
		/// </summary>
		public override string ToString() => TypeText(MethodNative.ReturnType(_index)) + " " + Name + TypeArgumentText() + ParameterText(_index);
	}

	/// <summary>A constructor of a reflectable type: an entry of the table of described methods (see <see cref="MethodBase"/>).</summary>
	internal sealed unsafe class RuntimeConstructorInfo : ConstructorInfo
	{
		private readonly int _index;
		private ParameterInfo[]? _parameters;

		internal RuntimeConstructorInfo(int index)
		{
			_index = index;
		}

		internal int Index => _index;

		public override string Name => ConstructorName;
		public override Type? DeclaringType => RuntimeType.FromHandle(MethodNative.DeclaringType(_index));
		public override bool IsStatic => false;
		public override bool IsPublic => (MethodNative.Flags(_index) & MethodNative.FlagPublic) != 0;
		public override MethodAttributes Attributes => RuntimeMethodInfo.AttributesOf(_index, base.Attributes);

		public override object[] GetCustomAttributes(bool inherit) => RuntimeMethodInfo.Row(_index, 0);

		public override ParameterInfo[] GetParameters()
		{
			_parameters ??= RuntimeMethodInfo.Parameters(this, _index);
			return (ParameterInfo[])_parameters.Clone();
		}

		public override object Invoke(object?[]? parameters)
		{
			Type type = DeclaringType!;
			if (type.IsAbstract) throw new MemberAccessException("Cannot create an instance of " + type.FullName + " because it is an abstract class.");
			return RuntimeMethodInfo.Call(_index, null, parameters)!;
		}

		/// <summary>Deviation from .NET: a constructor cannot be run again on an object that exists.</summary>
		public override object? Invoke(object? obj, object?[]? parameters)
		{
			throw new NotSupportedException("Running a constructor on an existing object is not supported; ConstructorInfo.Invoke(object[]) creates one.");
		}

		public override bool Equals(object? obj) => ReferenceEquals(this, obj);
		public override int GetHashCode() => _index;

		/// <summary>Like .NET: "Void .ctor(Int32, System.String)".</summary>
		public override string ToString() => "Void .ctor" + RuntimeMethodInfo.ParameterText(_index);
	}

	internal sealed unsafe class RuntimeParameterInfo : ParameterInfo
	{
		private readonly MethodBase _method;
		private readonly int _methodIndex;
		private readonly int _position;

		internal RuntimeParameterInfo(MethodBase method, int methodIndex, int position)
		{
			_method = method;
			_methodIndex = methodIndex;
			_position = position;
		}

		private uint Flags => MethodNative.ParameterFlags(_methodIndex, _position);

		public override string? Name
		{
			get
			{
				byte* name = MethodNative.ParameterName(_methodIndex, _position);
				return name != null ? String.CreateFromUtf8(name) : null;
			}
		}

		public override Type ParameterType
		{
			get
			{
				void* type = MethodNative.ParameterType(_methodIndex, _position);
				if (type == null) throw RuntimeMethodInfo.OpenType();
				return RuntimeType.FromHandle(type);
			}
		}

		public override string ToString() => RuntimeMethodInfo.TypeText(MethodNative.ParameterType(_methodIndex, _position)) + " " + Name;

		public override int Position => _position;
		public override MemberInfo Member => _method;
		public override bool IsOptional => (Flags & MethodNative.ParameterOptional) != 0;
		public override bool HasDefaultValue => (Flags & MethodNative.ParameterHasDefault) != 0;
		public override object? DefaultValue => HasDefaultValue ? RuntimeMethodInfo.DefaultValue(_methodIndex, _position) : DBNull.Value;

		internal NullabilityState Annotation
		{
			get
			{
				uint flags = Flags;
				if ((flags & MethodNative.ParameterNullable) != 0) return NullabilityState.Nullable;
				return (flags & MethodNative.ParameterNotNull) != 0 ? NullabilityState.NotNull : NullabilityState.Unknown;
			}
		}

		public override object[] GetCustomAttributes(bool inherit) => RuntimeMethodInfo.Row(_methodIndex, _position + 1);
	}
}
