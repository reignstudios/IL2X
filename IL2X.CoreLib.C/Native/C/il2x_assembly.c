/*
 * IL2X assembly support. See il2x_assembly.h.
 */
#include "il2x_assembly.h"

il2x_i32 il2x_assembly_get_count(void)
{
	return (il2x_i32)il2x_assembly_count;
}

il2x_i32 il2x_assembly_get_entry(void)
{
	return (il2x_i32)il2x_assembly_entry_index;
}

il2x_i32 il2x_assembly_of_type(const il2x_type* type)
{
	il2x_u32 index = type->flags >> IL2X_TYPE_ASSEMBLY_SHIFT;

	/* cannot happen with tables of the compiler; the core library is the answer that does the least harm */
	return index < il2x_assembly_count ? (il2x_i32)index : 0;
}

const char* il2x_assembly_name(il2x_i32 assembly)
{
	return il2x_assemblies[assembly].name;
}

const char* il2x_assembly_full_name(il2x_i32 assembly)
{
	return il2x_assemblies[assembly].fullName;
}

const char* il2x_assembly_module_name(il2x_i32 assembly)
{
	return il2x_assemblies[assembly].moduleName;
}

il2x_i32 il2x_assembly_resource_count(il2x_i32 assembly)
{
	return (il2x_i32)il2x_assemblies[assembly].resourceCount;
}

const char* il2x_assembly_resource_name(il2x_i32 assembly, il2x_i32 index)
{
	return il2x_assemblies[assembly].resources[index].name;
}

const il2x_u8* il2x_assembly_resource_data(il2x_i32 assembly, il2x_i32 index)
{
	return il2x_assemblies[assembly].resources[index].data;
}

il2x_i64 il2x_assembly_resource_size(il2x_i32 assembly, il2x_i32 index)
{
	return il2x_assemblies[assembly].resources[index].size;
}

const char* il2x_assembly_resource_file(il2x_i32 assembly, il2x_i32 index)
{
	return il2x_assemblies[assembly].resources[index].file;
}

il2x_i32 il2x_assembly_type_count(il2x_i32 assembly)
{
	return (il2x_i32)il2x_assemblies[assembly].typeCount;
}

const il2x_type* il2x_assembly_type(il2x_i32 assembly, il2x_i32 index)
{
	return il2x_assemblies[assembly].types[index];
}
