namespace System.Runtime.InteropServices
{
	/// <summary>
	/// An object of a class that implements this says at run time which interfaces it can be used through.
	/// It is asked when it is cast to an interface its class does not implement, and when a method is called
	/// through such an interface: the method that runs is the one the interface it names then has for it.
	/// </summary>
	public interface IDynamicInterfaceCastable
	{
		/// <summary>Whether the object can be used through the interface. <paramref name="throwIfNotImplemented"/> is true when the cast throws on "no".</summary>
		bool IsInterfaceImplemented(RuntimeTypeHandle interfaceType, bool throwIfNotImplemented);

		/// <summary>
		/// The interface marked <see cref="DynamicInterfaceCastableImplementationAttribute"/> whose methods
		/// run for this object when it is called through <paramref name="interfaceType"/>.
		/// </summary>
		RuntimeTypeHandle GetInterfaceImplementation(RuntimeTypeHandle interfaceType);
	}

	/// <summary>
	/// Marks an interface an <see cref="IDynamicInterfaceCastable"/> object can name as its implementation of
	/// the interfaces it extends: it gives their methods bodies, which run with that object as 'this'.
	/// </summary>
	[AttributeUsage(AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
	public sealed class DynamicInterfaceCastableImplementationAttribute : Attribute
	{
	}
}
