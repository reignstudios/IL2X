/*
 * IL2X array types by their element type: reads the table of the array types the compiler emits with the
 * program.
 */
#include "il2x_arraytype.h"

const il2x_type* il2x_array_type_find(const il2x_type* elementType, il2x_i32 rank)
{
	il2x_u32 i;
	for (i = 0; i != il2x_array_type_count; ++i)
	{
		const il2x_type* type = il2x_array_type_table[i];
		/* the description of a multi-dimensional array type has the number of dimensions in the highest byte of its flags */
		il2x_i32 dimensions = (il2x_i32)(type->flags >> 24);
		if (type->elementType == elementType && (dimensions == 0 ? 1 : dimensions) == rank) return type;
	}
	return 0;
}
