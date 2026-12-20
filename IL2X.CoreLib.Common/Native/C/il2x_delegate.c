/*
 * IL2X delegate types by their signature: reads the table of the delegate types the compiler emits with the
 * program.
 */
#include "il2x_delegate.h"

il2x_i32 il2x_delegate_type_find(const il2x_type* type)
{
	il2x_u32 i;
	for (i = 0; i != il2x_delegate_type_count; ++i)
	{
		if (il2x_delegate_types[i].type == type) return (il2x_i32)i;
	}
	return -1;
}

const il2x_type* il2x_delegate_type_return(il2x_i32 row)
{
	return il2x_delegate_types[row].returnType;
}

il2x_i32 il2x_delegate_type_parameter_count(il2x_i32 row)
{
	return (il2x_i32)il2x_delegate_types[row].parameterCount;
}

const il2x_type* il2x_delegate_type_parameter(il2x_i32 row, il2x_i32 index)
{
	return il2x_delegate_types[row].parameterTypes[index];
}

il2x_object* il2x_delegate_type_new(il2x_i32 row)
{
	return il2x_new_object(il2x_delegate_types[row].type);
}
