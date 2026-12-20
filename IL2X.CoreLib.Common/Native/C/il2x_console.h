/*
 * IL2X console support (System.Console). Only linked into programs that use the console.
 */
#ifndef IL2X_CONSOLE_H
#define IL2X_CONSOLE_H

#include "il2x_platform.h"

/*
 * Writes UTF-16 text to the standard output stream, encoded as UTF-8. In programs with threads the text of
 * one call is never mixed with the text of another call. The text is passed on before the call returns, as
 * with the Console.Out of .NET, which flushes after every write: what a program reports is there at once
 * for the pipe or the file that its output goes to, also when the program keeps running or is ended from
 * the outside.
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

/*
 * 1 when the standard stream (0 input, 1 output, 2 error) is not a terminal: a file, a pipe or nothing.
 * Platforms that cannot tell say 1.
 */
il2x_bool il2x_console_is_redirected(il2x_i32 stream);

/*
 * Sets the colors of the text that is written to the terminal from now on. Both are values of
 * System.ConsoleColor (0 to 15), or -1 for the color the terminal had when the program first asked.
 * Does nothing when the standard output is not a terminal.
 */
void il2x_console_set_colors(il2x_i32 foreground, il2x_i32 background);

#endif
