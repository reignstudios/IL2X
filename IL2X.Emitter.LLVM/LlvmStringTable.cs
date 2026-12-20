using System.Globalization;
using System.Text;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// String literals of the program. Each distinct literal is emitted once as constant data laid out exactly like a
/// System.String object, so literals need no allocation and no initialization at startup. They are numbered
/// across the program and defined in one module, together with the function that allocates strings.
/// </summary>
internal sealed class LlvmStringTable
{
	public const string ModuleName = "il2x_strings";
	public const string AllocateFunctionName = "il2x_string_allocate";

	private readonly LlvmEmitState state;
	private readonly Dictionary<string, int> indices = new(StringComparer.Ordinal);
	private readonly List<string> values = [];
	private bool usesAllocate;

	public LlvmStringTable(LlvmEmitState state)
	{
		this.state = state;
	}

	public bool IsUsed => usesAllocate || values.Count != 0;

	/// <summary>The string object of a literal as an address.</summary>
	public string Reference(LlvmModule module, string value)
	{
		if (!indices.TryGetValue(value, out int index))
		{
			index = values.Count;
			values.Add(value);
			indices.Add(value, index);
		}
		string name = "il2x_string_" + index.ToString(CultureInfo.InvariantCulture);
		module.Declare(name, "@" + name + " = external constant " + LiteralType(value.Length));
		return "@" + name;
	}

	/// <summary>The function that allocates a string of a given length (its characters are zero), as the operand of a call.</summary>
	public string AllocateFunction(LlvmModule module)
	{
		usesAllocate = true;
		module.Declare(AllocateFunctionName, "declare ptr @" + AllocateFunctionName + "(i32)");
		return "@" + AllocateFunctionName;
	}

	/// <summary>The module of the literals and of the allocation function. Generated last, when every literal is known.</summary>
	public LlvmModule Emit()
	{
		var module = new LlvmModule(ModuleName);
		var stringClass = state.Types.String;
		var lengthField = stringClass.FindField("_length") ?? throw new CompilationException("System.String must declare the field _length");
		var firstCharField = stringClass.FindField("_firstChar") ?? throw new CompilationException("System.String must declare the field _firstChar");
		int lengthOffset = state.Layout.FieldOffset(lengthField);
		int firstCharOffset = state.Layout.FieldOffset(firstCharField);
		string typeInfo = state.TypeInfo(module, stringClass);

		// the literals below are written as an object header, the length and the characters: that is the layout of System.String
		if (lengthOffset != LlvmLayout.ObjectSize || firstCharOffset != lengthOffset + 4)
		{
			throw new CompilationException("System.String must start with the fields _length and _firstChar");
		}

		for (int i = 0; i != values.Count; ++i)
		{
			string value = values[i];
			string name = "il2x_string_" + i.ToString(CultureInfo.InvariantCulture);
			module.Define(name);
			var globals = module.Globals;
			globals.Append("; ").Append(Preview(value)).Append('\n');
			globals.Append('@').Append(name).Append(" = constant ").Append(LiteralType(value.Length)).Append(" { ptr ").Append(typeInfo)
				.Append(", i32 ").Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(", [")
				.Append((value.Length + 1).ToString(CultureInfo.InvariantCulture)).Append(" x i16] [");
			foreach (char c in value) globals.Append("i16 ").Append(((short)c).ToString(CultureInfo.InvariantCulture)).Append(", ");
			globals.Append("i16 0] }, align 8\n");
		}

		if (usesAllocate)
		{
			module.Define(AllocateFunctionName);
			string allocate = state.Runtime.Function(module, "il2x_allocate");
			string overflow = state.Runtime.Function(module, "il2x_throw_overflow");
			var code = module.Functions;
			code.Append("\n; Allocates a string of the given length; the characters are zero.\n");
			code.Append("define ptr @").Append(AllocateFunctionName).Append("(i32 %length) #0 {\n");
			code.Append("entry:\n");
			code.Append("  %negative = icmp slt i32 %length, 0\n");
			code.Append("  br i1 %negative, label %overflow, label %allocate\n");
			code.Append("overflow:\n");
			code.Append("  call void ").Append(overflow).Append("() #1\n");
			code.Append("  unreachable\n");
			code.Append("allocate:\n");
			// the characters and the zero behind them; memory without references
			code.Append("  %count = sext i32 %length to i64\n");
			code.Append("  %characters = add i64 %count, 1\n");
			code.Append("  %bytes = mul i64 %characters, 2\n");
			code.Append("  %size = add i64 %bytes, ").Append(firstCharOffset.ToString(CultureInfo.InvariantCulture)).Append('\n');
			code.Append("  %result = call ptr ").Append(allocate).Append("(i64 %size, i32 1)\n");
			code.Append("  store ptr ").Append(typeInfo).Append(", ptr %result, align 8\n");
			code.Append("  %length.address = getelementptr i8, ptr %result, i64 ").Append(lengthOffset.ToString(CultureInfo.InvariantCulture)).Append('\n');
			code.Append("  store i32 %length, ptr %length.address, align 4\n");
			code.Append("  ret ptr %result\n");
			code.Append("}\n");
		}
		return module;
	}

	/// <summary>The type of a literal: the object header, the length and the characters with the zero behind them.</summary>
	private static string LiteralType(int length) => "{ ptr, i32, [" + (length + 1).ToString(CultureInfo.InvariantCulture) + " x i16] }";

	/// <summary>The literal as text that is safe inside a comment of one line.</summary>
	private static string Preview(string value)
	{
		var builder = new StringBuilder("\"");
		foreach (char c in value)
		{
			if (builder.Length > 48)
			{
				builder.Append("...");
				break;
			}
			builder.Append(c >= 0x20 && c < 0x7F ? c : '.');
		}
		return builder.Append('"').ToString();
	}
}
