using System.Globalization;
using System.Text;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// One module of LLVM IR as text: what becomes a .ll file and, compiled, an object file.
///
/// A module has to declare everything it uses of other modules. Code that refers to a symbol says so with
/// <see cref="Declare"/>, whether or not the symbol turns out to be defined in the same module; when the
/// module is written, the declarations of the symbols it defines itself are left out.
/// </summary>
internal sealed class LlvmModule
{
	/// <summary>The type of the runtime descriptions of types (il2x_type of il2x_runtime.h), member by member.</summary>
	public const string TypeDescription = "%il2x_type";

	private const string TypeDescriptionDefinition = TypeDescription + " = type { ptr, ptr, ptr, i32, i32, i32, i32, ptr, ptr, ptr, i32, ptr, i32 }";

	/// <summary>
	/// The attributes of every generated function (#0). They are those Clang gives the functions of the
	/// runtime, so that code of both kinds can be inlined into each other once the program is linked as IR:
	/// the same CPU and features (<see cref="LlvmSimd.Processor"/>), and tables for unwinding, which the
	/// system reads to carry an exception through a function. None of them says that it throws nothing
	/// (nounwind): LLVM finds that out for the functions it is true of, and drops the handlers around a call
	/// of one that says so. The tables are the full ones ('uwtable'), unless the platform names its own
	/// (macOS on ARM64, see <see cref="LlvmSimd.Processor"/>).
	/// </summary>
	private static string CommonAttributes(string processor)
	{
		return processor.StartsWith("uwtable", StringComparison.Ordinal) ? processor : "uwtable " + processor;
	}

	/// <summary>The attributes of a call that does not return (the functions that throw).</summary>
	private const string NoReturnAttributes = "attributes #1 = { noreturn }";

	// #2 are the attributes of the function of a method that says it must not be inlined
	// ([MethodImpl(MethodImplOptions.NoInlining)]). A release build is optimized as one program, where
	// nothing else keeps a method out of its callers.

	/// <summary>
	/// The attributes of the call of a handler from the place an exception passes (#3). The call stays one:
	/// a handler with a try block of its own has tables of its own, which only a function can have (see
	/// LlvmMethodEmitter, protected regions).
	/// </summary>
	private const string HandlerCallAttributes = "attributes #3 = { noinline }";

	/// <summary>
	/// The attributes of a call that creates an object nobody has to see created (#4): the call does nothing
	/// but return memory no one else has. LLVM removes such a call when the object turns out unused. Nothing
	/// is said about the content of the memory (no "zeroed", no "uninitialized"): the header the runtime
	/// writes is neither.
	/// </summary>
	public const string AllocationAttributes = "#4";

	private const string AllocationAttributesDefinition = "attributes #4 = { allockind(\"alloc\") }";

	private readonly HashSet<string> defined = new(StringComparer.Ordinal);
	private readonly SortedDictionary<string, string> declared = new(StringComparer.Ordinal);
	private int nextPrivateId;

	public LlvmModule(string name)
	{
		Name = name;
	}

	/// <summary>Name of the module: its file without the extension.</summary>
	public string Name { get; }

	/// <summary>Definitions of global variables and constants.</summary>
	public StringBuilder Globals { get; } = new();

	/// <summary>Definitions of functions, each behind an empty line.</summary>
	public StringBuilder Functions { get; } = new();

	public bool UsesTypeDescription { get; set; }

	/// <summary>Functions of the module are written when the whole program is known (precise roots).</summary>
	public bool HasDeferred { get; set; }

	public bool IsEmpty => Globals.Length == 0 && Functions.Length == 0 && !HasDeferred;

	/// <summary>The module defines the symbol (without the '@'). False when it already did.</summary>
	public bool Define(string name) => defined.Add(name);

	/// <summary>The module uses the symbol; <paramref name="declaration"/> is the line that declares it in a module that does not define it.</summary>
	public void Declare(string name, string declaration) => declared.TryAdd(name, declaration);

	private readonly List<string> kept = [];

	/// <summary>
	/// A function of this module the linker has to take for one that is in use ('llvm.used', which marks its
	/// symbol), although no code names it. See <see cref="LlvmEmitState.LinkerForgetsFilters"/>.
	/// </summary>
	public void Keep(string function) => kept.Add(function);

	/// <summary>A name for a constant only this module sees (the data of an array initializer, a type name).</summary>
	public string NewPrivateName(string prefix) => "@" + prefix + "." + nextPrivateId++.ToString(CultureInfo.InvariantCulture);

	/// <summary>The module as text. <paramref name="features"/> are the CPU features its functions are compiled for: those of the SIMD level of the program.</summary>
	/// <param name="processor">The processor of the functions (<see cref="LlvmSimd.Processor"/>).</param>
	/// <param name="flags">What the module says about itself as a whole, or nothing (<see cref="LlvmSimd.ModuleFlags"/>).</param>
	public string Write(string processor, string flags = "")
	{
		var output = new StringBuilder("; Generated by IL2X. Do not edit: changes are overwritten when the program is published again.\n");
		if (UsesTypeDescription) output.Append('\n').Append(TypeDescriptionDefinition).Append('\n');
		if (Globals.Length != 0) output.Append('\n').Append(Globals);
		output.Append(Functions);

		bool first = true;
		foreach (var (name, declaration) in declared)
		{
			if (defined.Contains(name)) continue;
			if (first) output.Append('\n');
			first = false;
			output.Append(declaration).Append('\n');
		}

		if (kept.Count != 0)
		{
			output.Append("\n@llvm.used = appending global [").Append(kept.Count.ToString(CultureInfo.InvariantCulture)).Append(" x ptr] [")
				.AppendJoin(", ", kept.Select(function => "ptr " + function)).Append("], section \"llvm.metadata\"\n");
		}

		if (Functions.Length != 0)
		{
			string common = CommonAttributes(processor);
			output.Append("\nattributes #0 = { ").Append(common).Append(" }\n").Append(NoReturnAttributes).Append("\nattributes #2 = { noinline ").Append(common).Append(" }\n")
				.Append(HandlerCallAttributes).Append('\n').Append(AllocationAttributesDefinition).Append('\n');
			output.Append('\n').Append(LlvmAlias.Definitions);
		}
		output.Append(flags);
		return output.ToString();
	}
}
