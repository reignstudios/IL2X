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

		/// <summary>The hash code of the object itself, whatever its class makes of GetHashCode; 0 for null.</summary>
		public static int GetHashCode(object? o) => IL2X.Java.Lang.JavaSystem.IdentityHashCode(o);
	}
}
