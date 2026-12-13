/*
 * IL2X threads (System.Threading.Thread).
 *
 * A program that uses this header starts threads: the compiler then defines IL2X_THREADS for the whole
 * program, which switches the runtime, the garbage collector and the generated code to their thread safe
 * variants. Programs that never start a thread do not pay for any of that.
 *
 * The state of a thread lives in fields of its managed Thread object; the functions get the addresses of
 * the fields they read and write, and do so under one lock.
 */
#ifndef IL2X_THREAD_H
#define IL2X_THREAD_H

#include "il2x_runtime.h"

#if !defined(IL2X_THREADS)
#error "IL2X: il2x_thread.h is used, so the program has to be compiled with IL2X_THREADS defined"
#endif

/* Asm.js (fastcomp, no pthreads): starting a thread requires IL2X_THREAD_EMULATION. */
#if defined(__EMSCRIPTEN__) && !defined(__EMSCRIPTEN_PTHREADS__) && !defined(IL2X_THREAD_EMULATION)
#error "IL2X: asm.js Thread.Start requires IL2X_THREAD_EMULATION (no silent OS-thread path)"
#endif

#define IL2X_THREAD_START_OK 0
#define IL2X_THREAD_START_AGAIN 1  /* the thread was started before */
#define IL2X_THREAD_START_FAILED 2 /* the system could not create the thread */

/*
 * Starts a thread that calls run(thread) and returns when the new thread is known to the garbage collector.
 * run ends with a call of il2x_thread_finish. Threads that are not background threads keep the program
 * running after its main function has returned. stackSize is in bytes; 0 selects the default.
 */
il2x_i32 il2x_thread_start(il2x_object* thread, il2x_fnptr run, il2x_i32 stackSize, il2x_bool* started, il2x_bool* background);

/* The last thing a thread does: marks it as finished and wakes the threads that wait for it. */
void il2x_thread_finish(il2x_bool* finished, il2x_bool* background);

/*
 * Waits until the thread has finished. With a timeout (0 or more milliseconds) the function also returns
 * after waiting once, so the caller can work out how much time is left. The result tells whether the thread
 * has finished.
 */
il2x_bool il2x_thread_join(il2x_bool* finished, il2x_i32 timeoutMilliseconds);

il2x_bool il2x_thread_is_alive(il2x_bool* started, il2x_bool* finished);

/* Changes whether a thread, running or not, keeps the program alive. */
void il2x_thread_set_background(il2x_bool* background, il2x_bool* started, il2x_bool* finished, il2x_bool value);

/* Called when the main function has returned: waits until only background threads are left. */
void il2x_thread_shutdown(void);

#endif
