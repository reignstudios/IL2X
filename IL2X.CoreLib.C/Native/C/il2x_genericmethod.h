/*
 * IL2X generic methods: what System.Reflection.MethodInfo.MakeGenericMethod is built on.
 *
 * A compiled program contains the instantiations of generic methods it calls; no other can be made when it
 * runs. A program that makes instantiations of the generic methods of its reflectable types (it calls
 * il2x_generic_method_find, which the compiler looks for) has rows in the table of il2x_method.h for those
 * generic methods (IL2X_METHOD_GENERIC_DEFINITION; they have nothing to call) and for the instantiations of
 * them that it calls somewhere or was published with (IL2X_METHOD_GENERIC). This table names the generic
 * method and the type arguments of each of those instantiations. It is emitted with the program.
 */
#ifndef IL2X_GENERICMETHOD_H
#define IL2X_GENERICMETHOD_H

#include "il2x_method.h"

typedef struct il2x_generic_method
{
	il2x_i32 definition;                  /* the row of the generic method in il2x_methods */
	il2x_i32 method;                      /* the row of the instantiation in il2x_methods */
	const il2x_type* const* arguments;    /* as many as the generic method has type parameters */
} il2x_generic_method;

/* Emitted with the program. */
extern const il2x_generic_method il2x_generic_methods[];
extern const il2x_u32 il2x_generic_method_count;

/*
 * The row in il2x_methods of the instantiation of a generic method (a row of il2x_methods) with these type
 * arguments, as many as it has type parameters; -1 when the program does not contain it.
 */
il2x_i32 il2x_generic_method_find(il2x_i32 definition, const il2x_type* const* arguments);

/* The row in this table of an instantiation (a row of il2x_methods), or -1 for every other method. */
il2x_i32 il2x_generic_method_row(il2x_i32 method);

il2x_i32 il2x_generic_method_definition(il2x_i32 row);
const il2x_type* il2x_generic_method_argument(il2x_i32 row, il2x_i32 index);

#endif
