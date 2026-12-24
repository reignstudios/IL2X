using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

/// <summary>
/// References to places that are no structs (<c>ref int</c>, <c>out string</c>, <c>in double</c>).
///
/// The JVM has no addresses. A reference to a place is an object with two methods, <c>get</c> and
/// <c>set</c>, of one of five classes of the jar, by how the JVM computes with the value:
/// <c>IL2X/Ref$I</c>, <c>$J</c>, <c>$F</c>, <c>$D</c> and <c>$L</c>. An object of such a class itself is
/// a place: it has the field <c>value</c>, and its methods read and write that. A local variable whose
/// address goes somewhere is such an object from the start of its method. Classes derived from the five
/// stand for the other places: an element of an array (<c>IL2X/Ref$Element$I</c> and its like, one for
/// each kind of array), and a field (a class for each field a reference is made to).
///
/// A reference to a place of a struct type is none of this: it is the object the place holds.
/// </summary>
internal static class JavaRefs
{
	public const string ValueField = "value", Get = "get", Set = "set";

	/// <summary>
	/// The methods of a reference that say which array it leads into and at which index: null and 0, but for
	/// a reference to an element of an array (the bindings "refarray" and "refindex").
	/// </summary>
	public const string ArrayMethod = "array", IndexMethod = "index";

	private static char Letter(JavaKind kind) => kind switch
	{
		JavaKind.Int => 'I',
		JavaKind.Long => 'J',
		JavaKind.Float => 'F',
		JavaKind.Double => 'D',
		_ => 'L'
	};

	/// <summary>The descriptor of what a reference to a value of this kind reads and writes.</summary>
	public static string ValueDescriptor(JavaKind kind) => kind == JavaKind.Reference ? "Ljava/lang/Object;" : Letter(kind).ToString();

	/// <summary>The class of the references to values of this kind. Asking for it does not put it into the jar: <see cref="Require"/> does.</summary>
	public static string ClassOf(JavaKind kind) => "IL2X/Ref$" + Letter(kind);

	public static string GetDescriptor(JavaKind kind) => "()" + ValueDescriptor(kind);
	public static string SetDescriptor(JavaKind kind) => "(" + ValueDescriptor(kind) + ")V";

	/// <summary>The method of the class of <see cref="RequireThreadStatics"/> that returns the object of the calling thread.</summary>
	public const string ThreadStaticsGet = "get";

	/// <summary>
	/// The class that holds the thread static fields of a type, which the jar then has: an object of it has
	/// the fields as instance fields, every thread has one object (a <c>java.lang.ThreadLocal</c> holds
	/// them), and the static method <see cref="ThreadStaticsGet"/> returns the one of the calling thread,
	/// made at the first call. So a field is zero or null for every thread that did not write it, as in .NET.
	/// </summary>
	/// <summary>
	/// The method of the class of a type with thread static fields and a static constructor that does
	/// nothing. Reading a thread static field touches no member of that class, so the JVM would not run the
	/// static constructor before it: <see cref="ThreadStaticsGet"/> calls this method first.
	/// </summary>
	public const string TouchMethod = "$touch";

	/// <summary>The class of the type has <see cref="TouchMethod"/>.</summary>
	public static bool HasTouchMethod(JavaEmitState state, ResolvedType type) =>
		type.StaticFields.Any(field => field.IsThreadStatic) && state.Program.MethodsOf(type).Any(method => method.IsStaticConstructor && method.Body != null);

	public static string RequireThreadStatics(JavaEmitState state, ResolvedType type)
	{
		var names = state.Names;
		string name = names.HomeClass(type) + "$threadstatic";
		if (state.HasHelper(name)) return name;

		const string Local = "local", LocalType = "Ljava/lang/ThreadLocal;";
		string self = "L" + name + ";";
		var writer = new ClassWriter(state.Version, Access.Public | Access.Final | Access.Super, name, "java/lang/Object");
		state.AddHelper(writer);
		writer.AddField(Access.Public | Access.Static | Access.Final, Local, LocalType);

		var init = writer.AddMethod(Access.Public, "<init>", "()V");
		init.Load(init.This);
		init.InvokeSpecial("java/lang/Object", "<init>", "()V");
		foreach (var field in type.StaticFields)
		{
			if (!field.IsThreadStatic) continue;
			writer.AddField(Access.Public, names.FieldName(field), names.FieldDescriptor(field.FieldType));
			if (field.FieldType.Kind != ResolvedTypeKind.Struct) continue;

			// a place of a struct type owns an object
			init.Load(init.This);
			JavaTypeEmitter.NewInstance(state, init, field.FieldType);
			init.PutField(name, names.FieldName(field), names.FieldDescriptor(field.FieldType));
		}
		init.Return();

		var setup = writer.AddMethod(Access.Static, "<clinit>", "()V");
		setup.New("java/lang/ThreadLocal");
		setup.Op(Opcode.Dup);
		setup.InvokeSpecial("java/lang/ThreadLocal", "<init>", "()V");
		setup.PutStatic(name, Local, LocalType);
		setup.Return();

		var get = writer.AddMethod(Access.Public | Access.Static, ThreadStaticsGet, "()" + self);
		int own = get.DeclareLocal(self);
		var known = get.NewBlockLabel();
		if (HasTouchMethod(state, type)) get.InvokeStatic(names.HomeClass(type), TouchMethod, "()V");
		get.GetStatic(name, Local, LocalType);
		get.InvokeVirtual("java/lang/ThreadLocal", "get", "()Ljava/lang/Object;");
		get.CheckCast(name);
		get.Store(own);
		get.Load(own);
		get.Branch(Opcode.Ifnonnull, known);
		get.New(name);
		get.Op(Opcode.Dup);
		get.InvokeSpecial(name, "<init>", "()V");
		get.Store(own);
		get.GetStatic(name, Local, LocalType);
		get.Load(own);
		get.InvokeVirtual("java/lang/ThreadLocal", "set", "(Ljava/lang/Object;)V");
		get.Mark(known);
		get.Load(own);
		get.Return();
		return name;
	}

	/// <summary>The class of the references to values of this kind, which the jar then has.</summary>
	public static string Require(JavaEmitState state, JavaKind kind)
	{
		string name = ClassOf(kind);
		if (state.HasHelper(name)) return name;

		string value = ValueDescriptor(kind);
		var writer = new ClassWriter(state.Version, Access.Public | Access.Super, name, "java/lang/Object");
		state.AddHelper(writer);
		writer.AddField(Access.Public, ValueField, value);

		var init = writer.AddMethod(Access.Public, "<init>", "()V");
		init.Load(init.This);
		init.InvokeSpecial("java/lang/Object", "<init>", "()V");
		init.Return();

		var get = writer.AddMethod(Access.Public, Get, GetDescriptor(kind));
		get.Load(get.This);
		get.GetField(name, ValueField, value);
		get.Return();

		var set = writer.AddMethod(Access.Public, Set, SetDescriptor(kind));
		set.Load(set.This);
		set.Load(set.Parameter(0));
		set.PutField(name, ValueField, value);
		set.Return();

		// what only a reference to an element of an array answers (the bindings "refarray" and "refindex")
		var array = writer.AddMethod(Access.Public, ArrayMethod, "()Ljava/lang/Object;");
		array.PushNull();
		array.Return();

		var index = writer.AddMethod(Access.Public, IndexMethod, "()I");
		index.PushInt(0);
		index.Return();
		return name;
	}

	/// <summary>
	/// The class of the references to the elements of arrays with this element descriptor
	/// (<c>Z B C S I J F D</c>, or anything else for the arrays of references). Its constructor takes the
	/// array and the index, and reads the element once, so that a wrong index is found where .NET finds it.
	/// </summary>
	public static string RequireElement(JavaEmitState state, char element)
	{
		if (element is not ('Z' or 'B' or 'C' or 'S' or 'I' or 'J' or 'F' or 'D')) element = 'L';
		var kind = element switch
		{
			'J' => JavaKind.Long,
			'F' => JavaKind.Float,
			'D' => JavaKind.Double,
			'L' => JavaKind.Reference,
			_ => JavaKind.Int
		};
		string name = "IL2X/Ref$Element$" + element;
		if (state.HasHelper(name)) return name;

		string super = Require(state, kind);
		string array = element == 'L' ? "[Ljava/lang/Object;" : "[" + element;
		byte load = element switch
		{
			'Z' or 'B' => Opcode.Baload,
			'C' => Opcode.Caload,
			'S' => Opcode.Saload,
			'I' => Opcode.Iaload,
			'J' => Opcode.Laload,
			'F' => Opcode.Faload,
			'D' => Opcode.Daload,
			_ => Opcode.Aaload
		};
		byte store = (byte)(load - Opcode.Iaload + Opcode.Iastore);

		var writer = new ClassWriter(state.Version, Access.Public | Access.Final | Access.Super, name, super);
		state.AddHelper(writer);
		writer.AddField(Access.Private | Access.Final, "array", array);
		writer.AddField(Access.Private | Access.Final, "index", "I");

		var init = writer.AddMethod(Access.Public, "<init>", "(" + array + "I)V");
		init.Load(init.This);
		init.InvokeSpecial(super, "<init>", "()V");
		init.Load(init.This);
		init.Load(init.Parameter(0));
		init.PutField(name, "array", array);
		init.Load(init.This);
		init.Load(init.Parameter(1));
		init.PutField(name, "index", "I");
		init.Load(init.Parameter(0));
		init.Load(init.Parameter(1));
		init.Op(load);
		init.PopValue();
		init.Return();

		var get = writer.AddMethod(Access.Public, Get, GetDescriptor(kind));
		get.Load(get.This);
		get.GetField(name, "array", array);
		get.Load(get.This);
		get.GetField(name, "index", "I");
		get.Op(load);
		get.Return();

		var set = writer.AddMethod(Access.Public, Set, SetDescriptor(kind));
		set.Load(set.This);
		set.GetField(name, "array", array);
		set.Load(set.This);
		set.GetField(name, "index", "I");
		set.Load(set.Parameter(0));
		set.Op(store);
		set.Return();

		var whole = writer.AddMethod(Access.Public, ArrayMethod, "()Ljava/lang/Object;");
		whole.Load(whole.This);
		whole.GetField(name, "array", array);
		whole.Return();

		var place = writer.AddMethod(Access.Public, IndexMethod, "()I");
		place.Load(place.This);
		place.GetField(name, "index", "I");
		place.Return();
		return name;
	}

	/// <summary>
	/// The class of the references to one field: of an object (its constructor takes the object, and throws
	/// when it is null) or a static one (its constructor takes nothing).
	/// </summary>
	/// <param name="owner">The class that has the field.</param>
	/// <param name="ownerDescriptor">How the object with the field is declared, or null for a static field.</param>
	public static string RequireField(JavaEmitState state, string owner, string field, string fieldDescriptor, JavaKind kind, string? ownerDescriptor)
	{
		string key = owner + "." + field;
		if (state.FieldRefs.TryGetValue(key, out string? name)) return name;

		string super = Require(state, kind);
		name = state.Names.HelperClass(owner + "$ref$" + field);
		state.FieldRefs.Add(key, name);

		var writer = new ClassWriter(state.Version, Access.Public | Access.Final | Access.Super, name, super);
		state.AddHelper(writer);
		if (ownerDescriptor != null) writer.AddField(Access.Private | Access.Final, "target", ownerDescriptor);

		var init = writer.AddMethod(Access.Public, "<init>", ownerDescriptor != null ? "(" + ownerDescriptor + ")V" : "()V");
		init.Load(init.This);
		init.InvokeSpecial(super, "<init>", "()V");
		if (ownerDescriptor != null)
		{
			init.Load(init.Parameter(0));
			init.InvokeVirtual("java/lang/Object", "getClass", "()Ljava/lang/Class;");
			init.Op(Opcode.Pop);
			init.Load(init.This);
			init.Load(init.Parameter(0));
			init.PutField(name, "target", ownerDescriptor);
		}
		init.Return();

		var get = writer.AddMethod(Access.Public, Get, GetDescriptor(kind));
		if (ownerDescriptor != null)
		{
			get.Load(get.This);
			get.GetField(name, "target", ownerDescriptor);
			get.GetField(owner, field, fieldDescriptor);
		}
		else
		{
			get.GetStatic(owner, field, fieldDescriptor);
		}
		get.Return();

		var set = writer.AddMethod(Access.Public, Set, SetDescriptor(kind));
		if (ownerDescriptor != null)
		{
			set.Load(set.This);
			set.GetField(name, "target", ownerDescriptor);
		}
		set.Load(set.Parameter(0));
		if (kind == JavaKind.Reference && fieldDescriptor != "Ljava/lang/Object;") set.CheckCast(Descriptors.ClassNameOf(fieldDescriptor));
		if (ownerDescriptor != null) set.PutField(owner, field, fieldDescriptor);
		else set.PutStatic(owner, field, fieldDescriptor);
		set.Return();
		return name;
	}
}
