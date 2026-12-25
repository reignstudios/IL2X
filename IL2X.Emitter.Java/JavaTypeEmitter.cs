using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

/// <summary>
/// Writes the class of one type.
///
/// A class of the program is a class of the JVM with the same base class and the same interfaces. Its
/// instance fields are fields of the class, its static fields static fields, its static constructor the
/// static initializer of the class (<c>&lt;clinit&gt;</c>), which the JVM runs before the class is first
/// used. That is in time for a type whose static constructor has to run before its first use and allowed
/// for every other.
///
/// The code of every method is a static method of the class (<see cref="JavaMethodEmitter"/>). What is
/// called on an object is a small method beside it that calls the static one:
///   * for each slot of the virtual table the class implements itself, a method with the name of the slot
///     (<see cref="JavaNames.SlotName"/>), which a derived class overrides with its own;
///   * for each method of each interface the class implements, a method with the name the interface gives
///     it, which calls what this class answers the interface method with.
///
/// A constructor is a static method like every other (<c>$ctor</c>), called with the new object. The one
/// constructor the JVM asks a class for (<c>&lt;init&gt;</c>) takes nothing and only calls the one of the
/// base class.
///
/// A type that is a class of Java ([JavaClass]: System.Object, System.String) has a class too, under its
/// .NET name, for its static fields and the code of its methods; no object is ever of that class.
/// </summary>
internal static class JavaTypeEmitter
{
	/// <summary>The static method of a class that does nothing: calling it has the JVM run the static constructor of the class.</summary>
	public const string InitMethod = "$init";

	/// <summary>The type has a class of its own in the jar.</summary>
	public static bool HasClass(JavaEmitState state, ResolvedType type)
	{
		if (type.Definition == null) return false;
		if (type == state.Types.Object && type.IsConstructed) return true;
		switch (type.Kind)
		{
			case ResolvedTypeKind.Class or ResolvedTypeKind.Interface:
				// a static class is only a place for static members too
				if (!state.Names.IsJavaClass(type) && !(type.IsAbstract && type.IsSealed)) return true;
				break;
			case ResolvedTypeKind.Struct:
				// every value of a struct is an object of its class
				return true;
			case ResolvedTypeKind.Enum:
				// constructed without a box instruction: the core library makes boxes of it (ReflectionNative)
				if (type.IsBoxed || type.IsConstructed || state.Boxes.Contains(type)) return true;
				break;
			default:
				if (!type.IsPrimitive) return false;
				if (type.IsBoxed || type.IsConstructed || state.Boxes.Contains(type)) return true;
				break;
		}

		// only a place for static members: there when there are any
		return state.Program.MethodsOf(type).Any(method => method.Body != null) || type.StaticFields.Any(field => field.IsUsed);
	}

	/// <summary>
	/// A value type whose class has objects. A struct is one always: a variable of it holds an object of its
	/// own. A primitive type and an enum are numbers, and their class is the box of one.
	/// </summary>
	public static bool IsValueClass(JavaEmitState state, ResolvedType type)
	{
		return !state.Names.IsJavaClass(type) && (type.Kind is ResolvedTypeKind.Struct or ResolvedTypeKind.Enum || type.IsPrimitive && type.Kind != ResolvedTypeKind.Void);
	}

	/// <summary>
	/// The field of the box of a primitive type or an enum that holds the number. The field the type has
	/// in .NET for it (<c>m_value</c>, <c>value__</c>) is no field to the compiler: it is the number.
	/// </summary>
	public const string ValueField = "$value";

	public const string SetMethod = "$set", CopyMethod = "$copy", ClearMethod = "$clear", ArrayMethod = "$array", BoxMethod = "$box";

	private static string SuperclassOf(JavaEmitState state, ResolvedType type)
	{
		return JavaNames.JavaSuperclassOf(type) ?? (type.BaseType is { } baseType ? state.Names.ClassName(baseType) : "java/lang/Object");
	}

	public static ClassWriter Create(JavaEmitState state, ResolvedType type)
	{
		var names = state.Names;
		string name = names.HomeClass(type);
		bool ofJava = names.IsJavaClass(type);

		if (type.IsInterface && !ofJava)
		{
			return new ClassWriter(state.Version, Access.Public | Access.Interface | Access.Abstract, name, "java/lang/Object");
		}

		int access = Access.Public | Access.Super;
		string super = "java/lang/Object";
		if (type.Kind == ResolvedTypeKind.Class && !ofJava)
		{
			if (type.IsAbstract && !type.IsSealed) access |= Access.Abstract;
			super = SuperclassOf(state, type);
		}
		else if (IsValueClass(state, type))
		{
			access |= Access.Final;
			super = SuperclassOf(state, type);
		}
		else if (type != state.Types.Object)
		{
			// System.Object is java.lang.Object, and 'new object()' is an object of this class
			access |= Access.Final;
		}
		return new ClassWriter(state.Version, access, name, super);
	}

	public static void Emit(JavaEmitState state, ResolvedType type, ClassWriter writer)
	{
		var names = state.Names;
		bool ofJava = names.IsJavaClass(type);
		bool isInterface = type.IsInterface && !ofJava;
		bool isClass = type.Kind == ResolvedTypeKind.Class && !ofJava;
		bool isValue = IsValueClass(state, type);
		bool hasObjects = isClass || isValue;
		string name = names.HomeClass(type);

		// ---- what the class is
		if (isInterface || hasObjects)
		{
			foreach (var implemented in hasObjects ? state.InterfacesOf(type) : [.. type.Interfaces])
			{
				if (names.JavaClassOf(implemented) is { } javaInterface) writer.AddInterface(javaInterface);
				else if (state.ClassOf(implemented) != null) writer.AddInterface(names.HomeClass(implemented));
			}
		}

		// ---- what Object.MemberwiseClone copies an object with
		if (hasObjects && state.Clones) EmitClone(state, type, writer);

		// ---- fields
		if (hasObjects)
		{
			foreach (var field in type.InstanceFields) writer.AddField(Access.Public | (JavaNames.IsVolatile(field) ? Access.Volatile : 0), names.FieldName(field), names.StoredDescriptor(field));
			if (isValue && type.Kind != ResolvedTypeKind.Struct) writer.AddField(Access.Public, ValueField, names.FieldDescriptor(type));
		}

		// ---- what the JVM calls for an object nothing refers to: in the first class of a line of classes that has a finalizer
		if (isClass && !ofJava && FirstFinalized(state, type) == type && state.Finalizers) EmitFinalized(name, writer);
		if (!isInterface)
		{
			foreach (var field in type.StaticFields)
			{
				if (field.InitialValue != null || field.IsThreadStatic) continue;
				writer.AddField(Access.Public | Access.Static | (JavaNames.IsVolatile(field) ? Access.Volatile : 0), names.FieldName(field), names.FieldDescriptor(field.FieldType));
			}
		}

		// ---- the constructor of the JVM
		if (hasObjects || type == state.Types.Object)
		{
			var init = writer.AddMethod(Access.Public, "<init>", "()V");
			init.Load(init.This);
			init.InvokeSpecial(hasObjects ? SuperclassOf(state, type) : "java/lang/Object", "<init>", "()V");

			// a field of a struct type holds an object of its own from the start
			if (hasObjects)
			{
				foreach (var field in type.InstanceFields)
				{
					if (type.InlineArrayLength > 0)
					{
						// the elements of an inline array: an array of their number, which the object keeps
						string items = names.StoredDescriptor(field);
						init.Load(init.This);
						init.PushInt(type.InlineArrayLength);
						if (field.FieldType.Kind == ResolvedTypeKind.Struct) init.InvokeStatic(names.HomeClass(field.FieldType), ArrayMethod, "(I)" + items);
						else init.NewArray(items.Substring(1));
						init.PutField(name, names.FieldName(field), items);
						continue;
					}
					if (field.FieldType.Kind != ResolvedTypeKind.Struct) continue;
					init.Load(init.This);
					NewInstance(state, init, field.FieldType);
					init.PutField(name, names.FieldName(field), names.FieldDescriptor(field.FieldType));
				}
			}
			init.Return();
		}
		if (type == state.Types.Object)
		{
			// what .NET says of an object that is nothing more
			var text = writer.AddMethod(Access.Public, "toString", "()Ljava/lang/String;");
			text.PushString(type.FullName);
			text.Return();
		}

		// ---- the code of the methods
		bool initialized = false;
		foreach (var method in state.Program.MethodsOf(type))
		{
			if (method.Body == null && !JavaMethodEmitter.IsDelegateInvoke(method)) continue;
			JavaMethodEmitter.Emit(state, writer, method);
			initialized |= method.IsStaticConstructor;
		}
		if (!initialized && !isInterface && StaticInstances(type).Any())
		{
			var code = writer.AddMethod(Access.Static, "<clinit>", "()V");
			EmitStaticInstances(state, type, code);
			code.Return();
		}

		if (JavaRefs.HasTouchMethod(state, type))
		{
			writer.AddMethod(Access.Public | Access.Static | Access.Synthetic, JavaRefs.TouchMethod, "()V").Return();
		}

		if (state.Program.ModuleInitializers.Contains(type))
		{
			writer.AddMethod(Access.Public | Access.Static | Access.Synthetic, InitMethod, "()V").Return();
		}

		// ---- what a value of a value type needs
		if (isValue && type.Kind == ResolvedTypeKind.Struct) EmitStructMethods(state, type, writer);
		else if (isValue) EmitBoxMethod(state, type, writer);
		if (type == state.Types.ValueType) EmitValueTypeMethods(state, writer);
		if (type == state.Types.Enum || isValue && type.Kind == ResolvedTypeKind.Enum) EmitEnumMethods(state, type, writer);

		// ---- what Delegate.Combine makes a delegate of the same type with
		if (isClass && (type == state.Types.Delegate || type.IsDelegate))
		{
			string made = "()L" + names.HomeClass(state.Types.Delegate) + ";";
			if (type.IsAbstract)
			{
				if (type == state.Types.Delegate) writer.AddAbstractMethod(Access.Public, JavaMethodEmitter.NewDelegateMethod, made);
			}
			else
			{
				var create = writer.AddMethod(Access.Public, JavaMethodEmitter.NewDelegateMethod, made);
				create.New(name);
				create.Op(Opcode.Dup);
				create.InvokeSpecial(name, "<init>", "()V");
				create.Return();
			}
		}

		// ---- what is called on an object
		if (isInterface)
		{
			foreach (var method in type.InterfaceMethods)
			{
				if (method.GenericArguments.Count != 0 || method.Definition.HasGenericParameters) continue;
				writer.AddAbstractMethod(Access.Public, names.SlotName(method), names.SlotDescriptor(method));
			}
		}
		if (hasObjects)
		{
			EmitSlots(state, type, writer);
			EmitInterfaceMethods(state, type, writer);
		}
	}

	/// <summary>
	/// The method Object.MemberwiseClone calls (<see cref="JavaEmitState.CloneMethod"/>), in a program that
	/// uses it. The first class of the jar in a line of base classes has Java copy the object
	/// (<c>Object.clone</c>, for which it is <c>Cloneable</c>); a class with fields of struct types gives the
	/// copy objects of its own for them, since a place of a struct type shares its object with no other;
	/// and the copy of a struct is what <c>$copy</c> makes.
	/// </summary>
	private static void EmitClone(JavaEmitState state, ResolvedType type, ClassWriter writer)
	{
		var names = state.Names;
		string name = names.HomeClass(type);
		const string descriptor = "()Ljava/lang/Object;";

		if (type.Kind == ResolvedTypeKind.Struct)
		{
			var copy = writer.AddMethod(Access.Public, JavaEmitState.CloneMethod, descriptor);
			copy.Load(copy.This);
			copy.InvokeVirtual(name, CopyMethod, "()L" + name + ";");
			copy.Return();
			return;
		}

		bool first = JavaNames.JavaSuperclassOf(type) != null || type.BaseType == null || names.IsJavaClass(type.BaseType);
		var structs = type.InstanceFields.Where(field => field.DeclaringType == type && field.FieldType.Kind == ResolvedTypeKind.Struct).ToList();
		bool finalized = FirstFinalized(state, type) == type && state.Finalizers;
		if (first) writer.AddInterface(JavaEmitState.ClonedInterface);
		else if (structs.Count == 0 && !finalized) return;

		var code = writer.AddMethod(Access.Public, JavaEmitState.CloneMethod, descriptor);
		code.Load(code.This);
		if (first) code.InvokeSpecial("java/lang/Object", "clone", descriptor);
		else code.InvokeSpecial(SuperclassOf(state, type), JavaEmitState.CloneMethod, descriptor);
		if (finalized)
		{
			// the copy is an object of its own to the JVM, which calls its finalize() too: it is neither
			// suppressed nor finalized, whatever the object it was copied from is
			code.CheckCast(name);
			code.Op(Opcode.Dup);
			code.PushInt(0);
			code.PutField(name, JavaEmitState.SuppressedField, "Z");
			code.Op(Opcode.Dup);
			code.PushInt(0);
			code.PutField(name, JavaEmitState.FiredField, "Z");
			code.Op(Opcode.Dup);
			code.PushNull();
			code.PutField(name, JavaEmitState.GuardianField, "Ljava/lang/Object;");
		}
		if (structs.Count != 0)
		{
			code.CheckCast(name);
			foreach (var field in structs)
			{
				string fieldDescriptor = names.FieldDescriptor(field.FieldType);
				code.Op(Opcode.Dup);
				code.Load(code.This);
				code.GetField(name, names.FieldName(field), fieldDescriptor);
				code.InvokeVirtual(names.HomeClass(field.FieldType), CopyMethod, "()" + fieldDescriptor);
				code.PutField(name, names.FieldName(field), fieldDescriptor);
			}
		}
		code.Return();
	}

	/// <summary>Pushes a new object of a struct type: its default value.</summary>
	public static void NewInstance(JavaEmitState state, CodeBuilder code, ResolvedType type)
	{
		string made = state.Names.HomeClass(type);
		code.New(made);
		code.Op(Opcode.Dup);
		code.InvokeSpecial(made, "<init>", "()V");
	}

	private static IEnumerable<ResolvedField> StaticInstances(ResolvedType type)
	{
		return type.StaticFields.Where(field => field.FieldType.Kind == ResolvedTypeKind.Struct && field.InitialValue == null && !field.IsThreadStatic);
	}

	/// <summary>
	/// What the static constructor of the JVM does before any code of the type runs: every static field of
	/// a struct type gets the object it holds.
	/// </summary>
	public static void EmitStaticInstances(JavaEmitState state, ResolvedType type, CodeBuilder code)
	{
		if (type.IsInterface) return;
		foreach (var field in StaticInstances(type))
		{
			NewInstance(state, code, field.FieldType);
			code.PutStatic(state.Names.HomeClass(type), state.Names.FieldName(field), state.Names.FieldDescriptor(field.FieldType));
		}
	}

	/// <summary>
	/// What ValueType.Equals and ValueType.GetHashCode are in .NET, for a struct that does not say itself what
	/// they are: <c>equals</c> compares field by field with an object of the same struct, and <c>hashCode</c>
	/// is made of the hash codes of all fields. A field that is a reference is asked with its own
	/// <c>equals</c> and <c>hashCode</c>; a floating point field is equal when its bits are, as .NET has it
	/// for a struct without references.
	/// </summary>
	private static void EmitStructEquality(JavaEmitState state, ResolvedType type, ClassWriter writer)
	{
		var names = state.Names;
		string name = names.HomeClass(type);
		var objectType = state.Types.Object;
		var equals = objectType.FindMethod("Equals", [objectType]);
		var hashCode = objectType.FindMethod("GetHashCode", []);

		bool Inherited(ResolvedMethod? declaration)
		{
			if (declaration == null) return false;
			foreach (var slot in type.VTable)
			{
				if (slot.Declaration == declaration) return slot.Implementation.DeclaringType.Kind != ResolvedTypeKind.Struct;
			}
			return false;
		}

		if (Inherited(equals))
		{
			var code = writer.AddMethod(Access.Public, "equals", "(Ljava/lang/Object;)Z");
			var differs = code.NewLabel();
			code.Load(code.Parameter(0));
			code.InstanceOf(name);
			code.Branch(Opcode.Ifeq, differs);

			int other = code.DeclareLocal("L" + name + ";");
			code.Load(code.Parameter(0));
			code.CheckCast(name);
			code.Store(other);
			foreach (var field in type.InstanceFields)
			{
				string fieldName = names.FieldName(field);
				string fieldDescriptor = names.StoredDescriptor(field);
				code.Load(code.This);
				code.GetField(name, fieldName, fieldDescriptor);
				code.Load(other);
				code.GetField(name, fieldName, fieldDescriptor);
				if (type.InlineArrayLength > 0)
				{
					string items = ItemsOfArrays(fieldDescriptor);
					code.InvokeStatic("java/util/Arrays", "equals", "(" + items + items + ")Z");
					code.Branch(Opcode.Ifeq, differs);
					continue;
				}
				switch (fieldDescriptor[0])
				{
					case 'J':
						code.Op(Opcode.Lcmp);
						code.Branch(Opcode.Ifne, differs);
						break;
					case 'F' or 'D':
					{
						// as float.Equals and double.Equals have it: the same number (0 and -0 are), or both no number
						byte compare = fieldDescriptor[0] == 'F' ? Opcode.Fcmpl : Opcode.Dcmpl;
						var same = code.NewLabel();
						code.Op(compare);
						code.Branch(Opcode.Ifeq, same);
						foreach (int side in new[] { code.This, other })
						{
							for (int twice = 0; twice != 2; ++twice)
							{
								code.Load(side);
								code.GetField(name, fieldName, fieldDescriptor);
							}
							code.Op(compare);
							code.Branch(Opcode.Ifeq, differs);
						}
						code.Mark(same);
						break;
					}
					case 'L' or '[':
						code.InvokeStatic("java/util/Objects", "equals", "(Ljava/lang/Object;Ljava/lang/Object;)Z");
						code.Branch(Opcode.Ifeq, differs);
						break;
					default:
						code.Branch(Opcode.IfIcmpne, differs);
						break;
				}
			}
			code.PushInt(1);
			code.Return();
			code.Mark(differs);
			code.PushInt(0);
			code.Return();
		}

		if (Inherited(hashCode))
		{
			var code = writer.AddMethod(Access.Public, "hashCode", "()I");
			code.PushInt(0);
			foreach (var field in type.InstanceFields)
			{
				string fieldDescriptor = names.StoredDescriptor(field);
				code.PushInt(31);
				code.Op(Opcode.Imul);
				code.Load(code.This);
				code.GetField(name, names.FieldName(field), fieldDescriptor);
				if (type.InlineArrayLength > 0)
				{
					code.InvokeStatic("java/util/Arrays", "hashCode", "(" + ItemsOfArrays(fieldDescriptor) + ")I");
					code.Op(Opcode.Iadd);
					continue;
				}
				switch (fieldDescriptor[0])
				{
					case 'J': code.InvokeStatic("java/lang/Long", "hashCode", "(J)I"); break;
					// 0 added makes -0 the 0 it is equal to
					case 'F':
						code.PushFloat(0);
						code.Op(Opcode.Fadd);
						code.InvokeStatic("java/lang/Float", "hashCode", "(F)I");
						break;
					case 'D':
						code.PushDouble(0);
						code.Op(Opcode.Dadd);
						code.InvokeStatic("java/lang/Double", "hashCode", "(D)I");
						break;
					case 'L' or '[': code.InvokeStatic("java/util/Objects", "hashCode", "(Ljava/lang/Object;)I"); break;
				}
				code.Op(Opcode.Iadd);
			}
			code.Return();
		}
	}

	/// <summary>
	/// The methods every struct class has. A variable, a field and an element of a struct type hold an
	/// object of their own for as long as they exist, and a value is copied into it:
	/// <c>$set</c> takes the fields of another object, <c>$copy</c> makes a new object with the same fields,
	/// <c>$clear</c> makes the object the default value, and <c>$array</c> makes an array whose elements
	/// all hold their object.
	/// </summary>
	private static void EmitStructMethods(JavaEmitState state, ResolvedType type, ClassWriter writer)
	{
		var names = state.Names;
		string name = names.HomeClass(type);
		string descriptor = "L" + name + ";";

		var set = writer.AddMethod(Access.Public | Access.Final, SetMethod, "(" + descriptor + ")V");
		foreach (var field in type.InstanceFields)
		{
			string fieldName = names.FieldName(field);
			string fieldDescriptor = names.FieldDescriptor(field.FieldType);
			if (type.InlineArrayLength > 0)
			{
				string items = names.StoredDescriptor(field);
				if (field.FieldType.Kind == ResolvedTypeKind.Struct)
				{
					ForEachItem(set, type.InlineArrayLength, index =>
					{
						set.Load(set.This);
						set.GetField(name, fieldName, items);
						set.Load(index);
						set.Op(Opcode.Aaload);
						set.Load(set.Parameter(0));
						set.GetField(name, fieldName, items);
						set.Load(index);
						set.Op(Opcode.Aaload);
						set.InvokeVirtual(names.HomeClass(field.FieldType), SetMethod, "(" + fieldDescriptor + ")V");
					});
				}
				else
				{
					set.Load(set.Parameter(0));
					set.GetField(name, fieldName, items);
					set.PushInt(0);
					set.Load(set.This);
					set.GetField(name, fieldName, items);
					set.PushInt(0);
					set.PushInt(type.InlineArrayLength);
					set.InvokeStatic("java/lang/System", "arraycopy", "(Ljava/lang/Object;ILjava/lang/Object;II)V");
				}
				continue;
			}
			set.Load(set.This);
			if (field.FieldType.Kind == ResolvedTypeKind.Struct)
			{
				set.GetField(name, fieldName, fieldDescriptor);
				set.Load(set.Parameter(0));
				set.GetField(name, fieldName, fieldDescriptor);
				set.InvokeVirtual(names.HomeClass(field.FieldType), SetMethod, "(" + fieldDescriptor + ")V");
			}
			else
			{
				set.Load(set.Parameter(0));
				set.GetField(name, fieldName, fieldDescriptor);
				set.PutField(name, fieldName, fieldDescriptor);
			}
		}
		set.Return();

		EmitStructEquality(state, type, writer);

		var copy = writer.AddMethod(Access.Public | Access.Final, CopyMethod, "()" + descriptor);
		NewInstance(state, copy, type);
		copy.Op(Opcode.Dup);
		copy.Load(copy.This);
		copy.InvokeVirtual(name, SetMethod, "(" + descriptor + ")V");
		copy.Return();

		var clear = writer.AddMethod(Access.Public | Access.Final, ClearMethod, "()V");
		foreach (var field in type.InstanceFields)
		{
			string fieldName = names.FieldName(field);
			string fieldDescriptor = names.FieldDescriptor(field.FieldType);
			if (type.InlineArrayLength > 0)
			{
				string items = names.StoredDescriptor(field);
				if (field.FieldType.Kind == ResolvedTypeKind.Struct)
				{
					ForEachItem(clear, type.InlineArrayLength, index =>
					{
						clear.Load(clear.This);
						clear.GetField(name, fieldName, items);
						clear.Load(index);
						clear.Op(Opcode.Aaload);
						clear.InvokeVirtual(names.HomeClass(field.FieldType), ClearMethod, "()V");
					});
					continue;
				}

				string filled = ItemsOfArrays(items);
				clear.Load(clear.This);
				clear.GetField(name, fieldName, items);
				switch (filled[1])
				{
					case 'J': clear.PushLong(0); break;
					case 'F': clear.PushFloat(0); break;
					case 'D': clear.PushDouble(0); break;
					case 'L': clear.PushNull(); break;
					default: clear.PushInt(0); break;
				}
				clear.InvokeStatic("java/util/Arrays", "fill", "(" + filled + (filled[1] == 'L' ? "Ljava/lang/Object;" : filled.Substring(1)) + ")V");
				continue;
			}
			clear.Load(clear.This);
			if (field.FieldType.Kind == ResolvedTypeKind.Struct)
			{
				clear.GetField(name, fieldName, fieldDescriptor);
				clear.InvokeVirtual(names.HomeClass(field.FieldType), ClearMethod, "()V");
				continue;
			}
			switch (fieldDescriptor[0])
			{
				case 'J': clear.PushLong(0); break;
				case 'F': clear.PushFloat(0); break;
				case 'D': clear.PushDouble(0); break;
				case 'L' or '[': clear.PushNull(); break;
				default: clear.PushInt(0); break;
			}
			clear.PutField(name, fieldName, fieldDescriptor);
		}
		clear.Return();

		// the array of a length, every element with its object
		var array = writer.AddMethod(Access.Public | Access.Static, ArrayMethod, "(I)[" + descriptor);
		int made = array.DeclareLocal("[" + descriptor);
		int index = array.DeclareLocal("I");
		var next = array.NewBlockLabel();
		var done = array.NewBlockLabel();
		array.Load(array.Parameter(0));
		array.NewArray(descriptor);
		array.Store(made);
		array.Mark(next);
		array.Load(index);
		array.Load(array.Parameter(0));
		array.Branch(Opcode.IfIcmpge, done);
		array.Load(made);
		array.Load(index);
		NewInstance(state, array, type);
		array.Op(Opcode.Aastore);
		array.Increment(index, 1);
		array.Jump(next);
		array.Mark(done);
		array.Load(made);
		array.Return();

		if (SuperclassOf(state, type) == names.HomeClass(state.Types.ValueType)) EmitStructValueMethods(state, type, writer);
	}

	/// <summary>The parameter type of the method of java/util/Arrays that takes an array of this descriptor: every array of references is one of objects there.</summary>
	private static string ItemsOfArrays(string arrayDescriptor) => arrayDescriptor[1] is 'L' or '[' ? "[Ljava/lang/Object;" : arrayDescriptor;

	/// <summary>Writes a loop over the elements of an inline array; <paramref name="body"/> gets the variable with the index.</summary>
	private static void ForEachItem(CodeBuilder code, int length, Action<int> body)
	{
		int index = code.DeclareLocal("I");
		var next = code.NewBlockLabel();
		var done = code.NewBlockLabel();
		code.Mark(next);
		code.Load(index);
		code.PushInt(length);
		code.Branch(Opcode.IfIcmpge, done);
		body(index);
		code.Increment(index, 1);
		code.Jump(next);
		code.Mark(done);
	}

	public const string CopyValueMethod = "$copyValue", PutMethod = "$put", ResetMethod = "$reset";

	/// <summary>
	/// What the class of System.ValueType has for code that handles the elements of an array without knowing
	/// their type (Array.Copy, Array.Clear, Clone): the core library calls these by name. As they are here,
	/// they are right for a box, which is an object like any other; a struct class has its own.
	///   * <c>$copyValue()</c>: the value as an object nothing else holds.
	///   * <c>$put(array, index)</c>: the element takes this value.
	///   * <c>$reset(array, index)</c>: the element, which holds this object, becomes the default value.
	///   * <c>$isArray(object)</c>: the object is an array of structs.
	///   * <c>$values(object)</c>: that array.
	/// </summary>
	private static void EmitValueTypeMethods(JavaEmitState state, ClassWriter writer)
	{
		string name = state.Names.HomeClass(state.Types.ValueType);
		string array = "[L" + name + ";";

		var copy = writer.AddMethod(Access.Public, CopyValueMethod, "()L" + name + ";");
		copy.Load(copy.This);
		copy.Return();

		var put = writer.AddMethod(Access.Public, PutMethod, "(" + array + "I)V");
		put.Load(put.Parameter(0));
		put.Load(put.Parameter(1));
		put.Load(put.This);
		put.Op(Opcode.Aastore);
		put.Return();

		var reset = writer.AddMethod(Access.Public, ResetMethod, "(" + array + "I)V");
		reset.Load(reset.Parameter(0));
		reset.Load(reset.Parameter(1));
		reset.PushNull();
		reset.Op(Opcode.Aastore);
		reset.Return();

		// an array of a class derived from this one that nothing derives from: the class of a struct. (The classes
		// of the boxes are such classes too, but an array of numbers is an array of numbers.)
		var isArray = writer.AddMethod(Access.Public | Access.Static, "$isArray", "(Ljava/lang/Object;)Z");
		var no = isArray.NewLabel();
		isArray.Load(isArray.Parameter(0));
		isArray.InstanceOf(array);
		isArray.Branch(Opcode.Ifeq, no);
		isArray.Load(isArray.Parameter(0));
		isArray.InvokeVirtual("java/lang/Object", "getClass", "()Ljava/lang/Class;");
		isArray.InvokeVirtual("java/lang/Class", "getComponentType", "()Ljava/lang/Class;");
		isArray.InvokeVirtual("java/lang/Class", "getModifiers", "()I");
		isArray.PushInt(Access.Final);
		isArray.Op(Opcode.Iand);
		isArray.PushInt(4);
		isArray.Op(Opcode.Ishr);
		isArray.Return();
		isArray.Mark(no);
		isArray.PushInt(0);
		isArray.Return();

		var values = writer.AddMethod(Access.Public | Access.Static, "$values", "(Ljava/lang/Object;)" + array);
		values.Load(values.Parameter(0));
		values.CheckCast(array);
		values.Return();
	}

	/// <summary>The methods of <see cref="EmitValueTypeMethods"/> as a struct class has them: an element keeps its object.</summary>
	private static void EmitStructValueMethods(JavaEmitState state, ResolvedType type, ClassWriter writer)
	{
		string name = state.Names.HomeClass(type);
		string descriptor = "L" + name + ";";
		string valueType = state.Names.HomeClass(state.Types.ValueType);
		string array = "[L" + valueType + ";";

		var copy = writer.AddMethod(Access.Public, CopyValueMethod, "()L" + valueType + ";");
		copy.Load(copy.This);
		copy.InvokeVirtual(name, CopyMethod, "()" + descriptor);
		copy.Return();

		var put = writer.AddMethod(Access.Public, PutMethod, "(" + array + "I)V");
		put.Load(put.Parameter(0));
		put.Load(put.Parameter(1));
		put.Op(Opcode.Aaload);
		put.CheckCast(name);
		put.Load(put.This);
		put.InvokeVirtual(name, SetMethod, "(" + descriptor + ")V");
		put.Return();

		var reset = writer.AddMethod(Access.Public, ResetMethod, "(" + array + "I)V");
		reset.Load(reset.This);
		reset.InvokeVirtual(name, ClearMethod, "()V");
		reset.Return();
	}

	public const string BitsMethod = "$bits", WithMethod = "$with";

	/// <summary>
	/// What the class of an enum has for System.Enum, which does not know the type of the number:
	/// <c>$bits</c> is the number as 64 bits (a signed one with its sign, an unsigned one without), and
	/// <c>$with</c> makes an object of the same enum with another number. The class of System.Enum declares
	/// the two.
	/// </summary>
	private static void EmitEnumMethods(JavaEmitState state, ResolvedType type, ClassWriter writer)
	{
		var names = state.Names;
		string made = "(J)L" + names.HomeClass(state.Types.Enum) + ";";
		if (type == state.Types.Enum)
		{
			writer.AddAbstractMethod(Access.Public, BitsMethod, "()J");
			writer.AddAbstractMethod(Access.Public, WithMethod, made);
			return;
		}

		string name = names.HomeClass(type);
		string stored = names.FieldDescriptor(type);
		var kind = type.ElementType!.Kind;

		var bits = writer.AddMethod(Access.Public, BitsMethod, "()J");
		bits.Load(bits.This);
		bits.GetField(name, ValueField, stored);
		if (stored != "J")
		{
			if (kind == ResolvedTypeKind.Byte)
			{
				bits.PushInt(255);
				bits.Op(Opcode.Iand);
			}
			bits.Op(Opcode.I2l);
			if (kind == ResolvedTypeKind.UInt32)
			{
				bits.PushLong(0xFFFFFFFFL);
				bits.Op(Opcode.Land);
			}
		}
		bits.Return();

		var with = writer.AddMethod(Access.Public, WithMethod, made);
		NewInstance(state, with, type);
		with.Op(Opcode.Dup);
		with.Load(with.Parameter(0));
		if (stored != "J")
		{
			with.Op(Opcode.L2i);
			if (stored == "B") with.Op(Opcode.I2b);
			else if (stored == "S") with.Op(Opcode.I2s);
			else if (stored == "C") with.Op(Opcode.I2c);
		}
		with.PutField(name, ValueField, stored);
		with.Return();
	}

	/// <summary><c>$box</c> of a primitive type or an enum: the object that holds a number of the type.</summary>
	private static void EmitBoxMethod(JavaEmitState state, ResolvedType type, ClassWriter writer)
	{
		var names = state.Names;
		string name = names.HomeClass(type);

		var box = writer.AddMethod(Access.Public | Access.Static, BoxMethod, "(" + names.Descriptor(type) + ")L" + name + ";");
		NewInstance(state, box, type);
		box.Op(Opcode.Dup);
		box.Load(box.Parameter(0));
		box.PutField(name, ValueField, names.FieldDescriptor(type));
		box.Return();

		if (!UnboxesLoosely(type)) return;

		// $unbox: the number in a box of this type, or of a type .NET takes for it
		string stored = names.FieldDescriptor(type);
		var kind = JavaNames.Underlying(type).Kind;
		var unbox = writer.AddMethod(Access.Public | Access.Static, UnboxMethod, "(Ljava/lang/Object;)" + names.Descriptor(type));
		var classes = new List<string> { name };
		foreach (var other in state.Program.UsedTypes)
		{
			if (other != type && other.IsBoxed && UnboxesLoosely(other) && JavaNames.Underlying(other).Kind == kind && IsValueClass(state, other)) classes.Add(names.HomeClass(other));
		}
		classes.Add(name);
		for (int i = 0; i < classes.Count; ++i)
		{
			// the last one takes every object: the JVM throws for null and for an object of another class
			Label? next = null;
			if (i + 1 < classes.Count)
			{
				next = unbox.NewLabel();
				unbox.Load(unbox.Parameter(0));
				unbox.InstanceOf(classes[i]);
				unbox.Branch(Opcode.Ifeq, next);
			}
			unbox.Load(unbox.Parameter(0));
			unbox.CheckCast(classes[i]);
			unbox.GetField(classes[i], ValueField, stored);
			if (kind == ResolvedTypeKind.Byte)
			{
				unbox.PushInt(255);
				unbox.Op(Opcode.Iand);
			}
			unbox.Return();
			if (next != null) unbox.Mark(next);
		}
	}

	public const string UnboxMethod = "$unbox";

	/// <summary>
	/// Unboxing takes the box of another type for the type, as .NET does: an enum and the integer type it
	/// is stored as are unboxed as each other, and so are two enums that are stored as the same type.
	/// (A type test is exact: a boxed enum is no <c>int</c> to <c>is</c>.)
	/// </summary>
	public static bool UnboxesLoosely(ResolvedType type)
	{
		return JavaNames.Underlying(type).Kind is ResolvedTypeKind.SByte or ResolvedTypeKind.Byte or ResolvedTypeKind.Int16 or ResolvedTypeKind.UInt16
			or ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64;
	}

	/// <summary>
	/// Pushes what the method with the code of an instance method takes as its object, in an instance
	/// method of the class: the object, or for a primitive type and an enum the number in the box.
	/// </summary>
	private static void PushReceiver(JavaEmitState state, ResolvedType type, ResolvedMethod implementation, CodeBuilder code)
	{
		code.Load(code.This);
		if (implementation.DeclaringType != type || !JavaNames.PassesThisByValue(type)) return;

		code.GetField(state.Names.HomeClass(type), ValueField, state.Names.FieldDescriptor(type));
		if (JavaNames.Underlying(type).Kind == ResolvedTypeKind.Byte)
		{
			code.PushInt(255);
			code.Op(Opcode.Iand);
		}
	}

	private static bool HasCode(JavaEmitState state, ResolvedMethod method)
	{
		return (method.Body != null || JavaMethodEmitter.IsDelegateInvoke(method)) && state.ClassOf(method.DeclaringType) != null;
	}

	/// <summary>
	/// The method can be called as a static method of the class of its type: it has code, or it is a member
	/// of Java declared by a type with a class of its own, which then gets a static method that calls it.
	/// </summary>
	public static bool IsCallable(JavaEmitState state, ResolvedMethod method)
	{
		if (HasCode(state, method)) return true;
		if (method.Body != null || state.Names.IsJavaClass(method.DeclaringType)) return false;
		if (state.ClassOf(method.DeclaringType) is not { } home || state.BindingOf(method) is not { } binding) return false;
		if (state.Wrapped.Add(method)) JavaMethodEmitter.EmitBoundWrapper(state, home, method, binding);
		return true;
	}

	/// <summary>The methods of the virtual table the class implements itself.</summary>
	/// <summary>The finalizer of the objects of a class; null when no class up to System.Object has one.</summary>
	private static ResolvedMethod? FinalizerOf(JavaEmitState state, ResolvedType type)
	{
		foreach (var slot in type.VTable)
		{
			if (!JavaNames.IsFinalize(slot.Declaration)) continue;
			return state.Names.IsJavaClass(slot.Implementation.DeclaringType) ? null : slot.Implementation;
		}
		return null;
	}

	/// <summary>The first class with a finalizer among the class and its base classes; null when none has one.</summary>
	private static ResolvedType? FirstFinalized(JavaEmitState state, ResolvedType type)
	{
		if (type.IsInterface || type.IsValueType || FinalizerOf(state, type) == null) return null;
		var first = type;
		while (first.BaseType is { } baseType && !state.Names.IsJavaClass(baseType) && FinalizerOf(state, baseType) != null) first = baseType;
		return first;
	}

	/// <summary>
	/// What the first class with a finalizer in a line of classes has for it (JavaEmitState.Finalizers): the
	/// <c>finalize</c> the JVM calls, the three fields, and the methods of the interface but the one that
	/// runs the finalizer, which every class with a finalizer has as the method of its slot.
	/// </summary>
	private static void EmitFinalized(string name, ClassWriter writer)
	{
		const string Suppressed = JavaEmitState.SuppressedField, Fired = JavaEmitState.FiredField, Guardian = JavaEmitState.GuardianField;
		writer.AddInterface(JavaEmitState.FinalizedInterface);
		writer.AddField(Access.Public | Access.Volatile, Suppressed, "Z");
		writer.AddField(Access.Public | Access.Volatile, Fired, "Z");
		writer.AddField(Access.Public | Access.Volatile, Guardian, "Ljava/lang/Object;");

		void Due(CodeBuilder code)
		{
			code.Load(code.This);
			code.InvokeStatic(JavaEmitState.FinalizersClass, JavaEmitState.DueMethod, "(Ljava/lang/Object;)V");
		}

		// the JVM calls this once
		var code = writer.AddMethod(Access.Protected, "finalize", "()V");
		var done = code.NewLabel();
		code.Load(code.This);
		code.PushInt(1);
		code.PutField(name, Fired, "Z");
		code.Load(code.This);
		code.GetField(name, Suppressed, "Z");
		code.Branch(Opcode.Ifne, done);
		Due(code);
		code.Mark(done);
		code.Return();

		code = writer.AddMethod(Access.Public, JavaEmitState.SuppressMethod, "()V");
		code.Load(code.This);
		code.PushInt(1);
		code.PutField(name, Suppressed, "Z");
		code.Load(code.This);
		code.PushNull();
		code.PutField(name, Guardian, "Ljava/lang/Object;");
		code.Return();

		// the finalizer runs (again): the JVM does not call finalize() a second time, so a guardian does
		code = writer.AddMethod(Access.Public, JavaEmitState.RegisterMethod, "()V");
		done = code.NewLabel();
		code.Load(code.This);
		code.PushInt(0);
		code.PutField(name, Suppressed, "Z");
		code.Load(code.This);
		code.GetField(name, Fired, "Z");
		code.Branch(Opcode.Ifeq, done);
		code.Load(code.This);
		code.New(JavaEmitState.GuardianClass);
		code.Op(Opcode.Dup);
		code.Load(code.This);
		code.InvokeSpecial(JavaEmitState.GuardianClass, "<init>", "(L" + JavaEmitState.FinalizedInterface + ";)V");
		code.PutField(name, Guardian, "Ljava/lang/Object;");
		code.Mark(done);
		code.Return();

		// called by the finalize() of a guardian: it counts only while it is the guardian of the object
		code = writer.AddMethod(Access.Public, JavaEmitState.GuardedMethod, "(Ljava/lang/Object;)V");
		done = code.NewLabel();
		code.Load(code.This);
		code.GetField(name, Guardian, "Ljava/lang/Object;");
		code.Load(code.Parameter(0));
		code.Branch(Opcode.IfAcmpne, done);
		code.Load(code.This);
		code.PushNull();
		code.PutField(name, Guardian, "Ljava/lang/Object;");
		code.Load(code.This);
		code.GetField(name, Suppressed, "Z");
		code.Branch(Opcode.Ifne, done);
		Due(code);
		code.Mark(done);
		code.Return();
	}

	private static void EmitSlots(JavaEmitState state, ResolvedType type, ClassWriter writer)
	{
		var names = state.Names;
		var written = new HashSet<string>(StringComparer.Ordinal);
		bool namesItself = false;
		var toString = state.Types.Object.FindMethod("ToString", []);

		foreach (var slot in type.VTable)
		{
			var implementation = slot.Implementation;
			if (toString != null && slot.Declaration == toString && state.BindingOf(implementation) != null && names.IsJavaClass(implementation.DeclaringType))
			{
				// nobody up to System.Object says what the object is as text
				namesItself = true;
			}
			if (implementation.DeclaringType != type) continue;
			if (implementation.GenericArguments.Count != 0 || implementation.Definition.HasGenericParameters) continue;
			string name = names.SlotName(slot.Declaration);

			// (a type only the declaration of a slot names needs no class: JavaNames.Declaring)
			names.Declaring = true;
			string descriptor = names.SlotDescriptor(slot.Declaration);
			names.Declaring = false;
			if (!written.Add(name + descriptor)) continue;

			if (implementation.IsAbstract)
			{
				if (type.IsAbstract) writer.AddAbstractMethod(Access.Public, name, descriptor);
				continue;
			}
			if (!IsCallable(state, implementation))
			{
				// The compiler left the method out: every object the program makes of this type is of a type
				// that overrides it. A call names the slot on the class that declares it, and the JVM looks
				// for the method there before it looks at the object, so the class needs one all the same.
				var missing = writer.AddMethod(Access.Public, name, descriptor);
				missing.New("java/lang/AbstractMethodError");
				missing.Op(Opcode.Dup);
				missing.InvokeSpecial("java/lang/AbstractMethodError", "<init>", "()V");
				missing.Throw();
				continue;
			}

			var code = writer.AddMethod(Access.Public, name, descriptor);
			PushReceiver(state, type, implementation, code);
			for (int i = 0; i < implementation.ParameterTypes.Count; ++i) code.Load(code.Parameter(i));
			code.InvokeStatic(names.HomeClass(type), names.MethodName(implementation), names.MethodDescriptor(implementation));
			code.Return();
		}

		// Java would answer with the name of the class and a number; .NET answers with the name of the type
		if (namesItself && (type.IsConstructed || type.IsBoxed) && written.Add("toString()Ljava/lang/String;"))
		{
			var code = writer.AddMethod(Access.Public, "toString", "()Ljava/lang/String;");
			code.PushString(type.FullName.Replace('/', '+'));
			code.Return();
		}
	}

	/// <summary>The methods of the interfaces of the class, each handing on to what the class implements it with.</summary>
	private static void EmitInterfaceMethods(JavaEmitState state, ResolvedType type, ClassWriter writer)
	{
		var names = state.Names;
		var written = new HashSet<string>(StringComparer.Ordinal);

		foreach (var implemented in state.InterfacesOf(type))
		{
			// (an interface of Java has its methods under the names Java gives them: a class of the program
			// that implements java.lang.Runnable has a run() Java can call)
			if (!names.IsJavaClass(implemented) && state.ClassOf(implemented) == null) continue;
			bool inherited = type.BaseType is { } baseType && baseType.Implements(implemented) && !names.IsJavaClass(baseType);

			foreach (var method in implemented.InterfaceMethods)
			{
				if (method.GenericArguments.Count != 0 || method.Definition.HasGenericParameters) continue;
				var implementation = type.FindInterfaceImplementation(method);
				if (implementation == null) continue;

				// the method the base class has for it does the same
				if (inherited && type.BaseType!.FindInterfaceImplementation(method) == implementation) continue;

				string name = names.SlotName(method);
				string descriptor = names.SlotDescriptor(method);
				if (!written.Add(name + descriptor)) continue;

				if (implementation.IsAbstract)
				{
					// an abstract class leaves it to the classes derived from it, which get this method themselves
					continue;
				}
				if (!IsCallable(state, implementation)) continue;

				var code = writer.AddMethod(Access.Public, name, descriptor);
				PushReceiver(state, type, implementation, code);
				for (int i = 0; i < method.ParameterTypes.Count; ++i) code.Load(code.Parameter(i));
				code.InvokeStatic(names.HomeClass(implementation.DeclaringType), names.MethodName(implementation), names.MethodDescriptor(implementation), implementation.DeclaringType.IsInterface);
				code.Return();
			}
		}
	}
}
