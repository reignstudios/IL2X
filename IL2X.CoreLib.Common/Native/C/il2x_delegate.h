/*
 * IL2X delegate types by their signature: what System.Reflection.MethodInfo.CreateDelegate is built on.
 *
 * A delegate of a type that is only known at run time has to be checked against the method it is made of,
 * and an object of that type has to be made. A program that does this (it calls il2x_delegate_type_find,
 * which the compiler looks for) carries a table with a row for each delegate type it has a runtime
 * description of: what its Invoke method returns and takes. Every such type counts as one the program
 * creates objects of. The table is emitted with the program.
 */
#ifndef IL2X_DELEGATE_H
#define IL2X_DELEGATE_H

#include "il2x_runtime.h"

typedef struct il2x_delegate_type
{
	const il2x_type* type;                    /* the delegate type */
	const il2x_type* returnType;              /* 0 for a type without a description (by reference, pointers) */
	il2x_u32 parameterCount;
	const il2x_type* const* parameterTypes;   /* 0 for a type without a description */
} il2x_delegate_type;

/* Emitted with the program. */
extern const il2x_delegate_type il2x_delegate_types[];
extern const il2x_u32 il2x_delegate_type_count;

/* The row of a delegate type, or -1 for every other type and for a delegate type the program does not describe. */
il2x_i32 il2x_delegate_type_find(const il2x_type* type);

const il2x_type* il2x_delegate_type_return(il2x_i32 row);
il2x_i32 il2x_delegate_type_parameter_count(il2x_i32 row);
const il2x_type* il2x_delegate_type_parameter(il2x_i32 row, il2x_i32 index);

/* A new delegate of the type with no target and no function. */
il2x_object* il2x_delegate_type_new(il2x_i32 row);

#endif
