/*
 * IL2X generic type information: what System.Type.GetGenericTypeDefinition, GetGenericArguments and
 * MakeGenericType are built on.
 *
 * A compiled program only contains the instantiations of generic types it uses, each as a type of its own.
 * A program that asks which generic type a type was made of (it calls il2x_generic_find, which the compiler
 * looks for) carries a table with a row for each of them. The table is emitted with the program.
 *
 * A generic type without type arguments (typeof(List<>)) is a description with IL2X_TYPE_GENERIC_DEFINITION:
 * a name to compare with and to find instantiations by. It has no base type, interfaces or members.
 */
#ifndef IL2X_GENERIC_H
#define IL2X_GENERIC_H

#include "il2x_runtime.h"

typedef struct il2x_generic
{
	const il2x_type* type;                 /* the instantiation */
	const il2x_type* definition;           /* the generic type it was made of */
	const il2x_type* const* arguments;     /* the type arguments, as many as the definition has parameters; 0 for one without a description (pointers) */
} il2x_generic;

/* Emitted with the program. */
extern const il2x_generic il2x_generic_table[];
extern const il2x_u32 il2x_generic_count;

/* The row of an instantiation of a generic type, or -1 for every other type. */
il2x_i32 il2x_generic_find(const il2x_type* type);

const il2x_type* il2x_generic_definition(il2x_i32 row);
const il2x_type* il2x_generic_argument(il2x_i32 row, il2x_i32 index);

/* The number of type parameters of a generic type definition. */
il2x_i32 il2x_generic_parameter_count(const il2x_type* definition);

/*
 * The instantiation of a generic type definition with the given type arguments (as many as it has
 * parameters), or 0 when the program does not contain it.
 */
const il2x_type* il2x_generic_make(const il2x_type* definition, const il2x_type* const* arguments);

#endif
