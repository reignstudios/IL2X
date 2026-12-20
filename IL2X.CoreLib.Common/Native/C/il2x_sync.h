/*
 * IL2X synchronization: what threads wait for each other with (System.Threading.Monitor and the C# lock
 * statement, the wait handles, the slim events and semaphores, tasks).
 *
 * Nothing here owns a resource of the operating system that would have to be given back:
 *
 *   - The state of a monitor lives in a table of the runtime while the monitor is held or waited for, and
 *     nowhere while it is free. Objects pay nothing for it: there is no field in the object header.
 *   - The state of events, semaphores and mutexes is a counter in a field of their managed object; the
 *     functions get the address of the field, like the functions of il2x_thread.h.
 *   - A thread that waits does so on a record on its own stack.
 *
 * Unlike il2x_thread.h this header does not make a program one with threads. A program that uses locks but
 * never starts a thread gets the same functions without any locking; waiting for something only another
 * thread could do is reported to the caller there (IL2X_SYNC_ALONE).
 */
#ifndef IL2X_SYNC_H
#define IL2X_SYNC_H

#include "il2x_runtime.h"

/* Results of the functions below. */
#define IL2X_SYNC_TIMEOUT 0       /* the time ran out */
#define IL2X_SYNC_OK 1
#define IL2X_SYNC_NOT_OWNER 2     /* the calling thread does not hold the monitor */
#define IL2X_SYNC_ALONE 3         /* a program without threads would wait forever: nobody else is there */
#define IL2X_SYNC_OUT_OF_MEMORY 4

/* Timeouts are in milliseconds; a negative timeout waits without limit and 0 does not wait at all. */

/* ---- monitors ---- */

/*
 * Takes the monitor of the object for the calling thread, which may hold it already: a monitor is given back
 * as often as it was taken. IL2X_SYNC_OK, IL2X_SYNC_TIMEOUT or IL2X_SYNC_OUT_OF_MEMORY.
 */
il2x_i32 il2x_monitor_enter(il2x_object* object, il2x_i32 timeoutMilliseconds);

/* IL2X_SYNC_OK or IL2X_SYNC_NOT_OWNER. */
il2x_i32 il2x_monitor_exit(il2x_object* object);

/* Whether the calling thread holds the monitor of the object. */
il2x_bool il2x_monitor_is_entered(il2x_object* object);

/* Whether the calling thread holds the monitor of any object (only in a program with finalizers). */
#if defined(IL2X_FINALIZERS)
il2x_bool il2x_monitor_any_entered(void);
#endif

/*
 * Gives the monitor up, however often the thread has taken it, waits until another thread pulses it and
 * takes it again as often as before. IL2X_SYNC_OK when the thread was pulsed, IL2X_SYNC_TIMEOUT when the
 * time ran out first (the thread holds the monitor again in both cases), IL2X_SYNC_NOT_OWNER, or
 * IL2X_SYNC_ALONE without having waited.
 */
il2x_i32 il2x_monitor_wait(il2x_object* object, il2x_i32 timeoutMilliseconds);

/* Wakes the thread that has waited longest in il2x_monitor_wait, or all of them. IL2X_SYNC_OK or IL2X_SYNC_NOT_OWNER. */
il2x_i32 il2x_monitor_pulse(il2x_object* object, il2x_bool all);

/* ---- counters: events, semaphores and mutexes ---- */

/*
 * Waits until the counter is positive and takes 'take' from it (1 for semaphores, mutexes and events that
 * reset themselves, 0 for events that stay set). Threads are served in the order they arrived.
 * IL2X_SYNC_OK, IL2X_SYNC_TIMEOUT or IL2X_SYNC_ALONE.
 */
il2x_i32 il2x_sync_count_wait(il2x_i32* count, il2x_i32 take, il2x_i32 timeoutMilliseconds);

/*
 * Adds a positive value to the counter and serves the threads that wait for it. Returns what the counter
 * held before, or -1 without changing it when it would exceed the maximum.
 */
il2x_i32 il2x_sync_count_add(il2x_i32* count, il2x_i32 value, il2x_i32 maximum);

/* Sets the counter and, when the value is positive, serves the threads that wait for it. */
void il2x_sync_count_set(il2x_i32* count, il2x_i32 value);

/* The counter as the other functions see it. */
il2x_i32 il2x_sync_count_get(il2x_i32* count);

/*
 * ---- waiting for one of several counters ----
 *
 *     ticket = il2x_sync_any_begin();
 *     while (none of the counters has what the thread wants) ticket = il2x_sync_any_wait(ticket, timeout);
 *     il2x_sync_any_end();
 *
 * il2x_sync_any_wait returns when a counter was raised since the ticket was handed out or when the time is
 * over; in the second case the result is the ticket it was called with. In programs without threads there
 * is nothing to wait for: the result is -1 right away.
 */
il2x_i32 il2x_sync_any_begin(void);
il2x_i32 il2x_sync_any_wait(il2x_i32 ticket, il2x_i32 timeoutMilliseconds);
void il2x_sync_any_end(void);

#endif
