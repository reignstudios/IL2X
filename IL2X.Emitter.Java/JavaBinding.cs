using System.Text;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.Java;

internal enum JavaBindingKind
{
	/// <summary>A static method. An instance member passes its object as the first argument.</summary>
	Static,

	/// <summary>A method of a class, called on the object: the object of an instance member, the first argument otherwise.</summary>
	Virtual,

	/// <summary>The same for a method of an interface.</summary>
	Interface,

	/// <summary>A constructor: the object is created and is the result.</summary>
	New,
	GetStatic,
	PutStatic,
	GetField,
	PutField,

	/// <summary>
	/// The instruction that takes the monitor of the first argument, where the call stands: the JVM gives a
	/// monitor back when the method that took it returns. A second argument is a <c>ref bool</c> that is set
	/// to true behind it.
	/// </summary>
	MonitorEnter,

	/// <summary>The instruction that gives the monitor of the argument back.</summary>
	MonitorExit,

	/// <summary>
	/// No member of Java: a member of .NET that only unsafe code has a use for (the methods of Unsafe and
	/// Marshal, native memory). A program that calls one has unsafe code, which the target does not compile.
	/// </summary>
	Unsafe,

	/// <summary>
	/// The unbox instruction of IL as a method (Unsafe.Unbox): a reference to the value in the box, which
	/// the instruction gives a program of this target too. The type argument of the method is the type of the value.
	/// </summary>
	Unbox,

	/// <summary>
	/// The array a reference leads into (JavaRefs.ArrayMethod of the object of the reference): null for a
	/// reference to anything but an element of an array, and for a reference to a struct, which is the object of the struct.
	/// </summary>
	RefArray,

	/// <summary>The index of the element such a reference leads to, 0 where <see cref="RefArray"/> gives null.</summary>
	RefIndex
}

/// <summary>
/// What a method of the core library marked <c>[NativeExtern(NativeTarget.Java, "...")]</c> is to the JVM
/// (IL2X/JavaClassAttribute.cs of IL2X.CoreLib.Java says how the text is read).
/// </summary>
internal sealed class JavaBinding
{
	private JavaBinding(JavaBindingKind kind, string owner, string name, string descriptor, bool takesObject)
	{
		Kind = kind;
		Owner = owner;
		Name = name;
		Descriptor = descriptor;
		TakesObject = takesObject;
	}

	public JavaBindingKind Kind { get; }

	/// <summary>The class of Java.</summary>
	public string Owner { get; }

	/// <summary>The method or the field.</summary>
	public string Name { get; }

	/// <summary>
	/// The method descriptor, or the field descriptor of a field. Where the text of the attribute has none,
	/// it is made of the types of the method as they are stored (a byte is the byte of Java).
	/// </summary>
	public string Descriptor { get; }

	/// <summary>The first argument of the call is the object the JVM instruction works on; the descriptor does not name it.</summary>
	public bool TakesObject { get; }

	public static JavaBinding Parse(JavaNames names, ResolvedMethod method, string text)
	{
		Exception Wrong(string why) => new CompilationException($"[NativeExtern(NativeTarget.Java, \"{text}\")] of {method.FullName}: {why}");

		string rest = text.Trim();
		if (rest == "unsafe") return new JavaBinding(JavaBindingKind.Unsafe, "", "", "", false);
		if (rest == "unbox")
		{
			if (method.GenericArguments.Count != 1 || method.ParameterTypes.Count != 1 || !method.IsStatic) throw Wrong("the method takes an object and has the type of the value as its one type argument");
			return new JavaBinding(JavaBindingKind.Unbox, "", "", "", false);
		}
		if (rest is "refarray" or "refindex")
		{
			if (!method.IsStatic || method.ParameterTypes.Count != 1 || method.ParameterTypes[0].Kind != ResolvedTypeKind.ByRef) throw Wrong("the method is static and takes one reference");
			return new JavaBinding(rest == "refarray" ? JavaBindingKind.RefArray : JavaBindingKind.RefIndex, "", "", "", false);
		}
		string? verb = null;
		int space = rest.IndexOf(' ');
		if (space >= 0)
		{
			verb = rest[..space];
			rest = rest[(space + 1)..].Trim();
		}

		string? descriptor = null;
		int parenthesis = rest.IndexOf('(');
		if (parenthesis >= 0)
		{
			descriptor = rest[parenthesis..];
			rest = rest[..parenthesis];
		}

		string? owner = null;
		string member = rest;
		if (verb == "new")
		{
			owner = rest;
			member = "<init>";
		}
		else
		{
			int dot = rest.LastIndexOf('.');
			if (dot >= 0)
			{
				owner = rest[..dot];
				member = rest[(dot + 1)..];
			}
		}
		if (member.Length == 0 || owner is { Length: 0 }) throw Wrong("the text names no member");

		string? ownClass = names.JavaClassOf(method.DeclaringType);
		bool instance = !method.IsStatic;

		// the types of the arguments, the object of an instance member first
		var arguments = new List<ResolvedType>();
		if (instance) arguments.Add(method.DeclaringType);
		arguments.AddRange(method.ParameterTypes);

		string Signature(int first, ResolvedType result)
		{
			var signature = new StringBuilder("(");
			for (int i = first; i < arguments.Count; ++i) signature.Append(names.FieldDescriptor(arguments[i]));
			return signature.Append(')').Append(names.FieldDescriptor(result)).ToString();
		}

		switch (verb)
		{
			case null when member is "monitorenter" or "monitorexit" && owner == null:
				if (instance || arguments.Count is 0 or > 2 || member == "monitorexit" && arguments.Count != 1) throw Wrong("a monitor is taken or given back by a static method with the object as its argument");
				return new JavaBinding(member == "monitorenter" ? JavaBindingKind.MonitorEnter : JavaBindingKind.MonitorExit, "java/lang/Object", member, "", false);

			case null:
				if (owner != null) return new JavaBinding(JavaBindingKind.Static, owner, member, descriptor ?? Signature(0, method.ReturnType), false);
				if (ownClass == null) throw Wrong("the text names no class, and the type of the method is no class of Java ([JavaClass])");
				if (!instance) return new JavaBinding(JavaBindingKind.Static, ownClass, member, descriptor ?? Signature(0, method.ReturnType), false);
				return new JavaBinding(method.DeclaringType.IsInterface ? JavaBindingKind.Interface : JavaBindingKind.Virtual, ownClass, member, descriptor ?? Signature(1, method.ReturnType), true);

			case "virtual" or "interface":
				if (arguments.Count == 0) throw Wrong("there is no argument to call the method on");
				return new JavaBinding(verb == "virtual" ? JavaBindingKind.Virtual : JavaBindingKind.Interface, owner ?? ownClass ?? throw Wrong("the text names no class"), member,
					descriptor ?? Signature(1, method.ReturnType), true);

			case "new":
				if (instance) throw Wrong("a constructor of Java is declared as a static method that returns the object");
				return new JavaBinding(JavaBindingKind.New, owner!, member, descriptor ?? Signature(0, method.DeclaringType.Context.Void), false);

			case "getstatic":
				if (arguments.Count != 0) throw Wrong("a static field is read without arguments");
				return new JavaBinding(JavaBindingKind.GetStatic, owner ?? ownClass ?? throw Wrong("the text names no class"), member, descriptor ?? names.FieldDescriptor(method.ReturnType), false);

			case "putstatic":
				if (arguments.Count != 1) throw Wrong("a static field is written with one argument");
				return new JavaBinding(JavaBindingKind.PutStatic, owner ?? ownClass ?? throw Wrong("the text names no class"), member, descriptor ?? names.FieldDescriptor(arguments[0]), false);

			case "getfield":
				if (arguments.Count != 1) throw Wrong("a field is read from one object");
				return new JavaBinding(JavaBindingKind.GetField, owner ?? ownClass ?? throw Wrong("the text names no class"), member, descriptor ?? names.FieldDescriptor(method.ReturnType), true);

			case "inlinearray":
			{
				// the elements of an inline array: the array the class of the struct holds in place of its one field
				var buffer = method.ParameterTypes.Count == 1 ? method.ParameterTypes[0].ElementType : null;
				var items = buffer is { InlineArrayLength: > 0 } ? buffer.InstanceFields.FirstOrDefault() : null;
				if (buffer == null || items == null) throw Wrong("'inlinearray' takes a reference to an inline array");
				return new JavaBinding(JavaBindingKind.GetField, names.HomeClass(buffer), names.FieldName(items), names.StoredDescriptor(items), true);
			}

			case "putfield":
				if (arguments.Count != 2) throw Wrong("a field is written with an object and a value");
				return new JavaBinding(JavaBindingKind.PutField, owner ?? ownClass ?? throw Wrong("the text names no class"), member, descriptor ?? names.FieldDescriptor(arguments[1]), true);

			default:
				throw Wrong($"'{verb}' is not known");
		}
	}
}
