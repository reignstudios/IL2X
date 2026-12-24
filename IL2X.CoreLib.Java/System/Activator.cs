using IL2X;

namespace System
{
	/// <summary>
	/// Creates objects of a type that is known when the program is compiled. Deviation from .NET: there is
	/// no CreateInstance(Type) on this target, since a program does not know the constructors of its types.
	/// </summary>
	public static class Activator
	{
		/// <summary>What 'new T()' compiles to. The compiler writes the code in place of the call.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.ActivatorCreateInstance)]
		public static extern T CreateInstance<T>();
	}
}
