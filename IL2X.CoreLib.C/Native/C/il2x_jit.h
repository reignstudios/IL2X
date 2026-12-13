/*
 * IL2X runtime: what a program needs to run in the LLVM JIT instead of as a linked executable.
 *
 * Programs built for the JIT (Clang option of the C target) are compiled with IL2X_JIT defined. Their code is
 * the same C; the differences are all about things a linker and the loader of the operating system do for an
 * executable, and that nobody does for code the JIT puts into memory:
 *
 *  - Static data. A garbage collector that finds the static data of a program on its own (Boehm) asks the
 *    operating system for the data of the loaded executable and libraries. The data of the program is not
 *    among them, so the bitcode linker (il2x_jit_host.c) adds a table of it, and the GC backend registers it.
 *
 *  - Thread local storage. The JIT of LLVM generates calls to __emutls_get_address for the variables every
 *    thread has a copy of ("emulated TLS"). That function normally comes from the runtime library of the
 *    compiler; il2x_jit.c has it, built on the garbage collector, so references in such variables are found.
 *
 *  - setjmp on 64 bit Windows, see il2x_runtime.h.
 */
#ifndef IL2X_JIT_H
#define IL2X_JIT_H

#include "il2x_platform.h"

#if defined(IL2X_JIT)

/* One variable of the program, or several that lie next to each other. */
typedef struct il2x_jit_root
{
	void* start;
	size_t size;
} il2x_jit_root;

/*
 * Calls add for all static data of the program that may hold references to managed objects, as ranges
 * [start, end). Data that lies close together is passed as one range; the ranges are in ascending order
 * and do not overlap. For the il2x_gc_init of GC backends that would otherwise look for static data
 * themselves; backends that are told about every root by the generated code do not need it.
 */
void il2x_jit_add_roots(void (*add)(void* start, void* end));

#endif

#endif
