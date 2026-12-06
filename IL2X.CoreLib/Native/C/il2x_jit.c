/*
 * IL2X runtime: support for running in the LLVM JIT. See il2x_jit.h.
 *
 * This file is part of every program that is built for the JIT and compiles to nothing in any other build.
 */
#include "il2x_jit.h"
#include "il2x_runtime.h"

#include <stdlib.h>
#include <string.h>

/* ISO C has no translation units without a declaration, and without IL2X_JIT this would be one */
typedef int il2x_jit_unused;

#if defined(IL2X_JIT)

/* ---- static data ---- */

/* Written by the bitcode linker (il2x_jit_host.c): every writable variable of the program that can hold a pointer. */
extern const il2x_jit_root il2x_jit_roots[];
extern const size_t il2x_jit_root_count;

/*
 * Variables on the same page of memory or on neighbouring pages are registered as one range: what lies
 * between them is memory of the program as well (other variables, constants), so it can be read. 4096 is
 * the smallest page size of the systems the JIT runs on; with larger pages fewer ranges would do.
 */
#define IL2X_JIT_PAGE ((size_t)4096)

static int il2x_jit_compare_roots(const void* left, const void* right)
{
	const char* a = (const char*)((const il2x_jit_root*)left)->start;
	const char* b = (const char*)((const il2x_jit_root*)right)->start;
	return a < b ? -1 : (a > b ? 1 : 0);
}

void il2x_jit_add_roots(void (*add)(void* start, void* end))
{
	size_t count = il2x_jit_root_count;
	il2x_jit_root* roots;
	char* start;
	char* end;
	size_t i;

	if (count == 0) return;
	roots = (il2x_jit_root*)malloc(count * sizeof(il2x_jit_root));
	if (roots == 0)
	{
		/* unsorted and one by one: correct, only more work for the collector */
		for (i = 0; i != count; ++i) add(il2x_jit_roots[i].start, (char*)il2x_jit_roots[i].start + il2x_jit_roots[i].size);
		return;
	}

	/* the addresses are only known now: the JIT decides where the variables live */
	memcpy(roots, il2x_jit_roots, count * sizeof(il2x_jit_root));
	qsort(roots, count, sizeof(il2x_jit_root), il2x_jit_compare_roots);

	start = (char*)roots[0].start;
	end = start + roots[0].size;
	for (i = 1; i != count; ++i)
	{
		char* next = (char*)roots[i].start;
		if ((size_t)next / IL2X_JIT_PAGE - (size_t)(end - 1) / IL2X_JIT_PAGE > 1)
		{
			add(start, end);
			start = next;
			end = next;
		}
		if (next + roots[i].size > end) end = next + roots[i].size;
	}
	add(start, end);
	free(roots);
}

/* ---- thread local storage ---- */

#if defined(IL2X_THREADS)

/*
 * What the code generator of LLVM emits for a thread local variable when the storage of the operating
 * system cannot be used: one of these, and a call of __emutls_get_address with it wherever the variable is
 * accessed. The layout is the one of the runtime libraries of Clang and GCC, which this replaces.
 */
typedef struct il2x_jit_tls_variable
{
	size_t size;
	size_t alignment;
	size_t index;       /* the place of the variable in the table of every thread plus one; 0 until first used */
	void* initialValue; /* 0 when the variable starts out as zeros */
} il2x_jit_tls_variable;

/* The variables of one thread, created when the thread first uses one of them. */
typedef struct il2x_jit_tls_table
{
	size_t count;
	void** variables;
} il2x_jit_tls_table;

/*
 * Largest alignment the memory of malloc is known to have. Variables that need more get it from a larger
 * block; where their block starts is kept in front of them.
 */
#define IL2X_JIT_TLS_MALLOC_ALIGNMENT (sizeof(void*) * 2)

static il2x_mutex il2x_jit_tls_mutex = IL2X_MUTEX_INIT;
static size_t il2x_jit_tls_variable_count = 0;
static il2x_bool il2x_jit_tls_ready = 0;

/* Runs when a thread ends. The copies are not collector memory, like real thread local storage is not. */
static void il2x_jit_tls_free(void* value)
{
	il2x_jit_tls_table* table = (il2x_jit_tls_table*)value;
	size_t i;

	if (table == 0) return;
	for (i = 0; i != table->count; ++i)
	{
		if (table->variables[i] != 0) free(((void**)table->variables[i])[-1]);
	}
	free(table->variables);
	free(table);
}

/* ---- the one slot of the operating system the table of a thread hangs on ---- */

#if defined(_WIN32)

/* Declared here instead of including <windows.h>, see il2x_time.c. Fiber local storage needs Windows Vista or later. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) unsigned long __stdcall FlsAlloc(void (__stdcall *callback)(void* value));
__declspec(dllimport) void* __stdcall FlsGetValue(unsigned long index);
__declspec(dllimport) int __stdcall FlsSetValue(unsigned long index, void* value);
#endif

/* Unlike TlsAlloc, this storage calls a function with the value of a thread that ends. */
static unsigned long il2x_jit_tls_slot = 0;

static void __stdcall il2x_jit_tls_thread_exit(void* value)
{
	il2x_jit_tls_free(value);
}

static il2x_bool il2x_jit_tls_slot_create(void)
{
	il2x_jit_tls_slot = FlsAlloc(il2x_jit_tls_thread_exit);
	return (il2x_bool)(il2x_jit_tls_slot != 0xFFFFFFFFUL);
}

#define IL2X_JIT_TLS_GET() FlsGetValue(il2x_jit_tls_slot)
#define IL2X_JIT_TLS_SET(value) (FlsSetValue(il2x_jit_tls_slot, (value)) != 0)

#else

#include <pthread.h>

static pthread_key_t il2x_jit_tls_slot;

static il2x_bool il2x_jit_tls_slot_create(void)
{
	return (il2x_bool)(pthread_key_create(&il2x_jit_tls_slot, il2x_jit_tls_free) == 0);
}

#define IL2X_JIT_TLS_GET() pthread_getspecific(il2x_jit_tls_slot)
#define IL2X_JIT_TLS_SET(value) (pthread_setspecific(il2x_jit_tls_slot, (value)) == 0)

#endif

static IL2X_NORETURN void il2x_jit_tls_fail(void)
{
	/* nothing of the runtime can be used to report it: exceptions live in thread local storage themselves */
	abort();
}

/* Gives the variable its place in the tables, and creates the slot of the operating system. */
static size_t il2x_jit_tls_assign(il2x_jit_tls_variable* variable)
{
	size_t index;

	il2x_mutex_lock(&il2x_jit_tls_mutex);
	if (!il2x_jit_tls_ready)
	{
		if (!il2x_jit_tls_slot_create()) il2x_jit_tls_fail();
		il2x_jit_tls_ready = 1;
	}
	if (variable->index == 0) variable->index = ++il2x_jit_tls_variable_count;
	index = variable->index;
	il2x_mutex_unlock(&il2x_jit_tls_mutex);
	return index;
}

/* The copy of a thread local variable that belongs to the calling thread. */
void* __emutls_get_address(il2x_jit_tls_variable* variable);
void* __emutls_get_address(il2x_jit_tls_variable* variable)
{
	/*
	 * Read without the lock: the index is written once, and a thread that still reads 0 while another one
	 * assigns it takes the slow path, where it gets the same index.
	 */
	size_t index = variable->index;
	il2x_jit_tls_table* table;
	void** slot;

	if (index == 0) index = il2x_jit_tls_assign(variable);

	table = (il2x_jit_tls_table*)IL2X_JIT_TLS_GET();
	if (table == 0)
	{
		table = (il2x_jit_tls_table*)calloc(1, sizeof(il2x_jit_tls_table));
		if (table == 0 || !IL2X_JIT_TLS_SET(table)) il2x_jit_tls_fail();
	}

	if (table->count < index)
	{
		/* variables that were first used after this thread made its table: room for them, and for some more */
		size_t count = index + 8;
		void** variables = (void**)calloc(count, sizeof(void*));
		if (variables == 0) il2x_jit_tls_fail();
		if (table->count != 0) memcpy(variables, table->variables, table->count * sizeof(void*));
		free(table->variables);
		table->variables = variables;
		table->count = count;
	}

	slot = &table->variables[index - 1];
	if (*slot == 0)
	{
		size_t alignment = variable->alignment > IL2X_JIT_TLS_MALLOC_ALIGNMENT ? variable->alignment : IL2X_JIT_TLS_MALLOC_ALIGNMENT;
		char* block = (char*)malloc(sizeof(void*) + alignment + variable->size);
		char* memory;
		if (block == 0) il2x_jit_tls_fail();

		/* alignments are powers of two */
		memory = block + sizeof(void*);
		memory += (alignment - ((size_t)memory & (alignment - 1))) & (alignment - 1);
		((void**)memory)[-1] = block;

		if (variable->initialValue != 0) memcpy(memory, variable->initialValue, variable->size);
		else memset(memory, 0, variable->size);
		*slot = memory;
	}
	return *slot;
}

#endif

#endif
