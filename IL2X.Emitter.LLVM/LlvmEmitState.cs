using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>What the parts of the LLVM emitter share while one program is generated.</summary>
internal sealed class LlvmEmitState
{
	public LlvmEmitState(CompiledProgram program, LlvmTargetDescription target, DiagnosticBag diagnostics)
	{
		Program = program;
		Target = target;
		Diagnostics = diagnostics;
		Names = new LlvmNames(program);
		Strings = new LlvmStringTable(this);
		Bridge = new LlvmBridge(this);
		Threads = ThreadStarts.CanStartThreads(program.Methods);
	}

	public CompiledProgram Program { get; }
	public TypeSystemContext Types => Program.Types;
	public LlvmTargetDescription Target { get; }
	public DiagnosticBag Diagnostics { get; }
	public LlvmNames Names { get; }
	public LlvmLayout Layout { get; } = new();
	public LlvmRuntime Runtime { get; } = new();
	public LlvmStringTable Strings { get; }
	public LlvmBridge Bridge { get; }

	public bool PortableGc => Target.GarbageCollector == LlvmGarbageCollector.Portable;

	/// <summary>
	/// The program can start threads, so it is built with the thread safe runtime and its static constructors
	/// run once whatever thread comes first. The same question the analysis asks (see <see cref="ThreadStarts"/>).
	/// </summary>
	public bool Threads { get; }

	/// <summary>What the emitter cannot generate yet: an error that names the feature, so that no program is built without it.</summary>
	public static CompilationException NotSupported(string what) => new(what + " not supported by the LLVM target yet");

	/// <summary>
	/// Whether the emitter writes a function for the method. Methods mapped to native functions, intrinsics
	/// and abstract methods have none.
	/// </summary>
	public static bool HasFunction(ResolvedMethod method)
	{
		if (method.GetNativeExtern(NativeTarget.C) != null) return false;

		// an intrinsic with a body is an optional one: calls the compiler did not replace run the body
		return method.HasILBody || method.IsRuntimeImplemented;
	}

	// ---- types of values ----

	/// <summary>
	/// The LLVM type of a value of the type. Integers have no sign in LLVM: whether a value is extended with
	/// its sign is said by the instruction that widens it, from the managed type (<see cref="IsUnsigned"/>).
	/// </summary>
	public string ValueType(ResolvedType type)
	{
		switch (type.Kind)
		{
			case ResolvedTypeKind.Void: return "void";
			case ResolvedTypeKind.Boolean:
			case ResolvedTypeKind.SByte:
			case ResolvedTypeKind.Byte: return "i8";
			case ResolvedTypeKind.Char:
			case ResolvedTypeKind.Int16:
			case ResolvedTypeKind.UInt16: return "i16";
			case ResolvedTypeKind.Int32:
			case ResolvedTypeKind.UInt32: return "i32";
			case ResolvedTypeKind.Int64:
			case ResolvedTypeKind.UInt64:
			case ResolvedTypeKind.IntPtr:
			case ResolvedTypeKind.UIntPtr: return "i64";
			case ResolvedTypeKind.Single: return "float";
			case ResolvedTypeKind.Double: return "double";
			case ResolvedTypeKind.Enum: return ValueType(type.ElementType!);
			case ResolvedTypeKind.Struct: throw NotSupported($"Values of struct types ({type.FullName}) are");
			default: return "ptr";
		}
	}

	/// <summary>Whether a value of the integer type is widened with zeros, as C does for its unsigned types.</summary>
	public static bool IsUnsigned(ResolvedType type)
	{
		return type.Kind switch
		{
			ResolvedTypeKind.Boolean or ResolvedTypeKind.Char or ResolvedTypeKind.Byte or ResolvedTypeKind.UInt16
				or ResolvedTypeKind.UInt32 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.UIntPtr => true,
			ResolvedTypeKind.Enum => IsUnsigned(type.ElementType!),
			_ => false
		};
	}

	/// <summary>The value every variable of the LLVM type starts with when its method asks for zeroed locals.</summary>
	public static string Zero(string valueType) => valueType switch
	{
		"ptr" => "null",
		"float" or "double" => "0.0",
		_ => "0"
	};

	// ---- symbols of the program, declared in the module that uses them ----

	/// <summary>The runtime description of a type as an address.</summary>
	public string TypeInfo(LlvmModule module, ResolvedType type)
	{
		string name = Names.TypeInfo(type);
		module.UsesTypeDescription = true;
		module.Declare(name, "@" + name + " = external constant " + LlvmModule.TypeDescription);
		return "@" + name;
	}

	/// <summary>The runtime description of a type as the value of a member of a table: null for a type the program has no description of.</summary>
	public string TypeInfoOrNull(LlvmModule module, ResolvedType? type)
	{
		return type is { RequiresRuntimeType: true } ? TypeInfo(module, type) : "null";
	}

	/// <summary>The function generated for a method as the operand of a call.</summary>
	public string Function(LlvmModule module, ResolvedMethod method)
	{
		string name = Names.Method(method);
		module.Declare(name, "declare " + Signature(method, name, named: false));
		return "@" + name;
	}

	/// <summary>
	/// 'RESULT @name(PARAMETERS)' of the function of a method. The receiver comes first. Parameters are passed
	/// as the platform passes the same values of C, which is what the functions of the runtime are called with:
	/// small integers as they are (no extension the callee could rely on), references and addresses as pointers.
	/// </summary>
	public string Signature(ResolvedMethod method, string name, bool named)
	{
		var builder = new System.Text.StringBuilder();
		builder.Append(ValueType(method.ReturnType)).Append(" @").Append(name).Append('(');
		int index = 0;
		if (!method.IsStatic) Append(method.ThisType!);
		foreach (var parameterType in method.ParameterTypes) Append(parameterType);
		return builder.Append(')').ToString();

		void Append(ResolvedType type)
		{
			if (index != 0) builder.Append(", ");
			builder.Append(ValueType(type));
			if (named) builder.Append(" %p").Append(index.ToString(System.Globalization.CultureInfo.InvariantCulture));
			++index;
		}
	}

	/// <summary>The global variable of a static field as an address.</summary>
	public string StaticField(LlvmModule module, ResolvedField field)
	{
		if (field.IsThreadStatic) throw NotSupported($"Thread static fields ({field.FullName}) are");
		string name = Names.StaticField(field);
		module.Declare(name, "@" + name + " = external global " + ValueType(field.FieldType));
		return "@" + name;
	}

	/// <summary>The flag that says whether the static constructor of a type has run, as an address.</summary>
	public string StaticInitFlag(LlvmModule module, ResolvedType type)
	{
		string name = Names.StaticInitFlag(type);
		module.Declare(name, "@" + name + " = external global i8");
		return "@" + name;
	}

	/// <summary>The function that runs the static constructor of a type, as the operand of a call.</summary>
	public string StaticInitFunction(LlvmModule module, ResolvedType type)
	{
		string name = Names.StaticInitFunction(type);
		module.Declare(name, "declare void @" + name + "()");
		return "@" + name;
	}
}
