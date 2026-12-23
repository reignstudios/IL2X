using IL2X.Core.TypeSystem;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.Interop;

/// <summary>
/// Generates the code that crosses the border between managed and native code:
///
///  - for a P/Invoke method ([DllImport]): a method with the same signature that finds the native function,
///    converts the arguments, calls the function through its address and converts the result
///  - for a delegate type that is turned into a native function pointer (Marshal.GetFunctionPointerForDelegate,
///    delegate arguments and delegate fields of structures passed to native code): entry points native code
///    can call, which convert their arguments and call the delegate
///  - for a delegate type a native function pointer is turned into (Marshal.GetDelegateForFunctionPointer):
///    a method that makes the native call, which the delegate is bound to
///  - for structures and classes that do not have the same layout in native code (bool, text and delegate
///    fields): a struct with the native layout, and the code that copies field by field
///
/// .NET does this at run time from metadata (or with source generators); ahead of time everything is known when
/// the program is compiled. The code is generated as IL and added to the loaded metadata like the methods of
/// <see cref="ValueTypeMethodSynthesizer"/>, so it runs through the same lowering and optimization as code
/// written by hand and every emitter gets native calls without knowing about marshalling: all an emitter needs
/// is the indirect call ('calli') with a native calling convention. Finding libraries and functions at run time
/// and the conversions of text are library code (IL2X.Runtime.InteropMarshal of the core library, which also
/// documents the deviations from .NET).
///
/// What is not supported is reported as a <see cref="CompilationException"/> that says which part of a
/// signature cannot be converted; the caller turns that into code that throws when it is reached.
/// Not supported: arrays of structures with fields that need conversion, arrays by reference, 'ref string',
/// arrays as fields other than by-value arrays (UnmanagedType.ByValArray) of elements that need no
/// conversion, COM interfaces, VARIANT, BSTR, SAFEARRAY, custom marshallers.
/// </summary>
/// <summary>
/// A P/Invoke method the linker binds (<see cref="DirectPInvokeSet"/>): the method, the library it names, the
/// symbol of the function and the signature the function is called with after the arguments are converted.
/// </summary>
public sealed record DirectImport(MethodDefinition Method, string Library, string Symbol, CallSite Signature);

internal sealed partial class InteropStubGenerator
{
	/// <summary>Number of native entry points generated per delegate type, see InteropMarshal.RegisterCallback.</summary>
	public const int CallbackSlots = 32;

	// flags of InteropMarshal.LoadFunction
	private const int ExactSpelling = 1;
	private const int UnicodeNames = 2;

	private const NativeType LPUTF8Str = (NativeType)0x30;

	// what compilers write for the elements of an array that names none (NATIVE_TYPE_MAX)
	private const NativeType UnspecifiedElement = (NativeType)0x50;

	// row ids of real methods are far below this; ids only have to be unique within their type
	private const uint FirstSyntheticRowId = 0x00E00000;

	private const string InteropNamespace = "IL2X.Interop";

	private readonly TypeSystemContext types;
	private readonly TypeDefinition objectDefinition;
	private readonly TypeDefinition valueTypeDefinition;
	private readonly TypeDefinition delegateDefinition;
	private readonly TypeReference voidType;
	private readonly TypeReference byteType;
	private readonly TypeReference charType;
	private readonly TypeReference int16Type;
	private readonly TypeReference int32Type;
	private readonly TypeReference intPtrType;
	private readonly TypeReference stringType;
	private readonly TypeReference voidPointerType;

	private readonly Dictionary<MethodDefinition, object> pinvokeStubs = [];
	private readonly Dictionary<MethodDefinition, object> unmanagedCallersOnlyEntries = [];
	private readonly Dictionary<TypeDefinition, TypeDefinition> unmanagedCallersOnlyHolders = [];
	private readonly Dictionary<MethodDefinition, MethodDefinition> nativeMethodEntries = [];
	private readonly Dictionary<TypeDefinition, TypeDefinition> nativeMethodHolders = [];
	private readonly Dictionary<TypeDefinition, PInvokeHolder> pinvokeHolders = [];
	private readonly Dictionary<FieldDefinition, DirectImport> directImports = [];
	private readonly Dictionary<ResolvedType, DelegateInterop> delegates = [];
	private readonly Dictionary<ResolvedType, object?> structPlans = [];
	private readonly Dictionary<(int Size, bool Utf16), TypeDefinition> fixedBuffers = [];
	private readonly Dictionary<(ResolvedType Element, int Size), TypeDefinition> fixedArrays = [];
	private readonly Dictionary<string, MethodDefinition> helpers = new(StringComparer.Ordinal);
	private uint nextRowId = FirstSyntheticRowId;

	public InteropStubGenerator(TypeSystemContext types)
	{
		this.types = types;
		var coreLib = types.CoreLibModule;
		objectDefinition = types.Object.Definition!;
		valueTypeDefinition = types.ValueType.Definition!;
		delegateDefinition = types.Delegate.Definition!;
		voidType = coreLib.TypeSystem.Void;
		byteType = coreLib.TypeSystem.Byte;
		charType = coreLib.TypeSystem.Char;
		int16Type = coreLib.TypeSystem.Int16;
		int32Type = coreLib.TypeSystem.Int32;
		intPtrType = coreLib.TypeSystem.IntPtr;
		stringType = coreLib.TypeSystem.String;
		voidPointerType = new PointerType(voidType);
	}

	// ---- what the compiler asks for ----

	/// <summary>The method that is called in place of a P/Invoke method; it has the same signature.</summary>
	public ResolvedMethod GetPInvokeStub(ResolvedMethod method)
	{
		var definition = method.Definition;
		if (!pinvokeStubs.TryGetValue(definition, out object? entry))
		{
			try
			{
				entry = CreatePInvokeStub(definition);
			}
			catch (CompilationException exception)
			{
				entry = $"P/Invoke method '{method.FullName}' cannot be compiled: {exception.Message}";
			}
			pinvokeStubs.Add(definition, entry);
		}
		if (entry is string message) throw new CompilationException(message);
		return types.ResolveMethod((MethodDefinition)entry, GenericContext.Empty);
	}

	/// <summary>
	/// What the linker binds a static field of a P/Invoke holder to, or null for every other field: the
	/// emitter defines such a field as the address of the function instead of leaving it zero.
	/// </summary>
	public DirectImport? GetDirectImport(FieldDefinition field) => directImports.GetValueOrDefault(field);

	/// <summary>
	/// The method 'static IntPtr (D callback)' that returns a native function pointer for a delegate.
	/// A null delegate gives a null pointer, or ArgumentNullException when <paramref name="throwOnNull"/> is set.
	/// </summary>
	public ResolvedMethod GetFunctionPointerFactory(ResolvedType delegateType, bool throwOnNull)
	{
		var interop = GetDelegateInterop(delegateType);
		if (interop.GetPointer == null && interop.GetPointerProblem == null)
		{
			EnterDelegate(interop);
			try
			{
				CreateCallbacks(interop);
			}
			catch (CompilationException exception)
			{
				interop.GetPointerProblem = $"Delegates of type '{delegateType.FullName}' cannot be called by native code: {exception.Message}";
			}
			finally
			{
				interop.InProgress = false;
			}
		}
		if (interop.GetPointerProblem != null) throw new CompilationException(interop.GetPointerProblem);
		return types.ResolveMethod(throwOnNull ? interop.GetPointerOrThrow! : interop.GetPointer!, GenericContext.Empty);
	}

	/// <summary>
	/// The method 'static D (IntPtr function)' that returns a delegate which calls a native function, or the
	/// delegate the function pointer was made from. A null pointer gives ArgumentNullException.
	/// </summary>
	public ResolvedMethod GetDelegateFactory(ResolvedType delegateType)
	{
		return types.ResolveMethod(GetNativeDelegate(delegateType).FromPointer!, GenericContext.Empty);
	}

	/// <summary>Like <see cref="GetDelegateFactory"/>, but a null pointer gives no delegate: what marshalling does.</summary>
	private MethodDefinition GetNullableDelegateFactory(ResolvedType delegateType) => GetNativeDelegate(delegateType).FromPointerOrNull!;

	private DelegateInterop GetNativeDelegate(ResolvedType delegateType)
	{
		var interop = GetDelegateInterop(delegateType);
		if (interop.FromPointer == null && interop.FromPointerProblem == null)
		{
			EnterDelegate(interop);
			try
			{
				CreateNativeDelegate(interop);
			}
			catch (CompilationException exception)
			{
				interop.FromPointerProblem = $"Delegates of type '{delegateType.FullName}' cannot call native functions: {exception.Message}";
			}
			finally
			{
				interop.InProgress = false;
			}
		}
		if (interop.FromPointerProblem != null) throw new CompilationException(interop.FromPointerProblem);
		return interop;
	}

	/// <summary>
	/// The code for a delegate type is generated from its signature, which may name delegate types in turn.
	/// One that leads back to a type whose code is being generated cannot be generated that way.
	/// </summary>
	private static void EnterDelegate(DelegateInterop interop)
	{
		if (interop.InProgress)
		{
			throw new CompilationException($"the signature of the delegate type '{interop.Type.FullName}' uses the type itself, which is not supported between managed and native code");
		}
		interop.InProgress = true;
	}

	// ---- how values are converted ----

	private enum MarshalKind
	{
		/// <summary>The same in managed and native code.</summary>
		Identity,

		/// <summary>A value that is converted on the evaluation stack (bool, ANSI char, delegate, SafeHandle).</summary>
		Scalar,

		/// <summary>Text as the address of zero terminated characters.</summary>
		String,

		/// <summary>Text embedded in a structure (UnmanagedType.ByValTStr).</summary>
		FixedString,

		/// <summary>An array embedded in a structure (UnmanagedType.ByValArray).</summary>
		FixedArray,

		/// <summary>A structure with a native layout of its own.</summary>
		Struct,

		/// <summary>A class with a layout, passed as the address of a structure.</summary>
		Class,

		StringBuilder,

		/// <summary>An array of elements that need no conversion, passed as the address of the first element.</summary>
		Array,

		/// <summary>An array of bool, ANSI characters or text, passed as the address of a copy with converted elements.</summary>
		ConvertedArray
	}

	private sealed class Marshalling
	{
		public required MarshalKind Kind { get; init; }

		/// <summary>The type of the value in native code.</summary>
		public required TypeReference NativeType { get; init; }

		/// <summary>Scalar: converts the managed value on the stack; null when that direction is not supported.</summary>
		public Action<ILProcessor>? ToNative { get; init; }

		/// <summary>Scalar: converts the native value on the stack; null when that direction is not supported.</summary>
		public Action<ILProcessor>? FromNative { get; init; }

		/// <summary>Text: UTF-16, otherwise UTF-8.</summary>
		public bool Utf16 { get; init; }

		/// <summary>FixedString: number of characters, the terminating zero included. FixedArray: number of elements.</summary>
		public int Size { get; init; }

		/// <summary>Struct and Class.</summary>
		public StructPlan? Struct { get; init; }

		/// <summary>Array, ConvertedArray and FixedArray: the type of the elements.</summary>
		public TypeReference? ElementType { get; init; }

		/// <summary>ConvertedArray: how an element is converted.</summary>
		public Marshalling? Element { get; init; }
	}

	private sealed record FieldPlan(FieldDefinition Managed, FieldDefinition Native, Marshalling Marshalling);

	/// <summary>How a structure or a class with a layout is passed to native code.</summary>
	private sealed class StructPlan
	{
		public required ResolvedType Type { get; init; }

		/// <summary>The structure native code sees; the managed type itself when that needs no conversion.</summary>
		public required TypeDefinition Native { get; init; }

		/// <summary>Every field is the same in managed and native code.</summary>
		public required bool IsBlittable { get; init; }

		/// <summary>The native structure owns memory after conversion (text).</summary>
		public required bool NeedsCleanup { get; init; }

		public required List<FieldPlan> Fields { get; init; }
	}

	/// <summary>Charset, calling convention and error handling of a native function.</summary>
	/// <param name="SuppressGcTransition">[SuppressGCTransition]: the thread does not leave compiled code for the call, see <see cref="IR.IRCallIndirect.GcTransition"/>.</param>
	private sealed record CallSettings(MethodCallingConvention Convention, bool Unicode, bool SetLastError, bool SuppressGcTransition = false);

	private static CompilationException Unsupported(string what) => new(what);

	private static TypeReference StripModifiers(TypeReference type)
	{
		while (type is RequiredModifierType or OptionalModifierType or PinnedType) type = ((TypeSpecification)type).ElementType;
		return type;
	}

	private static Marshalling Identity(TypeReference type) => new() { Kind = MarshalKind.Identity, NativeType = type };

	/// <summary>Decides how a value of a type is passed. By-refs are handled by the callers.</summary>
	private Marshalling Classify(TypeReference reference, MarshalInfo? info, bool unicode, bool isField)
	{
		reference = StripModifiers(reference);
		var type = types.ResolveType(reference, GenericContext.Empty);
		var native = info?.NativeType ?? NativeType.None;

		switch (type.Kind)
		{
			case ResolvedTypeKind.Boolean:
				// one byte, like the bool of IL2X
				if (native is NativeType.I1 or NativeType.U1) return Identity(reference);
				if (native == NativeType.VariantBool)
				{
					return new Marshalling
					{
						Kind = MarshalKind.Scalar,
						NativeType = int16Type,
						ToNative = il => { il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Cgt_Un); il.Emit(OpCodes.Neg); },
						FromNative = il => { il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Cgt_Un); }
					};
				}
				if (native is not (NativeType.None or NativeType.Boolean or NativeType.I4 or NativeType.U4)) break;

				// the BOOL of Windows: 32 bits, and everything but zero is true
				return new Marshalling
				{
					Kind = MarshalKind.Scalar,
					NativeType = int32Type,
					ToNative = il => { il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Cgt_Un); },
					FromNative = il => { il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Cgt_Un); }
				};

			case ResolvedTypeKind.Char:
				if (native is NativeType.I2 or NativeType.U2 || (native == NativeType.None && unicode)) return Identity(reference);
				if (native is not (NativeType.None or NativeType.I1 or NativeType.U1)) break;
				return new Marshalling
				{
					Kind = MarshalKind.Scalar,
					NativeType = byteType,
					ToNative = il => il.Emit(OpCodes.Conv_U1),
					FromNative = il => il.Emit(OpCodes.Conv_U2)
				};

			case ResolvedTypeKind.SByte:
			case ResolvedTypeKind.Byte:
			case ResolvedTypeKind.Int16:
			case ResolvedTypeKind.UInt16:
			case ResolvedTypeKind.Int32:
			case ResolvedTypeKind.UInt32:
			case ResolvedTypeKind.Int64:
			case ResolvedTypeKind.UInt64:
			case ResolvedTypeKind.IntPtr:
			case ResolvedTypeKind.UIntPtr:
			case ResolvedTypeKind.Single:
			case ResolvedTypeKind.Double:
			case ResolvedTypeKind.Enum:
			case ResolvedTypeKind.Pointer:
			case ResolvedTypeKind.FunctionPointer:
				return Identity(reference);

			case ResolvedTypeKind.Struct:
			{
				if (type.GenericArguments.Count != 0)
				{
					// instantiations are passed as they are
					if (type.ContainsReferences) break;
					return Identity(reference);
				}
				var plan = GetStructPlan(type);
				if (plan.IsBlittable) return Identity(reference);
				return new Marshalling { Kind = MarshalKind.Struct, NativeType = plan.Native, Struct = plan };
			}

			case ResolvedTypeKind.Class:
			{
				if (type == types.String)
				{
					if (native == NativeType.FixedSysString)
					{
						if (!isField || info is not FixedSysStringMarshalInfo { Size: > 0 } fixedInfo) break;
						return new Marshalling
						{
							Kind = MarshalKind.FixedString,
							NativeType = GetFixedBuffer(fixedInfo.Size, unicode),
							Utf16 = unicode,
							Size = fixedInfo.Size
						};
					}

					bool utf16;
					if (native is NativeType.LPWStr or NativeType.LPTStr) utf16 = true;
					else if (native is NativeType.LPStr or LPUTF8Str) utf16 = false;
					else if (native == NativeType.None) utf16 = unicode;
					else break;
					return new Marshalling { Kind = MarshalKind.String, NativeType = voidPointerType, Utf16 = utf16 };
				}

				if (type.IsDelegate)
				{
					if (native is not (NativeType.None or NativeType.Func)) break;

					// a function pointer that comes from native code (a result, a ref / out argument, an
					// argument of a callback) becomes a delegate that calls it; delegate fields of a structure
					// that is copied back keep their value
					return new Marshalling
					{
						Kind = MarshalKind.Scalar,
						NativeType = intPtrType,
						ToNative = il => il.Emit(OpCodes.Call, GetFunctionPointerFactory(type, false).Definition),
						FromNative = isField ? null : il => il.Emit(OpCodes.Call, GetNullableDelegateFactory(type))
					};
				}

				if (type.FullName == "System.Text.StringBuilder")
				{
					if (isField) break;
					bool utf16;
					if (native is NativeType.LPWStr or NativeType.LPTStr) utf16 = true;
					else if (native is NativeType.LPStr or LPUTF8Str) utf16 = false;
					else if (native == NativeType.None) utf16 = unicode;
					else break;
					return new Marshalling { Kind = MarshalKind.StringBuilder, NativeType = voidPointerType, Utf16 = utf16 };
				}

				if (IsSafeHandle(type))
				{
					return new Marshalling
					{
						Kind = MarshalKind.Scalar,
						NativeType = intPtrType,
						ToNative = il => il.Emit(OpCodes.Call, Helper("SafeHandleValue"))
					};
				}

				// a class with a layout is passed as the address of a structure with its fields
				if (!isField && type.Definition is { IsAutoLayout: false, HasGenericParameters: false } && !types.IsMissingType(type) && type != types.Object)
				{
					var plan = GetStructPlan(type);
					return new Marshalling { Kind = MarshalKind.Class, NativeType = new PointerType(plan.Native), Struct = plan };
				}
				break;
			}

			case ResolvedTypeKind.Array:
			{
				if (isField && native == NativeType.FixedArray && reference is ArrayType { IsVector: true } embedded)
				{
					// [MarshalAs(UnmanagedType.ByValArray, SizeConst = n)]: the elements themselves are in the structure
					if (info is not FixedArrayMarshalInfo { Size: > 0 } fixedInfo) break;
					var embeddedInfo = fixedInfo.ElementType is NativeType.None or UnspecifiedElement ? null : new MarshalInfo(fixedInfo.ElementType);
					var embeddedType = StripModifiers(embedded.ElementType);
					if (Classify(embeddedType, embeddedInfo, unicode, true).Kind != MarshalKind.Identity)
					{
						throw Unsupported($"arrays of '{type.ElementType!.FullName}' cannot be embedded in a structure (ByValArray), because the elements need a conversion");
					}
					return new Marshalling
					{
						Kind = MarshalKind.FixedArray,
						NativeType = GetFixedArray(embeddedType, fixedInfo.Size),
						ElementType = embeddedType,
						Size = fixedInfo.Size
					};
				}

				if (isField || reference is not ArrayType { IsVector: true } array) break;
				if (native is not (NativeType.None or NativeType.Array)) break;

				// what the elements are in native code: ArraySubType of [MarshalAs], otherwise as a value of the type alone
				var elementInfo = info is ArrayMarshalInfo { ElementType: not (NativeType.None or UnspecifiedElement) } arrayInfo ? new MarshalInfo(arrayInfo.ElementType) : null;
				var element = Classify(array.ElementType, elementInfo, unicode, true);
				var elementType = StripModifiers(array.ElementType);
				if (element.Kind == MarshalKind.Identity)
				{
					return new Marshalling { Kind = MarshalKind.Array, NativeType = new PointerType(elementType), ElementType = elementType };
				}

				var elementKind = types.ResolveType(elementType, GenericContext.Empty).Kind;
				bool converted = element.Kind == MarshalKind.String
					|| (element.Kind == MarshalKind.Scalar && elementKind is ResolvedTypeKind.Boolean or ResolvedTypeKind.Char);
				if (!converted)
				{
					throw Unsupported($"arrays of '{type.ElementType!.FullName}' cannot be passed to native code, because the elements need a conversion that is not supported for arrays");
				}
				return new Marshalling
				{
					Kind = MarshalKind.ConvertedArray,
					NativeType = new PointerType(element.NativeType),
					ElementType = elementType,
					Element = element
				};
			}
		}

		string marshalAs = native == NativeType.None ? "" : $" marshalled as {native}";
		throw Unsupported($"values of type '{type.FullName}'{marshalAs} cannot be passed between managed and native code");
	}

	private bool IsSafeHandle(ResolvedType type)
	{
		for (var current = type; current != null; current = current.BaseType)
		{
			if (current.FullName == "System.Runtime.InteropServices.SafeHandle") return true;
		}
		return false;
	}

	// ---- structures ----

	private StructPlan GetStructPlan(ResolvedType type)
	{
		if (structPlans.TryGetValue(type, out object? entry))
		{
			if (entry is StructPlan existing) return existing;
			throw Unsupported(entry as string ?? $"'{type.FullName}' contains itself");
		}

		structPlans.Add(type, null);
		try
		{
			var plan = CreateStructPlan(type);
			structPlans[type] = plan;
			return plan;
		}
		catch (CompilationException exception)
		{
			structPlans[type] = exception.Message;
			throw;
		}
	}

	private StructPlan CreateStructPlan(ResolvedType type)
	{
		var definition = type.Definition!;
		if (!type.IsValueType && type.BaseType != types.Object)
		{
			throw Unsupported($"'{type.FullName}' cannot be passed to native code: classes with a layout that derive from other classes are not supported");
		}

		// text in structures follows the charset of the structure
		bool unicode = definition.IsUnicodeClass || definition.IsAutoClass;
		var managedFields = definition.Fields.Where(field => !field.IsStatic).ToList();
		var marshallings = new List<Marshalling>();
		bool blittable = true;
		bool needsCleanup = false;

		foreach (var field in managedFields)
		{
			Marshalling marshalling;
			try
			{
				marshalling = Classify(field.FieldType, field.HasMarshalInfo ? field.MarshalInfo : null, unicode, true);
			}
			catch (CompilationException exception)
			{
				throw Unsupported($"field '{field.Name}' of '{type.FullName}': {exception.Message}");
			}

			if (marshalling.Kind != MarshalKind.Identity) blittable = false;
			if (marshalling.Kind == MarshalKind.String || marshalling.Struct is { NeedsCleanup: true }) needsCleanup = true;
			marshallings.Add(marshalling);
		}

		var fields = new List<FieldPlan>();
		TypeDefinition native;
		if (blittable && type.IsValueType)
		{
			native = definition;
			for (int i = 0; i != managedFields.Count; ++i) fields.Add(new FieldPlan(managedFields[i], managedFields[i], marshallings[i]));
		}
		else
		{
			var attributes = TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit
				| (definition.IsExplicitLayout ? TypeAttributes.ExplicitLayout : TypeAttributes.SequentialLayout);
			native = new TypeDefinition(InteropNamespace, "Native_" + type.FullName, attributes, valueTypeDefinition);

			// (both or none: Cecil forgets one that is set alone)
			if (definition.HasLayoutInfo)
			{
				native.PackingSize = Math.Max(definition.PackingSize, (short)0);
				native.ClassSize = definition.IsExplicitLayout ? Math.Max(definition.ClassSize, 0) : 0;
			}

			for (int i = 0; i != managedFields.Count; ++i)
			{
				var managed = managedFields[i];
				var nativeField = new FieldDefinition(managed.Name, FieldAttributes.Public, marshallings[i].NativeType);
				if (definition.IsExplicitLayout) nativeField.Offset = managed.Offset;
				native.Fields.Add(nativeField);
				fields.Add(new FieldPlan(managed, nativeField, marshallings[i]));
			}
		}

		return new StructPlan { Type = type, Native = native, IsBlittable = blittable, NeedsCleanup = needsCleanup, Fields = fields };
	}

	/// <summary>The struct that holds text embedded in a structure: Size characters, like a fixed size buffer of C#.</summary>
	private TypeDefinition GetFixedBuffer(int size, bool utf16)
	{
		if (!fixedBuffers.TryGetValue((size, utf16), out var buffer))
		{
			buffer = new TypeDefinition(InteropNamespace, (utf16 ? "FixedUtf16_" : "FixedUtf8_") + size,
				TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit | TypeAttributes.SequentialLayout, valueTypeDefinition)
			{
				PackingSize = 0,
				ClassSize = size * (utf16 ? 2 : 1)
			};
			buffer.Fields.Add(new FieldDefinition("FixedElementField", FieldAttributes.Public, utf16 ? charType : byteType));
			fixedBuffers.Add((size, utf16), buffer);
		}
		return buffer;
	}

	/// <summary>
	/// The struct that holds an array embedded in a structure: one field for each element, which is the
	/// layout of an array in C and needs no knowledge of the size or the alignment of an element.
	/// </summary>
	private TypeDefinition GetFixedArray(TypeReference elementType, int size)
	{
		var element = types.ResolveType(elementType, GenericContext.Empty);
		if (!fixedArrays.TryGetValue((element, size), out var buffer))
		{
			buffer = new TypeDefinition(InteropNamespace, "FixedArray_" + size + "_" + element.FullName,
				TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit | TypeAttributes.SequentialLayout, valueTypeDefinition);
			for (int i = 0; i != size; ++i) buffer.Fields.Add(new FieldDefinition("e" + i, FieldAttributes.Public, elementType));
			fixedArrays.Add((element, size), buffer);
		}
		return buffer;
	}

	/// <summary>
	/// Copies a structure to its native form field by field. <paramref name="loadManaged"/> pushes the address of
	/// the managed structure (or the reference to the object of a class), <paramref name="loadNative"/> the address
	/// of the native structure.
	/// </summary>
	private void EmitStructToNative(ILProcessor il, StructPlan plan, Action loadManaged, Action loadNative)
	{
		foreach (var field in plan.Fields)
		{
			var marshalling = field.Marshalling;
			switch (marshalling.Kind)
			{
				case MarshalKind.Identity:
					loadNative();
					loadManaged();
					il.Emit(OpCodes.Ldfld, field.Managed);
					il.Emit(OpCodes.Stfld, field.Native);
					break;

				case MarshalKind.Scalar:
					if (marshalling.ToNative == null) throw Unsupported($"field '{field.Managed.Name}' of '{plan.Type.FullName}' cannot be passed to native code");
					loadNative();
					loadManaged();
					il.Emit(OpCodes.Ldfld, field.Managed);
					marshalling.ToNative(il);
					il.Emit(OpCodes.Stfld, field.Native);
					break;

				case MarshalKind.String:
					loadNative();
					loadManaged();
					il.Emit(OpCodes.Ldfld, field.Managed);
					// CoTaskMem memory like in .NET: native code may keep the text, or release it and store another
					il.Emit(OpCodes.Call, Helper(marshalling.Utf16 ? "StringToTaskUtf16" : "StringToTaskUtf8"));
					il.Emit(OpCodes.Stfld, field.Native);
					break;

				case MarshalKind.FixedString:
					loadManaged();
					il.Emit(OpCodes.Ldfld, field.Managed);
					loadNative();
					il.Emit(OpCodes.Ldflda, field.Native);
					il.Emit(OpCodes.Ldc_I4, marshalling.Size);
					il.Emit(OpCodes.Call, Helper(marshalling.Utf16 ? "StringToFixedUtf16" : "StringToFixedUtf8"));
					break;

				case MarshalKind.FixedArray:
					loadManaged();
					il.Emit(OpCodes.Ldfld, field.Managed);
					loadNative();
					il.Emit(OpCodes.Ldflda, field.Native);
					il.Emit(OpCodes.Ldc_I4, marshalling.Size);
					il.Emit(OpCodes.Sizeof, marshalling.ElementType!);
					il.Emit(OpCodes.Call, Helper("ArrayToFixed"));
					break;

				case MarshalKind.Struct:
					EmitStructToNative(il, marshalling.Struct!,
						() => { loadManaged(); il.Emit(OpCodes.Ldflda, field.Managed); },
						() => { loadNative(); il.Emit(OpCodes.Ldflda, field.Native); });
					break;

				default:
					throw Unsupported($"field '{field.Managed.Name}' of '{plan.Type.FullName}' cannot be passed to native code");
			}
		}
	}

	/// <summary>Copies the native form of a structure back, see <see cref="EmitStructToNative"/>. Delegate fields keep their value.</summary>
	private void EmitStructFromNative(ILProcessor il, StructPlan plan, Action loadManaged, Action loadNative)
	{
		foreach (var field in plan.Fields)
		{
			var marshalling = field.Marshalling;
			switch (marshalling.Kind)
			{
				case MarshalKind.Identity:
					loadManaged();
					loadNative();
					il.Emit(OpCodes.Ldfld, field.Native);
					il.Emit(OpCodes.Stfld, field.Managed);
					break;

				case MarshalKind.Scalar:
					if (marshalling.FromNative == null) break;
					loadManaged();
					loadNative();
					il.Emit(OpCodes.Ldfld, field.Native);
					marshalling.FromNative(il);
					il.Emit(OpCodes.Stfld, field.Managed);
					break;

				case MarshalKind.String:
					loadManaged();
					loadNative();
					il.Emit(OpCodes.Ldfld, field.Native);
					il.Emit(OpCodes.Call, Helper(marshalling.Utf16 ? "Utf16ToString" : "Utf8ToString"));
					il.Emit(OpCodes.Stfld, field.Managed);
					break;

				case MarshalKind.FixedString:
					loadManaged();
					loadNative();
					il.Emit(OpCodes.Ldflda, field.Native);
					il.Emit(OpCodes.Ldc_I4, marshalling.Size);
					il.Emit(OpCodes.Call, Helper(marshalling.Utf16 ? "FixedUtf16ToString" : "FixedUtf8ToString"));
					il.Emit(OpCodes.Stfld, field.Managed);
					break;

				case MarshalKind.FixedArray:
					// like .NET: always a new array of the size of the layout
					loadManaged();
					il.Emit(OpCodes.Ldc_I4, marshalling.Size);
					il.Emit(OpCodes.Newarr, marshalling.ElementType!);
					il.Emit(OpCodes.Stfld, field.Managed);
					loadManaged();
					il.Emit(OpCodes.Ldfld, field.Managed);
					loadNative();
					il.Emit(OpCodes.Ldflda, field.Native);
					il.Emit(OpCodes.Ldc_I4, marshalling.Size);
					il.Emit(OpCodes.Sizeof, marshalling.ElementType!);
					il.Emit(OpCodes.Call, Helper("FixedToArray"));
					break;

				case MarshalKind.Struct:
					EmitStructFromNative(il, marshalling.Struct!,
						() => { loadManaged(); il.Emit(OpCodes.Ldflda, field.Managed); },
						() => { loadNative(); il.Emit(OpCodes.Ldflda, field.Native); });
					break;
			}
		}
	}

	/// <summary>Releases the memory the native form of a structure owns (the copies of its text).</summary>
	private void EmitStructCleanup(ILProcessor il, StructPlan plan, Action loadNative)
	{
		if (!plan.NeedsCleanup) return;
		foreach (var field in plan.Fields)
		{
			var marshalling = field.Marshalling;
			if (marshalling.Kind == MarshalKind.String)
			{
				loadNative();
				il.Emit(OpCodes.Ldfld, field.Native);
				il.Emit(OpCodes.Call, Helper("FreeTask"));
			}
			else if (marshalling.Kind == MarshalKind.Struct)
			{
				EmitStructCleanup(il, marshalling.Struct!, () => { loadNative(); il.Emit(OpCodes.Ldflda, field.Native); });
			}
		}
	}

	// ---- calls from managed to native code ----

	/// <summary>One argument of a native call.</summary>
	private sealed class ArgumentPlan
	{
		public required TypeReference NativeType { get; init; }

		/// <summary>Runs before the call: converts the argument.</summary>
		public Action? Prepare { get; init; }

		/// <summary>Pushes the native argument.</summary>
		public required Action Load { get; init; }

		/// <summary>Runs after the call: copies results back and releases what the conversion allocated.</summary>
		public Action? After { get; init; }
	}

	private sealed class PInvokeHolder
	{
		public required TypeDefinition Type { get; init; }

		/// <summary>The static fields that keep the addresses of the native functions once they are found.</summary>
		public Dictionary<MethodDefinition, FieldDefinition> Addresses { get; } = [];
	}

	/// <summary>
	/// The static class that holds the stubs of the P/Invoke methods of a type. The fields exist before the
	/// class is resolved for the first time; methods are added as they are asked for.
	/// </summary>
	private PInvokeHolder GetPInvokeHolder(TypeDefinition declaringType)
	{
		if (!pinvokeHolders.TryGetValue(declaringType, out var holder))
		{
			var type = new TypeDefinition(InteropNamespace, "PInvoke_" + declaringType.FullName.Replace('/', '+'),
				TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, objectDefinition);
			holder = new PInvokeHolder { Type = type };

			int index = 0;
			foreach (var method in declaringType.Methods)
			{
				if (!method.IsPInvokeImpl) continue;
				var field = new FieldDefinition("address" + index++ + "_" + method.Name, FieldAttributes.Public | FieldAttributes.Static, intPtrType);
				type.Fields.Add(field);
				holder.Addresses.Add(method, field);
			}
			pinvokeHolders.Add(declaringType, holder);
		}
		return holder;
	}

	/// <summary>
	/// The convention of a P/Invoke method that names none itself (CallingConvention.Winapi): the one of
	/// [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })], which is how a [LibraryImport] method
	/// says it, otherwise the one of the platform's own interfaces.
	/// </summary>
	private static MethodCallingConvention UnmanagedCallConvention(MethodDefinition method)
	{
		foreach (var attribute in method.CustomAttributes)
		{
			if (attribute.AttributeType.FullName != "System.Runtime.InteropServices.UnmanagedCallConvAttribute") continue;

			foreach (var named in attribute.Fields.Concat(attribute.Properties))
			{
				if (named.Name != "CallConvs" || named.Argument.Value is not CustomAttributeArgument[] conventions) continue;

				foreach (var convention in conventions)
				{
					switch ((convention.Value as TypeReference)?.FullName)
					{
						case "System.Runtime.CompilerServices.CallConvCdecl": return MethodCallingConvention.C;
						case "System.Runtime.CompilerServices.CallConvStdcall": return MethodCallingConvention.StdCall;
						case "System.Runtime.CompilerServices.CallConvThiscall": return MethodCallingConvention.ThisCall;
						case "System.Runtime.CompilerServices.CallConvFastcall": return MethodCallingConvention.FastCall;
					}
				}
			}
		}
		return MethodCallingConvention.Unmanaged;
	}

	/// <summary>
	/// [SuppressGCTransition], or CallConvSuppressGCTransition among the conventions of [UnmanagedCallConv]:
	/// the function is called without telling the collector, as in .NET. That is for functions that return at
	/// once; a collection has to wait for the thread until they do.
	/// </summary>
	private static bool SuppressesGcTransition(MethodDefinition method)
	{
		foreach (var attribute in method.CustomAttributes)
		{
			switch (attribute.AttributeType.FullName)
			{
				case "System.Runtime.InteropServices.SuppressGCTransitionAttribute":
					return true;

				case "System.Runtime.InteropServices.UnmanagedCallConvAttribute":
					foreach (var named in attribute.Fields.Concat(attribute.Properties))
					{
						if (named.Name != "CallConvs" || named.Argument.Value is not CustomAttributeArgument[] conventions) continue;
						if (conventions.Any(convention => (convention.Value as TypeReference)?.FullName == SuppressGcTransitionName)) return true;
					}
					break;
			}
		}
		return false;
	}

	private const string SuppressGcTransitionName = "System.Runtime.CompilerServices.CallConvSuppressGCTransition";

	private MethodDefinition CreatePInvokeStub(MethodDefinition method)
	{
		var info = method.PInvokeInfo;
		if (info?.Module == null) throw Unsupported("it does not name a native library");
		if (method.HasGenericParameters || method.DeclaringType.HasGenericParameters) throw Unsupported("generic P/Invoke methods are not supported");

		string entryPoint = string.IsNullOrEmpty(info.EntryPoint) ? method.Name : info.EntryPoint;
		if (entryPoint.StartsWith('#')) throw Unsupported("functions that are named by their ordinal are not supported");

		bool unicode = info.IsCharSetUnicode || info.IsCharSetAuto;
		var convention = info.IsCallConvCdecl ? MethodCallingConvention.C
			: info.IsCallConvStdCall ? MethodCallingConvention.StdCall
			: info.IsCallConvThiscall ? MethodCallingConvention.ThisCall
			: info.IsCallConvFastcall ? MethodCallingConvention.FastCall
			: UnmanagedCallConvention(method);
		var settings = new CallSettings(convention, unicode, info.SupportsLastError, SuppressesGcTransition(method));

		var holder = GetPInvokeHolder(method.DeclaringType);
		var address = holder.Addresses[method];

		var stub = CreateMethod(method.Name, method.ReturnType);
		foreach (var parameter in method.Parameters)
		{
			stub.Parameters.Add(new ParameterDefinition(parameter.Name, parameter.Attributes & (ParameterAttributes.In | ParameterAttributes.Out), parameter.ParameterType));
		}
		var il = stub.Body.GetILProcessor();

		// A direct import: the linker binds the function, and the emitter defines the field as its address
		// (see DirectImport). There is nothing to look up, and no name of a library or a function in the program.
		bool direct = types.DirectPInvokes.TryGetSymbol(info.Module.Name, entryPoint, info.IsNoMangle, unicode, out string symbol);
		if (direct && !IsNativeIdentifier(symbol))
		{
			throw Unsupported($"'{symbol}' is to be bound by the linker (direct P/Invoke), which takes a name that is an identifier of C");
		}

		var function = Local(il, intPtrType);
		il.Emit(OpCodes.Ldsfld, address);
		il.Emit(OpCodes.Stloc, function);
		if (!direct)
		{
			// the address of the function: looked up when the method is called for the first time
			var found = il.Create(OpCodes.Nop);
			il.Emit(OpCodes.Ldloc, function);
			il.Emit(OpCodes.Brtrue, found);
			il.Emit(OpCodes.Ldstr, info.Module.Name);
			il.Emit(OpCodes.Ldstr, entryPoint);
			il.Emit(OpCodes.Ldc_I4, (info.IsNoMangle ? ExactSpelling : 0) | (unicode ? UnicodeNames : 0));
			il.Emit(OpCodes.Call, Helper("LoadFunction"));
			il.Emit(OpCodes.Stloc, function);
			il.Emit(OpCodes.Ldloc, function);
			il.Emit(OpCodes.Stsfld, address);
			il.Append(found);
		}

		var site = EmitNativeCall(il, method, stub, 0, settings, function, !method.IsPreserveSig);
		Finish(stub);
		holder.Type.Methods.Add(stub);
		if (direct) directImports.Add(address, new DirectImport(method, info.Module.Name, symbol, site));
		return stub;
	}

	private static bool IsNativeIdentifier(string name)
	{
		if (name.Length == 0 || char.IsAsciiDigit(name[0])) return false;
		foreach (char character in name)
		{
			if (!char.IsAsciiLetterOrDigit(character) && character != '_') return false;
		}
		return true;
	}

	/// <summary>
	/// The body of a method that calls a native function: converts the arguments of <paramref name="stub"/>
	/// (starting at <paramref name="firstArgument"/>) as the parameters of <paramref name="signature"/> say,
	/// calls the function whose address is in <paramref name="function"/>, converts and returns the result.
	/// Returns the signature the native function is called with.
	///
	/// With <paramref name="returnsHResult"/> (PreserveSig = false) the native function returns an HRESULT, which
	/// becomes an exception when it says failure, and what the method returns is written through an address
	/// that is passed as one more argument, the last one. Arguments are copied back and released before the
	/// exception is thrown (.NET does not copy back after a failure).
	/// </summary>
	private CallSite EmitNativeCall(ILProcessor il, MethodDefinition signature, MethodDefinition stub, int firstArgument, CallSettings settings, VariableDefinition function,
		bool returnsHResult = false)
	{
		// ---- result ----
		var returnType = StripModifiers(signature.ReturnType);
		bool returnsValue = types.ResolveType(returnType, GenericContext.Empty).Kind != ResolvedTypeKind.Void;
		TypeReference nativeReturnType = voidType;
		Action? prepareResult = null;
		Action? convertResult = null;
		if (returnsValue)
		{
			if (returnType is ByReferenceType) throw Unsupported("results by reference are not supported");

			Marshalling marshalling;
			try
			{
				var returnInfo = signature.MethodReturnType.HasMarshalInfo ? signature.MethodReturnType.MarshalInfo : null;
				marshalling = Classify(returnType, returnInfo, settings.Unicode, false);
			}
			catch (CompilationException exception)
			{
				throw Unsupported("the result: " + exception.Message);
			}

			nativeReturnType = marshalling.NativeType;
			var resolvedReturnType = types.ResolveType(returnType, GenericContext.Empty);
			if (IsSafeHandle(resolvedReturnType))
			{
				// Like .NET: the object exists before the function is called, so that a handle the function
				// returns is never left without an owner because there was no memory for the object.
				MethodDefinition constructor;
				try
				{
					constructor = SafeHandleConstructor(resolvedReturnType);
				}
				catch (CompilationException exception)
				{
					throw Unsupported("the result: " + exception.Message);
				}

				var safeHandle = Local(il, returnType);
				prepareResult = () =>
				{
					il.Emit(OpCodes.Newobj, constructor);
					il.Emit(OpCodes.Stloc, safeHandle);
				};
				convertResult = () =>
				{
					il.Emit(OpCodes.Ldloc, safeHandle);
					il.Emit(OpCodes.Call, Helper("InitSafeHandle"));
					il.Emit(OpCodes.Ldloc, safeHandle);
				};
			}
			else switch (marshalling.Kind)
			{
				case MarshalKind.Identity:
					break;
				case MarshalKind.Scalar when marshalling.FromNative != null:
					convertResult = () => marshalling.FromNative(il);
					break;
				case MarshalKind.String:
					// copied and released, like in .NET: the function allocated the text for its caller
					convertResult = () => il.Emit(OpCodes.Call, Helper(marshalling.Utf16 ? "Utf16ResultToString" : "Utf8ResultToString"));
					break;
				default:
					throw Unsupported($"results of type '{returnType.FullName}' are not supported");
			}
		}

		// ---- arguments ----
		// the way a function pointer type says "no transition": a modifier of the return type, which the IR builder reads
		TypeReference siteReturnType = returnsHResult ? int32Type : nativeReturnType;
		if (settings.SuppressGcTransition)
		{
			var modifier = types.CoreLibModule.GetType("System.Runtime.CompilerServices", "CallConvSuppressGCTransition")
				?? throw new CompilationException("The core library does not define " + SuppressGcTransitionName);
			siteReturnType = new OptionalModifierType(modifier, siteReturnType);
		}
		var site = new CallSite(siteReturnType) { CallingConvention = settings.Convention };
		var plans = new List<ArgumentPlan>();
		for (int i = 0; i != signature.Parameters.Count; ++i)
		{
			var declared = signature.Parameters[i];
			try
			{
				plans.Add(PlanArgument(il, stub.Parameters[firstArgument + i], declared, settings.Unicode));
			}
			catch (CompilationException exception)
			{
				throw Unsupported($"parameter '{declared.Name}': {exception.Message}");
			}
		}

		foreach (var plan in plans)
		{
			site.Parameters.Add(new ParameterDefinition(plan.NativeType));
			plan.Prepare?.Invoke();
		}
		prepareResult?.Invoke();

		VariableDefinition? result = returnsValue ? Local(il, nativeReturnType) : null;
		if (returnsHResult && result != null)
		{
			site.Parameters.Add(new ParameterDefinition(new PointerType(nativeReturnType)));
			il.Emit(OpCodes.Ldloca, result);
			il.Emit(OpCodes.Initobj, nativeReturnType);
		}

		// ---- the call ----
		if (settings.SetLastError) il.Emit(OpCodes.Call, Helper("ClearLastError"));
		foreach (var plan in plans) plan.Load();
		if (returnsHResult && result != null) il.Emit(OpCodes.Ldloca, result);
		il.Emit(OpCodes.Ldloc, function);
		il.Emit(OpCodes.Calli, site);

		VariableDefinition? hresult = null;
		if (returnsHResult)
		{
			hresult = Local(il, int32Type);
			il.Emit(OpCodes.Stloc, hresult);
		}
		else if (result != null)
		{
			il.Emit(OpCodes.Stloc, result);
		}

		// nothing that calls into the system may run between the call and this
		if (settings.SetLastError) il.Emit(OpCodes.Call, Helper("SaveLastError"));

		foreach (var plan in plans) plan.After?.Invoke();

		if (hresult != null)
		{
			il.Emit(OpCodes.Ldloc, hresult);
			il.Emit(OpCodes.Call, Helper("ThrowForHResult"));
		}

		if (result != null)
		{
			il.Emit(OpCodes.Ldloc, result);
			convertResult?.Invoke();
		}
		il.Emit(OpCodes.Ret);
		return site;
	}

	private ArgumentPlan PlanArgument(ILProcessor il, ParameterDefinition argument, ParameterDefinition declared, bool unicode)
	{
		var type = StripModifiers(declared.ParameterType);
		var info = declared.HasMarshalInfo ? declared.MarshalInfo : null;
		bool isIn = declared.IsIn;
		bool isOut = declared.IsOut;

		if (type is ByReferenceType byRef)
		{
			var elementType = StripModifiers(byRef.ElementType);
			var element = Classify(elementType, info, unicode, false);
			bool copyIn = !isOut || isIn;   // 'out' carries nothing in
			bool copyOut = !isIn || isOut;  // 'in' and [In] ref carry nothing back

			var resolvedElementType = types.ResolveType(elementType, GenericContext.Empty);
			if (IsSafeHandle(resolvedElementType)) return PlanSafeHandleByReference(il, argument, elementType, resolvedElementType, copyIn, copyOut);

			switch (element.Kind)
			{
				case MarshalKind.Identity:
					// the address of the value itself: nothing moves objects
					return new ArgumentPlan { NativeType = new PointerType(elementType), Load = () => il.Emit(OpCodes.Ldarg, argument) };

				case MarshalKind.Scalar when element.ToNative != null && element.FromNative != null:
				{
					var native = Local(il, element.NativeType);
					return new ArgumentPlan
					{
						NativeType = new PointerType(element.NativeType),
						Prepare = () =>
						{
							if (copyIn)
							{
								il.Emit(OpCodes.Ldarg, argument);
								il.Emit(OpCodes.Ldobj, elementType);
								element.ToNative(il);
							}
							else
							{
								il.Emit(OpCodes.Ldc_I4_0);
							}
							il.Emit(OpCodes.Stloc, native);
						},
						Load = () => il.Emit(OpCodes.Ldloca, native),
						After = !copyOut ? null : () =>
						{
							il.Emit(OpCodes.Ldarg, argument);
							il.Emit(OpCodes.Ldloc, native);
							element.FromNative(il);
							il.Emit(OpCodes.Stobj, elementType);
						}
					};
				}

				case MarshalKind.Struct:
				{
					var plan = element.Struct!;
					var native = Local(il, plan.Native);
					return new ArgumentPlan
					{
						NativeType = new PointerType(plan.Native),
						Prepare = () =>
						{
							il.Emit(OpCodes.Ldloca, native);
							il.Emit(OpCodes.Initobj, plan.Native);
							if (copyIn) EmitStructToNative(il, plan, () => il.Emit(OpCodes.Ldarg, argument), () => il.Emit(OpCodes.Ldloca, native));
						},
						Load = () => il.Emit(OpCodes.Ldloca, native),
						After = () =>
						{
							if (copyOut) EmitStructFromNative(il, plan, () => il.Emit(OpCodes.Ldarg, argument), () => il.Emit(OpCodes.Ldloca, native));
							EmitStructCleanup(il, plan, () => il.Emit(OpCodes.Ldloca, native));
						}
					};
				}

				default:
					throw Unsupported($"'{elementType.FullName}' cannot be passed by reference");
			}
		}

		var marshalling = Classify(type, info, unicode, false);
		switch (marshalling.Kind)
		{
			case MarshalKind.Identity:
				return new ArgumentPlan { NativeType = type, Load = () => il.Emit(OpCodes.Ldarg, argument) };

			case MarshalKind.Scalar when marshalling.ToNative != null:
				return new ArgumentPlan
				{
					NativeType = marshalling.NativeType,
					Load = () =>
					{
						il.Emit(OpCodes.Ldarg, argument);
						marshalling.ToNative(il);
					}
				};

			case MarshalKind.String when marshalling.Utf16:
				// the characters of the string itself
				return new ArgumentPlan
				{
					NativeType = voidPointerType,
					Load = () =>
					{
						il.Emit(OpCodes.Ldarg, argument);
						il.Emit(OpCodes.Call, Helper("StringPointer"));
					}
				};

			case MarshalKind.String:
			{
				var native = Local(il, voidPointerType);
				return new ArgumentPlan
				{
					NativeType = voidPointerType,
					Prepare = () =>
					{
						il.Emit(OpCodes.Ldarg, argument);
						il.Emit(OpCodes.Call, Helper("StringToUtf8"));
						il.Emit(OpCodes.Stloc, native);
					},
					Load = () => il.Emit(OpCodes.Ldloc, native),
					After = () =>
					{
						il.Emit(OpCodes.Ldloc, native);
						il.Emit(OpCodes.Call, Helper("Free"));
					}
				};
			}

			case MarshalKind.StringBuilder:
			{
				var native = Local(il, voidPointerType);
				return new ArgumentPlan
				{
					NativeType = voidPointerType,
					Prepare = () =>
					{
						il.Emit(OpCodes.Ldarg, argument);
						il.Emit(marshalling.Utf16 ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
						il.Emit(OpCodes.Call, Helper("StringBuilderToNative"));
						il.Emit(OpCodes.Stloc, native);
					},
					Load = () => il.Emit(OpCodes.Ldloc, native),
					After = () =>
					{
						il.Emit(OpCodes.Ldarg, argument);
						il.Emit(OpCodes.Ldloc, native);
						il.Emit(marshalling.Utf16 ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
						il.Emit(OpCodes.Call, Helper("StringBuilderFromNative"));
					}
				};
			}

			case MarshalKind.Array:
				return new ArgumentPlan
				{
					NativeType = marshalling.NativeType,
					Load = () =>
					{
						il.Emit(OpCodes.Ldarg, argument);
						il.Emit(OpCodes.Call, Helper("ArrayPointer"));
					}
				};

			case MarshalKind.ConvertedArray:
			{
				// Like .NET: native code gets a copy, which is copied back only for [Out]; with [Out] alone
				// nothing is copied in. The conversions are library code (InteropMarshal).
				bool copyIn = isIn || !isOut;
				bool copyOut = isOut;
				var element = marshalling.Element!;
				var native = Local(il, voidPointerType);

				string name;
				Action? loadFormat = null;
				if (element.Kind == MarshalKind.String)
				{
					name = "StringArray";
					loadFormat = () => il.Emit(element.Utf16 ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
				}
				else if (types.ResolveType(marshalling.ElementType!, GenericContext.Empty).Kind == ResolvedTypeKind.Boolean)
				{
					name = "BoolArray";
					loadFormat = () => il.Emit(OpCodes.Ldc_I4, element.NativeType == int16Type ? 2 : 4);
				}
				else
				{
					name = "CharArray";
				}

				return new ArgumentPlan
				{
					NativeType = marshalling.NativeType,
					Prepare = () =>
					{
						il.Emit(OpCodes.Ldarg, argument);
						loadFormat?.Invoke();
						il.Emit(copyIn ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
						il.Emit(OpCodes.Call, Helper(name + "ToNative"));
						il.Emit(OpCodes.Stloc, native);
					},
					Load = () => il.Emit(OpCodes.Ldloc, native),
					After = () =>
					{
						if (copyOut)
						{
							il.Emit(OpCodes.Ldarg, argument);
							il.Emit(OpCodes.Ldloc, native);
							loadFormat?.Invoke();
							il.Emit(OpCodes.Call, Helper(name + "FromNative"));
						}

						if (element.Kind == MarshalKind.String)
						{
							il.Emit(OpCodes.Ldarg, argument);
							il.Emit(OpCodes.Ldloc, native);
							il.Emit(OpCodes.Call, Helper("StringArrayFree"));
						}
						else
						{
							il.Emit(OpCodes.Ldloc, native);
							il.Emit(OpCodes.Call, Helper("Free"));
						}
					}
				};
			}

			case MarshalKind.Struct:
			{
				var plan = marshalling.Struct!;
				var native = Local(il, plan.Native);
				return new ArgumentPlan
				{
					NativeType = plan.Native,
					Prepare = () =>
					{
						il.Emit(OpCodes.Ldloca, native);
						il.Emit(OpCodes.Initobj, plan.Native);
						EmitStructToNative(il, plan, () => il.Emit(OpCodes.Ldarga, argument), () => il.Emit(OpCodes.Ldloca, native));
					},
					Load = () => il.Emit(OpCodes.Ldloc, native),
					After = !plan.NeedsCleanup ? null : () => EmitStructCleanup(il, plan, () => il.Emit(OpCodes.Ldloca, native))
				};
			}

			case MarshalKind.Class:
			{
				// Like .NET: an object whose fields need no conversion is seen by native code as it is, so
				// changes always come back; otherwise it is a copy that is only copied back for [Out].
				var plan = marshalling.Struct!;
				bool copyIn = !isOut || isIn;
				bool copyOut = plan.IsBlittable || isOut;
				var native = Local(il, plan.Native);
				var pointer = Local(il, marshalling.NativeType);
				return new ArgumentPlan
				{
					NativeType = marshalling.NativeType,
					Prepare = () =>
					{
						// null stays null
						var isNull = il.Create(OpCodes.Nop);
						il.Emit(OpCodes.Ldc_I4_0);
						il.Emit(OpCodes.Conv_U);
						il.Emit(OpCodes.Stloc, pointer);
						il.Emit(OpCodes.Ldarg, argument);
						il.Emit(OpCodes.Brfalse, isNull);
						il.Emit(OpCodes.Ldloca, native);
						il.Emit(OpCodes.Initobj, plan.Native);
						if (copyIn) EmitStructToNative(il, plan, () => il.Emit(OpCodes.Ldarg, argument), () => il.Emit(OpCodes.Ldloca, native));
						il.Emit(OpCodes.Ldloca, native);
						il.Emit(OpCodes.Conv_U);
						il.Emit(OpCodes.Stloc, pointer);
						il.Append(isNull);
					},
					Load = () => il.Emit(OpCodes.Ldloc, pointer),
					After = !copyOut && !plan.NeedsCleanup ? null : () =>
					{
						var isNull = il.Create(OpCodes.Nop);
						il.Emit(OpCodes.Ldarg, argument);
						il.Emit(OpCodes.Brfalse, isNull);
						if (copyOut) EmitStructFromNative(il, plan, () => il.Emit(OpCodes.Ldarg, argument), () => il.Emit(OpCodes.Ldloca, native));
						EmitStructCleanup(il, plan, () => il.Emit(OpCodes.Ldloca, native));
						il.Append(isNull);
					}
				};
			}

			default:
				throw Unsupported($"values of type '{type.FullName}' cannot be passed to native code");
		}
	}

	/// <summary>
	/// A SafeHandle by reference: native code gets the address of the handle. Like .NET, 'out' always stores a
	/// new object, and 'ref' stores a new object when the function changed the handle and leaves the object
	/// of the caller alone otherwise. The object is made before the call, see the result of a call.
	/// </summary>
	private ArgumentPlan PlanSafeHandleByReference(ILProcessor il, ParameterDefinition argument, TypeReference type, ResolvedType resolved, bool copyIn, bool copyOut)
	{
		var constructor = copyOut ? SafeHandleConstructor(resolved) : null;
		var native = Local(il, intPtrType);
		var original = Local(il, intPtrType);
		var fresh = copyOut ? Local(il, type) : null;
		return new ArgumentPlan
		{
			NativeType = new PointerType(intPtrType),
			Prepare = () =>
			{
				if (copyOut)
				{
					il.Emit(OpCodes.Newobj, constructor!);
					il.Emit(OpCodes.Stloc, fresh!);
				}
				if (copyIn)
				{
					il.Emit(OpCodes.Ldarg, argument);
					il.Emit(OpCodes.Ldind_Ref);
					il.Emit(OpCodes.Call, Helper("SafeHandleValue"));
				}
				else
				{
					il.Emit(OpCodes.Ldc_I4_0);
					il.Emit(OpCodes.Conv_I);
				}
				il.Emit(OpCodes.Stloc, native);
				il.Emit(OpCodes.Ldloc, native);
				il.Emit(OpCodes.Stloc, original);
			},
			Load = () => il.Emit(OpCodes.Ldloca, native),
			After = !copyOut ? null : () =>
			{
				var unchanged = il.Create(OpCodes.Nop);
				if (copyIn)
				{
					il.Emit(OpCodes.Ldloc, native);
					il.Emit(OpCodes.Ldloc, original);
					il.Emit(OpCodes.Beq, unchanged);
				}
				il.Emit(OpCodes.Ldloc, native);
				il.Emit(OpCodes.Ldloc, fresh!);
				il.Emit(OpCodes.Call, Helper("InitSafeHandle"));
				il.Emit(OpCodes.Ldarg, argument);
				il.Emit(OpCodes.Ldloc, fresh!);
				il.Emit(OpCodes.Stind_Ref);
				il.Append(unchanged);
			}
		};
	}

	/// <summary>The constructor that makes the object for a handle native code returns.</summary>
	private static MethodDefinition SafeHandleConstructor(ResolvedType type)
	{
		var definition = type.Definition;
		if (definition == null || definition.IsAbstract || type.GenericArguments.Count != 0)
		{
			throw Unsupported($"a handle native code returns needs a type an object can be made of; '{type.FullName}' is abstract or generic");
		}
		return definition.Methods.FirstOrDefault(method => method.IsConstructor && !method.IsStatic && method.Parameters.Count == 0)
			?? throw Unsupported($"a handle native code returns needs a constructor without parameters, which '{type.FullName}' does not have");
	}

	// ---- delegates ----

	private sealed class DelegateInterop
	{
		public required ResolvedType Type { get; init; }
		public required TypeDefinition Holder { get; init; }
		public required FieldDefinition Slots { get; init; }
		public required MethodDefinition Invoke { get; init; }
		public required CallSettings Settings { get; init; }

		public MethodDefinition? GetPointer { get; set; }
		public MethodDefinition? GetPointerOrThrow { get; set; }
		public string? GetPointerProblem { get; set; }

		public MethodDefinition? FromPointer { get; set; }
		public MethodDefinition? FromPointerOrNull { get; set; }
		public string? FromPointerProblem { get; set; }

		/// <summary>Set while the code for the type is generated, see <see cref="EnterDelegate"/>.</summary>
		public bool InProgress { get; set; }
	}

	private DelegateInterop GetDelegateInterop(ResolvedType type)
	{
		if (delegates.TryGetValue(type, out var interop)) return interop;

		var definition = type.Definition;
		var invoke = definition?.Methods.FirstOrDefault(method => method.Name == "Invoke" && !method.IsStatic);
		if (!type.IsDelegate || definition == null || definition.IsAbstract || invoke == null)
		{
			throw new CompilationException($"The type of the delegate must be known when the program is compiled to convert between delegates and native function pointers; '{type.FullName}' is not a delegate type");
		}
		if (type.GenericArguments.Count != 0)
		{
			throw new CompilationException($"Generic delegates cannot be converted to or from native function pointers: '{type.FullName}'");
		}

		var holder = new TypeDefinition(InteropNamespace, "Callbacks_" + type.FullName,
			TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, objectDefinition);
		var slots = new FieldDefinition("slots", FieldAttributes.Public | FieldAttributes.Static, new ArrayType(delegateDefinition));
		holder.Fields.Add(slots);

		interop = new DelegateInterop { Type = type, Holder = holder, Slots = slots, Invoke = invoke, Settings = ReadDelegateSettings(definition) };
		delegates.Add(type, interop);
		return interop;
	}

	/// <summary>[UnmanagedFunctionPointer] of a delegate type; without it the convention of the platform and UTF-8 text.</summary>
	private static CallSettings ReadDelegateSettings(TypeDefinition definition)
	{
		var convention = MethodCallingConvention.Unmanaged;
		bool unicode = false;
		bool setLastError = false;

		try
		{
			foreach (var attribute in definition.CustomAttributes)
			{
				if (attribute.AttributeType.FullName != "System.Runtime.InteropServices.UnmanagedFunctionPointerAttribute") continue;

				// the values of System.Runtime.InteropServices.CallingConvention and CharSet
				if (attribute.ConstructorArguments.Count != 0)
				{
					convention = Convert.ToInt32(attribute.ConstructorArguments[0].Value) switch
					{
						2 => MethodCallingConvention.C,
						3 => MethodCallingConvention.StdCall,
						4 => MethodCallingConvention.ThisCall,
						5 => MethodCallingConvention.FastCall,
						_ => MethodCallingConvention.Unmanaged
					};
				}
				foreach (var field in attribute.Fields)
				{
					if (field.Name == "CharSet") unicode = Convert.ToInt32(field.Argument.Value) is 3 or 4;
					else if (field.Name == "SetLastError") setLastError = field.Argument.Value is true;
				}
			}
		}
		catch (Exception exception) when (exception is AssemblyResolutionException or InvalidCastException or FormatException)
		{
			// attributes that cannot be read: the defaults
		}
		return new CallSettings(convention, unicode, setLastError);
	}

	/// <summary>
	/// Native code to managed code: the entry points for the delegates of a type and the method that hands them out.
	///
	///   static R Invoke(int slot, native arguments)   converts the arguments and calls the delegate in the slot
	///   static R Callback7(native arguments)          what native code calls: Invoke(7, ...) as a call from native code
	///   static IntPtr GetPointer(D callback)          puts the delegate into a slot and returns the address of its entry point
	/// </summary>
	private void CreateCallbacks(DelegateInterop interop)
	{
		var invoke = interop.Invoke;
		var settings = interop.Settings;
		var delegateType = interop.Type.Definition!;

		// ---- the native signature ----
		var returnType = StripModifiers(invoke.ReturnType);
		bool returnsValue = types.ResolveType(returnType, GenericContext.Empty).Kind != ResolvedTypeKind.Void;
		TypeReference nativeReturnType = voidType;
		Action<ILProcessor>? convertResult = null;
		if (returnsValue)
		{
			if (returnType is ByReferenceType) throw Unsupported("results by reference are not supported");
			Marshalling marshalling;
			try
			{
				var returnInfo = invoke.MethodReturnType.HasMarshalInfo ? invoke.MethodReturnType.MarshalInfo : null;
				marshalling = Classify(returnType, returnInfo, settings.Unicode, false);
			}
			catch (CompilationException exception)
			{
				throw Unsupported("the result: " + exception.Message);
			}

			nativeReturnType = marshalling.NativeType;
			if (marshalling.Kind == MarshalKind.Scalar && marshalling.ToNative != null && marshalling.FromNative != null) convertResult = marshalling.ToNative;
			else if (marshalling.Kind != MarshalKind.Identity) throw Unsupported($"results of type '{returnType.FullName}' cannot be returned to native code");
		}

		var nativeTypes = new List<TypeReference>();
		var conversions = new List<Action<ILProcessor>?>();
		foreach (var parameter in invoke.Parameters)
		{
			try
			{
				var type = StripModifiers(parameter.ParameterType);
				var info = parameter.HasMarshalInfo ? parameter.MarshalInfo : null;
				if (type is ByReferenceType byRef)
				{
					var elementType = StripModifiers(byRef.ElementType);
					if (Classify(elementType, info, settings.Unicode, false).Kind != MarshalKind.Identity)
					{
						throw Unsupported($"'{elementType.FullName}' cannot be passed by reference from native code");
					}
					nativeTypes.Add(new PointerType(elementType));
					conversions.Add(null);
					continue;
				}

				var marshalling = Classify(type, info, settings.Unicode, false);
				switch (marshalling.Kind)
				{
					case MarshalKind.Identity:
						conversions.Add(null);
						break;
					case MarshalKind.Scalar when marshalling.FromNative != null:
						conversions.Add(marshalling.FromNative);
						break;
					case MarshalKind.String:
						conversions.Add(il => il.Emit(OpCodes.Call, Helper(marshalling.Utf16 ? "Utf16ToString" : "Utf8ToString")));
						break;
					default:
						throw Unsupported($"values of type '{type.FullName}' cannot be passed from native code");
				}
				nativeTypes.Add(marshalling.NativeType);
			}
			catch (CompilationException exception)
			{
				throw Unsupported($"parameter '{parameter.Name}': {exception.Message}");
			}
		}

		// ---- R Invoke(int slot, native arguments) ----
		var invokeSlot = CreateMethod("Invoke", nativeReturnType);
		invokeSlot.Parameters.Add(new ParameterDefinition("slot", ParameterAttributes.None, int32Type));
		for (int i = 0; i != nativeTypes.Count; ++i)
		{
			invokeSlot.Parameters.Add(new ParameterDefinition(invoke.Parameters[i].Name, ParameterAttributes.None, nativeTypes[i]));
		}
		{
			var il = invokeSlot.Body.GetILProcessor();
			il.Emit(OpCodes.Ldsfld, interop.Slots);
			il.Emit(OpCodes.Ldarg, invokeSlot.Parameters[0]);
			il.Emit(OpCodes.Ldelem_Ref);
			il.Emit(OpCodes.Castclass, delegateType);
			for (int i = 0; i != nativeTypes.Count; ++i)
			{
				il.Emit(OpCodes.Ldarg, invokeSlot.Parameters[i + 1]);
				conversions[i]?.Invoke(il);
			}
			il.Emit(OpCodes.Callvirt, invoke);
			if (returnsValue) convertResult?.Invoke(il);
			il.Emit(OpCodes.Ret);
			Finish(invokeSlot);
		}

		// ---- the entry points ----
		var callbacks = new MethodDefinition[CallbackSlots];
		for (int slot = 0; slot != CallbackSlots; ++slot)
		{
			// the calling convention makes the emitters declare the function the way native code calls it
			var callback = CreateMethod("Callback" + slot, nativeReturnType);
			callback.CallingConvention = settings.Convention;
			for (int i = 0; i != nativeTypes.Count; ++i)
			{
				callback.Parameters.Add(new ParameterDefinition(invoke.Parameters[i].Name, ParameterAttributes.None, nativeTypes[i]));
			}

			int number = slot;
			EmitCallFromNative(callback, il =>
			{
				il.Emit(OpCodes.Ldc_I4, number);
				foreach (var parameter in callback.Parameters) il.Emit(OpCodes.Ldarg, parameter);
				il.Emit(OpCodes.Call, invokeSlot);
			});
			callbacks[slot] = callback;
		}

		// ---- IntPtr GetPointer(D callback) ----
		var getPointer = CreateMethod("GetPointer", intPtrType);
		getPointer.Parameters.Add(new ParameterDefinition("callback", ParameterAttributes.None, delegateType));
		{
			var il = getPointer.Body.GetILProcessor();
			var argument = getPointer.Parameters[0];
			var existing = Local(il, intPtrType);
			var notNull = il.Create(OpCodes.Nop);
			var register = il.Create(OpCodes.Nop);
			var cases = new Instruction[CallbackSlots];
			for (int slot = 0; slot != CallbackSlots; ++slot) cases[slot] = il.Create(OpCodes.Ldftn, callbacks[slot]);

			// no delegate, no function
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Brtrue, notNull);
			il.Emit(OpCodes.Ldc_I4_0);
			il.Emit(OpCodes.Conv_I);
			il.Emit(OpCodes.Ret);

			// a delegate that calls a native function: that function
			il.Append(notNull);
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Call, Helper("NativeFunctionOf"));
			il.Emit(OpCodes.Stloc, existing);
			il.Emit(OpCodes.Ldloc, existing);
			il.Emit(OpCodes.Brfalse, register);
			il.Emit(OpCodes.Ldloc, existing);
			il.Emit(OpCodes.Ret);

			il.Append(register);
			il.Emit(OpCodes.Ldsflda, interop.Slots);
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Ldc_I4, CallbackSlots);
			il.Emit(OpCodes.Call, Helper("RegisterCallback"));
			il.Emit(OpCodes.Switch, cases);
			il.Emit(OpCodes.Ldc_I4_0);
			il.Emit(OpCodes.Conv_I);
			il.Emit(OpCodes.Ret);
			foreach (var target in cases)
			{
				// noted, so that the function pointer becomes this delegate again when it comes back
				il.Append(target);
				il.Emit(OpCodes.Conv_I);
				il.Emit(OpCodes.Ldarg, argument);
				il.Emit(OpCodes.Call, Helper("RememberCallback"));
				il.Emit(OpCodes.Ret);
			}
			Finish(getPointer);
		}

		// ---- IntPtr GetPointerOrThrow(D callback): what Marshal.GetFunctionPointerForDelegate is ----
		var getPointerOrThrow = CreateMethod("GetPointerOrThrow", intPtrType);
		getPointerOrThrow.Parameters.Add(new ParameterDefinition("d", ParameterAttributes.None, delegateType));
		{
			var il = getPointerOrThrow.Body.GetILProcessor();
			var argument = getPointerOrThrow.Parameters[0];
			var notNull = il.Create(OpCodes.Nop);
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Brtrue, notNull);
			il.Emit(OpCodes.Ldstr, "d");
			il.Emit(OpCodes.Call, Helper("ThrowArgumentNull"));
			il.Append(notNull);
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Call, getPointer);
			il.Emit(OpCodes.Ret);
			Finish(getPointerOrThrow);
		}

		interop.Holder.Methods.Add(invokeSlot);
		foreach (var callback in callbacks) interop.Holder.Methods.Add(callback);
		interop.Holder.Methods.Add(getPointer);
		interop.Holder.Methods.Add(getPointerOrThrow);
		interop.GetPointer = getPointer;
		interop.GetPointerOrThrow = getPointerOrThrow;
	}

	/// <summary>
	/// The body of a function that native code calls. It holds no object references itself and does nothing
	/// but call the method that does the work (<paramref name="call"/> loads the arguments and calls it)
	/// between CallbackTransition.Enter and Leave: PortableGC is told that the thread runs compiled code
	/// again only by Enter, and before that nothing of the collector's may be touched, which a method with
	/// object references does on entry where their slots are registered (WASM, asm.js). No try and finally:
	/// an exception that leaves the method ends the program (il2x_callback_enter of the runtime).
	/// </summary>
	private void EmitCallFromNative(MethodDefinition entry, Action<ILProcessor> call)
	{
		var transition = types.CoreLibModule.GetType("IL2X.Runtime", "CallbackTransition")
			?? throw new CompilationException("The core library does not define IL2X.Runtime.CallbackTransition, so native code cannot call the program");
		var frameType = types.CoreLibModule.GetType("IL2X.Runtime", "CallbackFrame")
			?? throw new CompilationException("The core library does not define IL2X.Runtime.CallbackFrame");
		var enter = transition.Methods.FirstOrDefault(method => method.Name == "Enter")
			?? throw new CompilationException("The core library does not define IL2X.Runtime.CallbackTransition.Enter");
		var leave = transition.Methods.FirstOrDefault(method => method.Name == "Leave")
			?? throw new CompilationException("The core library does not define IL2X.Runtime.CallbackTransition.Leave");

		var il = entry.Body.GetILProcessor();
		var frame = Local(il, frameType);
		bool returnsValue = types.ResolveType(entry.ReturnType, GenericContext.Empty).Kind != ResolvedTypeKind.Void;
		VariableDefinition? result = returnsValue ? Local(il, entry.ReturnType) : null;

		il.Emit(OpCodes.Ldloca, frame);
		il.Emit(OpCodes.Conv_U);
		il.Emit(OpCodes.Call, enter);
		call(il);
		if (result != null) il.Emit(OpCodes.Stloc, result);
		il.Emit(OpCodes.Ldloca, frame);
		il.Emit(OpCodes.Conv_U);
		il.Emit(OpCodes.Call, leave);
		if (result != null) il.Emit(OpCodes.Ldloc, result);
		il.Emit(OpCodes.Ret);
		Finish(entry);
	}

	/// <summary>
	/// The function whose address 'ldftn' of an [UnmanagedCallersOnly] method gives: it has the signature and
	/// the calling convention of the method and calls it as a call from native code (see
	/// <see cref="EmitCallFromNative"/>). The method itself stays an ordinary one.
	/// </summary>
	public ResolvedMethod GetUnmanagedCallersOnlyEntry(ResolvedMethod method)
	{
		var definition = method.Definition;
		if (!unmanagedCallersOnlyEntries.TryGetValue(definition, out object? entry))
		{
			try
			{
				entry = CreateUnmanagedCallersOnlyEntry(definition);
			}
			catch (CompilationException exception)
			{
				entry = $"[UnmanagedCallersOnly] method '{method.FullName}' cannot be called by native code: {exception.Message}";
			}
			unmanagedCallersOnlyEntries.Add(definition, entry);
		}
		if (entry is string message) throw new CompilationException(message);
		return types.ResolveMethod((MethodDefinition)entry, GenericContext.Empty);
	}

	/// <summary>
	/// The method whose address 'ldftn' of a [NativeExtern] method gives on a target where such a method has no
	/// address of its own (<see cref="TargetDescription.NativeMethodsHaveAddresses"/>): it has the signature of
	/// the method and calls it. One for each method, so two delegates over the same method are equal.
	/// </summary>
	public ResolvedMethod GetNativeMethodEntry(ResolvedMethod method)
	{
		var definition = method.Definition;
		if (!nativeMethodEntries.TryGetValue(definition, out var entry))
		{
			if (!nativeMethodHolders.TryGetValue(definition.DeclaringType, out var holder))
			{
				holder = new TypeDefinition(InteropNamespace, "NativeMethods_" + definition.DeclaringType.FullName.Replace('/', '+'),
					TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, objectDefinition);
				nativeMethodHolders.Add(definition.DeclaringType, holder);
			}

			entry = CreateMethod(definition.Name, definition.ReturnType);
			foreach (var parameter in definition.Parameters)
			{
				entry.Parameters.Add(new ParameterDefinition(parameter.Name, ParameterAttributes.None, parameter.ParameterType));
			}
			var il = entry.Body.GetILProcessor();
			foreach (var parameter in entry.Parameters) il.Emit(OpCodes.Ldarg, parameter);
			il.Emit(OpCodes.Call, definition);
			il.Emit(OpCodes.Ret);
			Finish(entry);
			holder.Methods.Add(entry);
			nativeMethodEntries.Add(definition, entry);
		}
		return types.ResolveMethod(entry, GenericContext.Empty);
	}

	/// <summary>Whether the method is marked [UnmanagedCallersOnly].</summary>
	public static bool IsUnmanagedCallersOnly(MethodDefinition method)
	{
		return method.HasCustomAttributes
			&& method.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.Runtime.InteropServices.UnmanagedCallersOnlyAttribute");
	}

	private MethodDefinition CreateUnmanagedCallersOnlyEntry(MethodDefinition method)
	{
		// what .NET asks of such a method
		if (!method.IsStatic) throw Unsupported("it is not static");
		if (method.HasGenericParameters || method.DeclaringType.HasGenericParameters) throw Unsupported("it is generic or a method of a generic type");

		var convention = MethodCallingConvention.Unmanaged;
		foreach (var attribute in method.CustomAttributes)
		{
			if (attribute.AttributeType.FullName != "System.Runtime.InteropServices.UnmanagedCallersOnlyAttribute") continue;
			foreach (var named in attribute.Fields.Concat(attribute.Properties))
			{
				if (named.Name != "CallConvs" || named.Argument.Value is not CustomAttributeArgument[] conventions) continue;
				foreach (var item in conventions)
				{
					switch ((item.Value as TypeReference)?.FullName)
					{
						case "System.Runtime.CompilerServices.CallConvCdecl": convention = MethodCallingConvention.C; break;
						case "System.Runtime.CompilerServices.CallConvStdcall": convention = MethodCallingConvention.StdCall; break;
						case "System.Runtime.CompilerServices.CallConvThiscall": convention = MethodCallingConvention.ThisCall; break;
						case "System.Runtime.CompilerServices.CallConvFastcall": convention = MethodCallingConvention.FastCall; break;
					}
				}
			}
		}

		if (!unmanagedCallersOnlyHolders.TryGetValue(method.DeclaringType, out var holder))
		{
			holder = new TypeDefinition(InteropNamespace, "UnmanagedCallers_" + method.DeclaringType.FullName.Replace('/', '+'),
				TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, objectDefinition);
			unmanagedCallersOnlyHolders.Add(method.DeclaringType, holder);
		}

		var entry = CreateMethod(method.Name, method.ReturnType);
		entry.CallingConvention = convention;
		foreach (var parameter in method.Parameters)
		{
			entry.Parameters.Add(new ParameterDefinition(parameter.Name, ParameterAttributes.None, parameter.ParameterType));
		}
		EmitCallFromNative(entry, il =>
		{
			foreach (var parameter in entry.Parameters) il.Emit(OpCodes.Ldarg, parameter);
			il.Emit(OpCodes.Call, method);
		});
		holder.Methods.Add(entry);
		return entry;
	}

	/// <summary>
	/// Managed code to native code through a delegate:
	///
	///   static R Call(NativeFunction function, arguments)   converts the arguments and calls the function
	///   static D FromPointer(IntPtr function)               a delegate bound to Call and the address
	///   static D FromPointerOrNull(IntPtr function)         the same, and no delegate for a null pointer
	/// </summary>
	private void CreateNativeDelegate(DelegateInterop interop)
	{
		var invoke = interop.Invoke;
		var delegateType = interop.Type.Definition!;
		var constructor = delegateType.Methods.FirstOrDefault(method => method.IsConstructor && !method.IsStatic && method.Parameters.Count == 2)
			?? throw Unsupported("the delegate type has no constructor");

		var nativeFunction = types.CoreLibModule.GetType("IL2X.Runtime", "NativeFunction")
			?? throw new CompilationException("The core library does not define IL2X.Runtime.NativeFunction, so delegates cannot call native functions");
		var pointerField = nativeFunction.Fields.FirstOrDefault(field => field.Name == "Pointer")
			?? throw new CompilationException("IL2X.Runtime.NativeFunction has no field 'Pointer'");
		var nativeFunctionConstructor = nativeFunction.Methods.FirstOrDefault(method => method.IsConstructor && !method.IsStatic && method.Parameters.Count == 1)
			?? throw new CompilationException("IL2X.Runtime.NativeFunction has no constructor");

		// ---- R Call(NativeFunction function, arguments) ----
		var call = CreateMethod("Call", invoke.ReturnType);
		call.Parameters.Add(new ParameterDefinition("function", ParameterAttributes.None, nativeFunction));
		foreach (var parameter in invoke.Parameters)
		{
			call.Parameters.Add(new ParameterDefinition(parameter.Name, parameter.Attributes & (ParameterAttributes.In | ParameterAttributes.Out), parameter.ParameterType));
		}
		{
			var il = call.Body.GetILProcessor();
			var function = Local(il, intPtrType);
			il.Emit(OpCodes.Ldarg, call.Parameters[0]);
			il.Emit(OpCodes.Ldfld, pointerField);
			il.Emit(OpCodes.Stloc, function);
			EmitNativeCall(il, invoke, call, 1, interop.Settings, function);
			Finish(call);
		}

		// ---- D FromPointer(IntPtr function) ----
		var fromPointer = CreateMethod("FromPointer", delegateType);
		fromPointer.Parameters.Add(new ParameterDefinition("ptr", ParameterAttributes.None, intPtrType));
		{
			var il = fromPointer.Body.GetILProcessor();
			var argument = fromPointer.Parameters[0];
			var notNull = il.Create(OpCodes.Nop);
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Brtrue, notNull);
			il.Emit(OpCodes.Ldstr, "ptr");
			il.Emit(OpCodes.Call, Helper("ThrowArgumentNull"));
			il.Append(notNull);

			// like .NET: a function pointer that was made from a delegate of this type is that delegate
			var existing = Local(il, delegateType);
			var native = il.Create(OpCodes.Nop);
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Call, Helper("CallbackOf"));
			il.Emit(OpCodes.Isinst, delegateType);
			il.Emit(OpCodes.Stloc, existing);
			il.Emit(OpCodes.Ldloc, existing);
			il.Emit(OpCodes.Brfalse, native);
			il.Emit(OpCodes.Ldloc, existing);
			il.Emit(OpCodes.Ret);

			il.Append(native);
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Newobj, nativeFunctionConstructor);
			il.Emit(OpCodes.Ldftn, call);
			il.Emit(OpCodes.Newobj, constructor);
			il.Emit(OpCodes.Ret);
			Finish(fromPointer);
		}

		// ---- D FromPointerOrNull(IntPtr function) ----
		var fromPointerOrNull = CreateMethod("FromPointerOrNull", delegateType);
		fromPointerOrNull.Parameters.Add(new ParameterDefinition("ptr", ParameterAttributes.None, intPtrType));
		{
			var il = fromPointerOrNull.Body.GetILProcessor();
			var argument = fromPointerOrNull.Parameters[0];
			var notNull = il.Create(OpCodes.Nop);
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Brtrue, notNull);
			il.Emit(OpCodes.Ldnull);
			il.Emit(OpCodes.Ret);
			il.Append(notNull);
			il.Emit(OpCodes.Ldarg, argument);
			il.Emit(OpCodes.Call, fromPointer);
			il.Emit(OpCodes.Ret);
			Finish(fromPointerOrNull);
		}

		interop.Holder.Methods.Add(call);
		interop.Holder.Methods.Add(fromPointer);
		interop.Holder.Methods.Add(fromPointerOrNull);
		interop.FromPointer = fromPointer;
		interop.FromPointerOrNull = fromPointerOrNull;
	}

	// ---- helpers ----

	/// <summary>A method of IL2X.Runtime.InteropMarshal.</summary>
	private MethodDefinition Helper(string name)
	{
		if (!helpers.TryGetValue(name, out var helper))
		{
			var type = types.CoreLibModule.GetType("IL2X.Runtime", "InteropMarshal")
				?? throw new CompilationException("The core library does not define IL2X.Runtime.InteropMarshal, so native functions cannot be called");
			helper = type.Methods.FirstOrDefault(method => method.Name == name)
				?? throw new CompilationException($"The core library does not define IL2X.Runtime.InteropMarshal.{name}");
			helpers.Add(name, helper);
		}
		return helper;
	}

	private MethodDefinition CreateMethod(string name, TypeReference returnType) => SyntheticCode.CreateStaticMethod(name, returnType, ref nextRowId);

	private static VariableDefinition Local(ILProcessor il, TypeReference type) => SyntheticCode.Local(il, type);

	private static void Finish(MethodDefinition method) => SyntheticCode.Finish(method);
}
