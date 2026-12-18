/*
 * IL2X array types by their element type: what System.Array.CreateInstance and System.Type.MakeArrayType are
 * built on.
 *
 * A compiled program only contains the array types it uses, each with a description of its own. A program
 * that looks for the array type of an element type (it calls il2x_array_type_find, which the compiler looks
 * for) carries a table of them. The table is emitted with the program.
 */
#ifndef IL2X_ARRAYTYPE_H
#define IL2X_ARRAYTYPE_H

#include "il2x_runtime.h"

/* Emitted with the program: every array type that has a description. */
extern const il2x_type* const il2x_array_type_table[];
extern const il2x_u32 il2x_array_type_count;

/*
 * The type of the arrays with that element type and number of dimensions (1 for T[], 2 for T[,], ...), or 0
 * when the program does not contain it.
 */
const il2x_type* il2x_array_type_find(const il2x_type* elementType, il2x_i32 rank);

#endif
