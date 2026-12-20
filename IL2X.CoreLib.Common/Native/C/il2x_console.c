/*
 * IL2X console support implemented on the C standard I/O library.
 * Text is UTF-8 in both directions, whatever the code page of the terminal is.
 */
#include "il2x_console.h"

#include <stdio.h>

/*
 * In programs with threads the text of one call is written in one piece: the stream is locked for the
 * whole call instead of once per byte, with what the C library of the platform offers for that.
 */
#if !defined(IL2X_THREADS)
#define IL2X_CONSOLE_LOCK(stream)
#define IL2X_CONSOLE_UNLOCK(stream)
#elif defined(_WIN32)
#define IL2X_CONSOLE_LOCK(stream) _lock_file(stream)
#define IL2X_CONSOLE_UNLOCK(stream) _unlock_file(stream)
#elif defined(__native_client__)
/* NaCl newlib has no flockfile; console writes stay unlocked (tests are single-threaded under sel_ldr). */
#define IL2X_CONSOLE_LOCK(stream)
#define IL2X_CONSOLE_UNLOCK(stream)
#else
#define IL2X_CONSOLE_LOCK(stream) flockfile(stream)
#define IL2X_CONSOLE_UNLOCK(stream) funlockfile(stream)
#endif

/*
 * Like the console of .NET, the characters of the program are written as they are. On Windows the stream is
 * binary for the time of a write, so the C library does not write "\r\n" for '\n' (and "\r\r\n" for the
 * "\r\n" that ends a line there); what native code writes with the C library keeps the mode of the stream.
 */
#if defined(_WIN32)

#include <fcntl.h>
#include <io.h>

#define IL2X_CONSOLE_NEWLINE "\r\n"

/* Returns the mode the stream had, -1 when it has no file (a program without a console). */
static int il2x_console_begin(FILE* stream)
{
	int file = _fileno(stream);
	if (file < 0) return -1;
	fflush(stream);
	return _setmode(file, _O_BINARY);
}

static void il2x_console_end(FILE* stream, int mode)
{
	fflush(stream);
	if (mode != -1) _setmode(_fileno(stream), mode);
}

#else

#define IL2X_CONSOLE_NEWLINE "\n"

static int il2x_console_begin(FILE* stream)
{
	(void)stream;
	return 0;
}

static void il2x_console_end(FILE* stream, int mode)
{
	(void)mode;
	fflush(stream);
}

#endif

/* Bytes that are handed to the stream in one piece: an unbuffered stream gets a few large writes. */
#define IL2X_CONSOLE_CHUNK 512

static void il2x_console_put(FILE* stream, const il2x_char* chars, il2x_i32 length)
{
	char bytes[IL2X_CONSOLE_CHUNK];
	size_t used = 0;
	il2x_i32 i = 0;
	while (i < length)
	{
		unsigned long codePoint = chars[i++];

		/* combine surrogate pairs; unpaired surrogates become U+FFFD */
		if (codePoint >= 0xD800UL && codePoint <= 0xDBFFUL && i < length && chars[i] >= 0xDC00 && chars[i] <= 0xDFFF)
		{
			codePoint = 0x10000UL + ((codePoint - 0xD800UL) << 10) + ((unsigned long)chars[i++] - 0xDC00UL);
		}
		else if (codePoint >= 0xD800UL && codePoint <= 0xDFFFUL)
		{
			codePoint = 0xFFFDUL;
		}

		if (used > IL2X_CONSOLE_CHUNK - 4)
		{
			fwrite(bytes, 1, used, stream);
			used = 0;
		}

		if (codePoint < 0x80UL)
		{
			bytes[used++] = (char)codePoint;
		}
		else if (codePoint < 0x800UL)
		{
			bytes[used++] = (char)(0xC0UL | (codePoint >> 6));
			bytes[used++] = (char)(0x80UL | (codePoint & 0x3FUL));
		}
		else if (codePoint < 0x10000UL)
		{
			bytes[used++] = (char)(0xE0UL | (codePoint >> 12));
			bytes[used++] = (char)(0x80UL | ((codePoint >> 6) & 0x3FUL));
			bytes[used++] = (char)(0x80UL | (codePoint & 0x3FUL));
		}
		else
		{
			bytes[used++] = (char)(0xF0UL | (codePoint >> 18));
			bytes[used++] = (char)(0x80UL | ((codePoint >> 12) & 0x3FUL));
			bytes[used++] = (char)(0x80UL | ((codePoint >> 6) & 0x3FUL));
			bytes[used++] = (char)(0x80UL | (codePoint & 0x3FUL));
		}
	}
	if (used != 0) fwrite(bytes, 1, used, stream);
}

void il2x_console_write(const il2x_char* chars, il2x_i32 length)
{
	int mode;
	IL2X_CONSOLE_LOCK(stdout);
	mode = il2x_console_begin(stdout);
	il2x_console_put(stdout, chars, length);
	il2x_console_end(stdout, mode);
	IL2X_CONSOLE_UNLOCK(stdout);
}

void il2x_console_write_line(const il2x_char* chars, il2x_i32 length)
{
	int mode;
	IL2X_CONSOLE_LOCK(stdout);
	mode = il2x_console_begin(stdout);
	il2x_console_put(stdout, chars, length);
	fputs(IL2X_CONSOLE_NEWLINE, stdout);
	il2x_console_end(stdout, mode);
	IL2X_CONSOLE_UNLOCK(stdout);
}

void il2x_console_write_error(const il2x_char* chars, il2x_i32 length)
{
	int mode;
	/* what the program wrote to the standard output so far comes first when both go to the same place */
	fflush(stdout);
	IL2X_CONSOLE_LOCK(stderr);
	mode = il2x_console_begin(stderr);
	il2x_console_put(stderr, chars, length);
	il2x_console_end(stderr, mode);
	IL2X_CONSOLE_UNLOCK(stderr);
}

/* Second half of a character outside the basic multilingual plane, returned by the next read; 0 when there is none. */
static il2x_i32 il2x_console_pending_surrogate = 0;

il2x_i32 il2x_console_read(void)
{
	unsigned long codePoint;
	unsigned long minimum;
	int continuationCount;
	int value;

	if (il2x_console_pending_surrogate != 0)
	{
		il2x_i32 surrogate = il2x_console_pending_surrogate;
		il2x_console_pending_surrogate = 0;
		return surrogate;
	}

	fflush(stdout);
	value = getc(stdin);
	if (value == EOF) return -1;
	if (value < 0x80) return (il2x_i32)value;

	if ((value & 0xE0) == 0xC0) { continuationCount = 1; codePoint = (unsigned long)(value & 0x1F); minimum = 0x80UL; }
	else if ((value & 0xF0) == 0xE0) { continuationCount = 2; codePoint = (unsigned long)(value & 0x0F); minimum = 0x800UL; }
	else if ((value & 0xF8) == 0xF0) { continuationCount = 3; codePoint = (unsigned long)(value & 0x07); minimum = 0x10000UL; }
	else return 0xFFFD;

	while (continuationCount != 0)
	{
		value = getc(stdin);
		if (value == EOF) return 0xFFFD;
		if ((value & 0xC0) != 0x80)
		{
			/* not part of this character: it starts the next one */
			ungetc(value, stdin);
			return 0xFFFD;
		}
		codePoint = (codePoint << 6) | (unsigned long)(value & 0x3F);
		--continuationCount;
	}

	/* overlong encodings, surrogates and values past the end of Unicode are not valid UTF-8 */
	if (codePoint < minimum || codePoint > 0x10FFFFUL || (codePoint >= 0xD800UL && codePoint <= 0xDFFFUL)) return 0xFFFD;
	if (codePoint < 0x10000UL) return (il2x_i32)codePoint;

	codePoint -= 0x10000UL;
	il2x_console_pending_surrogate = (il2x_i32)(0xDC00UL + (codePoint & 0x3FFUL));
	return (il2x_i32)(0xD800UL + (codePoint >> 10));
}

/* ---- terminals ---- */

#if defined(_WIN32)

/* Declared here instead of including <windows.h>, see il2x_time.c. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall GetStdHandle(unsigned long handle);
__declspec(dllimport) int __stdcall GetConsoleMode(void* console, unsigned long* mode);
__declspec(dllimport) int __stdcall GetConsoleScreenBufferInfo(void* console, void* info);
__declspec(dllimport) int __stdcall SetConsoleTextAttribute(void* console, unsigned short attributes);
#endif

static void* il2x_console_handle(il2x_i32 stream)
{
	/* STD_INPUT_HANDLE is -10, STD_OUTPUT_HANDLE -11 and STD_ERROR_HANDLE -12 */
	return GetStdHandle((unsigned long)(-10L - (long)stream));
}

il2x_bool il2x_console_is_redirected(il2x_i32 stream)
{
	unsigned long mode = 0;
	void* handle;
	if (stream < 0 || stream > 2) return 1;
	handle = il2x_console_handle(stream);
	return (il2x_bool)(handle == 0 || !GetConsoleMode(handle, &mode));
}

/* The attributes of the terminal before the program changed them; -1 while they are not known. */
static long il2x_console_default_attributes = -1;

void il2x_console_set_colors(il2x_i32 foreground, il2x_i32 background)
{
	void* handle = il2x_console_handle(1);
	unsigned short info[11]; /* CONSOLE_SCREEN_BUFFER_INFO: 11 words, the attributes are the fifth */
	unsigned long attributes;

	if (il2x_console_is_redirected(1)) return;
	if (!GetConsoleScreenBufferInfo(handle, info)) return;
	if (il2x_console_default_attributes < 0) il2x_console_default_attributes = (long)info[4];

	/* the colors of System.ConsoleColor are the color bits of the attributes */
	attributes = (unsigned long)info[4] & ~0xFFUL;
	attributes |= foreground < 0 ? ((unsigned long)il2x_console_default_attributes & 0x0FUL) : ((unsigned long)foreground & 0x0FUL);
	attributes |= background < 0 ? ((unsigned long)il2x_console_default_attributes & 0xF0UL) : (((unsigned long)background & 0x0FUL) << 4);

	IL2X_CONSOLE_LOCK(stdout);
	fflush(stdout);
	SetConsoleTextAttribute(handle, (unsigned short)attributes);
	IL2X_CONSOLE_UNLOCK(stdout);
}

/* Not Emscripten: its isatty says that the standard streams are terminals whatever they are. */
#elif (defined(__unix__) || defined(__unix) || defined(__APPLE__)) && !defined(__native_client__) && !defined(__EMSCRIPTEN__)

#include <unistd.h>

il2x_bool il2x_console_is_redirected(il2x_i32 stream)
{
	if (stream < 0 || stream > 2) return 1;
	return (il2x_bool)(isatty((int)stream) ? 0 : 1);
}

void il2x_console_set_colors(il2x_i32 foreground, il2x_i32 background)
{
	/* the numbers of the ANSI escape sequences for the colors of System.ConsoleColor, in its order */
	static const int codes[16] = { 30, 34, 32, 36, 31, 35, 33, 37, 90, 94, 92, 96, 91, 95, 93, 97 };

	if (il2x_console_is_redirected(1)) return;
	IL2X_CONSOLE_LOCK(stdout);
	fprintf(stdout, "\033[%d;%dm", foreground < 0 ? 39 : codes[foreground & 15], background < 0 ? 49 : codes[background & 15] + 10);
	fflush(stdout);
	IL2X_CONSOLE_UNLOCK(stdout);
}

#else

il2x_bool il2x_console_is_redirected(il2x_i32 stream)
{
	(void)stream;
	return 1;
}

void il2x_console_set_colors(il2x_i32 foreground, il2x_i32 background)
{
	(void)foreground;
	(void)background;
}

#endif