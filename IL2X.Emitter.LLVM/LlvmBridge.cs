using System.Globalization;
using System.Text;
using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// The bridge between the IR of the program and native code: one C function for each [NativeExtern] method
/// the program calls, in one C file (il2x_bridge.c).
///
/// A [NativeExtern] method names something a C compiler understands after including a header: a function of
/// the runtime, of the C library or of the system, but just as well a macro, a compiler intrinsic or a
/// function whose declared types are not the managed ones (size_t, const char*, a struct of the system).
/// IR can only call a symbol whose exact machine level signature it declares itself. So the IR calls the
/// bridge function, whose signature is made of the managed types and nothing else, and the bridge function is
/// C: it includes the header and makes the call the C emitter would write in place.
///
/// The extra call costs nothing in a release build: the program is linked as IR (ThinLTO, see LlvmToolchain),
/// the bridge is compiled to IR as well, and LLVM inlines a bridge function and what it calls of the runtime
/// into its caller.
///
/// Two kinds of [NativeExtern] methods are more than a call with the arguments of the caller, both of them
/// the intrinsics of a SIMD level (il2x_simd.h):
///  - A vector struct (Vector128&lt;T&gt;, ...) is passed to an intrinsic as the vector type of the C compiler
///    and comes back as one. The IR knows a struct as its bytes, so the bridge has a struct of its own for each
///    vector type, of the same size and alignment, and converts it with the functions il2x_simd.h defines for
///    it (IL2X_SIMD_VECTOR_*), as the C emitter does where it calls the intrinsic.
///  - An immediate operand ([ConstantExpected]) has to be a literal where the intrinsic is called. A parameter
///    is none, so there is one bridge function for each combination of constants the program calls the method
///    with, which has the literals in its body and no parameters for them.
/// Another struct by value is not supported yet: nothing in the core library passes one.
///
/// Where a vector struct travels in general registers (<see cref="LlvmCallRules.VectorsOfCByAddress"/>), a call
/// by name goes to a second form of the bridge function, '..._at', which takes the address of each vector and
/// of the memory for its result. A function that is called through its address is the first form.
/// </summary>
internal sealed class LlvmBridge
{
	public const string FileName = "il2x_bridge.c";

	/// <summary>One bridge function: of a method, and of the constants it is called with when it has immediate operands (a value for each such parameter, null for the others).</summary>
	/// <param name="VectorsAt">The function takes the address of each vector struct and, first, of the memory for a vector it returns.</param>
	private sealed record Entry(ResolvedMethod Method, IReadOnlyList<long?>? Immediates, string Name, bool VectorsAt);

	private readonly LlvmEmitState state;
	private readonly Dictionary<(ResolvedMethod Method, string Immediates), Entry> functions = [];
	private readonly List<Entry> entries = [];
	private readonly List<ResolvedType> vectorTypes = [];

	public LlvmBridge(LlvmEmitState state)
	{
		this.state = state;
	}

	public bool IsUsed => entries.Count != 0;

	/// <summary>The headers the [NativeExtern] methods the program calls name, in the order of their first use.</summary>
	public IEnumerable<string> Headers => entries.Select(entry => entry.Method.GetNativeExtern(NativeTarget.C)!.Header).Where(header => header != null).Select(header => header!).Distinct();

	/// <summary>
	/// The bridge function of a [NativeExtern] method as the operand of a call, declared in the module.
	/// <paramref name="immediates"/> has the constant of the call for each immediate operand of the method and
	/// null for every other parameter: the function then takes the other parameters only. With
	/// <paramref name="vectorsAt"/> it is the form that takes its vectors by address (<see cref="VectorsAt"/>).
	/// </summary>
	public string Function(LlvmModule module, ResolvedMethod method, IReadOnlyList<long?>? immediates = null, bool vectorsAt = false)
	{
		string key = (vectorsAt ? "at:" : "") + (immediates == null ? "" : string.Join(",", immediates.Select(value => value?.ToString(CultureInfo.InvariantCulture) ?? "")));
		if (!functions.TryGetValue((method, key), out var entry))
		{
			if (method.GetNativeExtern(NativeTarget.C) == null) throw new CompilationException($"Internal error: '{method.FullName}' is not mapped to a native function");
			if (!method.IsStatic) throw new CompilationException($"[NativeExtern] methods must be static: {method.FullName}");

			// the types have to be ones the bridge can write before the function is promised to a caller
			string name = state.Names.BridgeFunction(method) + (vectorsAt ? "_at" : "");
			for (int i = 0; i != method.ParameterTypes.Count; ++i)
			{
				if (immediates?[i] is { } immediate)
				{
					name += "_" + (immediate < 0 ? "m" : "") + Math.Abs((decimal)immediate).ToString(CultureInfo.InvariantCulture);
					continue;
				}
				if (IsConstantExpected(method, i))
				{
					// Deviation from .NET, as on the C target: the intrinsic only compiles with a literal, and a function that is called through its address has none
					throw new CompilationException($"'{method.FullName}' can only be called directly: argument '{method.Definition.Parameters[i].Name}' is an immediate operand of the instruction and must be a constant");
				}
				CType(method.ParameterTypes[i], method);
			}
			if (method.ReturnType.Kind != ResolvedTypeKind.Void) CType(method.ReturnType, method);

			entry = new Entry(method, immediates, name, vectorsAt);
			functions.Add((method, key), entry);
			entries.Add(entry);
		}
		module.Declare(entry.Name, "declare " + state.FunctionType(method.ReturnType, PassedParameters(entry).Select(index => method.ParameterTypes[index]), "@" + entry.Name, named: false, ofC: true, vectorsAt));
		return "@" + entry.Name;
	}

	/// <summary>
	/// Whether a call of the method by name goes to the form of its bridge function that takes vectors by
	/// address: the rules of the platform pass a vector struct in general registers, and the method has one.
	/// </summary>
	public bool VectorsAt(ResolvedMethod method)
	{
		return state.Calls.VectorsOfCByAddress && (method.ReturnType.IsNativeVector || method.ParameterTypes.Any(type => type.IsNativeVector));
	}

	/// <summary>The parameters of the method a bridge function has parameters for: all but the immediate operands.</summary>
	private static IEnumerable<int> PassedParameters(Entry entry)
	{
		return Enumerable.Range(0, entry.Method.ParameterTypes.Count).Where(index => entry.Immediates?[index] == null);
	}

	/// <summary>The C file with the bridge functions of the program.</summary>
	public string Generate()
	{
		var output = new StringBuilder();
		output.Append("/* Generated by IL2X. Do not edit: changes are overwritten when the program is published again. */\n");
		output.Append("#include \"").Append(LlvmRuntimeFiles.RuntimeHeader).Append("\"\n");
		foreach (string header in Headers.Order(StringComparer.Ordinal))
		{
			if (header != LlvmRuntimeFiles.RuntimeHeader) output.Append(IncludeDirective(header)).Append('\n');
		}
		output.Append("\n/*\n");
		output.Append(" * The code of the program is LLVM IR. It calls native code through these functions: each takes and returns\n");
		output.Append(" * the managed types of a [NativeExtern] method and makes the call the method stands for, which only C can\n");
		output.Append(" * write (the name can be a macro, and the declared types are those of the header).\n");
		output.Append(" */\n");

		// The vector structs: the bytes the IR passes, as a struct of the size and alignment LlvmLayout gives the
		// type, with the two functions that convert it to the vector type of the compiler and back.
		foreach (var type in vectorTypes)
		{
			string name = state.Names.Type(type);
			int alignment = state.Layout.AlignOf(type);
			string part = alignment switch
			{
				8 => "il2x_u64",
				4 => "il2x_u32",
				2 => "il2x_u16",
				_ => "il2x_u8"
			};
			int parts = state.Layout.SizeOf(type) / Math.Min(alignment, 8);
			output.Append("\n/* ").Append(type.FullName.Replace("*/", "* /")).Append(" */\n");
			output.Append("typedef struct ").Append(name).Append(" { ").Append(part).Append(" parts[").Append(parts.ToString(CultureInfo.InvariantCulture)).Append("]; } ").Append(name).Append(";\n");
			output.Append("IL2X_SIMD_VECTOR_").Append(LlvmSimd.NativeVectorKind(type, state.Simd)).Append('(').Append(name).Append(")\n");
		}

		foreach (var entry in entries)
		{
			var method = entry.Method;
			var native = method.GetNativeExtern(NativeTarget.C)!;
			string returnType = method.ReturnType.Kind == ResolvedTypeKind.Void ? "void" : CType(method.ReturnType, method);

			var parameters = new StringBuilder();
			var arguments = new StringBuilder();
			for (int i = 0; i != method.ParameterTypes.Count; ++i)
			{
				if (i != 0) arguments.Append(", ");
				if (entry.Immediates?[i] is { } immediate)
				{
					arguments.Append(immediate.ToString(CultureInfo.InvariantCulture));
					continue;
				}

				var parameterType = method.ParameterTypes[i];
				string argument = "a" + i.ToString(CultureInfo.InvariantCulture);
				if (parameters.Length != 0) parameters.Append(", ");
				bool vectorAt = entry.VectorsAt && parameterType.IsNativeVector;
				parameters.Append(vectorAt ? "const " : "").Append(CType(parameterType, method)).Append(vectorAt ? "* " : " ").Append(argument);
				if (vectorAt) arguments.Append(state.Names.Type(parameterType)).Append("__simd_load(").Append(argument).Append(')');
				else if (parameterType.IsNativeVector) arguments.Append(state.Names.Type(parameterType)).Append("__to_simd(").Append(argument).Append(')');
				else arguments.Append(argument);
			}
			bool resultAt = entry.VectorsAt && method.ReturnType.IsNativeVector;
			if (resultAt) parameters.Insert(0, returnType + "* result" + (parameters.Length != 0 ? ", " : ""));
			if (parameters.Length == 0) parameters.Append("void");

			string prototype = (resultAt ? "void" : returnType) + " " + entry.Name + "(" + parameters + ")";
			output.Append("\n/* ").Append(method.FullName.Replace("*/", "* /")).Append(" */\n");
			output.Append(prototype).Append(";\n");
			output.Append(prototype).Append("\n{\n");
			string call = native.Name + "(" + arguments + ")";
			if (returnType == "void") output.Append('\t').Append(call).Append(";\n");
			else if (resultAt) output.Append('\t').Append(returnType).Append("__simd_store(result, ").Append(call).Append(");\n");
			else if (method.ReturnType.IsNativeVector) output.Append("\treturn ").Append(returnType).Append("__from_simd(").Append(call).Append(");\n");
			// native functions may declare another return type than the managed signature (const char*, size_t, ...)
			else output.Append("\treturn (").Append(returnType).Append(')').Append(call).Append(";\n");
			output.Append("}\n");
		}
		return output.ToString();
	}

	/// <summary>
	/// The C type a bridge function takes or returns for a managed type. References and addresses are void*:
	/// the declared parameter types of native functions are unknown, and void* converts to any object pointer.
	/// </summary>
	private string CType(ResolvedType type, ResolvedMethod method)
	{
		// a vector struct is passed as the struct the bridge has for it
		if (type.IsNativeVector)
		{
			if (LlvmSimd.NativeVectorKind(type, state.Simd) == null)
			{
				throw new CompilationException($"'{type.FullName}' has no native vector type in the SIMD level '{state.Simd.BuildLevel}', so '{method.FullName}' cannot be called");
			}
			if (!vectorTypes.Contains(type)) vectorTypes.Add(type);
			return state.Names.Type(type);
		}

		switch (type.Kind)
		{
			case ResolvedTypeKind.Boolean: return "il2x_bool";
			case ResolvedTypeKind.Char: return "il2x_char";
			case ResolvedTypeKind.SByte: return "il2x_i8";
			case ResolvedTypeKind.Byte: return "il2x_u8";
			case ResolvedTypeKind.Int16: return "il2x_i16";
			case ResolvedTypeKind.UInt16: return "il2x_u16";
			case ResolvedTypeKind.Int32: return "il2x_i32";
			case ResolvedTypeKind.UInt32: return "il2x_u32";
			case ResolvedTypeKind.Int64: return "il2x_i64";
			case ResolvedTypeKind.UInt64: return "il2x_u64";
			case ResolvedTypeKind.IntPtr: return "il2x_native_int";
			case ResolvedTypeKind.UIntPtr: return "il2x_native_uint";
			case ResolvedTypeKind.Single: return "il2x_f32";
			case ResolvedTypeKind.Double: return "il2x_f64";
			case ResolvedTypeKind.Enum: return CType(type.ElementType!, method);
			case ResolvedTypeKind.Class:
			case ResolvedTypeKind.Interface:
			case ResolvedTypeKind.Array:
			case ResolvedTypeKind.Pointer:
			case ResolvedTypeKind.ByRef: return "void*";
			case ResolvedTypeKind.FunctionPointer: return "il2x_fnptr";
			case ResolvedTypeKind.Struct:
				throw LlvmEmitState.NotSupported($"Native functions that take or return a struct by value ({method.FullName}: {type.FullName}) are");
			default:
				throw new CompilationException($"'{type.FullName}' cannot be passed to a native function ({method.FullName})");
		}
	}

	/// <summary>Turns the header of a NativeExtern attribute into an include directive.</summary>
	private static string IncludeDirective(string header)
	{
		return header.StartsWith('<') || header.StartsWith('"') ? "#include " + header : "#include \"" + header + "\"";
	}

	/// <summary>The parameter is an immediate operand of an instruction ([ConstantExpected]): the C behind it only compiles with a literal.</summary>
	public static bool IsConstantExpected(ResolvedMethod method, int parameterIndex)
	{
		var parameter = method.Definition.Parameters[parameterIndex];
		return parameter.HasCustomAttributes
			&& parameter.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.Diagnostics.CodeAnalysis.ConstantExpectedAttribute");
	}
}
