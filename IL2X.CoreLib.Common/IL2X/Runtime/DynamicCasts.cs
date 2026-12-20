using System;
using System.Runtime.InteropServices;

namespace IL2X.Runtime
{
	/// <summary>
	/// How the runtime asks an object which interfaces it can be used through
	/// (<see cref="IDynamicInterfaceCastable"/>, il2x_dynamic_cast.h): a cast to an interface the class of the
	/// object does not implement comes to <see cref="IsImplemented"/>, a call through one to <see cref="Methods"/>.
	///
	/// The compiler makes the static constructor part of a program that creates objects of a class that
	/// implements the interface, and runs it before Main. No other program has this class in it.
	/// </summary>
	internal static unsafe class DynamicCasts
	{
		static DynamicCasts()
		{
			Start(&IsImplemented, &Methods, &NoMethod);
		}

		/// <summary>The interface the object named for a call has no body for the method that is called.</summary>
		private static void NoMethod()
		{
			throw new EntryPointNotFoundException();
		}

		private static int IsImplemented(object castable, void* interfaceType, int throwIfNotImplemented)
		{
			return ((IDynamicInterfaceCastable)castable).IsInterfaceImplemented(new RuntimeTypeHandle((IntPtr)interfaceType), throwIfNotImplemented != 0) ? 1 : 0;
		}

		/// <summary>The methods that run for the object when it is called through the interface.</summary>
		private static void* Methods(object castable, void* interfaceType)
		{
			RuntimeTypeHandle implementation = ((IDynamicInterfaceCastable)castable).GetInterfaceImplementation(new RuntimeTypeHandle((IntPtr)interfaceType));
			if (implementation.Value == IntPtr.Zero)
			{
				throw new InvalidCastException("Unable to cast object of type '" + castable.GetType() + "' to type '"
					+ Type.GetTypeFromHandle(new RuntimeTypeHandle((IntPtr)interfaceType)) + "'.");
			}

			int problem;
			void* methods = Find((void*)implementation.Value, interfaceType, &problem);
			switch (problem)
			{
				case 1:
					throw new InvalidOperationException("Type '" + Type.GetTypeFromHandle(implementation) + "' returned by IDynamicInterfaceCastable is not an interface.");
				case 2:
					throw new InvalidOperationException("Type '" + Type.GetTypeFromHandle(implementation)
						+ "' returned by IDynamicInterfaceCastable does not have attribute 'DynamicInterfaceCastableImplementationAttribute'.");
				case 3:
					throw new InvalidOperationException("Type '" + Type.GetTypeFromHandle(implementation)
						+ "' returned by IDynamicInterfaceCastable does not implement the requested interface '"
						+ Type.GetTypeFromHandle(new RuntimeTypeHandle((IntPtr)interfaceType)) + "'.");
			}
			return methods;
		}

		[NativeExtern(NativeTarget.C, "il2x_dynamic_casts_start", Header = "il2x_dynamic_cast.h")]
		private static extern void Start(delegate*<object, void*, int, int> isImplemented, delegate*<object, void*, void*> methods, delegate*<void> noMethod);

		[NativeExtern(NativeTarget.C, "il2x_dynamic_cast_find", Header = "il2x_dynamic_cast.h")]
		private static extern void* Find(void* implementation, void* interfaceType, int* problem);
	}
}
