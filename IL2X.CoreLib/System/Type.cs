using IL2X;

namespace System
{
	// Reflection is not supported yet: these types only exist so the C# compiler can bind typeof and ldtoken.
	// Using them is reported as an error when compiling with IL2X.
	//
	// The one exception is 'typeof(A) == typeof(B)' (and '!='): the compiler evaluates the comparison while it
	// compiles a method, where both types are known even in generic code. Like in .NET, this is how generic code
	// is specialized per type argument: the branches for all other types are not compiled at all.

	public abstract class Type
	{
		[RuntimeIntrinsic(RuntimeIntrinsics.TypeFromHandle)]
		public static extern Type GetTypeFromHandle(RuntimeTypeHandle handle);

		[RuntimeIntrinsic(RuntimeIntrinsics.TypeEquals)]
		public static extern bool operator ==(Type? left, Type? right);

		[RuntimeIntrinsic(RuntimeIntrinsics.TypeNotEquals)]
		public static extern bool operator !=(Type? left, Type? right);

		public override bool Equals(object? obj) => ReferenceEquals(this, obj);
		public override int GetHashCode() => base.GetHashCode();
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
