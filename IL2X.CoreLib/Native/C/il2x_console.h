/*
 * IL2X console support (System.Console). Only linked into programs that use the console.
 */
#ifndef IL2X_CONSOLE_H
#define IL2X_CONSOLE_H

#include "il2x_platform.h"

/*
 * Writes UTF-16 text to the standard output stream, encoded as UTF-8. In programs with threads the text of
 * one call is never mixed with the text of another call.
 */
void il2x_console_write(const il2x_char* chars, il2x_i32 length);

/* Writes the text followed by a line feed. */
void il2x_console_write_line(const il2x_char* chars, il2x_i32 length);

/* Writes UTF-16 text to the standard error stream, encoded as UTF-8. */
void il2x_console_write_error(const il2x_char* chars, il2x_i32 length);

/*
 * Reads the next UTF-16 code unit from the standard input stream, which is decoded as UTF-8; invalid input
 * reads as U+FFFD. Returns -1 at the end of the input. Pending output is written first, so a prompt is
 * visible before the program waits.
 */
il2x_i32 il2x_console_read(void);

#endif
