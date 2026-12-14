/*
 * The native code of the NativeLibrary test.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project), where the P/Invoke methods of the test are bound to these
 * functions by the linker (the DirectPInvoke item).
 *
 * For the expected output the same file is built as a DLL, which the program loads when it runs on .NET:
 *   cl /LD /DSUITE_NATIVE_DLL SuiteNative.c
 */
#include <stddef.h>
#include <stdlib.h>
#include <string.h>
#include <errno.h>

#if defined(SUITE_NATIVE_DLL)
#define SUITE_API __declspec(dllexport)
#else
#define SUITE_API
#endif

#if defined(_WIN32)
__declspec(dllimport) void __stdcall SetLastError(unsigned long code);
#endif

/* a UTF-16 code unit: what a char of .NET is in native code on every system */
typedef unsigned short suite_char16;

typedef struct suite_point
{
	int x;
	int y;
} suite_point;

/* 24 bytes: value 0, flag 8, code 10, count 12, tag 16 (4 characters of text), 20 bytes used */
typedef struct suite_record
{
	double value;
	unsigned char flag;
	short code;
	int count;
	char tag[4];
} suite_record;

typedef struct suite_stream
{
	int next;
} suite_stream;

typedef int (*suite_unary)(int value);
typedef int (*suite_combine)(int total, int value);
typedef void (*suite_receive)(const suite_char16* text, int length);
typedef int (*suite_use)(suite_unary function, int value);
typedef suite_unary (*suite_provide)(void);

static int suite_counter;
static int suite_open_streams;

/* ---- values that need no conversion ---- */

SUITE_API int suite_add(int left, int right)
{
	return left + right;
}

SUITE_API double suite_scale(double value, float factor)
{
	return value * factor;
}

SUITE_API long long suite_multiply(long long left, int right)
{
	return left * right;
}

/* state of the library: the same for every method that is bound to it */
SUITE_API int suite_next(void)
{
	return ++suite_counter;
}

SUITE_API void suite_divide(int numerator, int denominator, int* quotient, int* remainder)
{
	*quotient = numerator / denominator;
	*remainder = numerator % denominator;
}

SUITE_API int suite_swap(int* left, int* right)
{
	int value = *left;
	*left = *right;
	*right = value;
	return *left - *right;
}

/* ---- bool: four bytes by default, one byte where the method says so ---- */

SUITE_API int suite_is_even(int value)
{
	return value % 2 == 0;
}

SUITE_API int suite_flags(int wide, unsigned char narrow)
{
	return wide * 10 + narrow;
}

SUITE_API unsigned char suite_not(unsigned char flag)
{
	return (unsigned char)(flag == 0);
}

/* ---- text ---- */

SUITE_API int suite_utf16_length(const suite_char16* text)
{
	int length = 0;
	if (text == NULL) return -1;
	while (text[length] != 0) ++length;
	return length;
}

SUITE_API int suite_utf16_last(const suite_char16* text)
{
	int length = suite_utf16_length(text);
	return length > 0 ? text[length - 1] : 0;
}

SUITE_API int suite_utf8_length(const char* text)
{
	return text == NULL ? -1 : (int)strlen(text);
}

SUITE_API int suite_utf8_last(const char* text)
{
	int length = suite_utf8_length(text);
	return length > 0 ? (unsigned char)text[length - 1] : 0;
}

/* writes the text in upper case (letters of ASCII) to a buffer of the caller; returns its length */
SUITE_API int suite_utf16_upper(const suite_char16* text, suite_char16* buffer, int capacity)
{
	int length = 0;
	while (text[length] != 0 && length < capacity - 1)
	{
		suite_char16 unit = text[length];
		buffer[length] = (suite_char16)(unit >= 'a' && unit <= 'z' ? unit - 'a' + 'A' : unit);
		++length;
	}
	buffer[length] = 0;
	return length;
}

/* text the library owns */
SUITE_API const char* suite_name(void)
{
	return "suite native";
}

SUITE_API int suite_total_length(const char** texts, int count)
{
	int total = 0;
	int i;
	if (texts == NULL) return -1;
	for (i = 0; i < count; ++i) total += texts[i] == NULL ? 100 : (int)strlen(texts[i]);
	return total;
}

/* ---- arrays ---- */

SUITE_API int suite_sum(const int* values, int count)
{
	int total = 0;
	int i;
	for (i = 0; i < count; ++i) total += values[i];
	return total;
}

SUITE_API void suite_fill(int* values, int count, int first)
{
	int i;
	for (i = 0; i < count; ++i) values[i] = first + i;
}

SUITE_API int suite_count_set(const unsigned char* flags, int count)
{
	int total = 0;
	int i;
	for (i = 0; i < count; ++i) total += flags[i] != 0;
	return total;
}

/* ---- arrays whose elements are not what they are in the program ---- */

/* bool as BOOL: 32 bits each. No array is not the same as an empty one. */
SUITE_API int suite_count_true(const int* flags, int count)
{
	int total = 0;
	int i;
	if (flags == NULL) return -1;
	for (i = 0; i < count; ++i) total += flags[i] != 0;
	return total;
}

/* bool as VARIANT_BOOL: 16 bits each, and true is -1 */
SUITE_API int suite_count_variant(const short* flags, int count)
{
	int total = 0;
	int i;
	for (i = 0; i < count; ++i) total += flags[i] == -1;
	return total;
}

SUITE_API void suite_invert(int* flags, int count)
{
	int i;
	for (i = 0; i < count; ++i) flags[i] = flags[i] == 0 ? 5 : 0;
}

/* sets every other flag; returns how many were set before */
SUITE_API int suite_first_flags(int* flags, int count)
{
	int before = 0;
	int i;
	for (i = 0; i < count; ++i)
	{
		before += flags[i] != 0;
		flags[i] = i % 2 == 0;
	}
	return before;
}

SUITE_API int suite_total_length16(const suite_char16** texts, int count)
{
	int total = 0;
	int i;
	for (i = 0; i < count; ++i) total += texts[i] == NULL ? 100 : suite_utf16_length(texts[i]);
	return total;
}

/* changes the texts where they are (letters of ASCII) */
SUITE_API void suite_upper_texts(char** texts, int count)
{
	int i;
	for (i = 0; i < count; ++i)
	{
		char* text = texts[i];
		if (text == NULL) continue;
		for (; *text != 0; ++text)
		{
			if (*text >= 'a' && *text <= 'z') *text = (char)(*text - 'a' + 'A');
		}
	}
}

SUITE_API void suite_upper_texts16(suite_char16** texts, int count)
{
	int i;
	for (i = 0; i < count; ++i)
	{
		suite_char16* text = texts[i];
		if (text == NULL) continue;
		for (; *text != 0; ++text)
		{
			if (*text >= 'a' && *text <= 'z') *text = (suite_char16)(*text - 'a' + 'A');
		}
	}
}

/* characters of one byte each; returns how many were changed */
SUITE_API int suite_upper_chars(char* chars, int count)
{
	int changed = 0;
	int i;
	for (i = 0; i < count; ++i)
	{
		if (chars[i] >= 'a' && chars[i] <= 'z')
		{
			chars[i] = (char)(chars[i] - 'a' + 'A');
			++changed;
		}
	}
	return changed;
}

/* ---- structures ---- */

SUITE_API suite_point suite_make_point(int x, int y)
{
	suite_point point;
	point.x = x;
	point.y = y;
	return point;
}

SUITE_API int suite_manhattan(suite_point point)
{
	return abs(point.x) + abs(point.y);
}

SUITE_API void suite_move(suite_point* point, int dx, int dy)
{
	point->x += dx;
	point->y += dy;
}

SUITE_API double suite_record_total(const suite_record* record)
{
	return record->value + record->flag * 1000 + record->code + record->count + (int)strlen(record->tag);
}

SUITE_API void suite_record_next(suite_record* record)
{
	record->value += 0.5;
	record->flag = (unsigned char)(record->flag == 0);
	record->code = (short)(record->code + 1);
	record->count *= 2;
	record->tag[0] = 'Z';
}

/* ---- functions of the program, called from here ---- */

static int suite_double(int value)
{
	return value * 2;
}

SUITE_API int suite_apply(suite_unary function, int value)
{
	return function(value) + 1;
}

SUITE_API int suite_accumulate(const int* values, int count, suite_combine combine)
{
	int total = 0;
	int i;
	for (i = 0; i < count; ++i) total = combine(total, values[i]);
	return total;
}

/* a function of the library for the program to call */
SUITE_API suite_unary suite_doubler(void)
{
	return suite_double;
}

/* the same function, or none: for a method that declares the result as a delegate */
SUITE_API suite_unary suite_pick(int which)
{
	return which == 0 ? NULL : suite_double;
}

SUITE_API void suite_pick_out(int which, suite_unary* function)
{
	*function = which == 0 ? NULL : suite_double;
}

/* a function goes in and comes back: one of the program or one of the library */
SUITE_API suite_unary suite_same(suite_unary function)
{
	return function;
}

/* a function of the library as an argument of a function of the program */
SUITE_API int suite_with_doubler(suite_use use, int value)
{
	return use(suite_double, value);
}

/* a function of the program that returns the function to call */
SUITE_API int suite_ask(suite_provide provide, int value)
{
	suite_unary function = provide();
	return function == NULL ? -1 : function(value);
}

/* hands the decimal digits of a number to the program as UTF-16 text */
SUITE_API void suite_describe(int value, suite_receive receive)
{
	suite_char16 text[16];
	suite_char16 digits[12];
	int count = 0;
	int length = 0;

	text[length++] = '#';
	do
	{
		digits[count++] = (suite_char16)('0' + value % 10);
		value /= 10;
	}
	while (value != 0);
	while (count != 0) text[length++] = digits[--count];
	text[length] = 0;
	receive(text, length);
}

/* ---- the error code of the system ---- */

SUITE_API int suite_fail(int code)
{
#if defined(_WIN32)
	SetLastError((unsigned long)code);
#else
	errno = code;
#endif
	return -1;
}

/* ---- handles ---- */

SUITE_API suite_stream* suite_open(int first)
{
	suite_stream* stream = (suite_stream*)malloc(sizeof(suite_stream));
	if (stream == NULL) return NULL;
	stream->next = first;
	++suite_open_streams;
	return stream;
}

SUITE_API int suite_create(int first, suite_stream** stream)
{
	*stream = first < 0 ? NULL : suite_open(first);
	return *stream != NULL;
}

SUITE_API int suite_read(suite_stream* stream)
{
	return stream->next++;
}

SUITE_API int suite_close(suite_stream* stream)
{
	free(stream);
	return --suite_open_streams;
}

SUITE_API int suite_open_count(void)
{
	return suite_open_streams;
}

/*
 * Opens another stream in place of the given one, which is closed; a negative number leaves the stream as it
 * is. The new stream is opened first, so that it is never at the address of the old one: a handle that
 * changed is how the caller knows there is a new stream.
 */
SUITE_API int suite_reopen(suite_stream** stream, int first)
{
	suite_stream* opened;
	if (first < 0) return 0;

	opened = suite_open(first);
	suite_close(*stream);
	*stream = opened;
	return 1;
}
