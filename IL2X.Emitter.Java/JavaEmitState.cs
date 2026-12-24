using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

/// <summary>What the parts of the Java emitter share while one program is written.</summary>
internal sealed class JavaEmitState
{
	private readonly Dictionary<ResolvedType, ClassWriter> classes = [];
	private readonly Dictionary<ResolvedMethod, JavaBinding?> bindings = [];
	private readonly Dictionary<string, ResolvedMethod> exports = new(StringComparer.Ordinal);

	public JavaEmitState(CompiledProgram program, JavaVersion version, DiagnosticBag diagnostics, bool strict)
	{
		Program = program;
		Version = version;
		Diagnostics = diagnostics;
		Strict = strict;

		foreach (var method in program.Methods)
		{
			if (method.GetNativeExport(NativeTarget.Java) is { } name) exports[name] = method;
		}
	}

	public CompiledProgram Program { get; }
	public TypeSystemContext Types => Program.Types;
	public JavaVersion Version { get; }
	public DiagnosticBag Diagnostics { get; }

	/// <summary>Code that cannot be compiled is an error (<c>--strict</c>); otherwise it is replaced by code that throws.</summary>
	public bool Strict { get; }

	public JavaNames Names { get; } = new();

	/// <summary>The classes of the program, by the type they are the home of, in the order they were made.</summary>
	public IReadOnlyCollection<ClassWriter> Classes => classes.Values;

	/// <summary>How many methods were replaced by code that throws.</summary>
	public int NotCompiled { get; set; }

	public void AddClass(ResolvedType type, ClassWriter writer) => classes.Add(type, writer);

	private readonly Dictionary<string, ClassWriter> helpers = new(StringComparer.Ordinal);

	/// <summary>The classes of the jar that stand for no type of the program (<see cref="JavaRefs"/>).</summary>
	public IReadOnlyCollection<ClassWriter> Helpers => helpers.Values;

	public bool HasHelper(string name) => helpers.ContainsKey(name);
	public void AddHelper(ClassWriter writer) => helpers.Add(writer.Name, writer);

	/// <summary>
	/// The primitive types and enums whose box the code names: one the program never boxes is among them when
	/// the program tests an object for it or unboxes it (which then always fails).
	/// </summary>
	public HashSet<ResolvedType> Boxes { get; } = [];

	/// <summary>The members of Java that got a static method to be called through (JavaMethodEmitter.EmitBoundWrapper).</summary>
	public HashSet<ResolvedMethod> Wrapped { get; } = [];

	/// <summary>The class of the references to a field, by the class of the field and its name.</summary>
	public Dictionary<string, string> FieldRefs { get; } = new(StringComparer.Ordinal);

	/// <summary>The class file that is written for a type, or null when the type has none.</summary>
	public ClassWriter? ClassOf(ResolvedType type) => classes.GetValueOrDefault(type);

	/// <summary>What a method is to the JVM when it is a member of a class of Java, or null for a method of the program.</summary>
	public JavaBinding? BindingOf(ResolvedMethod method)
	{
		if (!bindings.TryGetValue(method, out var binding))
		{
			binding = method.GetNativeExtern(NativeTarget.Java) is { } native ? JavaBinding.Parse(Names, method, native.Name) : null;
			bindings.Add(method, binding);
		}
		return binding;
	}

	/// <summary>The method of the core library that is marked <c>[NativeExport(NativeTarget.Java, name)]</c>: what generated code calls by itself.</summary>
	public ResolvedMethod Export(string name)
	{
		return exports.TryGetValue(name, out var method) ? method
			: throw new CompilationException($"The core library has no method marked [NativeExport(NativeTarget.Java, \"{name}\")]");
	}

}
