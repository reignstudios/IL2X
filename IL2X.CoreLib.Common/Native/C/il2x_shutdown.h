/*
 * IL2X shutdown request: what a host application says with IL2X_Shutdown to a program that is built as a
 * library (System.Environment.HasShutdownStarted). Part of every library and of no executable: nothing
 * asks a program that starts itself to end, and its generated code names neither file.
 */
#ifndef IL2X_SHUTDOWN_H
#define IL2X_SHUTDOWN_H

#include "il2x_platform.h"

/*
 * Not 0 once the host has asked. IL2X_Shutdown of the generated entry file sets it, from any thread of the
 * host, and nothing sets it back. It is volatile so that every read of the program is a read of the
 * memory: a loop that waits for the request cannot keep the value it saw before in a register.
 */
extern volatile int il2x_shutdown_request;

#define il2x_shutdown_requested() ((il2x_bool)(il2x_shutdown_request != 0))

#endif
