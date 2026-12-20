/*
 * IL2X environment support: what the program can find out about the machine it runs on (System.Environment).
 */
#ifndef IL2X_ENVIRONMENT_H
#define IL2X_ENVIRONMENT_H

#include "il2x_platform.h"

/* Number of processors the program can run on at the same time; 1 when the platform cannot tell. */
il2x_i32 il2x_environment_processor_count(void);

/*
 * Looks up an environment variable. The name and the value are UTF-16 text that is not zero terminated.
 * Returns -1 when there is no such variable, otherwise the length of its value, which is stored in the
 * buffer when it is not longer than capacity.
 */
il2x_i32 il2x_environment_get_variable(const il2x_char* name, il2x_i32 nameLength, il2x_char* buffer, il2x_i32 capacity);

/* 1 when this program was built with IL2X_THREAD_EMULATION (asm.js logical threads). */
il2x_bool il2x_thread_emulation(void);

#endif
