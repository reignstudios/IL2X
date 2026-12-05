using System.Globalization;
using System.Text;
using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>State shared by the parts of the C emitter while one program is emitted.</summary>
internal sealed class CEmitState
{
	public CEmitState(CompiledProgram program, CTargetDescription target, DiagnosticBag diagnostics)
	{
		Program = program;
		Target = target;
		Diagnostics = diagnostics;
		Names = new CNames(program, target.MaxIdentifierLength);
		Strings = new CStringTable(this);
	}

	public CompiledProgram Program { get; }
	public CTargetDescription Target { get; }
	public DiagnosticBag Diagnostics { get; }
	public CNames Names { get; }
	public CStringTable Strings { get; }
	public TypeSystemContext Types => Program.Types;

	/// <summary>Native headers needed by the code generated since this was set (from NativeExtern attributes).</summary>
	public SortedSet<string>? NativeHeaders { get; set; }

	/// <summary>The code generated since this was reset refers to the string table.</summary>
	public bool UsesStrings { get; set; }

	private int nextDataId;

	/// <summary>Name for a constant data table; unique in the whole program so files can be merged.</summary>
	public string NewDataName() => "il2x_data_" + nextDataId++.ToString(CultureInfo.InvariantCulture);

	public void UseNativeHeader(string? header)
	{
		if (!string.IsNullOrEmpty(header)) NativeHeaders?.Add(header);
	}

	/// <summary>Turns the header of a NativeExtern attribute into an include directive.</summary>
	public static string IncludeDirective(string header)
	{
		return header.StartsWith('<') || header.StartsWith('"') ? "#include " + header : "#include \"" + header + "\"";
	}

	/// <summary>C parameter types of a method, the receiver included. <paramref name="receiverType"/> replaces the type of 'this'.</summary>
	public string ParameterTypes(ResolvedMethod method, string? receiverType = null)
	{
		var builder = new StringBuilder();
		if (!method.IsStatic) builder.Append(receiverType ?? Names.CType(method.ThisType!));
		foreach (var parameter in method.ParameterTypes)
		{
			if (builder.Length != 0) builder.Append(", ");
			builder.Append(Names.CType(parameter));
		}
		return builder.Length == 0 ? "void" : builder.ToString();
	}

	/// <summary>The C function pointer type to cast to before calling a method through a table.</summary>
	public string FunctionPointerType(ResolvedMethod method, string? receiverType = null)
	{
		return Names.CType(method.ReturnType) + " (*)(" + ParameterTypes(method, receiverType) + ")";
	}

	public string Prototype(ResolvedMethod method)
	{
		return Names.CType(method.ReturnType) + " " + Names.Method(method) + "(" + ParameterTypes(method) + ")";
	}

	/// <summary>
	/// Whether the emitter writes a C function for the method. Methods mapped to native functions, intrinsics
	/// and abstract methods have none.
	/// </summary>
	public static bool HasFunction(ResolvedMethod method)
	{
		if (method.GetNativeExtern(NativeTarget.C) != null || method.IntrinsicName != null) return false;
		return method.HasILBody || method.IsRuntimeImplemented;
	}

	// ---- literals ----

	public static string Int32Literal(int value)
	{
		if (value == int.MinValue) return "(-2147483647 - 1)";
		string text = value.ToString(CultureInfo.InvariantCulture);
		return value < 0 ? "(" + text + ")" : text;
	}

	public static string Int64Literal(long value)
	{
		if (value == long.MinValue) return "(-IL2X_I64_C(9223372036854775807) - 1)";
		if (value < 0) return "(-IL2X_I64_C(" + (-value).ToString(CultureInfo.InvariantCulture) + "))";
		return "IL2X_I64_C(" + value.ToString(CultureInfo.InvariantCulture) + ")";
	}

	/// <summary>A floating point constant, or null when the value has no literal in C89 (NaN and infinities).</summary>
	public static string? FloatLiteral(double value, bool single)
	{
		if (double.IsNaN(value) || double.IsInfinity(value)) return null;

		// the shortest text that reads back as the same value
		string text = single
			? ((float)value).ToString("R", CultureInfo.InvariantCulture)
			: value.ToString("R", CultureInfo.InvariantCulture);

		bool negative = text.StartsWith('-');
		if (negative) text = text[1..];
		if (!text.Contains('.') && !text.Contains('E')) text += ".0";
		if (single) text += "f";
		return negative ? "(-" + text + ")" : text;
	}

	public static string StringLiteral(string text)
	{
		var builder = new StringBuilder("\"");
		foreach (byte b in Encoding.UTF8.GetBytes(text))
		{
			if (b == '"' || b == '\\') builder.Append('\\').Append((char)b);
			else if (b == '?') builder.Append("\\?"); // no trigraphs
			else if (b >= 0x20 && b < 0x7F) builder.Append((char)b);
			else builder.Append('\\').Append(Convert.ToString(b, 8).PadLeft(3, '0'));
		}
		return builder.Append('"').ToString();
	}
}
