/*
 * Objects that say at run time which interfaces they can be used through. See il2x_dynamic_cast.h.
 */
#include "il2x_dynamic_cast.h"

typedef il2x_i32 (*il2x_dynamic_cast_asks)(il2x_object* object, void* interfaceType, il2x_i32 throwIfNotImplemented);
typedef void* (*il2x_dynamic_cast_gets)(il2x_object* object, void* interfaceType);

/* IL2X.Runtime.DynamicCasts of the core library */
static il2x_dynamic_cast_asks il2x_dynamic_cast_ask = 0;
static il2x_dynamic_cast_gets il2x_dynamic_cast_get = 0;
static void (*il2x_dynamic_cast_no_method)(void) = 0;

void il2x_dynamic_casts_start(il2x_fnptr isImplemented, il2x_fnptr methods, il2x_fnptr noMethod)
{
	il2x_dynamic_cast_ask = (il2x_dynamic_cast_asks)isImplemented;
	il2x_dynamic_cast_get = (il2x_dynamic_cast_gets)methods;
	il2x_dynamic_cast_no_method = (void (*)(void))noMethod;
}

il2x_fnptr il2x_dynamic_cast_method(il2x_object* object, const il2x_type* interfaceType, il2x_u32 slot)
{
	il2x_fnptr method = il2x_interface_methods(object, interfaceType)[slot];

	/* only what an object names can be without a body for a method: a class has one for every method it is called through */
	if (method == 0 && il2x_dynamic_cast_no_method != 0) il2x_dynamic_cast_no_method();
	return method;
}

il2x_bool il2x_dynamic_cast_is_implemented(il2x_object* object, const il2x_type* interfaceType, il2x_bool throwIfNotImplemented)
{
	if (il2x_dynamic_cast_ask == 0 || il2x_dynamic_cast_ask(object, (void*)interfaceType, throwIfNotImplemented) == 0) return 0;

	/* the object says yes, but no implementation interface of the program extends the interface: nothing could run for a call through it */
	return (interfaceType->flags & IL2X_TYPE_DYNAMIC) != 0;
}

const il2x_fnptr* il2x_dynamic_cast_methods(il2x_object* object, const il2x_type* interfaceType)
{
	if ((interfaceType->flags & IL2X_TYPE_DYNAMIC) == 0 || il2x_dynamic_cast_get == 0) il2x_throw_invalid_cast();
	return (const il2x_fnptr*)il2x_dynamic_cast_get(object, (void*)interfaceType);
}

void* il2x_dynamic_cast_find(void* implementation, void* interfaceType, il2x_i32* problem)
{
	const il2x_type* type = (const il2x_type*)implementation;
	il2x_u32 i;

	*problem = 0;
	if ((type->flags & IL2X_TYPE_INTERFACE) == 0)
	{
		*problem = 1;
		return 0;
	}
	if ((type->flags & IL2X_TYPE_DYNAMIC_IMPLEMENTATION) == 0)
	{
		*problem = 2;
		return 0;
	}

	/* the methods an implementation interface has for itself are where a class has its virtual table */
	if (type == (const il2x_type*)interfaceType) return (void*)type->vtable;
	for (i = 0; i != type->interfaceCount; ++i)
	{
		/* an entry without a type ends the interfaces the type extends */
		if (type->interfaces[i].interfaceType == 0) break;
		if (type->interfaces[i].interfaceType == (const il2x_type*)interfaceType) return (void*)type->interfaces[i].methods;
	}
	*problem = 3;
	return 0;
}
