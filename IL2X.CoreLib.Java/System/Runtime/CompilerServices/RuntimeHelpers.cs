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
	}
}
