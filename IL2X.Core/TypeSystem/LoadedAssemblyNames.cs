using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Finds the assemblies a program loads by a name that is written in its code: a string literal that is given
/// to Assembly.Load. Such an assembly is treated like one that was named as reflectable
/// (<see cref="ReflectableSet"/>), because code that loads an assembly by name goes on with reflection.
///
/// This is a scan of the IL before anything is analyzed, and it only sees the plain forms:
///  - the literal is the argument of the call: Assembly.Load("Name");
///  - the literal is the argument of a call of a method that passes that parameter on unchanged, to
///    Assembly.Load or to another such method: Load("Name") with 'Load(string name) => Assembly.Load(name)'.
/// A display name ("Name, Version=...") counts with its simple name. A name that reaches the call any other
/// way (a field, a local, an array, a string that is put together) is not seen, and neither are calls through
/// delegates or of overriding methods. The scan does not know what the program reaches: a call in code that
/// never runs counts too, which can only make the program larger.
///
/// Only the modules that refer to Assembly.Load or to a method that passes a name on are read, so a program
/// without such calls pays for a look at the references of each module.
/// </summary>
internal sealed class LoadedAssemblyNames
{
	private const string LoadKey = "System.Reflection.Assembly::Load`1";

	private readonly AssemblyLoader loader;
	private readonly DiagnosticBag diagnostics;
	private readonly Action<AssemblyDefinition> loadReferences;

	/// <summary>The methods a name is given to, with the indices of the parameters that take it.</summary>
	private readonly Dictionary<string, HashSet<int>> sinks = new(StringComparer.Ordinal) { [LoadKey] = [0] };
	private readonly Dictionary<ModuleDefinition, HashSet<string>> referencedMethods = [];
	private readonly HashSet<ModuleDefinition> modulesWithSinks = [];
	private readonly HashSet<string> tried = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<AssemblyDefinition> found = [];
	private readonly List<(string Key, int Index, ModuleDefinition Module)> pending = [];
	private bool changed;

	private LoadedAssemblyNames(AssemblyLoader loader, DiagnosticBag diagnostics, Action<AssemblyDefinition> loadReferences)
	{
		this.loader = loader;
		this.diagnostics = diagnostics;
		this.loadReferences = loadReferences;
	}

	/// <summary>
	/// The assemblies whose names the program gives to Assembly.Load, ordered by name. An assembly that was not
	/// part of the program before is loaded like one that is named as reflectable; a name without an assembly
	/// and the core library are left out.
	/// </summary>
	/// <param name="loadReferences">Loads what an assembly references; called for assemblies that were not part of the program before.</param>
	public static List<AssemblyDefinition> Find(AssemblyLoader loader, DiagnosticBag diagnostics, Action<AssemblyDefinition> loadReferences)
	{
		var names = new LoadedAssemblyNames(loader, diagnostics, loadReferences);
		names.Scan();
		names.found.Sort((left, right) => string.CompareOrdinal(left.Name.Name, right.Name.Name));
		return names.found;
	}

	private void Scan()
	{
		// again while methods that pass a name on or assemblies are found: both add calls to look at
		do
		{
			changed = false;
			foreach (var assembly in loader.Assemblies.OrderBy(assembly => assembly.Name.Name, StringComparer.Ordinal).ToList())
			{
				if (assembly == loader.CoreLib) continue;
				foreach (var module in assembly.Modules)
				{
					if (!CallsSink(module)) continue;
					foreach (var type in module.GetTypes())
					{
						foreach (var method in type.Methods)
						{
							if (method.HasBody) Scan(method);
						}
					}
				}
			}
		}
		while (changed);
	}

	private bool CallsSink(ModuleDefinition module)
	{
		if (modulesWithSinks.Contains(module)) return true;
		if (!referencedMethods.TryGetValue(module, out var keys))
		{
			keys = new HashSet<string>(StringComparer.Ordinal);
			foreach (var reference in module.GetMemberReferences())
			{
				if (reference is MethodReference method) keys.Add(Key(method));
			}
			referencedMethods.Add(module, keys);
		}
		return keys.Overlaps(sinks.Keys);
	}

	/// <summary>Methods are told apart by type, name and number of parameters: enough for a scan that may find too much.</summary>
	private static string Key(MethodReference method)
	{
		return method.DeclaringType?.GetElementType().FullName + "::" + method.Name + "`" + method.Parameters.Count;
	}

	private void Scan(MethodDefinition method)
	{
		var instructions = method.Body.Instructions;
		for (int i = 0; i < instructions.Count; ++i)
		{
			var instruction = instructions[i];
			if (instruction.OpCode.Code is not (Code.Call or Code.Callvirt)) continue;
			if (instruction.Operand is not MethodReference target || !sinks.TryGetValue(Key(target), out var indices)) continue;

			foreach (int index in indices)
			{
				// the instruction that pushes the argument is known when everything after it only pushes a value
				int at = i - (target.Parameters.Count - index);
				if (at < 0) continue;
				bool known = true;
				for (int j = at + 1; j < i && known; ++j) known = PushesOneValue(instructions[j]);
				if (!known) continue;

				var argument = instructions[at];
				if (argument.OpCode.Code == Code.Ldstr)
				{
					Literal((string)argument.Operand, method);
				}
				else if (ParameterOf(argument, method) is { } parameter && parameter.ParameterType.FullName == "System.String" && !IsWritten(method, parameter))
				{
					pending.Add((Key(method), parameter.Index, method.Module));
				}
			}
		}

		foreach (var (key, index, module) in pending)
		{
			if (!sinks.TryGetValue(key, out var indices)) sinks.Add(key, indices = []);
			if (indices.Add(index)) changed = true;
			modulesWithSinks.Add(module);
		}
		pending.Clear();
	}

	private static bool PushesOneValue(Instruction instruction)
	{
		var code = instruction.OpCode;
		return code.FlowControl == FlowControl.Next && code.StackBehaviourPop == StackBehaviour.Pop0
			&& code.StackBehaviourPush is StackBehaviour.Push1 or StackBehaviour.Pushi or StackBehaviour.Pushi8 or StackBehaviour.Pushr4 or StackBehaviour.Pushr8 or StackBehaviour.Pushref;
	}

	/// <summary>The parameter an instruction loads; null when it loads something else ('this' included).</summary>
	private static ParameterDefinition? ParameterOf(Instruction instruction, MethodDefinition method)
	{
		int index;
		switch (instruction.OpCode.Code)
		{
			case Code.Ldarg_0: index = 0; break;
			case Code.Ldarg_1: index = 1; break;
			case Code.Ldarg_2: index = 2; break;
			case Code.Ldarg_3: index = 3; break;
			case Code.Ldarg:
			case Code.Ldarg_S:
				return instruction.Operand is ParameterDefinition { Index: >= 0 } parameter ? parameter : null;
			default:
				return null;
		}

		if (method.HasThis) --index;
		return index >= 0 && index < method.Parameters.Count ? method.Parameters[index] : null;
	}

	/// <summary>Whether a method assigns a parameter or takes its address: it does not pass on what it was given then.</summary>
	private static bool IsWritten(MethodDefinition method, ParameterDefinition parameter)
	{
		foreach (var instruction in method.Body.Instructions)
		{
			if (instruction.OpCode.Code is Code.Starg or Code.Starg_S or Code.Ldarga or Code.Ldarga_S && instruction.Operand == parameter) return true;
		}
		return false;
	}

	private void Literal(string name, MethodDefinition method)
	{
		int comma = name.IndexOf(',');
		string simpleName = (comma >= 0 ? name[..comma] : name).Trim();
		if (simpleName.Length == 0 || !tried.Add(simpleName)) return;

		int known = loader.Assemblies.Count;
		AssemblyDefinition? assembly;
		try
		{
			assembly = loader.Find(simpleName);
		}
		catch (Exception exception) when (exception is BadImageFormatException or IOException)
		{
			// a file of that name that is no assembly
			return;
		}
		if (assembly == null || assembly == loader.CoreLib || found.Contains(assembly)) return;

		found.Add(assembly);
		diagnostics.Info($"'{assembly.Name.Name}' stays reflectable: its name is given to Assembly.Load", method.FullName);
		if (loader.Assemblies.Count != known)
		{
			loadReferences(assembly);
			changed = true;
		}
	}
}
