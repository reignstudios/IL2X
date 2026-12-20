/*
 * IL2X method descriptions: reads the table of described methods the compiler emits with the program.
 */
#include "il2x_method.h"

il2x_i32 il2x_method_find(il2x_fnptr function)
{
	il2x_u32 i;
	if (function == 0) return -1;
	for (i = 0; i != il2x_method_count; ++i)
	{
		if (il2x_methods[i].function == function) return (il2x_i32)i;
	}
	return -1;
}

const char* il2x_method_name(il2x_i32 index)
{
	return il2x_methods[index].name;
}

const il2x_type* il2x_method_declaring_type(il2x_i32 index)
{
	return il2x_methods[index].declaringType;
}

const il2x_type* il2x_method_return_type(il2x_i32 index)
{
	return il2x_methods[index].returnType;
}

il2x_u32 il2x_method_flags(il2x_i32 index)
{
	return il2x_methods[index].flags;
}

il2x_i32 il2x_method_parameter_count(il2x_i32 index)
{
	return (il2x_i32)il2x_methods[index].parameterCount;
}

const il2x_type* il2x_method_parameter_type(il2x_i32 index, il2x_i32 parameter)
{
	return il2x_methods[index].parameterTypes[parameter];
}

const char* il2x_method_parameter_name(il2x_i32 index, il2x_i32 parameter)
{
	const char* const* names = il2x_methods[index].parameterNames;
	return names != 0 ? names[parameter] : 0;
}

il2x_u32 il2x_method_parameter_flags(il2x_i32 index, il2x_i32 parameter)
{
	return il2x_methods[index].parameterFlags[parameter];
}

il2x_fnptr il2x_method_invoker(il2x_i32 index)
{
	return il2x_methods[index].invoker;
}

il2x_fnptr il2x_method_function(il2x_i32 index)
{
	return il2x_methods[index].function;
}

il2x_fnptr il2x_method_details(il2x_i32 index)
{
	return il2x_methods[index].details;
}
