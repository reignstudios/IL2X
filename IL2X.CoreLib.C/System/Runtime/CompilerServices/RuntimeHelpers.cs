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

		/// <summary>Deviation from .NET: strings are not laid out by the C# compiler's rules; use 'fixed' on the string instead.</summary>
		public static int OffsetToStringData => throw new PlatformNotSupportedException();
	}
}
