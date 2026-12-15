/*
 * IL2X threads that native code started.
 *
 * Native code can call the program on a thread it started itself, through a delegate it was given as a
 * function pointer or through an [UnmanagedCallersOnly] method. The first such call makes the thread known
 * to the runtime (il2x_callback_enter), and from then on it has what every thread of the program has: its
 * record in the collector, its thread static fields, and its System.Threading.Thread object once the
 * program asks for it. Nothing tells the runtime when such a thread ends, so all of that stays until the
 * program ends, unless the native code says so before the thread ends:
 *
 *     void il2x_thread_detach(void);
 *
 * il2x_thread_detach is public API of the runtime: native code that is linked into the program (a static
 * library or a C file, --native-library, --lib or --source) declares it as above and calls it, and so
 * will a host that embeds the runtime. It is the same function on every system, like mono_thread_detach
 * of Mono and DetachCurrentThread of JNI.
 *
 * It is called on the thread that ends, at a time when no function of the program is running on it.
 * The thread is then what it was before its first call into the program: its values of thread static
 * fields and of ThreadLocal objects are let go, its Thread object reads as a thread that has ended
 * (IsAlive is false, Join returns), and the collector forgets it. A later call into the program on the
 * same thread starts over, with new thread static fields and a new Thread object.
 *
 * The call does nothing
 *   - on the main thread and on a thread the program started itself (Thread.Start), which end on their own;
 *   - while a function of the program is still running on the thread (inside a call from native code);
 *   - on a thread that never called into the program, or that was detached already;
 *   - in a program without threads (one that cannot reach Thread.Start), which has one thread only,
 *     and on asm.js, where the threads of the program take turns on the one thread there is;
 *   - with --gc none, where nothing is ever let go.
 *
 * Only a program that native code can call, or that is linked with native code of its own, has this file.
 */
#ifndef IL2X_NATIVE_THREAD_H
#define IL2X_NATIVE_THREAD_H

#include "il2x_runtime.h"

void il2x_thread_detach(void);

/*
 * For the core library: 'detach' is what il2x_thread_detach runs on the thread, as a function of the
 * program, before the runtime lets go of the thread. Set once, before Main.
 */
#if defined(IL2X_THREADS) && !defined(IL2X_THREAD_EMULATION)
void il2x_thread_on_detach(il2x_fnptr detach);
#else
#define il2x_thread_on_detach(detach) ((void)(detach))
#endif

#endif
