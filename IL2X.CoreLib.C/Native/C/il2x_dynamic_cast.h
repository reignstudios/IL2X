/*
 * Objects that say at run time which interfaces they can be used through
 * (System.Runtime.InteropServices.IDynamicInterfaceCastable).
 *
 * Only part of a program that creates objects of a class that implements that interface; the compiler
 * builds such a program with IL2X_DYNAMIC_CASTS. A cast to an interface and a call through an interface
 * (il2x_runtime.c) then come here when the class of the object does not implement the interface and the
 * class is marked IL2X_TYPE_DYNAMIC. Every other program has nothing of this in it.
 *
 * The object is asked by code of the core library (IL2X.Runtime.DynamicCasts), which is given to the
 * runtime once, before Main. The code that runs for a call is in an interface marked
 * [DynamicInterfaceCastableImplementation] (IL2X_TYPE_DYNAMIC_IMPLEMENTATION): its description has, for
 * each interface it extends, the methods it has for that interface, and where a class has its virtual
 * table the methods it has for itself.
 *
 * Deviations from .NET:
 *  - Only an interface that an implementation interface of the program extends (IL2X_TYPE_DYNAMIC on the
 *    interface) can be cast to this way. For any other interface the cast fails even when the object says
 *    yes; in .NET it is the call through the interface that fails then.
 *  - The object is asked for its implementation interface on every call. .NET remembers what it found for
 *    a class and a method, so there the first object of a class answers for the others.
 *  - A generic method of an interface is not found for such an object: the function that picks the code
 *    by the class of the object knows classes only, and throws InvalidCastException.
 */
#ifndef IL2X_DYNAMIC_CAST_H
#define IL2X_DYNAMIC_CAST_H

#include "il2x_runtime.h"

/*
 * For the core library, once: 'isImplemented' is 'il2x_i32 (il2x_object* object, void* interfaceType,
 * il2x_i32 throwIfNotImplemented)' and 'methods' is 'void* (il2x_object* object, void* interfaceType)',
 * which returns the method table of the interface for the object or throws. 'noMethod' is 'void (void)'
 * and throws the exception of a call of a method that what the object named has no body for.
 */
void il2x_dynamic_casts_start(il2x_fnptr isImplemented, il2x_fnptr methods, il2x_fnptr noMethod);

/*
 * The method table an implementation interface has for an interface, or 0 with the reason in 'problem':
 * 1 when 'implementation' is not an interface, 2 when it is not marked as an implementation, 3 when it
 * does not extend the interface.
 */
void* il2x_dynamic_cast_find(void* implementation, void* interfaceType, il2x_i32* problem);

/* For il2x_runtime.c: the object's class is marked IL2X_TYPE_DYNAMIC and does not implement the interface. */
il2x_bool il2x_dynamic_cast_is_implemented(il2x_object* object, const il2x_type* interfaceType, il2x_bool throwIfNotImplemented);
const il2x_fnptr* il2x_dynamic_cast_methods(il2x_object* object, const il2x_type* interfaceType);

#endif
