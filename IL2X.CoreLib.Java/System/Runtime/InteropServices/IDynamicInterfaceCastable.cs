namespace System.Runtime.InteropServices
{
	/// <summary>
	/// An object that says at run time which interfaces it can be used through. The Java target does not
	/// ask it: the JVM decides what an object can be cast to. The type is here because the compiler looks
	/// for it in every core library.
	/// </summary>
	public interface IDynamicInterfaceCastable
	{
		bool IsInterfaceImplemented(RuntimeTypeHandle interfaceType, bool throwIfNotImplemented);
		RuntimeTypeHandle GetInterfaceImplementation(RuntimeTypeHandle interfaceType);
	}
}
