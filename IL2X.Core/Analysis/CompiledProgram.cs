using IL2X.Core.TypeSystem;

namespace IL2X.Core.Analysis;

/// <summary>
/// The analyzed and optimized program handed to emitters: only what is reachable, with all generics instantiated.
/// </summary>
public sealed class CompiledProgram
{
	private readonly Dictionary<ResolvedType, List<ResolvedMethod>> methodsByType = [];

	public CompiledProgram(
		string name,
		TypeSystemContext types,
		ResolvedMethod entryPoint,
		ResolvedMethod? createArguments,
		IReadOnlyList<ResolvedType> usedTypes,
		IReadOnlyList<ResolvedMethod> methods,
		IReadOnlyList<ResolvedMethod> genericVirtualCalls,
		OptimizationDescription optimization)
	{
		Name = name;
		Types = types;
		EntryPoint = entryPoint;
		CreateArguments = createArguments;
		UsedTypes = usedTypes;
		Methods = methods;
		GenericVirtualCalls = genericVirtualCalls;
		Optimization = optimization;

		foreach (var method in methods)
		{
			if (!methodsByType.TryGetValue(method.DeclaringType, out var list)) methodsByType.Add(method.DeclaringType, list = []);
			list.Add(method);
		}
	}

	/// <summary>Name of the program (the name of the input assembly).</summary>
	public string Name { get; }

	public TypeSystemContext Types { get; }

	/// <summary>The SIMD level the program was compiled for.</summary>
	public SimdDescription Simd => Types.Simd;

	/// <summary>The managed Main method.</summary>
	public ResolvedMethod EntryPoint { get; }

	/// <summary>Runtime helper that builds the string[] for Main; null when Main takes no arguments.</summary>
	public ResolvedMethod? CreateArguments { get; }

	/// <summary>Every type the program uses, ordered by name.</summary>
	public IReadOnlyList<ResolvedType> UsedTypes { get; }

	/// <summary>Every method that can run.</summary>
	public IReadOnlyList<ResolvedMethod> Methods { get; }

	/// <summary>
	/// Generic virtual methods that are called through a dispatcher: the instantiations of the declarations
	/// call sites name. They have no table slot; emitters generate the dispatch (see IRCallKind.GenericVirtual).
	/// </summary>
	public IReadOnlyList<ResolvedMethod> GenericVirtualCalls { get; }

	/// <summary>
	/// The types of the assemblies whose types the program lists (Assembly.GetTypes), in the order of the
	/// metadata of each assembly. Assemblies the program does not list are not in here.
	/// </summary>
	public IReadOnlyDictionary<Mono.Cecil.AssemblyDefinition, IReadOnlyList<ResolvedType>> ListedTypes { get; init; }
		= new Dictionary<Mono.Cecil.AssemblyDefinition, IReadOnlyList<ResolvedType>>();

	/// <summary>
	/// The types the program was published with as reflectable that keep their members, ordered by name: the
	/// rows of the member table. Empty unless the program asks types it only knows at run time for their members.
	/// </summary>
	public IReadOnlyList<ResolvedType> ReflectedTypes { get; init; } = [];

	/// <summary>
	/// The &lt;Module&gt; types whose static constructor is a module initializer of the program, in the order
	/// they run in before Main (see <see cref="ProgramAnalyzer.ModuleInitializers"/>).
	/// </summary>
	public IReadOnlyList<ResolvedType> ModuleInitializers { get; init; } = [];

	/// <summary>
	/// The type whose static constructor sets up who runs finalizers, in a program that creates objects of a
	/// class with a finalizer; null in every other program (see <see cref="ProgramAnalyzer.FinalizerStarter"/>).
	/// </summary>
	public ResolvedType? FinalizerStarter { get; init; }

	/// <summary>
	/// The type whose static constructor sets up what is done for a thread native code started when it ends,
	/// in a program that native code can call and that can start threads; null in every other program (see
	/// <see cref="ProgramAnalyzer.NativeThreadStarter"/>).
	/// </summary>
	public ResolvedType? NativeThreadStarter { get; init; }

	/// <summary>
	/// The type whose static constructor tells the runtime how to ask an object which interfaces it can be
	/// used through, in a program that creates objects of a class that implements IDynamicInterfaceCastable;
	/// null in every other program (see <see cref="ProgramAnalyzer.DynamicCastStarter"/>).
	/// </summary>
	public ResolvedType? DynamicCastStarter { get; init; }

	/// <summary>
	/// The interfaces such an object can be used through without its class implementing them: the ones marked
	/// [DynamicInterfaceCastableImplementation] and what they extend (see <see cref="ProgramAnalyzer.DynamicInterfaces"/>).
	/// </summary>
	public IReadOnlySet<ResolvedType> DynamicInterfaces { get; init; } = new HashSet<ResolvedType>();

	/// <summary>
	/// The methods a host of the library calls by name, in a run that writes a library; none in an executable
	/// (see <see cref="LibraryExports.Find"/>).
	/// </summary>
	public IReadOnlyList<LibraryExport> Exports { get; init; } = [];

	public OptimizationDescription Optimization { get; }

	/// <summary>Reachable methods declared by a type.</summary>
	public IReadOnlyList<ResolvedMethod> MethodsOf(ResolvedType type)
	{
		return methodsByType.TryGetValue(type, out var list) ? list : [];
	}
}
