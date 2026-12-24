using IL2X;
using IL2X.Java.Lang;
using IL2X.Java.Util;

namespace System
{
	/// <summary>
	/// A type of the program.
	///
	/// Deviations from .NET: a Type knows the name of the type, what kind of type it is, its base type, its
	/// interfaces, the element type of an array and the members of an enum. There is no way to list or invoke
	/// fields, properties, methods or constructors, to read custom attributes or to find a type by its name.
	/// <see cref="FullName"/> writes generic arguments like the compiler names them
	/// (<c>System.Collections.Generic.List`1[System.Int32]</c>, without assembly names).
	///
	/// <c>typeof(A) == typeof(B)</c> (and <c>!=</c>) is evaluated by the compiler when both sides are typeof
	/// expressions, where both types are known even in generic code. The same is true for
	/// <c>typeof(T).IsValueType</c>.
	/// </summary>
	public abstract partial class Type : System.Reflection.MemberInfo
	{
		public static readonly Type[] EmptyTypes = new Type[0];

		/// <summary>The number of the type: the number of its line in the type table of the jar. -1 for a class of Java the program has no type for.</summary>
		internal int _handle = -1;

		internal Type() { }

		[RuntimeIntrinsic(RuntimeIntrinsics.TypeFromHandle)]
		public static Type GetTypeFromHandle(RuntimeTypeHandle handle) => handle._type!;

		[RuntimeIntrinsic(RuntimeIntrinsics.TypeEquals)]
		public static bool operator ==(Type? left, Type? right) => ReferenceEquals(left, right);

		[RuntimeIntrinsic(RuntimeIntrinsics.TypeNotEquals)]
		public static bool operator !=(Type? left, Type? right) => !ReferenceEquals(left, right);

		public RuntimeTypeHandle TypeHandle => new RuntimeTypeHandle(this);

		/// <summary>The name with namespace, enclosing types and generic arguments.</summary>
		// What a member of this class is in .NET (virtual or not) it is here too: a program that was compiled
		// against another core library calls a member that is not virtual there without looking at the object.
		public string FullName => FullNameCore;
		internal abstract string FullNameCore { get; }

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

		internal abstract int Flags { get; }

		public bool IsValueType
		{
			[RuntimeIntrinsic(RuntimeIntrinsics.TypeIsValueType)]
			get => (Flags & RuntimeType.FlagValueType) != 0;
		}

		public bool IsEnum => (Flags & RuntimeType.FlagEnum) != 0;
		public bool IsInterface => (Flags & RuntimeType.FlagInterface) != 0;
		public bool IsArray => (Flags & RuntimeType.FlagArray) != 0;
		public bool IsAbstract => (Flags & (RuntimeType.FlagAbstract | RuntimeType.FlagInterface)) != 0;
		public bool IsClass => (Flags & (RuntimeType.FlagValueType | RuntimeType.FlagInterface)) == 0;
		public bool IsSealed => (Flags & RuntimeType.FlagSealed) != 0;
		public bool IsPrimitive => (Flags & RuntimeType.FlagPrimitive) != 0;
		public bool IsSZArray => IsArray && GetArrayRank() == 1;
		public bool IsVariableBoundArray => IsArray && GetArrayRank() != 1;
		public bool IsByRef => false;
		public bool IsPointer => false;
		public bool HasElementType => IsArray;

		public Type? BaseType => BaseTypeCore;
		internal abstract Type? BaseTypeCore { get; }

		/// <summary>The type of the elements of an array type; null for every other type.</summary>
		public Type? GetElementType() => ElementTypeCore;
		internal abstract Type? ElementTypeCore { get; }

		public Type[] GetInterfaces() => InterfacesCore();
		internal abstract Type[] InterfacesCore();

		/// <summary>Objects of this type can be used through the interface: the type implements it, or an interface of the type can stand for it (variance).</summary>
		internal abstract bool Implements(Type interfaceType);

		/// <summary>The T of a Nullable&lt;T&gt;; null for every other type.</summary>
		internal abstract Type? NullableUnderlyingType { get; }

		public Type UnderlyingSystemType => this;

		public int GetArrayRank()
		{
			if (!IsArray) throw new ArgumentException("Must be an array type.");

			// the name of an array type ends in its dimensions: [] or [,]
			string name = FullName ?? string.Empty;
			int rank = 1;
			for (int i = name.Length - 2; i > 0 && name[i] == ','; --i) ++rank;
			return rank;
		}

		public bool IsSubclassOf(Type c)
		{
			if (c is null) throw new ArgumentNullException("c");
			for (Type? type = BaseType; type is not null; type = type.BaseType)
			{
				if (ReferenceEquals(type, c)) return true;
			}
			return false;
		}

		/// <summary>
		/// A value of the other type can be assigned to a variable of this one. Deviation from .NET: variance
		/// of delegates is not looked at.
		/// </summary>
		public bool IsAssignableFrom(Type? c)
		{
			if (c is null) return false;
			if (ReferenceEquals(c, this)) return true;
			if (IsInterface) return c.Implements(this);
			if (IsArray && c.IsArray)
			{
				if (GetArrayRank() != c.GetArrayRank()) return false;
				Type from = c.GetElementType()!, to = GetElementType()!;
				return !from.IsValueType && !to.IsValueType && to.IsAssignableFrom(from);
			}
			return c.IsSubclassOf(this) || (c.IsInterface && FullName == "System.Object");
		}

		public bool IsAssignableTo(Type? targetType) => targetType is not null && targetType.IsAssignableFrom(this);

		public bool IsInstanceOfType(object? o) => o is not null && IsAssignableFrom(o.GetType());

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

		public Type GetEnumUnderlyingType() => EnumUnderlyingTypeCore();
		public string[] GetEnumNames() => EnumNamesCore();
		public Array GetEnumValues() => EnumValuesCore();
		internal abstract Type EnumUnderlyingTypeCore();
		internal abstract string[] EnumNamesCore();
		internal abstract Array EnumValuesCore();

		public string? GetEnumName(object value) => Enum.GetName(this, value);
		public bool IsEnumDefined(object value) => Enum.IsDefined(this, value);

		public override bool Equals(object? o) => ReferenceEquals(this, o);
		public bool Equals(Type? o) => ReferenceEquals(this, o);
		public override int GetHashCode() => JavaSystem.IdentityHashCode(this);
		public override string ToString() => FullName;
	}

	/// <summary>
	/// The one kind of Type there is. What it knows was written by the compiler: a text with a line for each
	/// type (the class <c>IL2X/Types</c> of the jar), read when the first Type is asked for. The number of a
	/// type is the number of its line.
	/// </summary>
	internal sealed class RuntimeType : System.Reflection.TypeInfo
	{
		// the flags of a type, as the compiler writes them (JavaTypeTable)
		internal const int FlagEnumFlags = 0x1, FlagValueType = 0x2, FlagInterface = 0x4, FlagArray = 0x8, FlagEnum = 0x10, FlagAbstract = 0x20,
			FlagGeneric = 0x40, FlagPrimitive = 0x80, FlagNullable = 0x100, FlagSealed = 0x400, FlagGenericDefinition = 0x800;

		// What only a program that finds types and members at run time is told. Described: the type is found by
		// a name, as an instantiation of a generic type or as an array type. The others: the class
		// IL2X/Reflection of the jar has code for the type (see the classes of IL2X.Runtime that read them).
		internal const int FlagDescribed = 0x1000, FlagActivator = 0x2000, FlagInitializer = 0x4000, FlagMembers = 0x8000, FlagFieldGetter = 0x10000,
			FlagFieldSetter = 0x20000, FlagAttributes = 0x40000, FlagCreated = 0x80000;

		// The fields of a line, which are separated by tabs. A line ends with its last field that is not empty,
		// and only a program that asks for them at run time has the ones behind the variants: the generic
		// parts, the assembly, the fields, the methods, the properties, the events, the GUID and the class
		// of Java with the static constructor (JavaTypeTable of the compiler says what each holds).
		internal const int JavaNameField = 0, FullNameField = 1, FlagsField = 2, BaseField = 3, ElementField = 4, InterfacesField = 5, EnumNamesField = 6, EnumValuesField = 7, VariantsField = 8,
			GenericField = 9, AssemblyField = 10, FieldsField = 11, MethodsField = 12, PropertiesField = 13, EventsField = 14, GuidField = 15, HomeField = 16, FieldCount = 17;

		private static string[]? s_lines;
		private static RuntimeType?[]? s_types;

		/// <summary>The number of a type, by the name of the class of Java its objects have.</summary>
		private static HashMap? s_numbers;

		/// <summary>The types of objects whose class no type of the program has, by the name of the class.</summary>
		private static HashMap? s_others;

		private readonly string[] _fields;

		/// <summary>The line of the type in the table; -1 for a class of Java the program has no type for.</summary>
		private readonly int _number;
		private readonly string _fullName;
		private readonly int _flags;
		private Type[]? _interfaces;
		private string[]? _enumNames;
		private long[]? _enumValues;

		[NativeExtern(NativeTarget.Java, "IL2X/Types.data()[Ljava/lang/String;")]
		private static extern string[] Data();

		private static void Load()
		{
			string text = string.Concat(Data());
			int count = 0;
			for (int i = 0; i != text.Length; ++i)
			{
				if (text[i] == '\n') ++count;
			}

			string[] lines = new string[count];
			var numbers = new HashMap();
			int start = 0;
			for (int i = 0; i != count; ++i)
			{
				int end = text.IndexOf('\n', start);
				string line = text.Substring(start, end - start);
				lines[i] = line;
				start = end + 1;

				int tab = line.IndexOf('\t');
				if (tab > 0) numbers.Put(line.Substring(0, tab), i);
			}

			s_numbers = numbers;
			s_others = new HashMap();
			s_types = new RuntimeType?[count];
			s_lines = lines;
		}

		/// <summary>The type with a number: what <c>typeof</c> is compiled to.</summary>
		internal static RuntimeType FromHandle(int number)
		{
			if (s_lines == null) Load();
			RuntimeType? type = s_types![number];
			if (type == null)
			{
				type = new RuntimeType(Split(s_lines![number]), number);
				s_types[number] = type;
			}
			return type;
		}

		/// <summary>The type of an object.</summary>
		internal static Type Of(object value)
		{
			if (s_lines == null) Load();
			// an array of several dimensions is named by the array with its elements and their number (JavaTypeTable)
			string name = value is IL2X.Runtime.MultiArray multi ? Class.Of(multi.Data).GetName() + "," + multi.Lengths.Length.ToString() : Class.Of(value).GetName();
			object? number = s_numbers!.Get(name);
			if (number != null) return FromHandle((int)number);

			// an object of a class of Java the program has no type for: a class of that name
			object? known = s_others!.Get(name);
			if (known != null) return (Type)known;
			var other = new RuntimeType(Split(name + "\t" + name + "\t0\t-1\t-1"), -1);
			s_others.Put(name, other);
			return other;
		}

		private static string[] Split(string line)
		{
			// the fields a line does not have are empty
			string[] fields = new string[FieldCount];
			int start = 0;
			for (int i = 0; i != fields.Length; ++i)
			{
				if (start > line.Length)
				{
					fields[i] = string.Empty;
					continue;
				}
				int end = line.IndexOf('\t', start);
				if (end < 0) end = line.Length;
				fields[i] = line.Substring(start, end - start);
				start = end + 1;
			}
			return fields;
		}

		private static long Number(string text, int start, int end)
		{
			bool negative = text[start] == '-';
			long value = 0;
			for (int i = negative ? start + 1 : start; i != end; ++i) value = value * 10 - (text[i] - '0');
			return negative ? value : -value;
		}

		private static int Count(string list)
		{
			if (list.Length == 0) return 0;
			int count = 1;
			for (int i = 0; i != list.Length; ++i)
			{
				if (list[i] == ',') ++count;
			}
			return count;
		}

		private RuntimeType(string[] fields, int number)
		{
			_fields = fields;
			_number = number;
			_handle = number;
			_fullName = fields[FullNameField];
			_flags = (int)Number(fields[FlagsField], 0, fields[FlagsField].Length);
		}

		private Type? Named(int field)
		{
			string text = _fields[field];
			int number = (int)Number(text, 0, text.Length);
			return number < 0 ? null : FromHandle(number);
		}

		internal override string FullNameCore => _fullName;
		internal override int Flags => _flags;

		/// <summary>The number of types the table has.</summary>
		internal static int TypeCount
		{
			get
			{
				if (s_lines == null) Load();
				return s_lines!.Length;
			}
		}

		/// <summary>A field of the line of the type, as the compiler wrote it.</summary>
		internal string Cell(int field) => _fields[field];

		private int[]?[]? _numbers;
		private string[][]?[]? _rows;

		/// <summary>The numbers of a field that is a list of numbers with commas.</summary>
		internal int[] Numbers(int field)
		{
			int[]?[] all = _numbers ??= new int[FieldCount][];
			return all[field] ??= IL2X.Runtime.TableText.Ints(_fields[field]);
		}

		/// <summary>The two numbers of a field of the form <c>first:count</c>; none for an empty field.</summary>
		internal int[] Pair(int field)
		{
			int[]?[] all = _numbers ??= new int[FieldCount][];
			int[]? pair = all[field];
			if (pair == null)
			{
				string[] parts = IL2X.Runtime.TableText.Split(_fields[field], ':');
				pair = new int[parts.Length];
				for (int i = 0; i != parts.Length; ++i) pair[i] = IL2X.Runtime.TableText.Int(parts[i]);
				all[field] = pair;
			}
			return pair;
		}

		/// <summary>The members of a field that is a list of members with commas, each with its parts, which colons separate.</summary>
		internal string[][] Rows(int field)
		{
			string[][]?[] all = _rows ??= new string[FieldCount][][];
			string[][]? rows = all[field];
			if (rows == null)
			{
				string[] members = IL2X.Runtime.TableText.Split(_fields[field], ',');
				rows = new string[members.Length][];
				for (int i = 0; i != members.Length; ++i) rows[i] = IL2X.Runtime.TableText.Split(members[i], ':');
				all[field] = rows;
			}
			return rows;
		}

		/// <summary>
		/// A new object of the class of Java the objects of the type have, with every field zero: for a value
		/// type, a box. Null when the jar has no such class, which is so for a type the program neither
		/// creates objects of nor boxes or unboxes.
		/// </summary>
		internal object? NewObject()
		{
			string name = _fields[JavaNameField];
			if (name.Length == 0 || name[0] == '[') return null;
			try
			{
				return Class.ForName(name).NewInstance();
			}
			catch (Exception)
			{
				return null;
			}
		}
		internal bool IsFlagsEnum => (_flags & FlagEnumFlags) != 0;

		internal override Type? BaseTypeCore => Named(BaseField);
		internal override Type? ElementTypeCore => IsArray ? Named(ElementField) : null;
		internal override Type? NullableUnderlyingType => (_flags & FlagNullable) != 0 ? Named(ElementField) : null;

		internal override bool Implements(Type interfaceType)
		{
			if (interfaceType is not RuntimeType other) return false;
			return Lists(_fields[InterfacesField], other._number) || Lists(_fields[VariantsField], other._number);
		}

		/// <summary>The list of numbers has the number.</summary>
		private static bool Lists(string list, int number)
		{
			int start = 0;
			while (start < list.Length)
			{
				int end = list.IndexOf(',', start);
				if (end < 0) end = list.Length;
				if (Number(list, start, end) == number) return true;
				start = end + 1;
			}
			return false;
		}

		internal override Type[] InterfacesCore()
		{
			Type[]? interfaces = _interfaces;
			if (interfaces == null)
			{
				string list = _fields[InterfacesField];
				interfaces = new Type[Count(list)];
				int start = 0;
				for (int i = 0; i != interfaces.Length; ++i)
				{
					int end = list.IndexOf(',', start);
					if (end < 0) end = list.Length;
					interfaces[i] = FromHandle((int)Number(list, start, end));
					start = end + 1;
				}
				_interfaces = interfaces;
			}
			return interfaces.Length == 0 ? interfaces : (Type[])interfaces.Clone();
		}

		private void RequireEnum()
		{
			if (!IsEnum) throw new ArgumentException("Type provided must be an Enum.", "enumType");
		}

		internal override Type EnumUnderlyingTypeCore()
		{
			RequireEnum();
			return Named(ElementField)!;
		}

		/// <summary>The names of the members of an enum, in the order of their values as unsigned numbers.</summary>
		internal string[] EnumNames
		{
			get
			{
				string[]? names = _enumNames;
				if (names == null)
				{
					string list = _fields[EnumNamesField];
					names = new string[Count(list)];
					int start = 0;
					for (int i = 0; i != names.Length; ++i)
					{
						int end = list.IndexOf(',', start);
						if (end < 0) end = list.Length;
						names[i] = list.Substring(start, end - start);
						start = end + 1;
					}
					_enumNames = names;
				}
				return names;
			}
		}

		/// <summary>The values of the members of an enum, each as 64 bits, in the order of <see cref="EnumNames"/>.</summary>
		internal long[] EnumValues
		{
			get
			{
				long[]? values = _enumValues;
				if (values == null)
				{
					string list = _fields[EnumValuesField];
					values = new long[Count(list)];
					int start = 0;
					for (int i = 0; i != values.Length; ++i)
					{
						int end = list.IndexOf(',', start);
						if (end < 0) end = list.Length;
						values[i] = Number(list, start, end);
						start = end + 1;
					}
					_enumValues = values;
				}
				return values;
			}
		}

		internal override string[] EnumNamesCore()
		{
			RequireEnum();
			return (string[])EnumNames.Clone();
		}

		/// <summary>An array of the enum type with the values of its members: to the JVM, an array of the type the enum is stored as.</summary>
		internal override Array EnumValuesCore()
		{
			RequireEnum();
			long[] values = EnumValues;
			int count = values.Length;
			switch (Named(ElementField)!.FullName)
			{
				case "System.SByte":
				case "System.Byte":
				{
					byte[] array = new byte[count];
					for (int i = 0; i != count; ++i) array[i] = (byte)values[i];
					return array;
				}
				case "System.Int16":
				{
					short[] array = new short[count];
					for (int i = 0; i != count; ++i) array[i] = (short)values[i];
					return array;
				}
				case "System.UInt16":
				case "System.Char":
				{
					char[] array = new char[count];
					for (int i = 0; i != count; ++i) array[i] = (char)values[i];
					return array;
				}
				case "System.Int32":
				case "System.UInt32":
				{
					int[] array = new int[count];
					for (int i = 0; i != count; ++i) array[i] = (int)values[i];
					return array;
				}
				default:
					return (long[])values.Clone();
			}
		}
	}

	/// <summary>What <c>ldtoken</c> of a type gives: the type.</summary>
	public struct RuntimeTypeHandle
	{
		internal readonly Type? _type;

		internal RuntimeTypeHandle(Type type)
		{
			_type = type;
		}
	}

	public struct RuntimeFieldHandle
	{
	}
}
