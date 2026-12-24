using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

/// <summary>What the parts of the Java emitter share while one program is written.</summary>
internal sealed class JavaEmitState
{
	/// <summary>The static methods that make an array of the constant data of a field, by the class that has them, the field and the type of the array.</summary>
	public Dictionary<(string Home, ResolvedField Field, string Descriptor), string> DataArrays { get; } = [];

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

	/// <summary>The interface of the jar every class implements whose objects Object.MemberwiseClone copies.</summary>
	public const string ClonedInterface = "IL2X/Cloned";

	/// <summary>The method of <see cref="ClonedInterface"/>: a new object with the same fields.</summary>
	public const string CloneMethod = "$clone";

	private bool? clones;

	/// <summary>
	/// The program calls Object.MemberwiseClone, so every class with objects can copy one
	/// (<see cref="CloneMethod"/>), and the jar has <see cref="ClonedInterface"/>.
	/// </summary>
	public bool Clones
	{
		get
		{
			if (clones is { } known) return known;
			// the method that names the interface: MemberwiseClone itself is copied into its callers
			bool used = Program.MethodsOf(Types.Object).Any(method => method.Name == "Cloned");
			if (used)
			{
				// java.lang.Cloneable is what lets Object.clone copy an object of the class
				var writer = new ClassWriter(Version, Access.Public | Access.Interface | Access.Abstract, ClonedInterface, "java/lang/Object");
				writer.AddInterface("java/lang/Cloneable");
				writer.AddAbstractMethod(Access.Public, CloneMethod, "()Ljava/lang/Object;");
				AddHelper(writer);
			}
			clones = used;
			return used;
		}
	}

	/// <summary>The classes that stand for a method in a delegate, by the method and whether the object it is called on picks the implementation (JavaMethodEmitter.RequireFunction).</summary>
	public Dictionary<(ResolvedMethod Method, bool Dispatched), string> Functions { get; } = [];

	/// <summary>The descriptors of the methods of IL2X/Function: one for each form of call the delegates of the program have.</summary>
	public HashSet<string> FunctionShapes { get; } = new(StringComparer.Ordinal);

	private Dictionary<Mono.Cecil.TypeDefinition, List<ResolvedType>>? variantInterfaces;

	/// <summary>
	/// The interfaces of the class and, behind them, the ones its objects are used through by variance
	/// without the type implementing them (a List&lt;Dog&gt; as an IEnumerable&lt;Animal&gt;): the interfaces
	/// with variant type parameters the program casts to or calls through, where one of the interfaces of
	/// the type can stand for them. The class of Java implements them all, since the JVM knows no variance.
	/// </summary>
	public List<ResolvedType> InterfacesOf(ResolvedType type)
	{
		if (variantInterfaces == null)
		{
			variantInterfaces = [];
			foreach (var used in Program.UsedTypes)
			{
				if (!used.IsVariantTarget || !used.IsVariantInterface) continue;
				if (!variantInterfaces.TryGetValue(used.Definition!, out var list)) variantInterfaces.Add(used.Definition!, list = []);
				list.Add(used);
			}
		}

		var result = new List<ResolvedType>(type.Interfaces);
		if (variantInterfaces.Count == 0) return result;
		foreach (var implemented in type.Interfaces)
		{
			if (!implemented.IsVariantInterface || !variantInterfaces.TryGetValue(implemented.Definition!, out var candidates)) continue;
			foreach (var candidate in candidates)
			{
				if (candidate == type || result.Contains(candidate) || type.FindVariantOf(candidate) == null) continue;
				result.Add(candidate);
			}
		}
		return result;
	}

	private readonly Dictionary<ResolvedType, List<ResolvedType>> arraysOf = [];
	private List<ResolvedType>? arrayTypes;

	/// <summary>
	/// The array types of the program whose objects can be used through the interface
	/// (<see cref="JavaNames.IsArrayInterface"/>), and System.String when it implements the interface; empty
	/// for an interface none of them implements.
	/// </summary>
	public List<ResolvedType> ArraysOf(ResolvedType interfaceType)
	{
		if (arraysOf.TryGetValue(interfaceType, out var result)) return result;
		result = [];
		if (JavaNames.IsArrayInterface(interfaceType) && ClassOf(interfaceType) != null)
		{
			arrayTypes ??= [.. Program.UsedTypes.Where(type => type.IsArray && type.ElementType is { IsPointerLike: false, Kind: not ResolvedTypeKind.Void })];
			foreach (var array in arrayTypes)
			{
				if (array.Implements(interfaceType)) result.Add(array);
			}

			// a string is an object of a class of Java too
			if (Types.String.Implements(interfaceType)) result.Add(Types.String);
		}
		arraysOf.Add(interfaceType, result);
		return result;
	}

	/// <summary>The interface methods and the interfaces that got a static method that asks whether the object is an array (JavaMethodEmitter.InvokeInterface).</summary>
	public HashSet<object> ArrayDispatchers { get; } = [];

	/// <summary>The number of each type the program has a System.Type of (<see cref="JavaTypeTable"/>).</summary>
	public Dictionary<ResolvedType, int> TypeNumbers { get; } = [];

	/// <summary>The types with a number, in the order of their numbers.</summary>
	public List<ResolvedType> DescribedTypes { get; } = [];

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
