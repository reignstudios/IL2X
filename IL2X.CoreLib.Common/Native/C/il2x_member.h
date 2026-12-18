/*
 * IL2X member descriptions: what reading and writing fields by reflection (System.Reflection.FieldInfo) and
 * asking a type for its methods, constructors and properties is built on.
 *
 * The compiler keeps no metadata about the members of types. A program that was published with assemblies
 * or types as reflectable (--reflect) and that asks for the members of a type it only knows at run time (it
 * calls il2x_member_find, which the compiler looks for) carries a table with a row for each of those types.
 * The table is emitted with the program.
 */
#ifndef IL2X_MEMBER_H
#define IL2X_MEMBER_H

#include "il2x_runtime.h"

typedef struct il2x_property
{
	const char* name;                      /* UTF-8, or 0 when names are stripped */
	il2x_i32 getter;                       /* rows of il2x_methods (il2x_method.h); -1 for a property without one */
	il2x_i32 setter;
} il2x_property;

typedef struct il2x_members
{
	const il2x_type* type;
	il2x_fnptr fieldGetter;                /* 'object (object target, int field)': the value of a field of the field table of the type; 0 when the type has none */
	il2x_fnptr fieldSetter;                /* 'void (object target, int field, object value)' */
	il2x_i32 firstMethod;                  /* the methods and constructors the type declares: rows of il2x_methods */
	il2x_u32 methodCount;                  /* 0 in a program that does not ask types for their methods */
	il2x_u32 propertyCount;                /* the properties the type declares; 0 in a program that does not ask types for their properties */
	const il2x_property* properties;       /* every property in the order of the metadata; one without described accessors has -1 for both */
	il2x_fnptr attributes;                 /* 'object[] (int kind, int index)': creates custom attributes; 0 when there are none or the program does not ask */
} il2x_members;

/* Emitted with the program. */
extern const il2x_members il2x_member_table[];
extern const il2x_u32 il2x_member_count;

/* The row of a type, or -1 when the type is not reflectable. */
il2x_i32 il2x_member_find(const il2x_type* type);

/* The rows of the table: the reflectable types of the program. */
il2x_i32 il2x_member_type_count(void);
const il2x_type* il2x_member_type(il2x_i32 row);

il2x_fnptr il2x_member_field_getter(il2x_i32 row);
il2x_fnptr il2x_member_field_setter(il2x_i32 row);

/*
 * The methods and constructors the type declares: rows of il2x_methods (il2x_method.h) that follow each
 * other. A program has them when it calls il2x_member_method_count, which the compiler looks for.
 */
il2x_i32 il2x_member_first_method(il2x_i32 row);
il2x_i32 il2x_member_method_count(il2x_i32 row);

/*
 * The properties the type declares, which name their accessors among the methods above. A program has them
 * (and with them the methods) when it calls il2x_member_property_count, which the compiler looks for.
 */
il2x_i32 il2x_member_property_count(il2x_i32 row);
const char* il2x_member_property_name(il2x_i32 row, il2x_i32 property);         /* 0 when names are stripped */
il2x_i32 il2x_member_property_getter(il2x_i32 row, il2x_i32 property);          /* -1 without one */
il2x_i32 il2x_member_property_setter(il2x_i32 row, il2x_i32 property);          /* -1 without one */

/*
 * The generated function that creates the custom attributes of the type (kind 0, index 0), of a field
 * (kind 1, its index in the field table), of a property (kind 2, its index above), of an event (kind 4, its
 * index in il2x_memberevent.h) or the attributes of the type that derived types inherit (kind 3); it
 * returns null for what has none. 0 when nothing of the type
 * has attributes. A program has these when it calls il2x_member_attributes, which the compiler looks for.
 */
il2x_fnptr il2x_member_attributes(il2x_i32 row);

#endif
