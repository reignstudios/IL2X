/*
 * The native code of the ComDataTypes test: it plays the part of OLE data transfer (the clipboard, drag and
 * drop), which hands out data in the structures FORMATETC and STGMEDIUM and describes files with FILETIME.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project), so the test runs on targets that cannot load a library
 * too. For the expected output the same file is built as a DLL, which the program loads when it runs on .NET:
 *   cl /LD /DDATA_NATIVE_DLL DataNative.c
 */
#include <stddef.h>
#include <stdlib.h>
#include <string.h>

#if defined(DATA_NATIVE_DLL)
#define DATA_API __declspec(dllexport)
#else
#define DATA_API
#endif

/* the values of TYMED and DVASPECT */
#define DATA_TYMED_HGLOBAL 1
#define DATA_TYMED_FILE 2
#define DATA_TYMED_ISTREAM 4
#define DATA_ASPECT_CONTENT 1
#define DATA_ASPECT_ICON 4

#define DATA_OK 0
#define DATA_NO_FORMAT ((int)0x80040064) /* DV_E_FORMATETC */
#define DATA_NO_TYMED ((int)0x80040069)  /* DV_E_TYMED */
#define DATA_NO_ASPECT ((int)0x8004006B) /* DV_E_DVASPECT */

typedef struct data_format
{
	unsigned short format;
	void* device;
	unsigned int aspect;
	int index;
	unsigned int tymed;
} data_format;

typedef struct data_medium
{
	unsigned int tymed;
	void* data;
	void* release;
} data_medium;

typedef struct data_time
{
	unsigned int low;
	unsigned int high;
} data_time;

typedef struct data_file
{
	unsigned int attributes;
	data_time created;
	data_time accessed;
	data_time written;
	unsigned int size_high;
	unsigned int size_low;
} data_file;

/* the formats the object offers: 13 is CF_UNICODETEXT, 15 is CF_HDROP */
static const data_format data_formats[3] =
{
	{ 13, NULL, DATA_ASPECT_CONTENT, -1, DATA_TYMED_HGLOBAL },
	{ 15, NULL, DATA_ASPECT_CONTENT, -1, DATA_TYMED_HGLOBAL | DATA_TYMED_FILE },
	{ 49161, NULL, DATA_ASPECT_CONTENT | DATA_ASPECT_ICON, 2, DATA_TYMED_ISTREAM }
};

static int data_handed_out;

DATA_API size_t data_format_size(void)
{
	return sizeof(data_format);
}

DATA_API size_t data_medium_size(void)
{
	return sizeof(data_medium);
}

DATA_API int data_next_format(int index, data_format* format)
{
	if (index < 0 || index >= 3) return 1; /* S_FALSE: no more formats */
	*format = data_formats[index];
	return DATA_OK;
}

DATA_API int data_query(const data_format* format)
{
	int i;
	for (i = 0; i != 3; ++i)
	{
		if (data_formats[i].format != format->format) continue;
		if ((data_formats[i].aspect & format->aspect) == 0) return DATA_NO_ASPECT;
		if ((data_formats[i].tymed & format->tymed) == 0) return DATA_NO_TYMED;
		return DATA_OK;
	}
	return DATA_NO_FORMAT;
}

/* Hands out the text of the object: UTF-16 with a 0 at its end, in memory the caller gives back with data_release. */
DATA_API int data_get(const data_format* format, data_medium* medium)
{
	static const char text[] = "dragged text";
	unsigned short* chars;
	size_t i;
	int result = data_query(format);

	medium->tymed = 0;
	medium->data = NULL;
	medium->release = NULL;
	if (result != DATA_OK) return result;
	if (format->format != 13) return DATA_NO_FORMAT;

	chars = (unsigned short*)malloc(sizeof(text) * sizeof(unsigned short));
	if (chars == NULL) return (int)0x8007000E;
	for (i = 0; i != sizeof(text); ++i) chars[i] = (unsigned short)text[i];

	medium->tymed = DATA_TYMED_HGLOBAL;
	medium->data = chars;
	++data_handed_out;
	return DATA_OK;
}

/* like ReleaseStgMedium: frees what the medium holds and empties it */
DATA_API void data_release(data_medium* medium)
{
	if (medium->tymed == DATA_TYMED_HGLOBAL && medium->data != NULL)
	{
		free(medium->data);
		--data_handed_out;
	}
	medium->tymed = 0;
	medium->data = NULL;
	medium->release = NULL;
}

DATA_API int data_outstanding(void)
{
	return data_handed_out;
}

/* enumerations passed and returned by value */
DATA_API unsigned int data_tymed_for(unsigned int aspect)
{
	return aspect == DATA_ASPECT_ICON ? DATA_TYMED_ISTREAM : DATA_TYMED_HGLOBAL | DATA_TYMED_FILE;
}

/* a time passed by value: the halves put together, in seconds since January 1, 1601 */
DATA_API double data_seconds(data_time time)
{
	return (time.high * 4294967296.0 + time.low) / 10000000.0;
}

/* a file as a FILEDESCRIPTOR has it; the times are January 1 2001, July 4 2010 12:30 and December 31 2024 23:59:59 (UTC) */
DATA_API void data_describe(data_file* file)
{
	file->attributes = 0x20;
	file->created.low = 0xC89DC000u;
	file->created.high = 0x01C07385u;
	file->accessed.low = 0x9E871400u;
	file->accessed.high = 0x01CB1B74u;
	file->written.low = 0x1921A980u;
	file->written.high = 0x01DB5BE0u;
	file->size_high = 1;
	file->size_low = 2;
}

/* the same the other way: the time one day later */
DATA_API data_time data_day_after(data_time time)
{
	/* a day is 864000000000 steps of 100 nanoseconds: 0xC9 * 2^32 + 0x2A69C000 */
	data_time result;
	result.low = time.low + 0x2A69C000u;
	result.high = time.high + 0xC9u + (result.low < time.low ? 1u : 0u);
	return result;
}
