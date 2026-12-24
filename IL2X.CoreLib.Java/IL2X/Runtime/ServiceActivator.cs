using System;

namespace IL2X.Runtime
{
	/// <summary>Where the objects come from that a constructor takes (see <see cref="ServiceActivator"/>).</summary>
	public abstract class ServiceResolver
	{
		/// <summary>Whether <see cref="Resolve"/> has an object of the type.</summary>
		public abstract bool CanResolve(Type serviceType);

		/// <summary>The object for a parameter of the type.</summary>
		public abstract object? Resolve(Type serviceType);
	}

	/// <summary>
	/// Creates objects whose constructors take other objects of the program (dependency injection), which .NET
	/// does with reflection: Microsoft.Extensions.DependencyInjection looks at the constructors of a service
	/// at run time. A program compiled by IL2X has no descriptions of constructors, so the compiler generates
	/// the code for each type that is created this way.
	/// </summary>
	public static class ServiceActivator
	{
		/// <summary>
		/// Creates an object of a type with the public constructor that has the most parameters among the
		/// ones the resolver has objects for, and with those objects as the arguments.
		///
		/// Supported where the type is typeof(X) at the call (also typeof(T) in generic code); for a Type that
		/// is only known at run time NotSupportedException is thrown. Deviations from the dependency
		/// injection of .NET: default values of parameters are not used (a parameter the resolver has nothing
		/// for rules its constructor out), two constructors with the same number of parameters are not
		/// reported as ambiguous (the first one is taken), and instantiations of generic types are not
		/// supported.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.ServiceActivatorCreate)]
		public static object Create(Type type, ServiceResolver resolver)
		{
			if (type == null) throw new ArgumentNullException("type");
			throw new NotSupportedException("Services can only be created of a type that is known when the program is compiled (typeof(X)): '" + type.FullName + "'");
		}

		/// <summary>Called by the code the compiler generates when no public constructor can be called.</summary>
		public static object ThrowNoConstructor(Type type, Type? missing)
		{
			if (missing != null) throw new InvalidOperationException("Unable to resolve service for type '" + missing.FullName + "' while attempting to activate '" + type.FullName + "'.");
			throw new InvalidOperationException("A suitable constructor for type '" + type.FullName + "' could not be located. Ensure the type is concrete and services are registered for all parameters of a public constructor.");
		}
	}
}
