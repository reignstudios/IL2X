/*
 * IL2X multi-dimensional arrays (T[,], T[,,], ...). Only linked into programs that use one.
 *
 * Layout of an array of rank dimensions:
 *
 *   il2x_array_header            the header of every array; length is the number of all elements
 *   il2x_i32 lengths[rank]       the length of every dimension, padded to a multiple of the header size
 *   elements                     in row major order (the last index varies fastest), aligned like the
 *                                elements of a single dimensional array
 *
 * The description of the array type (il2x_type) has the offset of the elements as its size and the number of
 * dimensions in its flags, see IL2X_ARRAY_ELEMENTS in il2x_runtime.h. That is all the functions that work on
 * arrays of any kind (copy, clone, clear, pinning) need to know.
 *
 * Deviation from .NET: every dimension starts at index 0. Arrays with other lower bounds cannot be created.
 */
#ifndef IL2X_MDARRAY_H
#define IL2X_MDARRAY_H

#include "il2x_platform.h"
#include "il2x_runtime.h"

/* The flag of an array type that says how many dimensions it has; single dimensional arrays (T[]) have none. */
#define IL2X_TYPE_ARRAY_RANK(rank) ((il2x_u32)(rank) << IL2X_TYPE_RANK_SHIFT)

/* Number of dimensions of an array type: 1 for T[]. */
#define IL2X_TYPE_RANK(type) \
	(((type)->flags & IL2X_TYPE_RANK_MASK) != 0 ? (il2x_i32)(((type)->flags & IL2X_TYPE_RANK_MASK) >> IL2X_TYPE_RANK_SHIFT) : 1)

/* Bytes the lengths of the dimensions take: whole headers, so that the elements behind them are aligned. */
#define IL2X_MDARRAY_LENGTHS_SIZE(rank) \
	(((rank) * sizeof(il2x_i32) + sizeof(il2x_array_header) - 1) / sizeof(il2x_array_header) * sizeof(il2x_array_header))

/* Offset of the first element in an array of rank dimensions. */
#define IL2X_MDARRAY_DATA_OFFSET(rank) (sizeof(il2x_array_header) + IL2X_MDARRAY_LENGTHS_SIZE(rank))

/* The lengths of the dimensions of a multi-dimensional array, and one of them. */
#define IL2X_MDARRAY_LENGTHS(array) IL2X_ARRAY_DATA(il2x_i32, array)
#define IL2X_MDARRAY_LENGTH(array, dimension) (IL2X_MDARRAY_LENGTHS(array)[dimension])

/* The elements of a multi-dimensional array whose number of dimensions is known. */
#define IL2X_MDARRAY_DATA(elementType, array, rank) ((elementType*)((il2x_u8*)(array) + IL2X_MDARRAY_DATA_OFFSET(rank)))

/*
 * Checks of an element access. They have no value: generated code puts them in front of the position of the
 * element, separated by comma operators, so they happen in the order .NET performs them and before a length
 * of the array is read:
 *
 *   IL2X_MDARRAY_DATA(T, a, 2)[(IL2X_MDARRAY_NULL_CHECK(a), IL2X_MDARRAY_INDEX_CHECK(a, 0, i),
 *       IL2X_MDARRAY_INDEX_CHECK(a, 1, j), (il2x_native_int)i * IL2X_MDARRAY_LENGTH(a, 1) + (il2x_native_int)j)]
 *
 * The operands are evaluated more than once, the compiler only passes side effect free operands.
 */
#define IL2X_MDARRAY_NULL_CHECK(array) ((array) != 0 ? (void)0 : il2x_throw_null_reference())

#define IL2X_MDARRAY_INDEX_CHECK(array, dimension, index) \
	((il2x_native_uint)(index) < (il2x_native_uint)IL2X_MDARRAY_LENGTH(array, dimension) ? (void)0 : il2x_throw_index_out_of_range())

/*
 * Creates an array of the multi-dimensional array type with all elements zeroed. lengths has one length per
 * dimension of the type. Throws OverflowException when a length is negative and OutOfMemoryException when
 * the array would have more than 0x7FFFFFFF elements or cannot be allocated.
 */
il2x_array* il2x_new_mdarray(const il2x_type* arrayType, const il2x_i32* lengths);

/* ---- System.Array: these work on arrays of both kinds ---- */

/* Number of dimensions: 1 for T[]. */
il2x_i32 il2x_array_rank(il2x_array* array);

/* Length of a dimension, or -1 when the array has no such dimension. */
il2x_i32 il2x_array_dimension_length(il2x_array* array, il2x_i32 dimension);

#endif
