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
