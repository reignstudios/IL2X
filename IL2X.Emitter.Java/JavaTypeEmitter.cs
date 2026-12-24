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
		switch (type.Kind)
		{
			case ResolvedTypeKind.Class or ResolvedTypeKind.Interface:
				// a static class is only a place for static members too
				if (!state.Names.IsJavaClass(type) && !(type.IsAbstract && type.IsSealed)) return true;
				break;
			case ResolvedTypeKind.Struct or ResolvedTypeKind.Enum:
				break;
			default:
				if (!type.IsPrimitive) return false;
				break;
		}

		// only a place for static members: there when there are any
		return state.Program.MethodsOf(type).Any(method => method.Body != null) || type.StaticFields.Any(field => field.IsUsed);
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
			super = JavaNames.JavaSuperclassOf(type) ?? (type.BaseType is { } baseType ? names.ClassName(baseType) : "java/lang/Object");
		}
		else
		{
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

		// ---- what the class is
		if (isInterface || isClass)
		{
			foreach (var implemented in type.Interfaces)
			{
				if (names.JavaClassOf(implemented) is { } javaInterface) writer.AddInterface(javaInterface);
				else if (state.ClassOf(implemented) != null) writer.AddInterface(names.HomeClass(implemented));
			}
		}

		// ---- fields
		if (isClass)
		{
			foreach (var field in type.InstanceFields) writer.AddField(Access.Public, names.FieldName(field), names.FieldDescriptor(field.FieldType));
		}
		if (!isInterface)
		{
			foreach (var field in type.StaticFields)
			{
				if (field.InitialValue != null || field.IsThreadStatic) continue;
				writer.AddField(Access.Public | Access.Static, names.FieldName(field), names.FieldDescriptor(field.FieldType));
			}
		}

		// ---- the constructor of the JVM
		if (isClass)
		{
			var init = writer.AddMethod(Access.Public, "<init>", "()V");
			init.Load(init.This);
			init.InvokeSpecial(JavaNames.JavaSuperclassOf(type) ?? (type.BaseType is { } baseType ? names.ClassName(baseType) : "java/lang/Object"), "<init>", "()V");
			init.Return();
		}

		// ---- the code of the methods
		foreach (var method in state.Program.MethodsOf(type))
		{
			if (method.Body != null) JavaMethodEmitter.Emit(state, writer, method);
		}

		if (state.Program.ModuleInitializers.Contains(type))
		{
			writer.AddMethod(Access.Public | Access.Static | Access.Synthetic, InitMethod, "()V").Return();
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
		if (isClass)
		{
			EmitSlots(state, type, writer);
			EmitInterfaceMethods(state, type, writer);
		}
	}

	private static bool HasCode(JavaEmitState state, ResolvedMethod method) => method.Body != null && state.ClassOf(method.DeclaringType) != null;

	/// <summary>The methods of the virtual table the class implements itself.</summary>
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
			string descriptor = names.SlotDescriptor(slot.Declaration);
			if (!written.Add(name + descriptor)) continue;

			if (implementation.IsAbstract)
			{
				if (type.IsAbstract) writer.AddAbstractMethod(Access.Public, name, descriptor);
				continue;
			}
			if (!HasCode(state, implementation)) continue;

			var code = writer.AddMethod(Access.Public, name, descriptor);
			code.Load(code.This);
			for (int i = 0; i < implementation.ParameterTypes.Count; ++i) code.Load(code.Parameter(i));
			code.InvokeStatic(names.HomeClass(type), names.MethodName(implementation), names.MethodDescriptor(implementation));
			code.Return();
		}

		// Java would answer with the name of the class and a number; .NET answers with the name of the type
		if (namesItself && type.IsConstructed && written.Add("toString()Ljava/lang/String;"))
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

		foreach (var implemented in type.Interfaces)
		{
			if (names.IsJavaClass(implemented) || state.ClassOf(implemented) == null) continue;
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
				if (!HasCode(state, implementation)) continue;

				var code = writer.AddMethod(Access.Public, name, descriptor);
				code.Load(code.This);
				for (int i = 0; i < method.ParameterTypes.Count; ++i) code.Load(code.Parameter(i));
				code.InvokeStatic(names.HomeClass(implementation.DeclaringType), names.MethodName(implementation), names.MethodDescriptor(implementation), implementation.DeclaringType.IsInterface);
				code.Return();
			}
		}
	}
}
