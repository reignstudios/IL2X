/*
 * IL2X reflection support. See il2x_reflection.h.
 */
#include "il2x_reflection.h"
#include "il2x_gc.h"
#if defined(IL2X_DYNAMIC_CASTS)
#include "il2x_dynamic_cast.h"
#endif

/* ---- the System.Type objects ---- */

/*
 * An open addressing hash table from type description to Type object. The keys point to constant data of the
 * program and are kept in memory the collector does not scan; the objects are kept alive by the value array.
 * Types are never removed, so a slot that was filled once stays filled.
 */
typedef struct il2x_type_table
{
	const il2x_type** keys;
	il2x_object** values;
	size_t capacity;                /* a power of two, or 0 before the first object */
	size_t count;
} il2x_type_table;

static il2x_type_table il2x_type_objects;
static il2x_bool il2x_type_objects_rooted;

/*
 * Grow allocates new keys/values blocks before they are installed in il2x_type_objects. Those
 * payloads live only in C locals until then, and PortableGC does not scan C stacks — under
 * --gc-stress the second alloc would sweep the first. Hold them here as explicit roots.
 */
static void* il2x_type_grow_hold[2];
static il2x_bool il2x_type_grow_hold_rooted;

#if defined(IL2X_THREADS)
static il2x_mutex il2x_type_objects_lock = IL2X_MUTEX_INIT;
#define IL2X_TYPE_OBJECTS_LOCK() il2x_mutex_lock(&il2x_type_objects_lock)
#define IL2X_TYPE_OBJECTS_UNLOCK() il2x_mutex_unlock(&il2x_type_objects_lock)
#else
#define IL2X_TYPE_OBJECTS_LOCK()
#define IL2X_TYPE_OBJECTS_UNLOCK()
#endif

static size_t il2x_type_table_slot(const il2x_type_table* table, const il2x_type* type)
{
	/* type descriptions are aligned data: the low bits of the address carry no information */
	size_t address = (size_t)type;
	size_t slot = ((address >> 4) ^ (address >> 13)) & (table->capacity - 1);
	while (table->keys[slot] != 0 && table->keys[slot] != type) slot = (slot + 1) & (table->capacity - 1);
	return slot;
}

/* Returns 0 when there is no memory for a larger table; the table is unchanged then. */
static il2x_bool il2x_type_table_grow(il2x_type_table* table)
{
	il2x_type_table larger;
	size_t i;

	larger.capacity = table->capacity == 0 ? 64 : table->capacity * 2;
	larger.count = table->count;
	if (!il2x_type_grow_hold_rooted)
	{
		il2x_gc_add_roots(il2x_type_grow_hold, il2x_type_grow_hold + 2);
		il2x_type_grow_hold_rooted = 1;
	}
	/* keys: type descriptors are static — atomic. values: Type object slots — refs kind.
	 * Two allocations: grow_hold (add_roots) keeps both alive across the second alloc — C locals alone
	 * are not PortableGC roots (same class of bug as missing IL2X_GC_HOLD in other helpers). */
	larger.keys = (const il2x_type**)il2x_gc_alloc_atomic(larger.capacity * sizeof(const il2x_type*));
	if (larger.keys == 0) return 0;
	il2x_type_grow_hold[0] = (void*)larger.keys;
	larger.values = (il2x_object**)il2x_gc_alloc_refs(larger.capacity * sizeof(il2x_object*));
	if (larger.values == 0)
	{
		il2x_type_grow_hold[0] = 0;
#if defined(IL2X_PORTABLE_GC)
		/* Defined removal: keys stay unmarked and will be swept; drop the alloc retain. */
		il2x_gc_publish(0, 0, (void*)larger.keys);
#endif
		return 0;
	}
	il2x_type_grow_hold[1] = (void*)larger.values;

	for (i = 0; i != table->capacity; ++i)
	{
		size_t slot;
		if (table->keys[i] == 0) continue;
		slot = il2x_type_table_slot(&larger, table->keys[i]);
		larger.keys[slot] = table->keys[i];
		larger.values[slot] = table->values[i];
	}
	*table = larger;
	il2x_type_grow_hold[0] = 0;
	il2x_type_grow_hold[1] = 0;
#if defined(IL2X_PORTABLE_GC)
	/* Table (add_roots) now roots both blocks — drop alloc retains so depth stays nesting-bounded. */
	il2x_gc_publish(0, 0, (void*)larger.keys);
	il2x_gc_publish(0, 0, (void*)larger.values);
#endif
	return 1;
}

il2x_object* il2x_type_object_get(const il2x_type* type)
{
	il2x_object* result = 0;
	IL2X_TYPE_OBJECTS_LOCK();
	if (il2x_type_objects.capacity != 0) result = il2x_type_objects.values[il2x_type_table_slot(&il2x_type_objects, type)];
	IL2X_TYPE_OBJECTS_UNLOCK();
	return result;
}

il2x_object* il2x_type_object_add(const il2x_type* type, il2x_object* object)
{
	size_t slot;
	il2x_bool failed = 0;

	IL2X_TYPE_OBJECTS_LOCK();
	if (!il2x_type_objects_rooted)
	{
		il2x_gc_add_roots(&il2x_type_objects, &il2x_type_objects + 1);
		il2x_type_objects_rooted = 1;
	}

	/* at most half full, so searches stay short */
	if (il2x_type_objects.count * 2 >= il2x_type_objects.capacity) failed = (il2x_bool)!il2x_type_table_grow(&il2x_type_objects);
	if (!failed)
	{
		slot = il2x_type_table_slot(&il2x_type_objects, type);
		if (il2x_type_objects.keys[slot] == 0)
		{
			il2x_type_objects.keys[slot] = type;
			il2x_type_objects.values[slot] = object;
			++il2x_type_objects.count;
		}
		else
		{
			object = il2x_type_objects.values[slot];
		}
	}
	IL2X_TYPE_OBJECTS_UNLOCK();

	/* thrown after the lock is released */
	if (failed) il2x_throw_out_of_memory();
	return object;
}

/* ---- type descriptions ---- */

const char* il2x_type_name(const il2x_type* type)
{
	return type->name != 0 ? type->name : "";
}

il2x_u32 il2x_type_flags(const il2x_type* type)
{
	return type->flags;
}

const il2x_type* il2x_type_base(const il2x_type* type)
{
	return type->baseType;
}

const il2x_type* il2x_type_element(const il2x_type* type)
{
	return type->elementType;
}

il2x_i32 il2x_type_value_size(const il2x_type* type)
{
	return type->info != 0 ? (il2x_i32)type->info->valueSize : 0;
}

il2x_i32 il2x_type_field_count(const il2x_type* type)
{
	return type->info != 0 ? (il2x_i32)type->info->fieldCount : 0;
}

const char* il2x_type_field_name(const il2x_type* type, il2x_i32 index)
{
	return type->info->fields[index].name;
}

const il2x_type* il2x_type_field_type(const il2x_type* type, il2x_i32 index)
{
	return type->info->fields[index].type;
}

il2x_u32 il2x_type_field_flags(const il2x_type* type, il2x_i32 index)
{
	return type->info->fields[index].flags;
}

void* il2x_type_delegate_factory(const il2x_type* type)
{
	return type->info != 0 ? (void*)type->info->delegateFactory : 0;
}

il2x_fnptr il2x_type_initializer(const il2x_type* type)
{
	return type->info != 0 ? type->info->initializer : 0;
}

il2x_fnptr il2x_type_activator(const il2x_type* type)
{
	return (type->flags & IL2X_TYPE_REFLECTABLE) != 0 ? ((const il2x_type_reflection*)type->info)->activator : 0;
}

il2x_object* il2x_type_new_uninitialized(const il2x_type* type)
{
	return (type->flags & IL2X_TYPE_CREATED) != 0 ? il2x_new_object(type) : 0;
}

const char* il2x_type_guid(const il2x_type* type)
{
	return type->info != 0 ? type->info->guid : 0;
}

il2x_u32 il2x_type_flags_with_sealed(const il2x_type* type)
{
	return type->flags;
}

il2x_i32 il2x_type_interface_count(const il2x_type* type)
{
	/* an empty entry ends the interfaces the type implements; behind it are those it can be used through by variance */
	il2x_u32 count = 0;
	while (count != type->interfaceCount && type->interfaces[count].interfaceType != 0) ++count;
	return (il2x_i32)count;
}

const il2x_type* il2x_type_interface(const il2x_type* type, il2x_i32 index)
{
	return type->interfaces[index].interfaceType;
}

il2x_bool il2x_type_is_assignable(const il2x_type* target, const il2x_type* type)
{
	return il2x_type_is_a(type, target);
}

#if defined(IL2X_DYNAMIC_CASTS)
il2x_bool il2x_type_is_instance(const il2x_type* target, il2x_object* object)
{
	if (il2x_type_is_a(object->type, target)) return 1;
	if ((target->flags & IL2X_TYPE_INTERFACE) != 0 && (object->type->flags & IL2X_TYPE_DYNAMIC) != 0)
		return il2x_dynamic_cast_is_implemented(object, target, 0);
	return 0;
}
#endif

/* ---- enums ---- */

il2x_i32 il2x_type_enum_count(const il2x_type* type)
{
	return type->info != 0 ? (il2x_i32)type->info->enumCount : 0;
}

const char* il2x_type_enum_name(const il2x_type* type, il2x_i32 index)
{
	return type->info->enumNames[index];
}

il2x_i64 il2x_type_enum_value(const il2x_type* type, il2x_i32 index)
{
	return type->info->enumValues[index];
}

il2x_u32 il2x_type_enum_flags(const il2x_type* type)
{
	return type->info != 0 ? type->info->enumFlags : 0;
}

il2x_i64 il2x_boxed_integer_value(il2x_object* boxed, il2x_bool isSigned)
{
	const il2x_type_info* info = boxed->type->info;
	const il2x_u8* bytes;
	il2x_i8 i8;
	il2x_u8 u8;
	il2x_i16 i16;
	il2x_u16 u16;
	il2x_i32 i32;
	il2x_u32 u32;
	il2x_i64 i64;

	if (info == 0) return 0;
	bytes = (const il2x_u8*)boxed + info->valueOffset;

	/* copied out: reads the bytes whatever the byte order, and never through a pointer of another type */
	switch (info->valueSize)
	{
		case 1:
			if (isSigned) { memcpy(&i8, bytes, 1); return i8; }
			memcpy(&u8, bytes, 1);
			return u8;
		case 2:
			if (isSigned) { memcpy(&i16, bytes, 2); return i16; }
			memcpy(&u16, bytes, 2);
			return u16;
		case 4:
			if (isSigned) { memcpy(&i32, bytes, 4); return i32; }
			memcpy(&u32, bytes, 4);
			return (il2x_i64)u32;
		case 8:
			memcpy(&i64, bytes, 8);
			return i64;
		default:
			return 0;
	}
}

il2x_object* il2x_box_bytes(const il2x_type* type, const void* value, il2x_i32 size)
{
	const il2x_type_info* info = type->info;
	il2x_object* box;

	if (info == 0 || (type->flags & IL2X_TYPE_VALUE_TYPE) == 0 || info->valueSize != (il2x_u32)size) il2x_throw_invalid_cast();
	if (type->vtable == 0) return 0;
	box = il2x_new_object(type);
	memcpy((il2x_u8*)box + info->valueOffset, value, (size_t)size);
	return box;
}

void* il2x_boxed_value(il2x_object* boxed)
{
	const il2x_type_info* info = boxed->type->info;
	if (info == 0 || (boxed->type->flags & IL2X_TYPE_VALUE_TYPE) == 0) return 0;
	return (il2x_u8*)boxed + info->valueOffset;
}

/* ---- elements of arrays as objects ---- */

/* The description of a value type that can be boxed here: it tells the size of a value and where it is in a box. */
static il2x_bool il2x_has_value_info(const il2x_type* type)
{
	return type != 0 && type->info != 0 && type->info->valueSize != 0;
}

il2x_bool il2x_array_has_values(il2x_array* array)
{
	const il2x_type* elementType = array->object.type->elementType;
	if (elementType == 0) return 0;
	if ((elementType->flags & IL2X_TYPE_VALUE_TYPE) == 0) return 1;
	if ((elementType->flags & IL2X_TYPE_NULLABLE) != 0) return il2x_has_value_info(elementType->elementType);
	return il2x_has_value_info(elementType);
}

il2x_object* il2x_array_get_value(il2x_array* array, il2x_i32 position, il2x_i32* unboxable)
{
	const il2x_type* arrayType = array->object.type;
	const il2x_type* elementType = arrayType->elementType;
	const il2x_u8* element = IL2X_ARRAY_ELEMENTS(array) + (size_t)position * arrayType->elementSize;
	il2x_object* box;

	if ((elementType->flags & IL2X_TYPE_VALUE_TYPE) == 0) return *(il2x_object* const*)element;

	if ((elementType->flags & IL2X_TYPE_NULLABLE) != 0)
	{
		/* a Nullable<T> is a flag and behind it, at the end, the T */
		const il2x_type* underlying = elementType->elementType;
		il2x_u32 size = underlying->info->valueSize;
		if (*(const il2x_bool*)element == 0) return 0;
		box = il2x_box_bytes(underlying, element + (arrayType->elementSize - size), (il2x_i32)size);
	}
	else
	{
		box = il2x_box_bytes(elementType, element, (il2x_i32)elementType->info->valueSize);
	}

	/* no object and no null element either: a value of a type the program has no objects of */
	if (box == 0) *unboxable = 1;
	return box;
}

il2x_bool il2x_array_set_value(il2x_array* array, il2x_i32 position, il2x_object* value)
{
	const il2x_type* arrayType = array->object.type;
	const il2x_type* elementType = arrayType->elementType;
	il2x_u8* element = IL2X_ARRAY_ELEMENTS(array) + (size_t)position * arrayType->elementSize;

	if ((elementType->flags & IL2X_TYPE_VALUE_TYPE) == 0)
	{
		if (value != 0 && !il2x_type_is_a(value->type, elementType)) return 0;
		*(il2x_object**)element = value;
		return 1;
	}

	if (value == 0)
	{
		memset(element, 0, arrayType->elementSize);
		return 1;
	}

	if ((elementType->flags & IL2X_TYPE_NULLABLE) != 0)
	{
		const il2x_type* underlying = elementType->elementType;
		il2x_u32 size = underlying->info->valueSize;
		if (value->type != underlying) return 0;
		memset(element, 0, arrayType->elementSize);
		*(il2x_bool*)element = 1;
		memcpy(element + (arrayType->elementSize - size), (const il2x_u8*)value + underlying->info->valueOffset, size);
		return 1;
	}

	if (value->type != elementType) return 0;
	memcpy(element, (const il2x_u8*)value + elementType->info->valueOffset, elementType->info->valueSize);
	return 1;
}
