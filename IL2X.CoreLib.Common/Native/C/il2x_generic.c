/*
 * IL2X generic type information: reads the table of the instantiations of generic types the compiler emits
 * with the program.
 */
#include "il2x_generic.h"

il2x_i32 il2x_generic_find(const il2x_type* type)
{
	il2x_u32 i;
	if ((type->flags & (IL2X_TYPE_GENERIC | IL2X_TYPE_GENERIC_DEFINITION)) != IL2X_TYPE_GENERIC) return -1;
	for (i = 0; i != il2x_generic_count; ++i)
	{
		if (il2x_generic_table[i].type == type) return (il2x_i32)i;
	}
	return -1;
}

const il2x_type* il2x_generic_definition(il2x_i32 row)
{
	return il2x_generic_table[row].definition;
}

const il2x_type* il2x_generic_argument(il2x_i32 row, il2x_i32 index)
{
	return il2x_generic_table[row].arguments[index];
}

il2x_i32 il2x_generic_parameter_count(const il2x_type* definition)
{
	return (il2x_i32)definition->elementSize;
}

const il2x_type* il2x_generic_make(const il2x_type* definition, const il2x_type* const* arguments)
{
	il2x_u32 count = definition->elementSize;
	il2x_u32 i, argument;
	for (i = 0; i != il2x_generic_count; ++i)
	{
		const il2x_generic* row = &il2x_generic_table[i];
		if (row->definition != definition) continue;
		for (argument = 0; argument != count; ++argument)
		{
			if (row->arguments[argument] != arguments[argument]) break;
		}
		if (argument == count) return row->type;
	}
	return 0;
}
