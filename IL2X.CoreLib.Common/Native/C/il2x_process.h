/*
 * IL2X process support: what the program can find out about its own process (System.Environment.ProcessId).
 */
#ifndef IL2X_PROCESS_H
#define IL2X_PROCESS_H

#include "il2x_platform.h"

/*
 * The number the system gave this process. Where there are no processes (the browser, Native Client) it is
 * 42, which is what .NET says in the browser.
 */
il2x_i32 il2x_process_id(void);

#endif
