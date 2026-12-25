using IL2X;

namespace System.Runtime.CompilerServices
{
	public static class RuntimeHelpers
	{
		/// <summary>
		/// Fills an array from the constant data the C# compiler stores for array initializers. The compiler
		/// puts the data into the class file and has the array filled from it (IL2X.Runtime.ArrayData).
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.InitializeArray)]
		public static extern void InitializeArray(Array array, RuntimeFieldHandle fldHandle);

		/// <summary>
		/// A span over constant data of the program, which is what the C# compiler writes for a ReadOnlySpan
		/// of constants. Deviation from .NET: the field has to be named where the method is called (ldtoken),
		/// which is the only form the C# compiler writes.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.CreateSpan)]
		public static extern ReadOnlySpan<T> CreateSpan<T>(RuntimeFieldHandle fldHandle);

		/// <summary>
		/// What the compiler calls in place of <see cref="CreateSpan"/>. On the other targets it gets the
		/// address of the data; here the compiler passes an array with the data, which it makes once.
		/// </summary>
		internal static ReadOnlySpan<T> CreateSpanOfData<T>(T[] data, int length) => new ReadOnlySpan<T>(data, 0, length);

		/// <summary>
		/// Runs the static constructor of the type if it has not run yet: the JVM is asked for the class that
		/// has it, which runs it. Deviation from .NET: what the constructor throws arrives as it is thrown
		/// where the program first uses the type (a TypeInitializationException).
		/// </summary>
		public static void RunClassConstructor(RuntimeTypeHandle type)
		{
			if (type._type is null) throw new ArgumentException("Handle is not initialized.", "type");
			IL2X.Runtime.ReflectionNative.RunTypeInitializer(type._type._handle);
		}

		/// <summary>
		/// An object of the type with every field zeroed: no constructor runs. A value type gives a box of its
		/// default value, a Nullable&lt;T&gt; a box of the default value of T.
		///
		/// Deviations from .NET:
		/// - An object of a type that is named where the method is called (typeof(X), also typeof(T) in generic
		///   code) is made there. For a type that is only known at run time the jar has to have the class of
		///   its objects: that is so for the types the program was published with as reflectable (--reflect),
		///   which count as created in a program that calls this, and for every type the program creates
		///   objects of itself (a value type: boxes). For any other type NotSupportedException is thrown.
		/// - For a type that is only known at run time the static constructor is not run here; it runs when
		///   the program first uses a static member of the type or constructs an object of it.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.GetUninitializedObject)]
		public static object GetUninitializedObject(Type type)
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

		/// <summary>What the C# compiler calls for <c>array[1..3]</c>: a new array with the elements of the range.</summary>
		public static T[] GetSubArray<T>(T[] array, Range range)
		{
			if (array == null) throw new ArgumentNullException("array");

			(int offset, int length) = range.GetOffsetAndLength(array.Length);
			if (length == 0) return Array.Empty<T>();

			var result = new T[length];
			Array.Copy(array, offset, result, 0, length);
			return result;
		}

		/// <summary>The hash code of the object itself, whatever its class makes of GetHashCode; 0 for null.</summary>
		public static int GetHashCode(object? o) => IL2X.Java.Lang.JavaSystem.IdentityHashCode(o);

		/// <summary>
		/// In .NET, throws when the stack is nearly used up, for code that calls itself deeply.
		/// Deviation from .NET: does nothing. The JVM does not say how much stack is left; a stack that
		/// overflows is a StackOverflowException the program can catch.
		/// </summary>
		public static void EnsureSufficientExecutionStack()
		{
		}

		/// <summary>Always true; see <see cref="EnsureSufficientExecutionStack"/>.</summary>
		public static bool TryEnsureSufficientExecutionStack() => true;
	}
}
