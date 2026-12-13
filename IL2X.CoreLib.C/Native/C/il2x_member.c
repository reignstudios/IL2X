/*
 * IL2X member descriptions: reads the table of the reflectable types the compiler emits with the program.
 */
#include "il2x_member.h"

il2x_i32 il2x_member_find(const il2x_type* type)
{
	il2x_u32 i;
	for (i = 0; i != il2x_member_count; ++i)
	{
		if (il2x_member_table[i].type == type) return (il2x_i32)i;
	}
	return -1;
}

il2x_fnptr il2x_member_field_getter(il2x_i32 row)
{
	return il2x_member_table[row].fieldGetter;
}

il2x_fnptr il2x_member_field_setter(il2x_i32 row)
{
	return il2x_member_table[row].fieldSetter;
}
