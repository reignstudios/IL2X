/*
 * IL2X method descriptions: what System.Delegate.Method and DynamicInvoke are built on.
 *
 * The compiler keeps no metadata about methods. A program that asks a delegate for its method (it calls
 * il2x_method_find, which the compiler looks for) carries a table of the methods it makes delegates of:
 * their names, the names and types of their parameters, and two generated functions per method that call
 * it with objects as arguments and create its attributes. The table is emitted with the program.
 *
 * A program that asks the types it was published with as reflectable for their methods (it calls
 * il2x_member_method_count of il2x_member.h) has the methods and constructors of those types in the table
 * as well; the rows of a type follow each other.
 */
#ifndef IL2X_METHOD_H
#define IL2X_METHOD_H

#include "il2x_runtime.h"

#define IL2X_METHOD_STATIC 0x1
#define IL2X_METHOD_PUBLIC 0x2
#define IL2X_METHOD_CONSTRUCTOR 0x4 /* the invoker creates the object and returns it */
#define IL2X_METHOD_MEMBER 0x8      /* a member of a reflectable type: bits 16 to 31 are the method attributes of the metadata */
#define IL2X_METHOD_GENERIC_DEFINITION 0x10 /* a generic method without type arguments: no function and no invoker (il2x_genericmethod.h) */
#define IL2X_METHOD_GENERIC 0x20    /* an instantiation of a generic method (il2x_genericmethod.h) */

/* Of a generic method, with or without type arguments: bits 8 to 15 are the number of its type parameters. */
#define IL2X_METHOD_ARITY_SHIFT 8
#define IL2X_METHOD_ARITY_MASK 0x0000FF00UL

#define IL2X_PARAMETER_HAS_DEFAULT 0x1 /* a default value; the generated details function creates it */
#define IL2X_PARAMETER_OPTIONAL    0x2
#define IL2X_PARAMETER_NULLABLE    0x4 /* a reference type annotated as nullable ("string?") */
#define IL2X_PARAMETER_NOT_NULL    0x8 /* a reference type annotated as not nullable */

typedef struct il2x_method
{
	il2x_fnptr function;                      /* what a delegate of the method holds; 0 for a member no delegate can be made of */
	const char* name;                         /* UTF-8, or 0 when names are stripped */
	const il2x_type* declaringType;
	const il2x_type* returnType;              /* 0 for a type with a type parameter of the generic method in it */
	il2x_u32 flags;                           /* IL2X_METHOD constants */
	il2x_u32 parameterCount;
	const il2x_type* const* parameterTypes;   /* 0 for a type with a type parameter of the generic method in it */
	const char* const* parameterNames;        /* 0 when names are stripped */
	const il2x_u8* parameterFlags;            /* IL2X_PARAMETER constants */
	il2x_fnptr invoker;                       /* 'object (object target, object[] arguments)': calls the method; 0 for a generic method without type arguments */
	il2x_fnptr details;                       /* 'object[][] (void)': attributes and default values; 0 when there are none */
} il2x_method;

/* Emitted with the program. */
extern const il2x_method il2x_methods[];
extern const il2x_u32 il2x_method_count;

/* The index of the method a delegate with this function is made of, or -1 when the method is not described. */
il2x_i32 il2x_method_find(il2x_fnptr function);

const char* il2x_method_name(il2x_i32 index);                                  /* 0 when names are stripped */
const il2x_type* il2x_method_declaring_type(il2x_i32 index);
const il2x_type* il2x_method_return_type(il2x_i32 index);
il2x_u32 il2x_method_flags(il2x_i32 index);
il2x_i32 il2x_method_parameter_count(il2x_i32 index);
const il2x_type* il2x_method_parameter_type(il2x_i32 index, il2x_i32 parameter);
const char* il2x_method_parameter_name(il2x_i32 index, il2x_i32 parameter);    /* 0 when names are stripped */
il2x_u32 il2x_method_parameter_flags(il2x_i32 index, il2x_i32 parameter);
il2x_fnptr il2x_method_invoker(il2x_i32 index);

/*
 * What a delegate of the method holds, or 0 for a method no delegate can be made of. In a program that makes
 * delegates of methods it only knows at run time (see il2x_delegate.h) the instance methods of its
 * reflectable value types have the entry that takes the boxed value, and this is that entry.
 */
il2x_fnptr il2x_method_function(il2x_i32 index);
il2x_fnptr il2x_method_details(il2x_i32 index);                                /* 0 when there are none */

#endif
