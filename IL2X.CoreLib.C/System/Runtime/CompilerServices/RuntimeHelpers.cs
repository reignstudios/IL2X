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

		/// <summary>The hash code Object.GetHashCode gives: one that goes with the object, whatever its class overrides. 0 for null.</summary>
		public static int GetHashCode(object? o) => o == null ? 0 : IL2X.Runtime.RuntimeNative.ObjectHashCode(o);

		/// <summary>Deviation from .NET: strings are not laid out by the C# compiler's rules; use 'fixed' on the string instead.</summary>
		public static int OffsetToStringData => throw new PlatformNotSupportedException();
	}
}
