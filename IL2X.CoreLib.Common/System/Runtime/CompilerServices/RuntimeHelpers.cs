using IL2X;

namespace System.Runtime.CompilerServices
{
	public static class RuntimeHelpers
	{
		/// <summary>
		/// Fills an array from the constant data the C# compiler stores for array initializers.
		/// The compiler decodes the data per element at compile time, so this is endian independent.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.InitializeArray)]
		public static extern void InitializeArray(Array array, RuntimeFieldHandle fldHandle);

		/// <summary>
		/// A span over the constant data the C# compiler stores for 'stackalloc T[] { ... }', for a collection
		/// expression and for an array initializer that become a ReadOnlySpan&lt;T&gt; of constants. Nothing is
		/// allocated or copied: the span is the data in the program itself.
		///
		/// T has to be a primitive type or an enum, as in .NET. The data is the bytes of the assembly, which is
		/// the memory of the elements on a little endian machine. That is every target IL2X has; .NET copies
		/// and swaps the bytes on a big endian one.
		///
		/// Deviation from .NET: the field has to be named where the method is called (ldtoken), which is the
		/// only form the C# compiler writes. A handle from anywhere else (FieldInfo.FieldHandle) is not
		/// compiled: a warning, and NotSupportedException when the call is reached.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.CreateSpan)]
		public static extern ReadOnlySpan<T> CreateSpan<T>(RuntimeFieldHandle fldHandle);

		/// <summary>What the compiler calls in place of <see cref="CreateSpan"/>, with the address of the field.</summary>
		internal static unsafe ReadOnlySpan<T> CreateSpanOfData<T>(void* data, int length) => new ReadOnlySpan<T>(data, length);

		/// <summary>
		/// Values of the type are, or contain, references to managed objects. A constant in every
		/// instantiation of generic code: the compiler replaces the call with the answer.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.IsReferenceOrContainsReferences)]
		public static extern bool IsReferenceOrContainsReferences<T>();

		/// <summary>
		/// Runs the static constructor of the type if it has not run yet.
		/// Deviation from .NET: this works for a type that is named where the method is called
		/// (typeof(X).TypeHandle) and for the types the program lists (Assembly.GetTypes). The static constructor
		/// of any other type is only part of the program when the program uses the type, and runs then.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.RunClassConstructor)]
		public static unsafe void RunClassConstructor(RuntimeTypeHandle type)
		{
			if (type.Value == IntPtr.Zero) throw new ArgumentException("Handle is not initialized.", "type");
			delegate*<void> initializer = IL2X.Runtime.ReflectionNative.TypeInitializer(type.Value.ToPointer());
			if (initializer != null) initializer();
		}

		/// <summary>
		/// An object of the type with every field zeroed: no constructor runs. A value type gives a box of its
		/// default value, a Nullable&lt;T&gt; a box of the default value of T.
		///
		/// Deviations from .NET:
		/// - An object of a type that is named where the method is called (typeof(X), also typeof(T) in generic
		///   code) is made there. For a type that is only known at run time the program has to contain what
		///   objects of the type need: that is so for the types the program was published with as reflectable
		///   (--reflect), which count as created in a program that calls this, and for every type the program
		///   creates objects of itself (a value type: boxes). For any other type NotSupportedException is thrown.
		/// - For a type that is only known at run time the static constructor is not run here; it runs when
		///   the program first uses a static member of the type or constructs an object of it.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.GetUninitializedObject)]
		public static unsafe object GetUninitializedObject(Type type)
		{
			if (type == null) throw new ArgumentNullException("type");
			if (type.IsArray || type == typeof(void)) throw new ArgumentException("Value does not fall within the expected range.");
			if (type.ContainsGenericParameters) throw new MemberAccessException("Cannot create an instance of " + type.ToString() + " as it is an open type.");
			if (type == typeof(string)) throw new ArgumentException("Uninitialized Strings cannot be created.");
			if (type.IsInterface) throw new MemberAccessException("Cannot create an instance of an interface.");
			if (type.IsAbstract) throw new MemberAccessException("Cannot create an abstract class.");

			Type created = Nullable.GetUnderlyingType(type) ?? type;
			object? result = IL2X.Runtime.ReflectionNative.NewUninitialized(created._handle);
			if (result == null)
			{
				throw new NotSupportedException("RuntimeHelpers.GetUninitializedObject is only supported for a type that is known when the program is compiled (typeof(X)), that the program was published with as reflectable (--reflect) or that the program creates objects of: '" + type.FullName + "'");
			}
			return result;
		}

		/// <summary>The hash code Object.GetHashCode gives: one that goes with the object, whatever its class overrides. 0 for null.</summary>
		public static int GetHashCode(object? o) => o == null ? 0 : IL2X.Runtime.RuntimeNative.ObjectHashCode(o);

		/// <summary>
		/// In .NET, throws when the stack is nearly used up, for code that calls itself deeply.
		/// Deviation from .NET: does nothing. How much stack is left is not known, and a stack that overflows
		/// ends the program the way it does in C.
		/// </summary>
		public static void EnsureSufficientExecutionStack()
		{
		}

		/// <summary>Always true; see <see cref="EnsureSufficientExecutionStack"/>.</summary>
		public static bool TryEnsureSufficientExecutionStack() => true;

		/// <summary>A new array with the elements of a range of the array (what array[1..^1] is in C#).</summary>
		public static T[] GetSubArray<T>(T[] array, Range range)
		{
			if (array == null) throw new ArgumentNullException("array");

			(int offset, int length) = range.GetOffsetAndLength(array.Length);
			if (length == 0) return Array.Empty<T>();

			var result = new T[length];
			Array.Copy(array, offset, result, 0, length);
			return result;
		}

		/// <summary>
		/// Native memory of that many bytes, zeroed, that lives as long as the type does. Types are never
		/// unloaded in IL2X, so the memory stays until the program ends.
		/// </summary>
		public static unsafe IntPtr AllocateTypeAssociatedMemory(Type type, int size)
		{
			if (type is not RuntimeType) throw new ArgumentException("Type must be a runtime Type object.", "type");
			if (size < 0) throw new ArgumentOutOfRangeException("size");

			void* memory = IL2X.Runtime.InteropNative.AllocZeroed(1, (nuint)(size != 0 ? size : 1));
			if (memory == null) IL2X.Runtime.ThrowHelper.ThrowOutOfMemory();
			return (IntPtr)memory;
		}

		/// <summary>Deviation from .NET: strings are not laid out by the C# compiler's rules; use 'fixed' on the string instead.</summary>
		public static int OffsetToStringData => throw new PlatformNotSupportedException();
	}
}
