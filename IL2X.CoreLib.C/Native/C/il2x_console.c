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
	IL2X_CONSOLE_LOCK(stdout);
	il2x_console_put(stdout, chars, length);
	fflush(stdout);
	IL2X_CONSOLE_UNLOCK(stdout);
}

void il2x_console_write_line(const il2x_char* chars, il2x_i32 length)
{
	IL2X_CONSOLE_LOCK(stdout);
	il2x_console_put(stdout, chars, length);
	putc('\n', stdout);
	fflush(stdout);
	IL2X_CONSOLE_UNLOCK(stdout);
}

void il2x_console_write_error(const il2x_char* chars, il2x_i32 length)
{
	/* what the program wrote to the standard output so far comes first when both go to the same place */
	fflush(stdout);
	IL2X_CONSOLE_LOCK(stderr);
	il2x_console_put(stderr, chars, length);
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
