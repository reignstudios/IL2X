using IL2X;

namespace System
{
	/// <summary>
	/// An array is an array of the JVM, and the JVM has no class all arrays derive from but
	/// <c>java.lang.Object</c>: a variable of type System.Array is a variable of that class.
	/// </summary>
	[JavaClass("java/lang/Object")]
	public abstract class Array
	{
		internal Array() { }

		public extern int Length
		{
			[RuntimeIntrinsic(RuntimeIntrinsics.ArrayLength)]
			get;
		}
	}
}
