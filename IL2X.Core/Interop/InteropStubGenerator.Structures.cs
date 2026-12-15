using IL2X.Core.TypeSystem;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.Interop;

/// <summary>What Marshal does with a structure in native memory.</summary>
internal enum StructureOperation
{
	/// <summary>'static int ()': the size of the native form.</summary>
	SizeOf,

	/// <summary>'static T (IntPtr)': reads the native form (Marshal.PtrToStructure&lt;T&gt;).</summary>
	Read,

	/// <summary>'static object (IntPtr)': reads the native form as an object, null for a null address (Marshal.PtrToStructure(IntPtr, Type)).</summary>
	ReadObject,

	/// <summary>'static void (T, IntPtr)': writes the native form (Marshal.StructureToPtr).</summary>
	Write,

	/// <summary>'static void (IntPtr)': releases what the native form owns (Marshal.DestroyStructure).</summary>
	Destroy
}

// Marshal.SizeOf, PtrToStructure, StructureToPtr and DestroyStructure for types whose native form differs from
// the managed one: the same native structures and field by field copies that are used for P/Invoke arguments.
//
// The address given to Marshal need not be aligned for the structure, so its fields are never read or written
// there: the fields are those of a native structure in a local variable, and the bytes of that variable are
// copied from or to the address as a block (cpblk, which is memcpy in C and has no alignment requirements).
internal sealed partial class InteropStubGenerator
{
	private sealed class StructureInterop
	{
		public required MethodDefinition SizeOf { get; init; }
		public required MethodDefinition Read { get; init; }
		public required MethodDefinition ReadObject { get; init; }
		public required MethodDefinition Write { get; init; }
		public required MethodDefinition Destroy { get; init; }
	}

	// StructureInterop, null (the managed layout is the native one) or the message of what is not supported
	private readonly Dictionary<ResolvedType, object?> structures = [];

	/// <summary>
	/// The generated method that performs an operation of Marshal on a structure type, or null when the type
	/// is the same in native and managed memory and the general code of the core library does the job (blittable
	/// structs, primitive types) or the type is not one that has a native form (classes without a layout).
	/// Throws when the type has a native form the compiler cannot produce.
	/// </summary>
	public ResolvedMethod? GetStructureMethod(ResolvedType type, StructureOperation operation)
	{
		if (!structures.TryGetValue(type, out object? entry))
		{
			try
			{
				entry = CreateStructureInterop(type);
			}
			catch (CompilationException exception)
			{
				entry = $"'{type.FullName}' cannot be converted to or from native memory: {exception.Message}";
			}
			structures.Add(type, entry);
		}

		if (entry == null) return null;
		if (entry is string message) throw new CompilationException(message);

		var interop = (StructureInterop)entry;
		var method = operation switch
		{
			StructureOperation.SizeOf => interop.SizeOf,
			StructureOperation.Read => interop.Read,
			StructureOperation.ReadObject => interop.ReadObject,
			StructureOperation.Write => interop.Write,
			_ => interop.Destroy
		};
		return types.ResolveMethod(method, GenericContext.Empty);
	}

	private StructureInterop? CreateStructureInterop(ResolvedType type)
	{
		var definition = type.Definition;
		if (definition == null || type.GenericArguments.Count != 0 || definition.HasGenericParameters || types.IsMissingType(type)) return null;

		bool isClass;
		if (type.Kind == ResolvedTypeKind.Struct) isClass = false;
		else if (type.Kind == ResolvedTypeKind.Class && !definition.IsAutoLayout && type != types.Object && type != types.String && !type.IsDelegate) isClass = true;
		else return null;

		var plan = GetStructPlan(type);
		if (!isClass && plan.IsBlittable) return null;

		var holder = new TypeDefinition(InteropNamespace, "Structure_" + type.FullName,
			TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, objectDefinition);
		var nativePointer = new PointerType(plan.Native);
		TypeReference managed = definition;

		// ---- static int SizeOf() ----
		var sizeOf = CreateMethod("SizeOf", int32Type);
		{
			var il = sizeOf.Body.GetILProcessor();
			il.Emit(OpCodes.Sizeof, plan.Native);
			il.Emit(OpCodes.Ret);
			Finish(sizeOf);
		}

		// ---- static T Read(IntPtr pointer) ----
		var read = CreateMethod("Read", managed);
		read.Parameters.Add(new ParameterDefinition("pointer", ParameterAttributes.None, intPtrType));
		{
			var il = read.Body.GetILProcessor();
			var pointer = Local(il, nativePointer);
			var native = Local(il, plan.Native);
			var result = Local(il, managed);
			var notNull = il.Create(OpCodes.Nop);
			il.Emit(OpCodes.Ldarg_0);
			il.Emit(OpCodes.Stloc, pointer);
			il.Emit(OpCodes.Ldloc, pointer);
			il.Emit(OpCodes.Brtrue, notNull);

			if (isClass)
			{
				// like .NET: a null address gives null
				il.Emit(OpCodes.Ldnull);
				il.Emit(OpCodes.Ret);
				il.Append(notNull);
				EmitNativeCopy(il, plan, () => il.Emit(OpCodes.Ldloca, native), () => il.Emit(OpCodes.Ldloc, pointer));

				var constructor = definition.Methods.FirstOrDefault(candidate => candidate.IsConstructor && !candidate.IsStatic && !candidate.HasParameters)
					?? throw Unsupported("the class has no constructor without parameters");
				il.Emit(OpCodes.Newobj, constructor);
				il.Emit(OpCodes.Stloc, result);
				EmitStructFromNative(il, plan, () => il.Emit(OpCodes.Ldloc, result), () => il.Emit(OpCodes.Ldloca, native));
			}
			else
			{
				il.Emit(OpCodes.Call, Helper("ThrowNullReference"));
				il.Append(notNull);
				EmitNativeCopy(il, plan, () => il.Emit(OpCodes.Ldloca, native), () => il.Emit(OpCodes.Ldloc, pointer));
				il.Emit(OpCodes.Ldloca, result);
				il.Emit(OpCodes.Initobj, managed);
				EmitStructFromNative(il, plan, () => il.Emit(OpCodes.Ldloca, result), () => il.Emit(OpCodes.Ldloca, native));
			}
			il.Emit(OpCodes.Ldloc, result);
			il.Emit(OpCodes.Ret);
			Finish(read);
		}

		// ---- static object ReadObject(IntPtr pointer) ----
		// a class is read as an object anyway; a struct is boxed, and a null address gives null instead of an exception
		var readObject = read;
		if (!isClass)
		{
			readObject = CreateMethod("ReadObject", objectDefinition);
			readObject.Parameters.Add(new ParameterDefinition("pointer", ParameterAttributes.None, intPtrType));
			var il = readObject.Body.GetILProcessor();
			var notNull = il.Create(OpCodes.Nop);
			il.Emit(OpCodes.Ldarg_0);
			il.Emit(OpCodes.Brtrue, notNull);
			il.Emit(OpCodes.Ldnull);
			il.Emit(OpCodes.Ret);
			il.Append(notNull);
			il.Emit(OpCodes.Ldarg_0);
			il.Emit(OpCodes.Call, read);
			il.Emit(OpCodes.Box, managed);
			il.Emit(OpCodes.Ret);
			Finish(readObject);
			holder.Methods.Add(readObject);
		}

		// ---- static void Write(T structure, IntPtr pointer) ----
		var write = CreateMethod("Write", voidType);
		var structure = new ParameterDefinition("structure", ParameterAttributes.None, managed);
		write.Parameters.Add(structure);
		write.Parameters.Add(new ParameterDefinition("pointer", ParameterAttributes.None, intPtrType));
		{
			var il = write.Body.GetILProcessor();
			var pointer = Local(il, nativePointer);
			var native = Local(il, plan.Native);
			EmitPointerArgument(il, pointer, 1);
			if (isClass)
			{
				var notNull = il.Create(OpCodes.Nop);
				il.Emit(OpCodes.Ldarg_0);
				il.Emit(OpCodes.Brtrue, notNull);
				il.Emit(OpCodes.Ldstr, "structure");
				il.Emit(OpCodes.Call, Helper("ThrowArgumentNull"));
				il.Append(notNull);
			}
			il.Emit(OpCodes.Ldloca, native);
			il.Emit(OpCodes.Initobj, plan.Native);
			EmitStructToNative(il, plan,
				() => il.Emit(isClass ? OpCodes.Ldarg : OpCodes.Ldarga, structure),
				() => il.Emit(OpCodes.Ldloca, native));
			EmitNativeCopy(il, plan, () => il.Emit(OpCodes.Ldloc, pointer), () => il.Emit(OpCodes.Ldloca, native));
			il.Emit(OpCodes.Ret);
			Finish(write);
		}

		// ---- static void Destroy(IntPtr pointer) ----
		var destroy = CreateMethod("Destroy", voidType);
		destroy.Parameters.Add(new ParameterDefinition("pointer", ParameterAttributes.None, intPtrType));
		{
			var il = destroy.Body.GetILProcessor();
			var pointer = Local(il, nativePointer);
			EmitPointerArgument(il, pointer, 0);
			if (plan.NeedsCleanup)
			{
				var native = Local(il, plan.Native);
				EmitNativeCopy(il, plan, () => il.Emit(OpCodes.Ldloca, native), () => il.Emit(OpCodes.Ldloc, pointer));
				EmitStructCleanup(il, plan, () => il.Emit(OpCodes.Ldloca, native));
			}
			il.Emit(OpCodes.Ret);
			Finish(destroy);
		}

		holder.Methods.Add(sizeOf);
		holder.Methods.Add(read);
		holder.Methods.Add(write);
		holder.Methods.Add(destroy);
		return new StructureInterop { SizeOf = sizeOf, Read = read, ReadObject = readObject, Write = write, Destroy = destroy };
	}

	/// <summary>Copies the bytes of a native structure between a local variable and an address that need not be aligned.</summary>
	private static void EmitNativeCopy(ILProcessor il, StructPlan plan, Action loadDestination, Action loadSource)
	{
		loadDestination();
		loadSource();
		il.Emit(OpCodes.Sizeof, plan.Native);
		il.Emit(OpCodes.Cpblk);
	}

	/// <summary>Stores the address given as argument <paramref name="index"/> in a local; ArgumentNullException("ptr") for a null address.</summary>
	private void EmitPointerArgument(ILProcessor il, VariableDefinition pointer, int index)
	{
		var notNull = il.Create(OpCodes.Nop);
		il.Emit(OpCodes.Ldarg, il.Body.Method.Parameters[index]);
		il.Emit(OpCodes.Stloc, pointer);
		il.Emit(OpCodes.Ldloc, pointer);
		il.Emit(OpCodes.Brtrue, notNull);
		il.Emit(OpCodes.Ldstr, "ptr");
		il.Emit(OpCodes.Call, Helper("ThrowArgumentNull"));
		il.Append(notNull);
	}
}
