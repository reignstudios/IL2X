/*
 * IL2X environment support: what the program can find out about the machine it runs on (System.Environment).
 */
#ifndef IL2X_ENVIRONMENT_H
#define IL2X_ENVIRONMENT_H

#include "il2x_platform.h"

/* Number of processors the program can run on at the same time; 1 when the platform cannot tell. */
il2x_i32 il2x_environment_processor_count(void);

/* 1 when this program was built with IL2X_THREAD_EMULATION (asm.js logical threads). */
il2x_bool il2x_thread_emulation(void);

#endif
