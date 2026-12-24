using System.Globalization;
using System.Text;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

/// <summary>
/// What a program knows of its members when it runs (System.Reflection): the class <c>IL2X/Reflection</c> of
/// the jar. Only a program whose code calls a member of the core library that is bound to the class has it.
///
/// A method is no value to the JVM of the class files this target writes (no method handles), and the
/// reflection of Java is not used: the class has one static method for each kind of generated code the core
/// library runs by a number, and each is a switch over that number whose cases call the code by name
/// (<c>invokestatic</c>). The code itself is what the compiler generates for every target (the invokers and
/// the attributes of methods: MethodDescriptionGenerator; the fields: MemberAccessGenerator; the
/// constructors: ActivationStubGenerator).
///
/// <c>data()</c> returns a text. Each line begins with a letter that says what it is, and its fields are
/// separated by tabs; a type is its number in the type table (<see cref="JavaTypeTable"/>), -1 for none:
/// <list type="bullet">
/// <item><c>M</c>: a described method, whose number (its row) is the number of M lines before it: name,
/// declaring type, returned type, flags (those of il2x_method.h), the types, names and flags of its
/// parameters (each list with commas), the name of the class whose object stands for the method in a delegate,
/// the same for the class that stands for the slot, and 1 when it can be invoked plus 2 when it has
/// attributes or default values.</item>
/// <item><c>G</c>: an instantiation of a generic method: the row of the generic method, its own row, the type arguments.</item>
/// <item><c>V</c>: what a delegate made of a slot calls for an object of a type: the name of the class that
/// stands for the slot, the type of the object, the row of the method that type implements the slot with.</item>
/// <item><c>A</c>: an assembly, whose number is the number of A lines before it: name, full name, name of its module, the types it lists.</item>
/// <item><c>E</c>: the number of the assembly with the entry point.</item>
/// <item><c>D</c>: a delegate type a delegate can be made of at run time: the type, what its Invoke method returns and takes.</item>
/// </list>
/// The rows of the methods of a reflectable type follow each other, and the line of the type in the type
/// table names the first and their number.
/// </summary>
internal sealed class JavaReflection
{
	public const string ClassName = "IL2X/Reflection";

	// the flags of a method, as il2x_method.h of the C runtime has them and MethodNative of the core library reads them
	private const uint Static = 0x1, Public = 0x2, Constructor = 0x4, Member = 0x8, GenericDefinition = 0x10, Generic = 0x20;

	/// <summary>The most cases one switch has: a method has room for 65535 bytes of code, a class for 65535 constants.</summary>
	private const int MostCases = 400;

	private const string ObjectDescriptor = "Ljava/lang/Object;", ObjectsDescriptor = "[Ljava/lang/Object;";

	private readonly JavaEmitState state;
	private readonly List<string> lines = [];
	private int methodRows;

	// the row of each method that is no instantiation of a generic method
	private readonly Dictionary<ResolvedMethod, int> methodRow = [];

	private readonly List<(int Key, Action<CodeBuilder> Case)> invokers = [], details = [], functions = [], getters = [], setters = [], attributes = [], activators = [], arrays = [];

	private JavaReflection(JavaEmitState state)
	{
		this.state = state;
	}

	/// <summary>The rows of the methods and constructors a reflectable type declares.</summary>
	public Dictionary<ResolvedType, (int First, int Count)> MemberMethodRows { get; } = [];

	/// <summary>The row of each method of a reflectable type.</summary>
	public Dictionary<ResolvedMethod, int> MemberMethodRow { get; } = [];

	/// <summary>The types whose members the program can ask for.</summary>
	public HashSet<ResolvedType> Reflected { get; } = [];

	/// <summary>The types the class has code to create objects of, to read and to write the fields of, to make the attributes of.</summary>
	public HashSet<ResolvedType> Activated { get; } = [];
	public HashSet<ResolvedType> Read { get; } = [];
	public HashSet<ResolvedType> Written { get; } = [];
	public HashSet<ResolvedType> Attributed { get; } = [];

	/// <summary>The array types the class can make arrays of.</summary>
	public HashSet<ResolvedType> Created { get; } = [];

	private static string Text(long value) => value.ToString(CultureInfo.InvariantCulture);

	/// <summary>A name as a field of a line: no character that separates fields or list members.</summary>
	public static string Clean(string? name)
	{
		if (string.IsNullOrEmpty(name)) return "";
		return name.IndexOfAny(['\t', '\n', '\r', ',', ':']) < 0 ? name : name.Replace('\t', '_').Replace('\n', '_').Replace('\r', '_').Replace(',', '_').Replace(':', '_');
	}

	/// <summary>The number of a type the program has a description of; -1 for any other.</summary>
	public static int Number(JavaEmitState state, ResolvedType? type)
	{
		return type is { RequiresRuntimeType: true, IsPointerLike: false } ? JavaTypeTable.NumberOf(state, type) : -1;
	}

	private int Number(ResolvedType? type) => Number(state, type);

	/// <summary>Makes the class, and with it what the type table says about members (<see cref="JavaEmitState.Reflection"/>).</summary>
	public static ClassWriter Emit(JavaEmitState state)
	{
		var reflection = new JavaReflection(state);
		state.Reflection = reflection;
		JavaTypeTable.NumberTypes(state);
		reflection.AddMethods();
		reflection.AddTypes();
		reflection.AddAssemblies();
		reflection.AddDelegateTypes();
		return reflection.Write();
	}

	// ---- methods ----

	private void AddMethods()
	{
		bool withGenerics = state.ReflectsMethods && state.MakesGenericMethods;
		var definitionRows = new Dictionary<(ResolvedType, Mono.Cecil.MethodDefinition), int>();

		// the members of the reflectable types first: the rows of a type follow each other
		if (state.ReflectsMethods)
		{
			foreach (var type in state.Program.ReflectedTypes)
			{
				if (!type.RequiresRuntimeType) continue;
				int first = methodRows;
				foreach (var method in type.MemberMethods)
				{
					if (method.IsMember && state.HasCode(method.DescriptionInvoker)) AddRow(method, method.DescriptionInvoker!, true);
				}
				if (withGenerics)
				{
					foreach (var described in type.GenericMemberDefinitions)
					{
						definitionRows.Add((type, described.Definition), methodRows);
						AddDefinitionRow(type, described);
					}
				}
				if (methodRows != first) MemberMethodRows.Add(type, (first, methodRows - first));
			}
		}

		// the instantiations of generic methods: no type lists them, they are found by their generic method and type arguments
		if (withGenerics)
		{
			foreach (var type in state.Program.ReflectedTypes)
			{
				if (!type.RequiresRuntimeType) continue;
				foreach (var method in type.GenericMemberMethods)
				{
					if (!method.IsMember || !state.HasCode(method.DescriptionInvoker)) continue;
					if (!definitionRows.TryGetValue((type, method.Definition), out int definitionRow)) continue;
					if (method.GenericArguments.Any(argument => !argument.RequiresRuntimeType)) continue;

					lines.Add("G\t" + Text(definitionRow) + "\t" + Text(methodRows) + "\t" + string.Join(',', method.GenericArguments.Select(argument => Text(Number(argument)))));
					AddRow(method, method.DescriptionInvoker!, true);
				}
			}
		}

		// the methods delegates are made of
		if (state.DescribesMethods)
		{
			foreach (var method in state.Program.Methods)
			{
				if (!method.IsDescribed || method.IsMember || !state.HasCode(method) || !state.HasCode(method.DescriptionInvoker)) continue;
				AddRow(method, method.DescriptionInvoker!, false);
			}
		}
		AddSlots();
	}

	/// <summary>
	/// A delegate that was made of a virtual method or a method of an interface holds the object of the
	/// class that stands for the slot, whatever the type of its target. Which method that is for a target
	/// is said here, for every type the program has objects of.
	/// </summary>
	private void AddSlots()
	{
		foreach (var ((method, dispatched), function) in state.Functions.OrderBy(entry => entry.Value, StringComparer.Ordinal))
		{
			if (!dispatched) continue;
			bool ofInterface = method.DeclaringType.IsInterface;
			int slot = ofInterface ? -1 : method.VTableSlot;
			if (!ofInterface && slot < 0) continue;
			var declaration = ofInterface ? null : method.DeclaringType.VTable[slot].Declaration;

			foreach (var type in state.Program.UsedTypes)
			{
				if (!(type.IsConstructed || type.IsBoxed) || type.IsArray || type.IsInterface || !state.TypeNumbers.TryGetValue(type, out int number)) continue;
				ResolvedMethod? implementation;
				if (ofInterface) implementation = type.Implements(method.DeclaringType) ? type.FindInterfaceImplementation(method) : null;
				else
				{
					var table = type.VTable;
					implementation = slot < table.Count && table[slot].Declaration == declaration ? table[slot].Implementation : null;
				}
				if (implementation != null && methodRow.TryGetValue(implementation, out int row)) lines.Add("V\t" + function.Replace('/', '.') + "\t" + Text(number) + "\t" + Text(row));
			}
		}
	}

	private void AddRow(ResolvedMethod method, ResolvedMethod invoker, bool member)
	{
		bool generic = method.GenericArguments.Count != 0;
		uint flags = (method.IsStatic ? Static : 0) | (method.Definition.IsPublic ? Public : 0);
		if (member)
		{
			// the attributes of the metadata in the upper half
			flags |= (method.IsConstructor ? Constructor : 0) | Member | MetadataAttributes(method.Definition);
			if (generic) flags |= Generic | TypeParameterCount(method.GenericArguments.Count);
		}

		// The object that stands for the method in a delegate. A delegate does not tell that it is made of an
		// instantiation of a generic method. A member a delegate can be made of at run time gets its class here.
		string? function = null, slot = null;
		if (!generic)
		{
			if (state.Functions.TryGetValue((method, false), out string? known)) function = known;
			else if (member && state.BindsDelegates && !method.IsConstructor && state.HasCode(method)) function = JavaMethodEmitter.FunctionOf(state, method);
			if (state.Functions.TryGetValue((method, true), out string? dispatched)) slot = dispatched;
		}

		if (member && !generic) MemberMethodRow[method] = methodRows;
		if (!generic) methodRow.TryAdd(method, methodRows);
		AddCells(function, slot, method.Definition, method.DeclaringType, method.ReturnType, method.ParameterTypes, flags,
			index => state.Types.ParameterFlags(method, index), invoker, method.DescriptionDetails);
	}

	/// <summary>A generic method without type arguments: nothing can call it.</summary>
	private void AddDefinitionRow(ResolvedType type, GenericMemberDefinition described)
	{
		var definition = described.Definition;
		uint flags = (definition.IsStatic ? Static : 0) | (definition.IsPublic ? Public : 0) | Member | GenericDefinition
			| TypeParameterCount(definition.GenericParameters.Count) | MetadataAttributes(definition);
		AddCells(null, null, definition, type, described.ReturnType, described.ParameterTypes, flags,
			index => state.Types.ParameterFlags(definition, index, described.ParameterTypes[index] is { IsValueType: false }), null, described.Details);
	}

	private static uint TypeParameterCount(int typeParameters) => (uint)typeParameters << 8;

	private static uint MetadataAttributes(Mono.Cecil.MethodDefinition definition) => ((uint)definition.Attributes & 0xFFFF) << 16;

	/// <summary>A type without a number here is one with a type parameter of a generic method in it, or one the program has no description of.</summary>
	private void AddCells(string? function, string? slot, Mono.Cecil.MethodDefinition definition, ResolvedType declaringType, ResolvedType? returnType,
		IReadOnlyList<ResolvedType?> signature, uint flags, Func<int, int> parameterFlagsOf, ResolvedMethod? invoker, ResolvedMethod? detailsOf)
	{
		int row = methodRows++;
		int has = 0;
		if (invoker != null)
		{
			has |= 1;
			invokers.Add((row, code =>
			{
				code.Load(code.Parameter(1));
				code.Load(code.Parameter(2));
				Call(code, invoker, "(" + ObjectDescriptor + ObjectsDescriptor + ")" + ObjectDescriptor);
			}));
		}
		if (state.HasCode(detailsOf))
		{
			has |= 2;
			details.Add((row, code => Call(code, detailsOf!, "()[" + ObjectsDescriptor)));
		}
		if (function != null) functions.Add((row, code => code.GetStatic(function, JavaMethodEmitter.FunctionInstance, "L" + function + ";")));

		var line = new StringBuilder("M\t");
		line.Append(Clean(definition.Name)).Append('\t').Append(JavaTypeTable.NumberOf(state, declaringType)).Append('\t').Append(Number(returnType)).Append('\t').Append(flags);
		line.Append('\t').AppendJoin(',', signature.Select(type => Text(Number(type))));
		line.Append('\t').AppendJoin(',', definition.Parameters.Take(signature.Count).Select(parameter => Clean(parameter.Name)));
		line.Append('\t').AppendJoin(',', Enumerable.Range(0, signature.Count).Select(index => Text(parameterFlagsOf(index))));
		line.Append('\t').Append(function?.Replace('/', '.')).Append('\t').Append(slot?.Replace('/', '.')).Append('\t').Append(has);
		lines.Add(line.ToString());
	}

	/// <summary>The call of a generated static method, whose result the method of the switch returns.</summary>
	private void Call(CodeBuilder code, ResolvedMethod method, string descriptor)
	{
		string actual = state.Names.MethodDescriptor(method);
		if (actual != descriptor) throw new CompilationException($"Internal error of the Java emitter: {method.FullName} is {actual} where {ClassName} calls it as {descriptor}");
		code.InvokeStatic(state.Names.HomeClass(method.DeclaringType), state.Names.MethodName(method), actual);
		code.Return();
	}

	// ---- what the type table says about the members of a type ----

	private void AddTypes()
	{
		if (state.ReflectsMembers)
		{
			foreach (var type in state.Program.ReflectedTypes)
			{
				if (!type.RequiresRuntimeType) continue;
				int number = JavaTypeTable.NumberOf(state, type);
				Reflected.Add(type);

				if (state.HasCode(type.FieldGetter))
				{
					Read.Add(type);
					getters.Add((number, code =>
					{
						code.Load(code.Parameter(1));
						code.Load(code.Parameter(2));
						Call(code, type.FieldGetter!, "(" + ObjectDescriptor + "I)" + ObjectDescriptor);
					}));
				}
				if (state.HasCode(type.FieldSetter))
				{
					Written.Add(type);
					setters.Add((number, code =>
					{
						code.Load(code.Parameter(1));
						code.Load(code.Parameter(2));
						code.Load(code.Parameter(3));
						Call(code, type.FieldSetter!, "(" + ObjectDescriptor + "I" + ObjectDescriptor + ")V");
					}));
				}
				if (state.ReflectsAttributes && state.HasCode(type.AttributeFactory))
				{
					Attributed.Add(type);
					attributes.Add((number, code =>
					{
						code.Load(code.Parameter(1));
						code.Load(code.Parameter(2));
						Call(code, type.AttributeFactory!, "(II)" + ObjectsDescriptor);
					}));
				}
			}
		}

		foreach (var type in state.Program.UsedTypes)
		{
			if (!type.RequiresRuntimeType || type.IsPointerLike) continue;
			if (state.ActivatesTypes && state.HasCode(type.ReflectionActivator))
			{
				Activated.Add(type);
				activators.Add((JavaTypeTable.NumberOf(state, type), code =>
				{
					code.Load(code.Parameter(1));
					code.Load(code.Parameter(2));
					Call(code, type.ReflectionActivator!, "(" + ObjectsDescriptor + "Z)" + ObjectDescriptor);
				}));
			}

			// An array of a type the program finds by its element type (Array.CreateInstance): the array of
			// the JVM with that many elements, which for an array of several dimensions is the one with all of them.
			if (state.FindsArrayTypes && type.IsArray && type.ElementType is { IsPointerLike: false, Kind: not ResolvedTypeKind.Void } element)
			{
				bool isStruct = element.Kind == ResolvedTypeKind.Struct;
				if (isStruct && state.ClassOf(element) == null) continue;
				string descriptor = type.IsSZArray ? state.Names.FieldDescriptor(type) : state.Names.DataDescriptor(type);
				Created.Add(type);
				arrays.Add((JavaTypeTable.NumberOf(state, type), code =>
				{
					code.Load(code.Parameter(1));

					// every element of an array of structs holds its object from the start
					if (isStruct) code.InvokeStatic(state.Names.HomeClass(element), JavaTypeEmitter.ArrayMethod, "(I)" + descriptor);
					else code.NewArray(descriptor.Substring(1));
					code.Return();
				}));
			}
		}
	}

	// ---- assemblies and delegate types ----

	private void AddAssemblies()
	{
		if (!state.UsesAssemblies) return;
		var assemblies = state.Assemblies;
		int entry = 0;
		var entryAssembly = state.Program.EntryPoint.DeclaringType.Definition?.Module?.Assembly;
		for (int i = 0; i != assemblies.Count; ++i)
		{
			var assembly = assemblies[i];
			if (assembly == entryAssembly) entry = i;

			// the types of the assembly, for programs that list them (Assembly.GetTypes)
			var listed = state.Program.ListedTypes.TryGetValue(assembly, out var types) ? types.Where(type => type.RequiresRuntimeType).Select(type => Text(Number(type))) : [];
			lines.Add("A\t" + Clean(assembly.Name.Name) + "\t" + assembly.Name.FullName.Replace('\t', ' ').Replace('\n', ' ') + "\t" + Clean(assembly.MainModule.Name) + "\t" + string.Join(',', listed));
		}
		lines.Add("E\t" + Text(entry));
	}

	private void AddDelegateTypes()
	{
		if (!state.BindsDelegates) return;
		foreach (var type in state.Program.UsedTypes)
		{
			if (!type.IsDelegate || !type.RequiresRuntimeType || !type.IsConstructed || type.IsGenericDefinition) continue;
			if (type.FindMethod("Invoke") is not { } invoke) continue;
			lines.Add("D\t" + Text(Number(type)) + "\t" + Text(Number(invoke.ReturnType)) + "\t" + string.Join(',', invoke.ParameterTypes.Select(parameter => Text(Number(parameter)))));
		}
	}

	// ---- the class ----

	private ClassWriter Write()
	{
		var writer = new ClassWriter(state.Version, Access.Public | Access.Final | Access.Super, ClassName, "java/lang/Object");

		var chunks = new List<string>();
		var text = new StringBuilder();
		foreach (string line in lines)
		{
			if (text.Length != 0 && text.Length + line.Length + 1 > JavaTypeTable.ChunkLength)
			{
				chunks.Add(text.ToString());
				text.Clear();
			}
			if (line.Length + 1 > JavaTypeTable.ChunkLength)
			{
				// a line that is longer than a constant may be is cut
				string whole = line + "\n";
				for (int start = 0; start < whole.Length; start += JavaTypeTable.ChunkLength) chunks.Add(whole.Substring(start, Math.Min(JavaTypeTable.ChunkLength, whole.Length - start)));
			}
			else text.Append(line).Append('\n');
		}
		if (text.Length != 0) chunks.Add(text.ToString());

		var code = writer.AddMethod(Access.Public | Access.Static, JavaTypeTable.DataMethod, JavaTypeTable.DataDescriptor);
		code.PushInt(chunks.Count);
		code.NewArray("Ljava/lang/String;");
		for (int i = 0; i < chunks.Count; ++i)
		{
			code.Op(Opcode.Dup);
			code.PushInt(i);
			code.PushString(chunks[i]);
			code.Op(Opcode.Aastore);
		}
		code.Return();

		// by the row of a method
		Dispatch(writer, "invoke", "(I" + ObjectDescriptor + ObjectsDescriptor + ")" + ObjectDescriptor, 3, invokers);
		Dispatch(writer, "details", "(I)[" + ObjectsDescriptor, 1, details);
		Dispatch(writer, "function", "(I)L" + JavaMethodEmitter.FunctionClass + ";", 1, functions, returns: true);

		// by the number of a type
		Dispatch(writer, "getField", "(I" + ObjectDescriptor + "I)" + ObjectDescriptor, 3, getters);
		Dispatch(writer, "setField", "(I" + ObjectDescriptor + "I" + ObjectDescriptor + ")V", 4, setters, isVoid: true);
		Dispatch(writer, "attributes", "(III)" + ObjectsDescriptor, 3, attributes);
		Dispatch(writer, "activate", "(I" + ObjectsDescriptor + "Z)" + ObjectDescriptor, 3, activators);
		Dispatch(writer, "newArray", "(II)" + ObjectDescriptor, 2, arrays);
		return writer;
	}

	/// <summary>
	/// A static method that picks code by its first parameter, a number. Where there are more cases than one
	/// method has room for, the cases are in methods of classes of their own, and the method picks the class.
	/// </summary>
	private void Dispatch(ClassWriter writer, string name, string descriptor, int parameters, List<(int Key, Action<CodeBuilder> Case)> cases, bool isVoid = false, bool returns = false)
	{
		cases.Sort((left, right) => left.Key.CompareTo(right.Key));
		if (cases.Count <= MostCases)
		{
			Switch(writer, name, descriptor, cases, isVoid, returns);
			return;
		}

		var parts = new List<(int First, string Owner)>();
		for (int start = 0; start < cases.Count; start += MostCases)
		{
			string owner = ClassName + "$" + name + "$" + Text(parts.Count);
			var part = new ClassWriter(state.Version, Access.Public | Access.Final | Access.Super, owner, "java/lang/Object");
			Switch(part, name, descriptor, cases.GetRange(start, Math.Min(MostCases, cases.Count - start)), isVoid, returns);
			state.AddHelper(part);
			parts.Add((cases[start].Key, owner));
		}

		var code = writer.AddMethod(Access.Public | Access.Static, name, descriptor);
		for (int i = 0; i != parts.Count; ++i)
		{
			Label? next = null;
			if (i + 1 != parts.Count)
			{
				next = code.NewBlockLabel();
				code.Load(code.Parameter(0));
				code.PushInt(parts[i + 1].First);
				code.Branch(Opcode.IfIcmpge, next);
			}
			for (int parameter = 0; parameter != parameters; ++parameter) code.Load(code.Parameter(parameter));
			code.InvokeStatic(parts[i].Owner, name, descriptor);
			code.Return();
			if (next != null) code.Mark(next);
		}
	}

	private static void Switch(ClassWriter writer, string name, string descriptor, List<(int Key, Action<CodeBuilder> Case)> cases, bool isVoid, bool returns)
	{
		var code = writer.AddMethod(Access.Public | Access.Static, name, descriptor);
		var otherwise = code.NewBlockLabel();
		if (cases.Count != 0)
		{
			var labels = cases.Select(entry => new KeyValuePair<int, Label>(entry.Key, code.NewBlockLabel())).ToList();
			code.Load(code.Parameter(0));
			code.Switch(labels, otherwise);
			for (int i = 0; i != cases.Count; ++i)
			{
				code.Mark(labels[i].Value);
				cases[i].Case(code);
				if (returns) code.Return();
			}
		}

		// a number without code: nothing
		code.Mark(otherwise);
		if (!isVoid) code.PushNull();
		code.Return();
	}
}
