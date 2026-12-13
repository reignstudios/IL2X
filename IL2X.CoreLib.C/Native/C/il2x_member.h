/*
 * IL2X member descriptions: what reading and writing fields by reflection (System.Reflection.FieldInfo) is
 * built on.
 *
 * The compiler keeps no metadata about the members of types. A program that was published with assemblies
 * or types as reflectable (--reflect) and that asks for the members of a type it only knows at run time (it
 * calls il2x_member_find, which the compiler looks for) carries a table with a row for each of those types.
 * The table is emitted with the program.
 */
#ifndef IL2X_MEMBER_H
#define IL2X_MEMBER_H

#include "il2x_runtime.h"

typedef struct il2x_members
{
	const il2x_type* type;
	il2x_fnptr fieldGetter;                /* 'object (object target, int field)': the value of a field of the field table of the type; 0 when the type has none */
	il2x_fnptr fieldSetter;                /* 'void (object target, int field, object value)' */
} il2x_members;

/* Emitted with the program. */
extern const il2x_members il2x_member_table[];
extern const il2x_u32 il2x_member_count;

/* The row of a type, or -1 when the type is not reflectable. */
il2x_i32 il2x_member_find(const il2x_type* type);

il2x_fnptr il2x_member_field_getter(il2x_i32 row);
il2x_fnptr il2x_member_field_setter(il2x_i32 row);

#endif
