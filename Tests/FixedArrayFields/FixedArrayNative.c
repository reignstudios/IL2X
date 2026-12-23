/*
 * The native code of the FixedArrayFields test: functions that take structures with arrays inside them.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project), so the test runs on targets that cannot load a library
 * too. For the expected output the same file is built as a DLL, which the program loads when it runs on .NET:
 *   cl /LD /DFIXED_ARRAY_NATIVE_DLL FixedArrayNative.c
 */
#include <stddef.h>
#include <string.h>

#if defined(FIXED_ARRAY_NATIVE_DLL)
#define FIXED_ARRAY_API __declspec(dllexport)
#else
#define FIXED_ARRAY_API
#endif

typedef struct fixed_rectangle
{
	int left;
	int top;
	int right;
	int bottom;
} fixed_rectangle;

/* 'bool' is marshalled as a 32 bit integer */
typedef struct fixed_paint
{
	void* handle;
	int erase;
	fixed_rectangle area;
	int restore;
	int update;
	unsigned char reserved[32];
} fixed_paint;

typedef struct fixed_sizes
{
	fixed_rectangle rectangles[3];
	void* position;
} fixed_sizes;

FIXED_ARRAY_API size_t fixed_paint_size(void)
{
	return sizeof(fixed_paint);
}

FIXED_ARRAY_API void fixed_paint_copy(fixed_paint* destination, const fixed_paint* source)
{
	memcpy(destination, source, sizeof(fixed_paint));
}

/* Changes what it was given and says what it found there. */
FIXED_ARRAY_API int fixed_paint_turn(fixed_paint* paint)
{
	int i;
	int sum = paint->area.left + paint->area.top + paint->area.right + paint->area.bottom;
	for (i = 0; i != 16; ++i)
	{
		unsigned char first = paint->reserved[i];
		paint->reserved[i] = paint->reserved[31 - i];
		paint->reserved[31 - i] = first;
	}
	for (i = 0; i != 32; ++i) sum += paint->reserved[i];
	paint->erase = !paint->erase;
	paint->restore = !paint->restore;
	return sum;
}

FIXED_ARRAY_API void fixed_sizes_copy(void* destination, const fixed_sizes* source)
{
	memcpy(destination, source, sizeof(fixed_sizes));
}

FIXED_ARRAY_API int fixed_sizes_sum(const fixed_sizes* sizes)
{
	int i;
	int sum = 0;
	for (i = 0; i != 3; ++i)
	{
		sum += sizes->rectangles[i].left + sizes->rectangles[i].top + sizes->rectangles[i].right + sizes->rectangles[i].bottom;
	}
	return sum;
}

/*
 * The structure itself. On Windows x64 a structure of this size is passed as the address of a copy, so the
 * function above took it too; the System V rules of Linux and macOS on x64 put the copy on the stack.
 */
FIXED_ARRAY_API int fixed_sizes_sum_value(fixed_sizes sizes)
{
	return fixed_sizes_sum(&sizes);
}
