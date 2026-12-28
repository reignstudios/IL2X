using IL2X.Core.TypeSystem;
using Mono.Cecil;

namespace IL2X.Core.Analysis;

/// <summary>
/// A method a library shows its host by name: a static method of the assembly of the program that is marked
/// <c>[UnmanagedCallersOnly(EntryPoint = "name")]</c>, in a run that writes a library
/// (<c>--output-type library</c>). In an executable there is none.
/// </summary>
public sealed class LibraryExport
{
	public LibraryExport(string name, ResolvedMethod method, ResolvedMethod entry)
	{
		Name = name;
		Method = method;
		Entry = entry;
	}

	/// <summary>The name of the function the host calls: the EntryPoint of the attribute, as it is written.</summary>
	public string Name { get; }

	/// <summary>The method of the program.</summary>
	public ResolvedMethod Method { get; }

	/// <summary>
	/// The function native code calls for it (InteropStubGenerator.GetUnmanagedCallersOnlyEntry): it has the
	/// signature and the calling convention of the method and calls it as a call from native code. For a
	/// target whose host is no native code (<see cref="TargetDescription.ExportsAreNativeEntries"/>) it is
	/// the method itself.
	/// </summary>
	public ResolvedMethod Entry { get; }
}

/// <summary>Finds the methods a library exports, and says why one cannot be exported.</summary>
public static class LibraryExports
{
	private const string attributeName = "System.Runtime.InteropServices.UnmanagedCallersOnlyAttribute";

	/// <summary>
	/// The exported methods of the assembly of the program, in the order of its metadata. Each is checked
	/// before anything is compiled; null when one cannot be exported, with an error for each such method.
	/// Only the assembly with Main is looked at, as the native compiler of .NET does it.
	/// </summary>
	public static List<LibraryExport>? Find(AssemblyDefinition assembly, TypeSystemContext types, TargetDescription target, DiagnosticBag diagnostics)
	{
		var exports = new List<LibraryExport>();
		var taken = new Dictionary<string, string>(StringComparer.Ordinal);
		bool failed = false;

		foreach (var type in assembly.MainModule.GetTypes())
		{
			if (!type.HasMethods) continue;
			foreach (var method in type.Methods)
			{
				if (NameOf(method) is not { } name) continue;

				bool generic = method.HasGenericParameters || IsGeneric(method.DeclaringType);
				string shown = generic ? method.DeclaringType.FullName + "::" + method.Name : types.ResolveMethod(method, GenericContext.Empty).FullName;
				string cannot = $"[UnmanagedCallersOnly] method '{shown}' cannot be exported as '{name}': ";

				if (target.ExportNameProblem(name) is { } nameProblem)
				{
					diagnostics.Error(cannot + nameProblem);
					failed = true;
					continue;
				}
				if (taken.TryGetValue(name, out string? other))
				{
					diagnostics.Error($"[UnmanagedCallersOnly] methods '{other}' and '{shown}' cannot both be exported as '{name}'");
					failed = true;
					continue;
				}
				taken.Add(name, shown);

				// what .NET asks of such a method, said here because a generic method has no one function
				string? problem = !method.IsStatic ? "it is not static"
					: generic ? "it is generic or a method of a generic type"
					: SignatureProblem(method, types, target.ExportPointerProblem, target.ExportCaller);
				if (problem != null)
				{
					diagnostics.Error(cannot + problem);
					failed = true;
					continue;
				}

				try
				{
					var resolved = types.ResolveMethod(method, GenericContext.Empty);
					var entry = target.ExportsAreNativeEntries ? types.Interop.GetUnmanagedCallersOnlyEntry(resolved) : resolved;
					entry.ExportName = name;
					exports.Add(new LibraryExport(name, resolved, entry));
				}
				catch (CompilationException exception)
				{
					diagnostics.Error(exception.Message);
					failed = true;
				}
			}
		}
		return failed ? null : exports;
	}

	/// <summary>The EntryPoint of the [UnmanagedCallersOnly] attribute of the method, or null: the method is not exported.</summary>
	public static string? NameOf(MethodDefinition method)
	{
		if (!method.HasCustomAttributes) return null;
		foreach (var attribute in method.CustomAttributes)
		{
			if (attribute.AttributeType.FullName != attributeName) continue;
			foreach (var named in attribute.Fields.Concat(attribute.Properties))
			{
				if (named.Name == "EntryPoint" && named.Argument.Value is string name) return name;
			}
		}
		return null;
	}

	private static bool IsGeneric(TypeDefinition? type)
	{
		for (; type != null; type = type.DeclaringType)
		{
			if (type.HasGenericParameters) return true;
		}
		return false;
	}

	/// <summary>
	/// Null, or why native code cannot call the method: it takes and returns numbers, enums, pointers, function
	/// pointers and structs of those, which a host has types of C for. The host declares the function itself,
	/// from the signature of the method; no file of IL2X declares it. <paramref name="noPointers"/> is why the
	/// target has no pointers in such a signature (<see cref="TargetDescription.ExportPointerProblem"/>), or null,
	/// and <paramref name="caller"/> is who calls the method (<see cref="TargetDescription.ExportCaller"/>).
	/// </summary>
	private static string? SignatureProblem(MethodDefinition method, TypeSystemContext types, string? noPointers, string caller)
	{
		if (TypeProblem(method.ReturnType, types, result: true, caller, noPointers) is { } resultProblem) return "its result " + resultProblem;
		foreach (var parameter in method.Parameters)
		{
			if (TypeProblem(parameter.ParameterType, types, result: false, caller, noPointers) is { } problem) return $"its parameter '{parameter.Name}' " + problem;
		}
		return null;
	}

	private static string? TypeProblem(TypeReference type, TypeSystemContext types, bool result, string caller, string? noPointers = null)
	{
		type = WithoutModifiers(type);
		if (noPointers != null && type is FunctionPointerType) return "is a function pointer, " + noPointers;
		if (noPointers != null && type is PointerType) return "is a pointer, " + noPointers;
		if (type is FunctionPointerType function)
		{
			if (ConventionOf(function) == MethodCallingConvention.Default)
			{
				return "is a function pointer with the calling convention of managed code (delegate*<...>), which native code can neither make nor call";
			}
			if (TypeProblem(function.ReturnType, types, result: true, caller) is { } resultProblem) return "is a function pointer whose result " + resultProblem;
			for (int index = 0; index != function.Parameters.Count; ++index)
			{
				if (TypeProblem(function.Parameters[index].ParameterType, types, result: false, caller) is { } problem) return $"is a function pointer whose parameter {index + 1} " + problem;
			}
			return null;
		}
		if (type is PointerType pointer)
		{
			// a pointer to anything is a pointer to the host; only what a function pointer behind it says is looked at
			var element = WithoutModifiers(pointer.ElementType);
			return element is PointerType or FunctionPointerType ? TypeProblem(element, types, result: false, caller) : null;
		}
		if (type is ByReferenceType) return "is passed by reference, which .NET does not allow for such a method";

		var resolved = types.ResolveType(type, GenericContext.Empty);
		switch (resolved.Kind)
		{
			case ResolvedTypeKind.Void:
				return result ? null : "is void";
			case ResolvedTypeKind.Enum:
				return null;
			case ResolvedTypeKind.Struct:
				// by value, as the C compiler passes a struct with the same fields in the same order
				return resolved.ContainsReferences
					? $"is the struct '{resolved.FullName}', which holds a reference to an object and cannot be passed to or from {caller}"
					: null;
			default:
				return resolved.IsPrimitive ? null : $"is of the type '{resolved.FullName}', which cannot be passed to or from {caller}";
		}
	}

	/// <summary>The type without the modifiers a compiler puts around it (modopt, modreq).</summary>
	public static TypeReference WithoutModifiers(TypeReference type)
	{
		while (type is IModifierType modified) type = modified.ElementType;
		return type;
	}

	/// <summary>
	/// The calling convention of a function pointer type. C# writes one convention into the type itself and
	/// names it with a modifier of the result where the type says only "unmanaged" (delegate* unmanaged[Cdecl,
	/// SuppressGCTransition]); "unmanaged" alone is the convention of the platform.
	/// </summary>
	public static MethodCallingConvention ConventionOf(FunctionPointerType function)
	{
		if (function.CallingConvention != MethodCallingConvention.Unmanaged) return function.CallingConvention;
		for (var type = function.ReturnType; type is IModifierType modified; type = modified.ElementType)
		{
			switch (modified.ModifierType.FullName)
			{
				case "System.Runtime.CompilerServices.CallConvCdecl": return MethodCallingConvention.C;
				case "System.Runtime.CompilerServices.CallConvStdcall": return MethodCallingConvention.StdCall;
				case "System.Runtime.CompilerServices.CallConvThiscall": return MethodCallingConvention.ThisCall;
				case "System.Runtime.CompilerServices.CallConvFastcall": return MethodCallingConvention.FastCall;
			}
		}
		return MethodCallingConvention.Unmanaged;
	}
}
