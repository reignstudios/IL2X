/*
 * IL2X COM details: reads the table of the COM interfaces and COM classes the compiler emits with the program.
 */
#include "il2x_com_details.h"

il2x_fnptr il2x_com_details_find(const il2x_type* type, il2x_i32 kind)
{
	il2x_u32 i;
	for (i = 0; i != il2x_com_details_count; ++i)
	{
		if (il2x_com_details_table[i].type == type && il2x_com_details_table[i].kind == kind) return il2x_com_details_table[i].factory;
	}
	return 0;
}
