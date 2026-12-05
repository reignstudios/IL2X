/*
 * IL2X console support implemented on the C standard I/O library.
 */
#include "il2x_console.h"

#include <stdio.h>

void il2x_console_write(const il2x_char* chars, il2x_i32 length)
{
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

		if (codePoint < 0x80UL)
		{
			putc((int)codePoint, stdout);
		}
		else if (codePoint < 0x800UL)
		{
			putc((int)(0xC0UL | (codePoint >> 6)), stdout);
			putc((int)(0x80UL | (codePoint & 0x3FUL)), stdout);
		}
		else if (codePoint < 0x10000UL)
		{
			putc((int)(0xE0UL | (codePoint >> 12)), stdout);
			putc((int)(0x80UL | ((codePoint >> 6) & 0x3FUL)), stdout);
			putc((int)(0x80UL | (codePoint & 0x3FUL)), stdout);
		}
		else
		{
			putc((int)(0xF0UL | (codePoint >> 18)), stdout);
			putc((int)(0x80UL | ((codePoint >> 12) & 0x3FUL)), stdout);
			putc((int)(0x80UL | ((codePoint >> 6) & 0x3FUL)), stdout);
			putc((int)(0x80UL | (codePoint & 0x3FUL)), stdout);
		}
	}
}
