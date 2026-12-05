/*
 * IL2X runtime implementation. See il2x_runtime.h.
 *
 * Define IL2X_NO_STDIO to build without <stdio.h> (unhandled exceptions then end the program silently).
 */
#include "il2x_runtime.h"

#include <stdlib.h>
#include <string.h>
#include <math.h>

#ifndef IL2X_NO_STDIO
#include <stdio.h>
#endif

/* Exit code of a program that ends with an unhandled exception. */
#ifndef IL2X_UNHANDLED_EXCEPTION_EXIT_CODE
#define IL2X_UNHANDLED_EXCEPTION_EXIT_CODE 255
#endif

il2x_exception_frame* il2x_exception_frame_top = 0;
il2x_object* il2x_exception_current = 0;

/* ---- startup ---- */

void il2x_runtime_init(void)
{
	il2x_gc_init();
}

void il2x_runtime_shutdown(void)
{
	il2x_gc_shutdown();
}

/* ---- exceptions ---- */

static void il2x_unhandled_exception(il2x_object* exception)
{
#ifndef IL2X_NO_STDIO
	const char* name = exception->type->name;
	fflush(stdout);
	fputs("Unhandled exception. ", stderr);
	fputs(name != 0 ? name : "(type names are stripped)", stderr);
	fputc('\n', stderr);
	fflush(stderr);
#else
	(void)exception;
#endif
	exit(IL2X_UNHANDLED_EXCEPTION_EXIT_CODE);
}

void il2x_throw(il2x_object* exception)
{
	il2x_exception_frame* frame;

	/* throwing null raises NullReferenceException; the helper re-enters il2x_throw and does not return */
	if (exception == 0) il2x_throw_null_reference();

	frame = il2x_exception_frame_top;
	if (frame == 0) il2x_unhandled_exception(exception);

	il2x_exception_frame_top = frame->previous;
	il2x_exception_current = exception;
	longjmp(frame->context, 1);
}

/* ---- allocation ---- */

void* il2x_allocate(size_t size, int noReferences)
{
	void* memory = noReferences ? il2x_gc_alloc_atomic(size) : il2x_gc_alloc(size);
	if (memory == 0) il2x_throw_out_of_memory();
	return memory;
}

il2x_object* il2x_new_object(const il2x_type* type)
{
	il2x_object* object = (il2x_object*)il2x_allocate(type->size, (type->flags & IL2X_TYPE_NO_REFERENCES) != 0);
	object->type = type;
	return object;
}

il2x_array* il2x_new_array(const il2x_type* arrayType, il2x_native_int length)
{
	il2x_array* array;
	size_t maxLength;

	if (length < 0) il2x_throw_overflow();

	/* lengths are limited to what fits in the header and what can be allocated without overflowing size_t */
	maxLength = ((size_t)-1 - sizeof(il2x_array_header)) / (arrayType->elementSize != 0 ? arrayType->elementSize : 1);
	if (maxLength > 0x7FFFFFFF) maxLength = 0x7FFFFFFF;
	if ((size_t)length > maxLength) il2x_throw_out_of_memory();

	array = (il2x_array*)il2x_allocate(
		sizeof(il2x_array_header) + (size_t)length * arrayType->elementSize,
		(arrayType->flags & IL2X_TYPE_NO_REFERENCES) != 0);
	array->object.type = arrayType;
	array->length = (il2x_i32)length;
	return array;
}

/* ---- type checks ---- */

il2x_object* il2x_is_instance_of_class(il2x_object* object, const il2x_type* type)
{
	const il2x_type* current;
	if (object == 0) return 0;
	for (current = object->type; current != 0; current = current->baseType)
	{
		if (current == type) return object;
	}
	return 0;
}

il2x_object* il2x_is_instance_of_interface(il2x_object* object, const il2x_type* interfaceType)
{
	const il2x_type* type;
	il2x_u32 i;
	if (object == 0) return 0;
	type = object->type;
	for (i = 0; i != type->interfaceCount; ++i)
	{
		if (type->interfaces[i].interfaceType == interfaceType) return object;
	}
	return 0;
}

il2x_object* il2x_is_instance_of_exact(il2x_object* object, const il2x_type* type)
{
	return (object != 0 && object->type == type) ? object : 0;
}

il2x_object* il2x_cast_class(il2x_object* object, const il2x_type* type)
{
	if (object != 0 && il2x_is_instance_of_class(object, type) == 0) il2x_throw_invalid_cast();
	return object;
}

il2x_object* il2x_cast_interface(il2x_object* object, const il2x_type* interfaceType)
{
	if (object != 0 && il2x_is_instance_of_interface(object, interfaceType) == 0) il2x_throw_invalid_cast();
	return object;
}

il2x_object* il2x_cast_exact(il2x_object* object, const il2x_type* type)
{
	if (object != 0 && object->type != type) il2x_throw_invalid_cast();
	return object;
}

il2x_object* il2x_unbox(il2x_object* object, const il2x_type* type)
{
	if (object == 0) il2x_throw_null_reference();
	if (object->type != type) il2x_throw_invalid_cast();
	return object;
}

const il2x_fnptr* il2x_interface_methods(il2x_object* object, const il2x_type* interfaceType)
{
	const il2x_type* type;
	il2x_u32 i;
	if (object == 0) il2x_throw_null_reference();
	type = object->type;
	for (i = 0; i != type->interfaceCount; ++i)
	{
		if (type->interfaces[i].interfaceType == interfaceType) return type->interfaces[i].methods;
	}
	il2x_throw_invalid_cast();
	return 0;
}

/* ---- arithmetic ---- */

/*
 * Division overflow (minimum / -1) throws OverflowException like .NET does.
 * The remainder of that operation is defined as 0 here; .NET leaves it platform dependent.
 */

il2x_i32 il2x_div_i32(il2x_i32 left, il2x_i32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1)
	{
		if (left == (-2147483647 - 1)) il2x_throw_overflow();
		return -left;
	}
	return left / right;
}

il2x_i32 il2x_rem_i32(il2x_i32 left, il2x_i32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1) return 0;
	return left % right;
}

il2x_u32 il2x_div_u32(il2x_u32 left, il2x_u32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left / right;
}

il2x_u32 il2x_rem_u32(il2x_u32 left, il2x_u32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left % right;
}

il2x_i64 il2x_div_i64(il2x_i64 left, il2x_i64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1)
	{
		if (left == (-IL2X_I64_C(9223372036854775807) - 1)) il2x_throw_overflow();
		return -left;
	}
	return left / right;
}

il2x_i64 il2x_rem_i64(il2x_i64 left, il2x_i64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1) return 0;
	return left % right;
}

il2x_u64 il2x_div_u64(il2x_u64 left, il2x_u64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left / right;
}

il2x_u64 il2x_rem_u64(il2x_u64 left, il2x_u64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left % right;
}

il2x_f64 il2x_rem_f64(il2x_f64 left, il2x_f64 right)
{
	return fmod(left, right);
}

/* volatile keeps compilers from folding (and rejecting) the divisions by zero */
static volatile il2x_f64 il2x_f64_zero = 0.0;

il2x_f64 il2x_f64_nan(void)
{
	return il2x_f64_zero / il2x_f64_zero;
}

il2x_f64 il2x_f64_infinity(void)
{
	return 1.0 / il2x_f64_zero;
}

/* memcpy is the one way of reinterpreting a value that is valid C for every compiler and aliasing rule */

il2x_i64 il2x_f64_to_bits(il2x_f64 value)
{
	il2x_i64 bits;
	memcpy(&bits, &value, sizeof(bits));
	return bits;
}

il2x_f64 il2x_f64_from_bits(il2x_i64 bits)
{
	il2x_f64 value;
	memcpy(&value, &bits, sizeof(value));
	return value;
}

il2x_i32 il2x_f32_to_bits(il2x_f32 value)
{
	il2x_i32 bits;
	memcpy(&bits, &value, sizeof(bits));
	return bits;
}

il2x_f32 il2x_f32_from_bits(il2x_i32 bits)
{
	il2x_f32 value;
	memcpy(&value, &bits, sizeof(value));
	return value;
}

/* ---- helpers behind IL2X.Runtime.RuntimeNative ---- */

const char* il2x_object_type_name(il2x_object* object)
{
	const char* name = object->type->name;
	return name != 0 ? name : "";
}

il2x_i32 il2x_object_hash_code(il2x_object* object)
{
	/* objects never move, so the address identifies the object; the low alignment bits carry no information */
	size_t address = (size_t)object;
	return (il2x_i32)((address >> 3) ^ (address >> 19));
}

il2x_bool il2x_array_copy(il2x_array* source, il2x_i32 sourceIndex, il2x_array* destination, il2x_i32 destinationIndex, il2x_i32 length)
{
	size_t elementSize;
	if (source->object.type != destination->object.type) return 0;

	elementSize = source->object.type->elementSize;
	memmove(
		IL2X_ARRAY_DATA(il2x_u8, destination) + (size_t)destinationIndex * elementSize,
		IL2X_ARRAY_DATA(il2x_u8, source) + (size_t)sourceIndex * elementSize,
		(size_t)length * elementSize);
	return 1;
}

void il2x_array_clear(il2x_array* array, il2x_i32 index, il2x_i32 length)
{
	size_t elementSize = array->object.type->elementSize;
	memset(IL2X_ARRAY_DATA(il2x_u8, array) + (size_t)index * elementSize, 0, (size_t)length * elementSize);
}
