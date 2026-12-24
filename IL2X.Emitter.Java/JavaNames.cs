using System.Text;
using IL2X.Core.TypeSystem;
using Mono.Cecil;

namespace IL2X.Emitter.Java;

/// <summary>How the JVM computes with a value: the letter in the name of its instructions.</summary>
internal enum JavaKind
{
	Void,

	/// <summary>bool, char and every integer of up to 32 bits (<c>iload</c>, <c>iadd</c>).</summary>
	Int,

	/// <summary>The integers of 64 bits, and the native integers, which are 64 bits wide on this target.</summary>
	Long,
	Float,
	Double,

	/// <summary>A reference to an object or an array.</summary>
	Reference
}

/// <summary>What the messages of the Java emitter end or begin with, for whoever sorts them (the tests do).</summary>
public static class JavaDiagnostics
{
	/// <summary>The end of the message for something the target does not have yet.</summary>
	public const string NotYet = "not supported by the Java target yet";

	/// <summary>The beginning of the message for unsafe code, which the target never compiles.</summary>
	public const string Unsafe = "Unsafe code is not compiled for the Java target";
}

/// <summary>
/// Something the Java target does not compile: not yet, or never (unsafe code). The method it is in
/// becomes a method that throws, or an error with <c>--strict</c>.
/// </summary>
internal sealed class JavaNotSupportedException : Exception
{
	public JavaNotSupportedException(string what) : base(what + ": " + JavaDiagnostics.NotYet)
	{
	}

	private JavaNotSupportedException(string message, bool whole) : base(message)
	{
	}

	/// <summary>Unsafe code: what the JVM has nothing for and the target leaves out for good.</summary>
	public static JavaNotSupportedException Unsafe(string what) => new(JavaDiagnostics.Unsafe + ": " + what, whole: true);
}

/// <summary>
/// The names a program has in its class files: which class a type is, what its methods and fields are
/// called, and the descriptors the JVM knows their types by.
///
/// A type is the class its name says (<c>System.Text.StringBuilder</c> is <c>System/Text/StringBuilder</c>),
/// which is the <see cref="HomeClass"/> of its static members and of the code of its methods. A type that
/// is a class of Java (<c>[JavaClass]</c> of the core library: System.Object, System.String, the classes of
/// Java the core library uses) is that class wherever a value of it is declared (<see cref="ClassName"/>).
///
/// A name is made of the .NET name with every character a class file does not take replaced, and a name
/// that is taken gets a number: two types or two methods never share one. Names are given in the order
/// they are asked for, which is the same for the same program.
/// </summary>
internal sealed class JavaNames
{
	private const string JavaClassAttribute = "IL2X.JavaClassAttribute";
	private const string JavaSuperclassAttribute = "IL2X.JavaSuperclassAttribute";

	/// <summary>A class name longer than this is cut and ends in a number made of the whole name.</summary>
	private const int MostClassNameLength = 160;

	private readonly Dictionary<ResolvedType, string> homeClasses = [];
	private readonly HashSet<string> takenClasses = new(StringComparer.Ordinal);
	private readonly Dictionary<ResolvedType, string?> javaClasses = [];
	private readonly Dictionary<ResolvedMethod, string> methodNames = [];
	private readonly Dictionary<ResolvedType, HashSet<string>> takenMethods = [];
	private readonly Dictionary<ResolvedField, string> fieldNames = [];
	private readonly Dictionary<ResolvedType, HashSet<string>> takenFields = [];
	private readonly Dictionary<ResolvedMethod, string> slotNames = [];
	private readonly Dictionary<string, ResolvedMethod> takenInterfaceSlots = new(StringComparer.Ordinal);

	/// <summary>The class of the program's <c>main</c>, which no type of a program may be.</summary>
	public const string MainClass = "IL2X/Main";

	/// <summary>A name for a class of the jar that stands for no type, made of the name asked for.</summary>
	public string HelperClass(string name) => Unique(name, takenClasses);

	/// <summary>
	/// The types whose class has been named so far by something that needs the class: code, a field, a base
	/// class. A type that only the declaration of a slot names (<see cref="Declaring"/>) is not among them.
	/// </summary>
	public List<ResolvedType> NamedTypes => declaredOnly.Count == 0 ? [.. homeClasses.Keys] : [.. homeClasses.Keys.Where(type => !declaredOnly.Contains(type))];

	/// <summary>
	/// Set while the slots of a class are declared (JavaTypeEmitter.EmitSlots). The JVM loads no class
	/// because the descriptor of a method names it, and a slot somebody calls has its types among the used
	/// ones of the program. So a type that is named only here is one of a slot nobody calls, and it gets no
	/// class: without that, the virtual members of System.Type alone bring Assembly, FieldInfo, Stream and
	/// what their own slots name into every jar.
	/// </summary>
	public bool Declaring { get; set; }

	private readonly HashSet<ResolvedType> declaredOnly = [];

	public JavaNames()
	{
		takenClasses.Add(MainClass);
	}

	// ------------------------------------------------------------------ classes

	/// <summary>The class of Java a type marked <c>[JavaClass]</c> is, or null.</summary>
	public string? JavaClassOf(ResolvedType type)
	{
		if (!javaClasses.TryGetValue(type, out string? name))
		{
			name = AttributeText(type, JavaClassAttribute);
			javaClasses.Add(type, name);
		}
		return name;
	}

	/// <summary>The type is a class of Java: there is no class file for its objects, and it has no instance fields.</summary>
	public bool IsJavaClass(ResolvedType type) => JavaClassOf(type) != null;

	/// <summary>The class of Java a type marked <c>[JavaSuperclass]</c> derives from, or null.</summary>
	public static string? JavaSuperclassOf(ResolvedType type) => AttributeText(type, JavaSuperclassAttribute);

	private static string? AttributeText(ResolvedType type, string attributeName)
	{
		if (type.Definition is not { HasCustomAttributes: true } definition) return null;
		foreach (var attribute in definition.CustomAttributes)
		{
			if (attribute.AttributeType.FullName == attributeName && attribute.ConstructorArguments.Count == 1) return attribute.ConstructorArguments[0].Value as string;
		}
		return null;
	}

	/// <summary>The class a variable of the type is declared as: the class of Java for a <c>[JavaClass]</c> type, the class of the type otherwise.</summary>
	public string ClassName(ResolvedType type)
	{
		type = Referent(type);
		return JavaClassOf(type) ?? HomeClass(type);
	}

	/// <summary>
	/// The struct a reference to a struct names, and any other type itself. A reference to a place of a
	/// struct type (<c>ref S</c>, the <c>this</c> of a method of a struct) is the object that place holds.
	/// </summary>
	public static ResolvedType Referent(ResolvedType type)
	{
		return type.Kind == ResolvedTypeKind.ByRef && type.ElementType is { Kind: ResolvedTypeKind.Struct } named ? named : type;
	}

	/// <summary>The class that holds the static fields of a type and the code of its methods.</summary>
	public string HomeClass(ResolvedType type)
	{
		if (homeClasses.TryGetValue(type, out string? name))
		{
			if (!Declaring && declaredOnly.Count != 0) declaredOnly.Remove(type);
			return name;
		}
		if ((type.Definition ?? type.GenericDefinition) is not { } definition) throw new InvalidOperationException($"'{type.FullName}' has no class");
		if (Declaring) declaredOnly.Add(type);

		// the namespace is the one of the outermost type; a nested type is Outer$Inner, as Java names its own
		var chain = new List<TypeDefinition>();
		for (var current = definition; current != null; current = current.DeclaringType) chain.Insert(0, current);

		var text = new StringBuilder();
		string @namespace = chain[0].Namespace;
		if (@namespace.Length != 0)
		{
			foreach (string part in @namespace.Split('.')) text.Append(Clean(part)).Append('/');
		}
		for (int i = 0; i < chain.Count; ++i)
		{
			if (i != 0) text.Append('$');
			text.Append(Clean(WithoutArity(chain[i].Name)));
		}
		foreach (var argument in type.GenericArguments) text.Append('$').Append(ShortName(argument));

		name = text.ToString();
		if (name.Length > MostClassNameLength) name = name[..MostClassNameLength] + "$" + Hash(type.FullName).ToString("x8");
		name = Unique(name, takenClasses);
		homeClasses.Add(type, name);
		return name;
	}

	/// <summary>A type as part of the name of a generic class: its own name without its namespace.</summary>
	private static string ShortName(ResolvedType type)
	{
		switch (type.Kind)
		{
			case ResolvedTypeKind.Array: return ShortName(type.ElementType!) + (type.ArrayRank > 1 ? "Array" + type.ArrayRank : "Array");
			case ResolvedTypeKind.Pointer: return ShortName(type.ElementType!) + "Pointer";
			case ResolvedTypeKind.ByRef: return ShortName(type.ElementType!) + "Ref";
			case ResolvedTypeKind.FunctionPointer: return "Function";
		}
		if ((type.Definition ?? type.GenericDefinition) is not { } definition) return Clean(type.FullName);

		var text = new StringBuilder(Clean(WithoutArity(definition.Name)));
		foreach (var argument in type.GenericArguments) text.Append('$').Append(ShortName(argument));
		return text.ToString();
	}

	private static string WithoutArity(string name)
	{
		int tick = name.IndexOf('`');
		return tick < 0 ? name : name[..tick];
	}

	/// <summary>Letters, digits and '_' stay; every other character becomes '_'.</summary>
	private static string Clean(string name)
	{
		StringBuilder? text = null;
		for (int i = 0; i < name.Length; ++i)
		{
			char c = name[i];
			bool fits = c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_';
			if (fits)
			{
				text?.Append(c);
				continue;
			}
			text ??= new StringBuilder(name, 0, i, name.Length);
			text.Append('_');
		}
		string cleaned = text?.ToString() ?? name;
		return cleaned.Length == 0 ? "_" : cleaned;
	}

	private static string Unique(string name, HashSet<string> taken)
	{
		if (taken.Add(name)) return name;
		for (int number = 2; ; ++number)
		{
			string numbered = name + "$" + number;
			if (taken.Add(numbered)) return numbered;
		}
	}

	private static uint Hash(string text)
	{
		uint hash = 2166136261;
		foreach (char c in text) hash = (hash ^ c) * 16777619;
		return hash;
	}

	// ------------------------------------------------------------------ types of values

	/// <summary>
	/// The descriptor of a value of the type where the program computes with it: a variable, a parameter,
	/// the result of a method. A byte is an int there, with a value of 0 to 255. The JVM has only a signed
	/// byte, takes a parameter and a result that is declared as one for a number of -128 to 127, and cuts
	/// a result to that.
	/// </summary>
	public string Descriptor(ResolvedType type)
	{
		return Underlying(type).Kind == ResolvedTypeKind.Byte ? "I" : FieldDescriptor(type);
	}

	/// <summary>
	/// An interface arrays implement in .NET (IEnumerable&lt;T&gt;, IList&lt;T&gt; and their like). An array
	/// of the JVM implements none of them, so a value of such an interface can be an array: a call through
	/// the interface, a type test and a cast ask for that (JavaMethodEmitter.InvokeInterface), and an array
	/// with elements of such an interface is an array of <c>java.lang.Object</c> to the JVM, which would
	/// refuse to store an array in any other.
	///
	/// The same holds for the interfaces System.String implements: a string is an object of
	/// <c>java.lang.String</c>, which implements no interface of the jar either.
	/// </summary>
	public static bool IsArrayInterface(ResolvedType type)
	{
		if (!type.IsInterface || type.Definition is not { } definition) return false;
		return definition.Namespace switch
		{
			"System.Collections.Generic" => definition.Name is "IEnumerable`1" or "ICollection`1" or "IList`1" or "IReadOnlyCollection`1" or "IReadOnlyList`1",
			"System.Collections" => definition.Name is "IEnumerable" or "ICollection" or "IList" or "IStructuralComparable" or "IStructuralEquatable",
			"System" => definition.Name is "ICloneable" or "IComparable" or "IComparable`1" or "IEquatable`1" or "IConvertible",
			_ => false
		};
	}

	/// <summary>
	/// The descriptor of a value of the type where it is stored: a field, an element of an array. A byte is
	/// the signed byte of the JVM there, with the same bits, and whoever reads it makes it 0 to 255 again.
	/// </summary>
	public string FieldDescriptor(ResolvedType type)
	{
		switch (type.Kind)
		{
			case ResolvedTypeKind.Void: return "V";
			case ResolvedTypeKind.Boolean: return "Z";
			case ResolvedTypeKind.Char or ResolvedTypeKind.UInt16: return "C";
			case ResolvedTypeKind.SByte or ResolvedTypeKind.Byte: return "B";
			case ResolvedTypeKind.Int16: return "S";
			case ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32: return "I";
			case ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr: return "J";
			case ResolvedTypeKind.Single: return "F";
			case ResolvedTypeKind.Double: return "D";
			case ResolvedTypeKind.Enum: return FieldDescriptor(type.ElementType!);
			case ResolvedTypeKind.Class or ResolvedTypeKind.Interface or ResolvedTypeKind.Struct: return "L" + ClassName(type) + ";";
			case ResolvedTypeKind.Array when type.IsSZArray: return IsArrayInterface(type.ElementType!) ? "[Ljava/lang/Object;" : "[" + FieldDescriptor(type.ElementType!);

			// an array of several dimensions is an object of one class of the core library, whatever its elements are
			case ResolvedTypeKind.Array: return "L" + MultiArrayClass + ";";
			case ResolvedTypeKind.ByRef when type.ElementType is { Kind: ResolvedTypeKind.Struct } named: return FieldDescriptor(named);
			case ResolvedTypeKind.ByRef when type.ElementType is { IsPointerLike: false } named: return "L" + JavaRefs.ClassOf(KindOf(named)) + ";";

			// the address of a method is an object that calls it (JavaMethodEmitter.RequireFunction)
			case ResolvedTypeKind.FunctionPointer: return "LIL2X/Function;";

			// what the target has no values of yet; code that uses one is refused where it is written
			case ResolvedTypeKind.Pointer: return "J";
			default: return "Ljava/lang/Object;";
		}
	}

	/// <summary>
	/// The class of the core library an array of more than one dimension is an object of
	/// (IL2X.Runtime.MultiArray): the JVM has arrays of one dimension only.
	/// </summary>
	public const string MultiArrayClass = "IL2X/Runtime/MultiArray";

	/// <summary>The array of the JVM that holds the elements of an array type: the type itself for T[], the row of all elements for T[,].</summary>
	public string DataDescriptor(ResolvedType arrayType)
	{
		return IsArrayInterface(arrayType.ElementType!) ? "[Ljava/lang/Object;" : "[" + FieldDescriptor(arrayType.ElementType!);
	}

	/// <summary>What <c>instanceof</c> and <c>checkcast</c> name for the objects of an array type or a class.</summary>
	public string ObjectClass(ResolvedType type)
	{
		if (!type.IsArray) return ClassName(type);
		return type.IsSZArray ? FieldDescriptor(type) : MultiArrayClass;
	}

	/// <summary>The type an enum is stored as; any other type itself.</summary>
	public static ResolvedType Underlying(ResolvedType type) => type.Kind == ResolvedTypeKind.Enum ? type.ElementType! : type;

	public static JavaKind KindOf(ResolvedType type) => type.Kind switch
	{
		ResolvedTypeKind.Void => JavaKind.Void,
		ResolvedTypeKind.Boolean or ResolvedTypeKind.Char or ResolvedTypeKind.SByte or ResolvedTypeKind.Byte or ResolvedTypeKind.Int16
			or ResolvedTypeKind.UInt16 or ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 => JavaKind.Int,
		ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr => JavaKind.Long,
		ResolvedTypeKind.Single => JavaKind.Float,
		ResolvedTypeKind.Double => JavaKind.Double,
		ResolvedTypeKind.Enum => KindOf(type.ElementType!),
		ResolvedTypeKind.Pointer => JavaKind.Long,
		_ => JavaKind.Reference
	};

	/// <summary>
	/// The object of an instance method of this type is passed as its value, not as a reference to a
	/// variable: the primitive types and the enums, whose methods never change the value they are called on.
	/// </summary>
	public static bool PassesThisByValue(ResolvedType type) => type.IsPrimitive || type.Kind == ResolvedTypeKind.Enum;

	// ------------------------------------------------------------------ methods

	/// <summary>
	/// The descriptor of the static method that holds the code of a method. An instance method takes its
	/// object as the first parameter.
	/// </summary>
	public string MethodDescriptor(ResolvedMethod method)
	{
		var text = new StringBuilder("(");
		if (!method.IsStatic) text.Append(Descriptor(method.DeclaringType));
		foreach (var parameter in method.ParameterTypes) text.Append(Descriptor(parameter));
		return text.Append(')').Append(Descriptor(method.ReturnType)).ToString();
	}

	/// <summary>The descriptor of a method as it is called on an object (a virtual method, a method of an interface): without the object.</summary>
	public string SlotDescriptor(ResolvedMethod method)
	{
		var text = new StringBuilder("(");
		foreach (var parameter in method.ParameterTypes) text.Append(Descriptor(parameter));
		return text.Append(')').Append(Descriptor(method.ReturnType)).ToString();
	}

	/// <summary>The name of the static method that holds the code of a method, in the <see cref="HomeClass"/> of its type.</summary>
	public string MethodName(ResolvedMethod method)
	{
		if (methodNames.TryGetValue(method, out string? name)) return name;

		if (method.IsStaticConstructor)
		{
			name = "<clinit>";
		}
		else
		{
			var text = new StringBuilder(method.IsConstructor ? "$ctor" : Clean(method.Name));
			foreach (var argument in method.GenericArguments) text.Append('$').Append(ShortName(argument));

			// two methods of .NET can have the same types for the JVM (an int and a uint are both an int there)
			if (!takenMethods.TryGetValue(method.DeclaringType, out var taken)) takenMethods.Add(method.DeclaringType, taken = new HashSet<string>(StringComparer.Ordinal));
			string descriptor = MethodDescriptor(method);
			name = text.ToString();
			if (!taken.Add(name + descriptor))
			{
				for (int number = 2; ; ++number)
				{
					string numbered = name + "$" + number;
					if (!taken.Add(numbered + descriptor)) continue;
					name = numbered;
					break;
				}
			}
		}

		methodNames.Add(method, name);
		return name;
	}

	/// <summary>
	/// The name a virtual method or a method of an interface is called by on an object: the name of the
	/// method that introduced the slot, with the number of the slot, or with the interface in front of it.
	/// Every class that implements the slot has a method of that name which calls its implementation. A
	/// method of a class of Java has the name Java gives it (<c>toString</c>).
	/// </summary>
	/// <summary>The method of a class with a finalizer that runs the finalizer of the object.</summary>
	public const string FinalizeMethod = "$finalize";

	/// <summary>The method is System.Object.Finalize, which a finalizer (~T) overrides.</summary>
	public static bool IsFinalize(ResolvedMethod declaration) =>
		declaration.Name == "Finalize" && declaration.ParameterTypes.Count == 0 && declaration.DeclaringType.FullName == "System.Object";

	public string SlotName(ResolvedMethod declaration)
	{
		if (slotNames.TryGetValue(declaration, out string? name)) return name;

		if (declaration.GetNativeExtern(NativeTarget.Java) is { } native && IsJavaClass(declaration.DeclaringType))
		{
			name = native.Name;
		}
		else if (IsFinalize(declaration))
		{
			// the one method of the interface every class with a finalizer implements (JavaEmitState.Finalizers)
			name = FinalizeMethod;
		}
		else if (declaration.DeclaringType.IsInterface)
		{
			string owner = HomeClass(declaration.DeclaringType);
			string candidate = owner[(owner.LastIndexOf('/') + 1)..] + "$" + Clean(declaration.Name);
			string descriptor = SlotDescriptor(declaration);
			name = candidate;
			for (int number = 2; !takenInterfaceSlots.TryAdd(name + descriptor, declaration); ++number) name = candidate + "$" + number;
		}
		else
		{
			name = Clean(declaration.Name) + "$v" + declaration.VTableSlot;
		}

		slotNames.Add(declaration, name);
		return name;
	}

	// ------------------------------------------------------------------ fields

	/// <summary>The field is declared <c>volatile</c>, and is a volatile field of the JVM.</summary>
	public static bool IsVolatile(ResolvedField field)
	{
		return field.Definition.FieldType is Mono.Cecil.RequiredModifierType { ModifierType.FullName: "System.Runtime.CompilerServices.IsVolatile" };
	}

	/// <summary>
	/// The descriptor of the field of the JVM that holds an instance field. It is that of the type of the
	/// field, but for the one field of an inline array ([InlineArray(N)]), which is an array of N of them.
	/// </summary>
	public string StoredDescriptor(ResolvedField field)
	{
		return field.DeclaringType.InlineArrayLength > 0 && !field.IsStatic
			? FieldDescriptor(field.DeclaringType.Context.GetArrayType(field.FieldType))
			: FieldDescriptor(field.FieldType);
	}

	public string FieldName(ResolvedField field)
	{
		if (fieldNames.TryGetValue(field, out string? name)) return name;
		if (!takenFields.TryGetValue(field.DeclaringType, out var taken)) takenFields.Add(field.DeclaringType, taken = new HashSet<string>(StringComparer.Ordinal));
		name = Unique(Clean(field.Name), taken);
		fieldNames.Add(field, name);
		return name;
	}
}
