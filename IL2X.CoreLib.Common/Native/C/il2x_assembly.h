/*
 * IL2X assembly support: what System.Reflection.Assembly is built on. Only part of a program that uses it.
 *
 * Assemblies do not exist in a compiled program: all of them are linked into one executable. What is kept
 * of each is its name and, for programs that read them, its manifest resources, and, for programs that list
 * them, its types. The tables are constant data emitted by the compiler; a type says which assembly defined
 * it in the upper half of its flags (IL2X_TYPE_ASSEMBLY_SHIFT of il2x_runtime.h).
 */
#ifndef IL2X_ASSEMBLY_H
#define IL2X_ASSEMBLY_H

#include "il2x_runtime.h"

/*
 * A manifest resource. Small resources are part of the executable ('data'); large ones are files the
 * compiler writes next to the executable, because C compilers handle very large constant arrays badly or
 * not at all. 'file' is the path of that file relative to the directory of the executable, with '/' as
 * the separator, and 0 for a resource that is part of the executable.
 */
typedef struct il2x_resource
{
	const char* name;                      /* UTF-8 */
	const il2x_u8* data;                   /* 0 when the resource is a file */
	il2x_i64 size;                         /* in bytes */
	const char* file;                      /* UTF-8, or 0 */
} il2x_resource;

typedef struct il2x_assembly
{
	const char* name;                      /* simple name, UTF-8 */
	const char* fullName;                  /* "Name, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null" */
	const char* moduleName;                /* file name of the main module, like "Name.dll" */
	il2x_u32 resourceCount;                /* 0 in programs that do not read resources */
	const il2x_resource* resources;
	il2x_u32 typeCount;                    /* 0 unless the program lists the types of this assembly */
	const il2x_type* const* types;         /* in the order of the metadata of the assembly */
} il2x_assembly;

/* Emitted by the compiler. The core library is the first assembly. */
extern const il2x_assembly il2x_assemblies[];
extern const il2x_u32 il2x_assembly_count;
extern const il2x_u32 il2x_assembly_entry_index;       /* the assembly with the entry point of the program */

il2x_i32 il2x_assembly_get_count(void);
il2x_i32 il2x_assembly_get_entry(void);
il2x_i32 il2x_assembly_of_type(const il2x_type* type);
const char* il2x_assembly_name(il2x_i32 assembly);
const char* il2x_assembly_full_name(il2x_i32 assembly);
const char* il2x_assembly_module_name(il2x_i32 assembly);

il2x_i32 il2x_assembly_resource_count(il2x_i32 assembly);
const char* il2x_assembly_resource_name(il2x_i32 assembly, il2x_i32 index);
const il2x_u8* il2x_assembly_resource_data(il2x_i32 assembly, il2x_i32 index);
il2x_i64 il2x_assembly_resource_size(il2x_i32 assembly, il2x_i32 index);
const char* il2x_assembly_resource_file(il2x_i32 assembly, il2x_i32 index);

il2x_i32 il2x_assembly_type_count(il2x_i32 assembly);
const il2x_type* il2x_assembly_type(il2x_i32 assembly, il2x_i32 index);

#endif
