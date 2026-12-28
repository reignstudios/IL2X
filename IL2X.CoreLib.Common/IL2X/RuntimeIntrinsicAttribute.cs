using System;

namespace IL2X
{
	/// <summary>
	/// Marks a method whose implementation is supplied by the compiler instead of IL.
	/// <see cref="Name"/> identifies the intrinsic; see <see cref="RuntimeIntrinsics"/>.
	///
	/// A marked method that has a body as well is an optional intrinsic: the compiler replaces the calls it
	/// can evaluate while compiling, and every other call runs the body.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor, AllowMultiple = false, Inherited = false)]
	public sealed class RuntimeIntrinsicAttribute : Attribute
	{
		public RuntimeIntrinsicAttribute(string name)
		{
			Name = name;
		}

		public string Name { get; }
	}

	/// <summary>Intrinsic identifiers shared between IL2X.CoreLib.C and IL2X.Core.</summary>
	public static class RuntimeIntrinsics
	{
		/// <summary><c>int Array.Length</c>: length of a single dimensional array.</summary>
		public const string ArrayLength = "Array.Length";

		/// <summary><c>void FinalizerNative.Finalize(object)</c>: calls <c>Object.Finalize</c> of the object.</summary>
		public const string ObjectFinalize = "Object.Finalize";

		/// <summary><c>string String.FastAllocateString(int)</c>: allocates a zeroed string of the given length.</summary>
		public const string StringAllocate = "String.Allocate";

		/// <summary><c>void RuntimeHelpers.InitializeArray(Array, RuntimeFieldHandle)</c>.</summary>
		public const string InitializeArray = "RuntimeHelpers.InitializeArray";

		/// <summary>
		/// <c>ReadOnlySpan&lt;T&gt; RuntimeHelpers.CreateSpan&lt;T&gt;(RuntimeFieldHandle)</c>: a span over the constant
		/// data of the field, made by <c>RuntimeHelpers.CreateSpanOfData&lt;T&gt;</c>.
		/// </summary>
		public const string CreateSpan = "RuntimeHelpers.CreateSpan";

		/// <summary><c>void Unsafe.SkipInit&lt;T&gt;(out T)</c>: a local variable passed directly starts zeroed, nothing else.</summary>
		public const string UnsafeSkipInit = "Unsafe.SkipInit";

		// ---- constants of the SIMD level of the build ----
		// Calls to these become constants while IL is lowered, so the code of the branch that is not taken is
		// never compiled (it may use instructions the level does not have).

		/// <summary><c>bool IsSupported</c> of a class marked with <see cref="InstructionSetAttribute"/>.</summary>
		public const string InstructionSetIsSupported = "InstructionSet.IsSupported";

		/// <summary><c>bool Vector64.IsHardwareAccelerated</c>: false in every SIMD level.</summary>
		public const string Vector64IsHardwareAccelerated = "Vector64.IsHardwareAccelerated";

		/// <summary><c>bool Vector128.IsHardwareAccelerated</c>.</summary>
		public const string Vector128IsHardwareAccelerated = "Vector128.IsHardwareAccelerated";

		/// <summary><c>bool Vector256.IsHardwareAccelerated</c>.</summary>
		public const string Vector256IsHardwareAccelerated = "Vector256.IsHardwareAccelerated";

		/// <summary><c>bool Vector512.IsHardwareAccelerated</c>.</summary>
		public const string Vector512IsHardwareAccelerated = "Vector512.IsHardwareAccelerated";

		/// <summary><c>bool Vector.IsHardwareAccelerated</c>.</summary>
		public const string VectorIsHardwareAccelerated = "Vector.IsHardwareAccelerated";

		/// <summary><c>int Count</c> of a generic struct marked with <see cref="NativeVectorAttribute"/>: its size divided by the size of T.</summary>
		public const string VectorCount = "Vector.Count";

		/// <summary><c>bool IsSupported</c> of a generic vector struct: T is one of the primitive numeric types.</summary>
		public const string VectorIsSupported = "Vector.IsSupported";

		// ---- type tests of generic code ----
		// 'typeof(T) == typeof(float)' is a constant in every instantiation, so the compiler evaluates it and the
		// branch that is not taken is never compiled. Used in any other way, typeof(X) is the System.Type object.

		/// <summary><c>Type Type.GetTypeFromHandle(RuntimeTypeHandle)</c>.</summary>
		public const string TypeFromHandle = "Type.GetTypeFromHandle";

		/// <summary><c>bool Type.op_Equality(Type, Type)</c> (optional: has a body for types only known at run time).</summary>
		public const string TypeEquals = "Type.op_Equality";

		/// <summary><c>bool Type.op_Inequality(Type, Type)</c> (optional).</summary>
		public const string TypeNotEquals = "Type.op_Inequality";

		/// <summary><c>bool Type.IsValueType</c> (optional): a constant for typeof(X).</summary>
		public const string TypeIsValueType = "Type.IsValueType";

		/// <summary><c>TypeInfo IntrospectionExtensions.GetTypeInfo(Type)</c> (optional): typeof(X) stays a constant.</summary>
		public const string TypeGetTypeInfo = "Type.GetTypeInfo";

		/// <summary>
		/// <c>Type Type.GetType(string)</c> and its overloads (optional): looked up when the program is compiled
		/// if the name is a constant. For every other name the compiler calls <c>Type.GetTypeFrom</c> with the
		/// assembly of the caller, which looks the name up when the program runs; the body does the same
		/// without knowing the caller.
		/// </summary>
		public const string TypeGetType = "Type.GetType";

		/// <summary>
		/// A question about custom attributes of a type the compiler knows (typeof(A) or a type argument).
		/// Custom attributes are not part of a compiled program; the call compiles when the compiler can show
		/// that no attribute of that type exists anywhere in the program, and then gives the empty answer.
		/// Optional where the question is about an assembly: the body answers it at run time then.
		/// </summary>
		public const string CustomAttributesOfType = "CustomAttributes.OfType";

		/// <summary>
		/// Like <see cref="CustomAttributesOfType"/>, for questions about a type or one of its members. The
		/// body answers at run time what the compiler cannot answer, but only in a program that was published
		/// with something as reflectable (--reflect); every other program is compiled as if there were no body.
		/// </summary>
		public const string CustomAttributesOfMember = "CustomAttributes.OfMember";

		/// <summary>
		/// <c>object[]? (string name)</c>: the attributes of the assembly with that simple name when the program
		/// was published with it as reflectable (--reflect), created by code the compiler generates; null for
		/// every other name.
		/// </summary>
		public const string ReflectableAssemblyAttributes = "Reflectable.AssemblyAttributes";

		/// <summary>
		/// <c>bool ()</c>: whether the program was published with anything as reflectable (--reflect). A
		/// constant, so that what only reflectable types need is not part of any other program.
		/// </summary>
		public const string ReflectableAny = "Reflectable.Any";

		/// <summary>Enum.GetValues(typeof(E)): the array is made by Enum.GetValues&lt;E&gt;().</summary>
		public const string EnumGetValues = "Enum.GetValues";

		/// <summary><c>Assembly Assembly.GetExecutingAssembly()</c>: the assembly of the method that contains the call.</summary>
		public const string AssemblyGetExecutingAssembly = "Assembly.GetExecutingAssembly";

		/// <summary>
		/// <c>Assembly Type.Assembly</c> (optional): the compiler remembers which assembly it is when the type is
		/// a typeof, for <see cref="AssemblyGetTypes"/>. The body runs in every case.
		/// </summary>
		public const string TypeGetAssembly = "Type.Assembly";

		/// <summary>
		/// <c>Type[] Assembly.GetTypes()</c> (optional): when the assembly is one the compiler knows
		/// (Assembly.GetExecutingAssembly() or typeof(X).Assembly, used directly or through a local that is set
		/// once), only the types of that assembly are kept in the program for the call. Any other call keeps
		/// the types of every assembly.
		/// </summary>
		public const string AssemblyGetTypes = "Assembly.GetTypes";

		/// <summary>
		/// <c>RuntimeTypeHandle Type.TypeHandle</c> (optional): the compiler remembers which type it is when the
		/// type is a typeof, for <see cref="RunClassConstructor"/>. The body runs in every case.
		/// </summary>
		public const string TypeGetTypeHandle = "Type.TypeHandle";

		/// <summary>
		/// <c>void RuntimeHelpers.RunClassConstructor(RuntimeTypeHandle)</c> (optional): with the handle of a
		/// typeof, the static constructor of that type runs if it has not run yet. The body runs for every other handle.
		/// </summary>
		public const string RunClassConstructor = "RuntimeHelpers.RunClassConstructor";

		/// <summary><c>bool RuntimeHelpers.IsReferenceOrContainsReferences&lt;T&gt;()</c>: a constant in every instantiation.</summary>
		public const string IsReferenceOrContainsReferences = "RuntimeHelpers.IsReferenceOrContainsReferences";

		/// <summary>
		/// <c>object? ComparerHelpers.CreateNullableComparer&lt;T&gt;()</c>: where T is a Nullable&lt;U&gt;, a new
		/// NullableComparer&lt;U&gt;; null in every other instantiation. Generic code cannot name the U itself.
		/// </summary>
		public const string NullableComparer = "ComparerHelpers.CreateNullableComparer<T>";

		/// <summary><c>T Activator.CreateInstance&lt;T&gt;()</c>, what 'new T()' compiles to: the same as 'new X()' in every instantiation.</summary>
		public const string ActivatorCreateInstance = "Activator.CreateInstance<T>";

		/// <summary>
		/// <c>object Activator.CreateInstance(Type)</c> and <c>(Type, object[])</c> (optional): for typeof(X) the
		/// compiler generates the code that picks the constructor. The body runs for types only known at run time.
		/// </summary>
		public const string ActivatorCreateInstanceOfType = "Activator.CreateInstance(Type)";

		/// <summary>
		/// <c>object RuntimeHelpers.GetUninitializedObject(Type)</c> (optional): for typeof(X) the object is
		/// made where the method is called. The body runs for types only known at run time.
		/// </summary>
		public const string GetUninitializedObject = "RuntimeHelpers.GetUninitializedObject";

		/// <summary>
		/// <c>object ServiceActivator.Create(Type, ServiceResolver)</c> (optional): for typeof(X) the compiler
		/// generates the code that picks the constructor and asks the resolver for its arguments. The body
		/// runs for types only known at run time.
		/// </summary>
		public const string ServiceActivatorCreate = "ServiceActivator.Create";

		// ---- native interop ----
		// The compiler generates the code that converts between a delegate type and a native function pointer
		// (IL2X.Core/Interop/InteropStubGenerator.cs), so the delegate type has to be known where these are called.

		/// <summary><c>IntPtr Marshal.GetFunctionPointerForDelegate&lt;T&gt;(T)</c> and <c>(Delegate)</c>.</summary>
		public const string MarshalGetFunctionPointerForDelegate = "Marshal.GetFunctionPointerForDelegate";

		/// <summary><c>T Marshal.GetDelegateForFunctionPointer&lt;T&gt;(IntPtr)</c> and <c>(IntPtr, Type)</c>.</summary>
		public const string MarshalGetDelegateForFunctionPointer = "Marshal.GetDelegateForFunctionPointer";

		// Structures in native memory. All optional: the compiler replaces the call when it knows the type (a type
		// argument, typeof(X), a value that is boxed for the call) and the type has another layout in native code
		// (bool, text and delegate fields, classes with a layout). The bodies copy the bytes as they are.

		/// <summary><c>int Marshal.SizeOf&lt;T&gt;()</c>, <c>(T)</c>, <c>(Type)</c> and <c>(object)</c>.</summary>
		public const string MarshalSizeOf = "Marshal.SizeOf";

		/// <summary><c>T Marshal.PtrToStructure&lt;T&gt;(IntPtr)</c> and <c>object (IntPtr, Type)</c>.</summary>
		public const string MarshalPtrToStructure = "Marshal.PtrToStructure";

		/// <summary><c>void Marshal.StructureToPtr&lt;T&gt;(T, IntPtr, bool)</c> and <c>(object, IntPtr, bool)</c>.</summary>
		public const string MarshalStructureToPtr = "Marshal.StructureToPtr";

		/// <summary><c>void Marshal.DestroyStructure&lt;T&gt;(IntPtr)</c> and <c>(IntPtr, Type)</c>.</summary>
		public const string MarshalDestroyStructure = "Marshal.DestroyStructure";

		/// <summary>
		/// <c>bool RuntimeNative.IsLibrary</c>: whether the program is built as a library a host application
		/// runs (<c>--output-type library</c>). A constant of the build.
		/// </summary>
		public const string ProgramIsLibrary = "Program.IsLibrary";
	}
}
