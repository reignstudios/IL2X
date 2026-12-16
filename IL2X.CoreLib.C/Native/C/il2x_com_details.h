/*
 * IL2X COM details: what the .NET SDK wrote for the COM interfaces and COM classes of a program
 * ([GeneratedComInterface], [GeneratedComClass]).
 *
 * The SDK names what it wrote with an attribute on the interface or the class, and .NET reads that attribute
 * by reflection. The compiler keeps no attributes. A program that asks for the details of a type it only
 * knows at run time (it calls il2x_com_details_find, which the compiler looks for) carries a table with a row
 * for each type that has a runtime description and such an attribute. The table is emitted with the program.
 */
#ifndef IL2X_COM_DETAILS_H
#define IL2X_COM_DETAILS_H

#include "il2x_runtime.h"

#define IL2X_COM_DETAILS_INTERFACE 0   /* IUnknownDerivedAttribute<T, TImpl> on a COM interface */
#define IL2X_COM_DETAILS_CLASS 1       /* ComExposedClassAttribute<T> on a COM class */

typedef struct il2x_com_details
{
	const il2x_type* type;
	il2x_i32 kind;
	il2x_fnptr factory;                    /* 'object ()': creates the attribute */
} il2x_com_details;

/* Emitted with the program. */
extern const il2x_com_details il2x_com_details_table[];
extern const il2x_u32 il2x_com_details_count;

/* The function that creates the attribute of a kind of a type, or 0 when the type has none. */
il2x_fnptr il2x_com_details_find(const il2x_type* type, il2x_i32 kind);

#endif
