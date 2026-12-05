namespace System
{
	// Reflection is not supported yet: these types only exist so the C# compiler can bind typeof and ldtoken.
	// Using them is reported as an error when compiling with IL2X.

	public abstract class Type
	{
		public static Type GetTypeFromHandle(RuntimeTypeHandle handle) => throw new NotSupportedException();
	}

	public struct RuntimeTypeHandle
	{
		private IntPtr _value;
	}

	public struct RuntimeFieldHandle
	{
		private IntPtr _value;
	}

	public struct RuntimeMethodHandle
	{
		private IntPtr _value;
	}
}
