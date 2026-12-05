/*
 * IL2X time support (System.Diagnostics.Stopwatch, System.Threading.Thread.Sleep).
 * Only linked into programs that use it.
 */
#ifndef IL2X_TIME_H
#define IL2X_TIME_H

#include "il2x_platform.h"

/* Reading of a clock that never goes backwards. Only differences between two readings mean something. */
il2x_i64 il2x_time_ticks(void);

/* Number of ticks il2x_time_ticks advances by in one second. */
il2x_i64 il2x_time_ticks_per_second(void);

/* Suspends the calling thread for at least the given time. */
void il2x_time_sleep(il2x_i32 milliseconds);

/* Lets another thread that is ready to run have the processor. Returns 0 when the system says none was. */
il2x_bool il2x_time_yield(void);

#endif
