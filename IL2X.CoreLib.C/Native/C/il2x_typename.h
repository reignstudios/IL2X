/*
 * IL2X types by their name: what System.Type.GetType and System.Reflection.Assembly.GetType are built on when
 * the name is only known when the program runs.
 *
 * A compiled program only contains the types it uses, each with a description of its own where one is
 * needed. A program that looks for a type by a name (it calls il2x_type_name_find, which the compiler looks
 * for) carries a table of the types that have a description. The table is emitted with the program.
 */
#ifndef IL2X_TYPENAME_H
#define IL2X_TYPENAME_H

#include "il2x_runtime.h"

/* Emitted with the program: every type that has a description. */
extern const il2x_type* const il2x_named_type_table[];
extern const il2x_u32 il2x_named_type_count;

/*
 * The type with that full name (UTF-8, spelled like the name of an il2x_type) that an assembly defined, or 0
 * when the program has no description of such a type. assembly is the index of the assembly (il2x_assembly.h)
 * or -1 for any of them; with ignoreCase the letters A to Z are compared without regard to case. Nothing is
 * found in a program whose type names are stripped.
 */
const il2x_type* il2x_type_name_find(const char* name, il2x_i32 assembly, il2x_bool ignoreCase);

#endif
