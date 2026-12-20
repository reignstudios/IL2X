/*
 * IL2X reflection support: what System.Type, System.Enum and Object.GetType are built on.
 *
 * Only part of a program that uses one of them. The compiler keeps no metadata about members; a type is
 * known to the program by its runtime description (il2x_type) and, for value types, its il2x_type_info.
 */
#ifndef IL2X_REFLECTION_H
#define IL2X_REFLECTION_H

#include "il2x_runtime.h"

/*
 * The System.Type object of every type that was asked for: there is one per type, so types compare by reference.
 * il2x_type_object_get returns 0 when the type has none yet. il2x_type_object_add stores the object and returns
 * the one that is in the table afterwards, which is another one when a second thread was faster.
 */
il2x_object* il2x_type_object_get(const il2x_type* type);
il2x_object* il2x_type_object_add(const il2x_type* type, il2x_object* object);

/* ---- what a type description says ---- */

const char* il2x_type_name(const il2x_type* type);          /* "" when names are stripped */
il2x_u32 il2x_type_flags(const il2x_type* type);
const il2x_type* il2x_type_base(const il2x_type* type);
const il2x_type* il2x_type_element(const il2x_type* type);
il2x_i32 il2x_type_value_size(const il2x_type* type);       /* 0 for reference types and when unknown */
const char* il2x_type_guid(const il2x_type* type);          /* 0 when the type has none */

/*
 * The function that makes a delegate of this type from the address of a native function, or 0. Only delegate
 * types whose System.Type object the program creates (typeof) have one, and only in programs that ask for it.
 */
void* il2x_type_delegate_factory(const il2x_type* type);

/*
 * The function that runs the static constructor of the type if it has not run yet, or 0. Only the types
 * the program lists (System.Reflection.Assembly.GetTypes) have one, and only in programs that ask for it.
 */
il2x_fnptr il2x_type_initializer(const il2x_type* type);

/*
 * The function 'object (object[] args, bool nonPublic)' that creates an object of the type, or 0. Only the
 * types the program was published with as reflectable (--reflect) have one, and only in programs that ask for it.
 */
il2x_fnptr il2x_type_activator(const il2x_type* type);

/*
 * A new object of the type with every field zeroed, a box when it is a value type; 0 for a type without
 * IL2X_TYPE_CREATED. Only programs that call this have that flag in the descriptions of their types; the
 * compiler looks for calls of this function.
 */
il2x_object* il2x_type_new_uninitialized(const il2x_type* type);

/*
 * The fields a type declares (not the inherited ones), in declaration order. Only programs that call
 * il2x_type_field_count have them; the compiler looks for calls of that function.
 */
il2x_i32 il2x_type_field_count(const il2x_type* type);
const char* il2x_type_field_name(const il2x_type* type, il2x_i32 index);          /* 0 when names are stripped */
const il2x_type* il2x_type_field_type(const il2x_type* type, il2x_i32 index);     /* 0 for pointers */
il2x_u32 il2x_type_field_flags(const il2x_type* type, il2x_i32 index);            /* IL2X_FIELD constants */

/*
 * The flags of a type with IL2X_TYPE_SEALED among them. Only programs that call this have that flag in the
 * descriptions of their types; the compiler looks for calls of this function.
 */
il2x_u32 il2x_type_flags_with_sealed(const il2x_type* type);

/*
 * The interfaces a type implements, inherited ones included. Only programs that call
 * il2x_type_interface_count have all of them for every type; the compiler looks for calls of that function.
 * (Every other program only knows the interfaces it uses the objects of a type through.)
 */
il2x_i32 il2x_type_interface_count(const il2x_type* type);
const il2x_type* il2x_type_interface(const il2x_type* type, il2x_i32 index);

/* A variable of type 'target' can hold an instance of 'type' (same type, base class or implemented interface). */
il2x_bool il2x_type_is_assignable(const il2x_type* target, const il2x_type* type);

/*
 * 'object' (not null) can be used as a 'target'. More than il2x_type_is_assignable with the type of the
 * object only in a program with objects that say so themselves when asked (il2x_dynamic_cast.h); every
 * other program has no function for it.
 */
#if defined(IL2X_DYNAMIC_CASTS)
il2x_bool il2x_type_is_instance(const il2x_type* target, il2x_object* object);
#else
#define il2x_type_is_instance(target, object) il2x_type_is_assignable((target), ((il2x_object*)(object))->type)
#endif

/* ---- enums ---- */

il2x_i32 il2x_type_enum_count(const il2x_type* type);
const char* il2x_type_enum_name(const il2x_type* type, il2x_i32 index);
il2x_i64 il2x_type_enum_value(const il2x_type* type, il2x_i32 index);
il2x_u32 il2x_type_enum_flags(const il2x_type* type);       /* IL2X_ENUM constants */

/* The value in a boxed enum (or other boxed integer of 1, 2, 4 or 8 bytes), sign extended when the type is signed. */
il2x_i64 il2x_boxed_integer_value(il2x_object* boxed, il2x_bool isSigned);

/*
 * A new boxed value of the type with the given bytes; 'size' is checked against the type when it is known.
 * 0 for a type that has no table of virtual methods: the program has no code for objects of it, so the box
 * could not be used. The compiler keeps the tables of the value types a program can box this way (see
 * ProgramAnalyzer), so this is what is left when it missed one.
 */
il2x_object* il2x_box_bytes(const il2x_type* type, const void* value, il2x_i32 size);

/* The address of the value in a box, or 0 when the object is not a boxed value. */
void* il2x_boxed_value(il2x_object* boxed);

/*
 * The elements of an array of any element type and number of dimensions as objects (System.Array.GetValue and
 * SetValue). An element is named by its position among all elements, which the caller has checked.
 * il2x_array_has_values tells whether the elements can be accessed like this: not those of an array of pointers.
 * il2x_array_get_value returns a reference as it is, a value in a new box and a Nullable<T> as its T in a box or 0;
 * it sets 'unboxable' and returns 0 for a value of a type that il2x_box_bytes makes no object of.
 * il2x_array_set_value stores an object of the element type or the value of a box of exactly the element type
 * (for a Nullable<T>: of T), and 0 as the default value; it returns 0 and stores nothing for anything else.
 */
il2x_bool il2x_array_has_values(il2x_array* array);
il2x_object* il2x_array_get_value(il2x_array* array, il2x_i32 position, il2x_i32* unboxable);
il2x_bool il2x_array_set_value(il2x_array* array, il2x_i32 position, il2x_object* value);

#endif
