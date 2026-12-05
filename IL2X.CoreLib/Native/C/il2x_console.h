/*
 * IL2X console support (System.Console). Only linked into programs that use the console.
 */
#ifndef IL2X_CONSOLE_H
#define IL2X_CONSOLE_H

#include "il2x_platform.h"

/* Writes UTF-16 text to the standard output stream, encoded as UTF-8. */
void il2x_console_write(const il2x_char* chars, il2x_i32 length);

#endif
