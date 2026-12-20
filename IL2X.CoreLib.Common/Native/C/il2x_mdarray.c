#include "il2x_mdarray.h"

il2x_array* il2x_new_mdarray(const il2x_type* arrayType, const il2x_i32* lengths)
{
	il2x_array* array;
	il2x_i32* arrayLengths;
	il2x_i32 rank = IL2X_TYPE_RANK(arrayType);
	il2x_i32 dimension;
	unsigned long count = 1; /* at least 32 bits */
	size_t maxCount;
	int tooLong = 0;

	/*
	 * The dimensions are looked at in order, like .NET does: a negative length is an OverflowException, and
	 * a number of elements that does not fit in 32 bits an OutOfMemoryException. The product is checked before
	 * every multiplication, so it never overflows.
	 */
	for (dimension = 0; dimension != rank; ++dimension)
	{
		unsigned long length;
		if (lengths[dimension] < 0) il2x_throw_overflow();
		length = (unsigned long)lengths[dimension];
		if (length > 0x7FFFFFC7UL) tooLong = 1; /* the longest dimension .NET allows, also when the array has no elements */
		if (length != 0 && count > 0xFFFFFFFFUL / length) il2x_throw_out_of_memory();
		count *= length;
	}
	if (tooLong) il2x_throw_out_of_memory();

	/* the number of elements is limited to what fits in the header and what can be allocated without overflowing size_t */
	maxCount = ((size_t)-1 - arrayType->size) / (arrayType->elementSize != 0 ? arrayType->elementSize : 1);
	if (maxCount > 0x7FFFFFFF) maxCount = 0x7FFFFFFF;
	if (count > maxCount) il2x_throw_out_of_memory();

	array = (il2x_array*)il2x_allocate(
		arrayType->size + (size_t)count * arrayType->elementSize,
		(arrayType->flags & IL2X_TYPE_NO_REFERENCES) != 0);
	array->object.type = arrayType;
	array->length = (il2x_i32)count;

	arrayLengths = IL2X_MDARRAY_LENGTHS(array);
	for (dimension = 0; dimension != rank; ++dimension) arrayLengths[dimension] = lengths[dimension];
	return array;
}

il2x_i32 il2x_array_rank(il2x_array* array)
{
	return IL2X_TYPE_RANK(array->object.type);
}

il2x_i32 il2x_array_dimension_length(il2x_array* array, il2x_i32 dimension)
{
	const il2x_type* type = array->object.type;

	/* T[] has no lengths of dimensions */
	if ((type->flags & IL2X_TYPE_RANK_MASK) == 0) return dimension == 0 ? array->length : -1;

	if (dimension < 0 || dimension >= IL2X_TYPE_RANK(type)) return -1;
	return IL2X_MDARRAY_LENGTH(array, dimension);
}
