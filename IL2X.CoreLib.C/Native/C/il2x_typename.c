/*
 * IL2X types by their name: reads the table of the types the compiler emits with the program.
 */
#include "il2x_typename.h"

static il2x_bool il2x_type_name_equals(const char* left, const char* right, il2x_bool ignoreCase)
{
	for (;; ++left, ++right)
	{
		unsigned char a = (unsigned char)*left;
		unsigned char b = (unsigned char)*right;
		if (ignoreCase)
		{
			if (a >= 'A' && a <= 'Z') a = (unsigned char)(a + ('a' - 'A'));
			if (b >= 'A' && b <= 'Z') b = (unsigned char)(b + ('a' - 'A'));
		}
		if (a != b) return 0;
		if (a == 0) return 1;
	}
}

const il2x_type* il2x_type_name_find(const char* name, il2x_i32 assembly, il2x_bool ignoreCase)
{
	il2x_u32 i;
	for (i = 0; i != il2x_named_type_count; ++i)
	{
		const il2x_type* type = il2x_named_type_table[i];
		if (type->name == 0) continue;
		if (assembly >= 0 && (il2x_i32)IL2X_TYPE_ASSEMBLY(type) != assembly) continue;
		if (il2x_type_name_equals(type->name, name, ignoreCase)) return type;
	}
	return 0;
}
