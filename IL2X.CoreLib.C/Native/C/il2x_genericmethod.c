/*
 * IL2X generic methods: reads the table of the instantiations of generic methods the compiler emits with the program.
 */
#include "il2x_genericmethod.h"

il2x_i32 il2x_generic_method_find(il2x_i32 definition, const il2x_type* const* arguments)
{
	il2x_u32 count = (il2x_methods[definition].flags & IL2X_METHOD_ARITY_MASK) >> IL2X_METHOD_ARITY_SHIFT;
	il2x_u32 i;
	il2x_u32 argument;
	for (i = 0; i != il2x_generic_method_count; ++i)
	{
		const il2x_generic_method* row = &il2x_generic_methods[i];
		if (row->definition != definition) continue;
		for (argument = 0; argument != count; ++argument)
		{
			if (row->arguments[argument] != arguments[argument]) break;
		}
		if (argument == count) return row->method;
	}
	return -1;
}

il2x_i32 il2x_generic_method_row(il2x_i32 method)
{
	il2x_u32 i;
	for (i = 0; i != il2x_generic_method_count; ++i)
	{
		if (il2x_generic_methods[i].method == method) return (il2x_i32)i;
	}
	return -1;
}

il2x_i32 il2x_generic_method_definition(il2x_i32 row)
{
	return il2x_generic_methods[row].definition;
}

const il2x_type* il2x_generic_method_argument(il2x_i32 row, il2x_i32 index)
{
	return il2x_generic_methods[row].arguments[index];
}
