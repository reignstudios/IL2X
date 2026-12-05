using System.Globalization;
using System.Text;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// String literals of the program. Each distinct literal is emitted once as constant data laid out exactly like a
/// System.String object, so literals need no allocation and no initialization at startup.
/// </summary>
internal sealed class CStringTable
{
	public const string UnitName = "il2x_strings";
	public const string AllocateFunction = "il2x_string_allocate";

	private readonly CEmitState state;
	private readonly Dictionary<string, int> indices = new(StringComparer.Ordinal);
	private readonly List<string> values = [];

	public CStringTable(CEmitState state)
	{
		this.state = state;
	}

	/// <summary>Expression for the string object of a literal.</summary>
	public string Reference(string value)
	{
		if (!indices.TryGetValue(value, out int index))
		{
			index = values.Count;
			values.Add(value);
			indices.Add(value, index);
		}
		state.UsesStrings = true;
		return "((" + state.Names.CType(state.Types.String) + ")&il2x_string_" + index.ToString(CultureInfo.InvariantCulture) + ")";
	}

	/// <summary>Declarations of the literals and of the allocation function. Requires the declarations of System.String.</summary>
	public void EmitDeclarations(StringBuilder output)
	{
		string stringType = state.Names.CType(state.Types.String);
		output.Append("/* Allocates a string of the given length; the characters are zero. */\n");
		output.Append(stringType).Append(' ').Append(AllocateFunction).Append("(il2x_i32 length);\n");
		if (values.Count == 0) return;

		output.Append("\n/* String literals: constant data with the layout of System.String. */\n");
		var declaredLengths = new HashSet<int>();
		for (int i = 0; i != values.Count; ++i)
		{
			int length = values[i].Length + 1;
			if (declaredLengths.Add(length))
			{
				output.Append("typedef struct ").Append(LiteralType(length)).Append(" { il2x_object object; il2x_i32 length; il2x_char chars[")
					.Append(length).Append("]; } ").Append(LiteralType(length)).Append(";\n");
			}
			output.Append("extern const ").Append(LiteralType(length)).Append(" il2x_string_").Append(i).Append("; /* ").Append(Preview(values[i])).Append(" */\n");
		}
	}

	public void EmitDefinitions(StringBuilder output)
	{
		var names = state.Names;
		var stringClass = state.Types.String;
		var lengthField = stringClass.FindField("_length") ?? throw new CompilationException("System.String must declare the field _length");
		var firstCharField = stringClass.FindField("_firstChar") ?? throw new CompilationException("System.String must declare the field _firstChar");
		string structName = names.Type(stringClass);
		string typeInfo = names.TypeInfo(stringClass);

		output.Append(structName).Append("* ").Append(AllocateFunction).Append("(il2x_i32 length)\n{\n");
		output.Append('\t').Append(structName).Append("* result;\n");
		output.Append("\tif (length < 0) il2x_throw_overflow();\n");
		output.Append("\tresult = (").Append(structName).Append("*)il2x_allocate(offsetof(").Append(structName).Append(", ").Append(names.Field(firstCharField))
			.Append(") + ((size_t)length + 1) * sizeof(il2x_char), 1);\n");
		output.Append("\t((il2x_object*)result)->type = &").Append(typeInfo).Append(";\n");
		output.Append("\tresult->").Append(names.Field(lengthField)).Append(" = length;\n");
		output.Append("\treturn result;\n}\n");

		for (int i = 0; i != values.Count; ++i)
		{
			string value = values[i];
			output.Append("\nconst ").Append(LiteralType(value.Length + 1)).Append(" il2x_string_").Append(i).Append(" =\n{\n");
			output.Append("\t{ &").Append(typeInfo).Append(" }, ").Append(value.Length).Append(",\n\t{");
			for (int c = 0; c != value.Length; ++c)
			{
				output.Append(c % 20 == 0 ? "\n\t\t" : " ").Append((int)value[c]).Append(',');
			}
			output.Append(value.Length == 0 ? " 0 }\n};\n" : "\n\t\t0\n\t}\n};\n");
		}
	}

	private static string LiteralType(int length) => "il2x_string_literal_" + length.ToString(CultureInfo.InvariantCulture);

	/// <summary>The literal as text that is safe inside a C comment.</summary>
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
			bool plain = c >= 0x20 && c < 0x7F && c != '*' && c != '/' && c != '\\' && c != '?';
			builder.Append(plain ? c : '.');
		}
		return builder.Append('"').ToString();
	}
}
