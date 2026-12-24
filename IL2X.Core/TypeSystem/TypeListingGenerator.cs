using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Generates what a program that lists the types of an assembly (System.Reflection.Assembly.GetTypes) needs:
///  - 'static Type[] List(Assembly assembly)' for an assembly that is known where GetTypes is called. It
///    returns what GetTypes returns; a program that contains the method keeps every type of that assembly,
///    which is how the analysis learns which assemblies are listed (see <see cref="ListedAssembly"/>);
///  - 'static void Run()' for a listed type with a static constructor: runs the constructor if it has not
///    run yet. It is what the type initializer of the type calls when it is invoked by reflection.
///
/// The methods are generated as IL like the code of <see cref="ActivationStubGenerator"/>, so every emitter
/// gets them without knowing about them.
/// </summary>
internal sealed class TypeListingGenerator
{
	// row ids of real methods are far below this; ids only have to be unique within their type
	private const uint FirstSyntheticRowId = 0x00B00000;

	private readonly TypeSystemContext types;
	private readonly Dictionary<AssemblyDefinition, MethodDefinition> listers = [];
	private readonly Dictionary<MethodDefinition, AssemblyDefinition> listedAssemblies = [];
	private readonly Dictionary<ResolvedType, MethodDefinition> initializerRunners = [];
	private uint nextRowId = FirstSyntheticRowId;

	public TypeListingGenerator(TypeSystemContext types)
	{
		this.types = types;
	}

	/// <summary>The method 'static Type[] List(Assembly assembly)' of an assembly.</summary>
	public ResolvedMethod GetLister(AssemblyDefinition assembly)
	{
		if (!listers.TryGetValue(assembly, out var lister))
		{
			lister = CreateLister(assembly);
			listers.Add(assembly, lister);
			listedAssemblies.Add(lister, assembly);
		}
		return types.ResolveMethod(lister, GenericContext.Empty);
	}

	/// <summary>The assembly whose types the method lists, when it is one of <see cref="GetLister"/>.</summary>
	public AssemblyDefinition? ListedAssembly(ResolvedMethod method)
	{
		return listedAssemblies.Count != 0 && listedAssemblies.TryGetValue(method.Definition, out var assembly) ? assembly : null;
	}

	/// <summary>The method 'static void Run()' of a type that has a static constructor.</summary>
	public ResolvedMethod GetInitializerRunner(ResolvedType type)
	{
		if (!initializerRunners.TryGetValue(type, out var runner))
		{
			runner = CreateInitializerRunner(type);
			initializerRunners.Add(type, runner);
		}
		return types.ResolveMethod(runner, GenericContext.Empty);
	}

	private MethodDefinition CreateLister(AssemblyDefinition assembly)
	{
		var coreLib = types.CoreLibModule;
		var typeType = coreLib.GetType("System", "Type") ?? throw new CompilationException("The core library does not define System.Type");
		var assemblyType = coreLib.GetType("System.Reflection", "Assembly") ?? throw new CompilationException("The core library does not define System.Reflection.Assembly");
		var list = coreLib.GetType("System.Reflection", "RuntimeAssembly")?.Methods.FirstOrDefault(method => method.Name == "ListTypes" && method.IsStatic)
			?? throw new CompilationException("The core library does not define System.Reflection.RuntimeAssembly.ListTypes");

		var holder = new TypeDefinition("IL2X.Reflection", "Types_" + assembly.Name.Name,
			TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, types.Object.Definition!);
		var lister = SyntheticCode.CreateStaticMethod("List", new ArrayType(typeType), ref nextRowId);

		// the method stands for "the types of this assembly are listed": a call of it must stay one
		lister.ImplAttributes |= MethodImplAttributes.NoInlining;
		var listed = new ParameterDefinition("assembly", ParameterAttributes.None, assemblyType);
		lister.Parameters.Add(listed);
		holder.Methods.Add(lister);

		var il = lister.Body.GetILProcessor();
		il.Emit(OpCodes.Ldarg, listed);
		il.Emit(OpCodes.Call, list);
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(lister);
		return lister;
	}

	private MethodDefinition CreateInitializerRunner(ResolvedType type)
	{
		var definition = type.Definition;
		if (definition == null || type.GenericArguments.Count != 0 || definition.HasGenericParameters || type.StaticConstructor == null)
		{
			throw new CompilationException($"'{type.FullName}' has no static constructor that can be run by reflection");
		}

		var coreLib = types.CoreLibModule;
		var run = coreLib.GetType("System.Runtime.CompilerServices", "RuntimeHelpers")?.Methods.FirstOrDefault(method => method.Name == "RunClassConstructor")
			?? throw new CompilationException("The core library does not define System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor");

		var holder = new TypeDefinition("IL2X.Reflection", "TypeInitializer_" + type.FullName,
			TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, types.Object.Definition!);
		var runner = SyntheticCode.CreateStaticMethod("Run", coreLib.TypeSystem.Void, ref nextRowId);
		holder.Methods.Add(runner);

		var il = runner.Body.GetILProcessor();
		il.Emit(OpCodes.Ldtoken, definition);

		// A core library has the compiler replace the call (the method is marked as that intrinsic), which
		// takes the token as it is. Where the method is one like any other, a handle is a value the program
		// can only get from a Type, so the code is that of 'typeof(X).TypeHandle'.
		if (!run.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == typeof(IL2X.RuntimeIntrinsicAttribute).FullName))
		{
			var typeType = coreLib.GetType("System", "Type") ?? throw new CompilationException("The core library does not define System.Type");
			var fromHandle = typeType.Methods.FirstOrDefault(method => method.Name == "GetTypeFromHandle")
				?? throw new CompilationException("The core library does not define System.Type.GetTypeFromHandle");
			var handleOf = typeType.Methods.FirstOrDefault(method => method.Name == "get_TypeHandle")
				?? throw new CompilationException("The core library does not define System.Type.TypeHandle");
			il.Emit(OpCodes.Call, fromHandle);
			il.Emit(handleOf.IsVirtual ? OpCodes.Callvirt : OpCodes.Call, handleOf);
		}
		il.Emit(OpCodes.Call, run);
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(runner);
		return runner;
	}
}
