/*
 * The native code of the InteropMemory test: a library that allocates memory for the program to release and
 * releases memory the program allocated, with the allocators native code uses for that on Windows
 * (CoTaskMemAlloc / CoTaskMemFree, LocalAlloc / LocalFree, malloc / free, _aligned_malloc / _aligned_free).
 *
 * To tell whether the program used the same allocator, the library watches the COM task allocator through
 * the interface COM has for that (IMallocSpy): it sees every block that is allocated and released there, by
 * whomever. A block the program releases with another function is never seen being released, and a block
 * the program allocated with another function is not one the task allocator knows.
 *
 * Everywhere else there is one allocator (malloc / free) and nothing to watch: the questions about blocks
 * are answered as they are answered on Windows when everything is right.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program. For the expected output the same file is built as a DLL, which the program loads when it runs on
 * .NET:
 *   cl /LD /MD /DMEMORY_NATIVE_DLL MemoryNative.c
 */
#if defined(_WIN32)
#define _CRT_SECURE_NO_WARNINGS /* sprintf */
#endif

#include <stddef.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#if defined(_WIN32)
#include <windows.h>
#include <objbase.h>
#include <malloc.h>
#pragma comment(lib, "ole32.lib")
#endif

#if defined(MEMORY_NATIVE_DLL)
#define MEMORY_API __declspec(dllexport)
#else
#define MEMORY_API
#endif

/* a UTF-16 code unit: what a char of .NET is in native code on every system */
typedef unsigned short memory_char16;

/* id 0, name 8, note 16 on a system with pointers of 64 bits */
typedef struct memory_entry
{
	int id;
	memory_char16* name;
	char* note;
} memory_entry;

/* ---- the blocks the library handed out or was given last, for the program to ask about ---- */

#define MEMORY_NOTED 8

static void* memory_noted_blocks[MEMORY_NOTED];

static void memory_note(void* block)
{
	int i;
	for (i = MEMORY_NOTED - 1; i > 0; --i) memory_noted_blocks[i] = memory_noted_blocks[i - 1];
	memory_noted_blocks[0] = block;
}

/* The block the library handed out or was given last (index 0), the one before (1), and so on. */
MEMORY_API void* memory_noted(int index)
{
	return index >= 0 && index < MEMORY_NOTED ? memory_noted_blocks[index] : 0;
}

/* ---- the task allocator ---- */

#if defined(_WIN32)

#define MEMORY_TRACKED 4096
#define MEMORY_OWNED 64

static void* memory_live[MEMORY_TRACKED];     /* allocated since the library began to watch, and not released */
static void* memory_released[MEMORY_TRACKED]; /* released since then; the oldest are overwritten */
static int memory_released_next;
static void* memory_owned[MEMORY_OWNED];      /* what the library allocated for the program to release */
static int memory_owned_count;
static void* memory_resized;
static SIZE_T memory_resized_size;
static int memory_watching;

static int memory_find(void** blocks, void* block)
{
	int i;
	if (block == 0) return -1;
	for (i = 0; i != MEMORY_TRACKED; ++i)
	{
		if (blocks[i] == block) return i;
	}
	return -1;
}

static void memory_allocated(void* block)
{
	int i;
	if (block == 0 || memory_find(memory_live, block) >= 0) return;
	for (i = 0; i != MEMORY_TRACKED; ++i)
	{
		if (memory_live[i] == 0)
		{
			memory_live[i] = block;
			return;
		}
	}
}

static void memory_gone(void* block, int released)
{
	int index = memory_find(memory_live, block);
	if (index < 0) return;

	memory_live[index] = 0;
	if (released)
	{
		memory_released[memory_released_next] = block;
		memory_released_next = (memory_released_next + 1) % MEMORY_TRACKED;
	}
}

static const GUID memory_iid_unknown = { 0x00000000, 0x0000, 0x0000, { 0xC0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x46 } };
static const GUID memory_iid_spy = { 0x0000001d, 0x0000, 0x0000, { 0xC0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x46 } };

static HRESULT STDMETHODCALLTYPE memory_spy_query(IMallocSpy* spy, REFIID id, void** object)
{
	if (memcmp(id, &memory_iid_unknown, sizeof(GUID)) == 0 || memcmp(id, &memory_iid_spy, sizeof(GUID)) == 0)
	{
		*object = spy;
		return S_OK;
	}
	*object = 0;
	return E_NOINTERFACE;
}

static ULONG STDMETHODCALLTYPE memory_spy_add_ref(IMallocSpy* spy)
{
	(void)spy;
	return 2;
}

static ULONG STDMETHODCALLTYPE memory_spy_release(IMallocSpy* spy)
{
	(void)spy;
	return 1;
}

static SIZE_T STDMETHODCALLTYPE memory_spy_pre_alloc(IMallocSpy* spy, SIZE_T size)
{
	(void)spy;
	return size;
}

static void* STDMETHODCALLTYPE memory_spy_post_alloc(IMallocSpy* spy, void* block)
{
	(void)spy;
	memory_allocated(block);
	return block;
}

static void* STDMETHODCALLTYPE memory_spy_pre_free(IMallocSpy* spy, void* block, BOOL spyed)
{
	(void)spy;
	(void)spyed;
	memory_gone(block, 1);
	return block;
}

static void STDMETHODCALLTYPE memory_spy_post_free(IMallocSpy* spy, BOOL spyed)
{
	(void)spy;
	(void)spyed;
}

static SIZE_T STDMETHODCALLTYPE memory_spy_pre_realloc(IMallocSpy* spy, void* block, SIZE_T size, void** newBlock, BOOL spyed)
{
	(void)spy;
	(void)spyed;
	memory_resized = block;
	memory_resized_size = size;
	*newBlock = block;
	return size;
}

static void* STDMETHODCALLTYPE memory_spy_post_realloc(IMallocSpy* spy, void* block, BOOL spyed)
{
	(void)spy;
	(void)spyed;

	/* a size of 0 releases the block; a block that moved or stayed is not one that was released */
	if (memory_resized_size == 0) memory_gone(memory_resized, 1);
	else if (block != 0) memory_gone(memory_resized, 0);
	memory_allocated(block);
	memory_resized = 0;
	return block;
}

static void* STDMETHODCALLTYPE memory_spy_pre_get_size(IMallocSpy* spy, void* block, BOOL spyed)
{
	(void)spy;
	(void)spyed;
	return block;
}

static SIZE_T STDMETHODCALLTYPE memory_spy_post_get_size(IMallocSpy* spy, SIZE_T size, BOOL spyed)
{
	(void)spy;
	(void)spyed;
	return size;
}

static void* STDMETHODCALLTYPE memory_spy_pre_did_alloc(IMallocSpy* spy, void* block, BOOL spyed)
{
	(void)spy;
	(void)spyed;
	return block;
}

static int STDMETHODCALLTYPE memory_spy_post_did_alloc(IMallocSpy* spy, void* block, BOOL spyed, int actual)
{
	(void)spy;
	(void)block;
	(void)spyed;
	return actual;
}

static void STDMETHODCALLTYPE memory_spy_pre_heap_minimize(IMallocSpy* spy)
{
	(void)spy;
}

static void STDMETHODCALLTYPE memory_spy_post_heap_minimize(IMallocSpy* spy)
{
	(void)spy;
}

static IMallocSpyVtbl memory_spy_functions =
{
	memory_spy_query,
	memory_spy_add_ref,
	memory_spy_release,
	memory_spy_pre_alloc,
	memory_spy_post_alloc,
	memory_spy_pre_free,
	memory_spy_post_free,
	memory_spy_pre_realloc,
	memory_spy_post_realloc,
	memory_spy_pre_get_size,
	memory_spy_post_get_size,
	memory_spy_pre_did_alloc,
	memory_spy_post_did_alloc,
	memory_spy_pre_heap_minimize,
	memory_spy_post_heap_minimize
};

static IMallocSpy memory_spy = { &memory_spy_functions };

/* Begins to watch the task allocator. Returns 1 when the library sees what is allocated and released there. */
MEMORY_API int memory_watch(void)
{
	if (!memory_watching && CoRegisterMallocSpy(&memory_spy) == S_OK) memory_watching = 1;
	return memory_watching;
}

MEMORY_API void memory_unwatch(void)
{
	if (memory_watching) CoRevokeMallocSpy();
	memory_watching = 0;
}

/* Whether the block is one of the task allocator: allocated there since the library watches, and not released. */
MEMORY_API int memory_is_task_block(void* block)
{
	return memory_find(memory_live, block) >= 0;
}

/* Whether the block was released through the task allocator. */
MEMORY_API int memory_was_released(void* block)
{
	return memory_find(memory_released, block) >= 0;
}

/* The number of blocks the library allocated for the program to release that were not released. */
MEMORY_API int memory_outstanding(void)
{
	int i;
	int count = 0;
	for (i = 0; i != memory_owned_count; ++i)
	{
		if (memory_find(memory_released, memory_owned[i]) < 0) ++count;
	}
	return count;
}

/* A block of the task allocator for the program to release. */
static void* memory_hand_out(size_t size)
{
	void* block = CoTaskMemAlloc(size);
	int index;

	/* an address that is used again was not released again */
	while ((index = memory_find(memory_released, block)) >= 0) memory_released[index] = 0;
	for (index = 0; index != memory_owned_count; ++index)
	{
		if (memory_owned[index] == block) break;
	}
	if (index == memory_owned_count && memory_owned_count != MEMORY_OWNED) memory_owned[memory_owned_count++] = block;
	memory_note(block);
	return block;
}

static void memory_release_task_block(void* block)
{
	CoTaskMemFree(block);
}

#else

MEMORY_API int memory_watch(void)
{
	return 1;
}

MEMORY_API void memory_unwatch(void)
{
}

MEMORY_API int memory_is_task_block(void* block)
{
	return block != 0;
}

MEMORY_API int memory_was_released(void* block)
{
	return block != 0;
}

MEMORY_API int memory_outstanding(void)
{
	return 0;
}

static void* memory_hand_out(size_t size)
{
	void* block = malloc(size != 0 ? size : 1);
	memory_note(block);
	return block;
}

static void memory_release_task_block(void* block)
{
	free(block);
}

#endif

/* ---- memory the library allocates and the program releases ---- */

static size_t memory_format(char* buffer, const char* what, int number)
{
	sprintf(buffer, "%s %d", what, number);
	return strlen(buffer);
}

static memory_char16* memory_make_utf16(const char* what, int number)
{
	char buffer[64];
	size_t length = memory_format(buffer, what, number);
	memory_char16* text = (memory_char16*)memory_hand_out((length + 1) * sizeof(memory_char16));
	size_t i;
	for (i = 0; i <= length; ++i) text[i] = (memory_char16)(unsigned char)buffer[i];
	return text;
}

static char* memory_make_utf8(const char* what, int number)
{
	char buffer[64];
	size_t length = memory_format(buffer, what, number);
	char* text = (char*)memory_hand_out(length + 1);
	memcpy(text, buffer, length + 1);
	return text;
}

/* Text the caller releases, as a function that returns a string does it for .NET. */
MEMORY_API memory_char16* memory_text_utf16(int number)
{
	return memory_make_utf16("wide", number);
}

MEMORY_API char* memory_text_utf8(int number)
{
	return memory_make_utf8("narrow", number);
}

typedef memory_char16* (*memory_text_function_type)(int number);

/* The address of memory_text_utf16, for a delegate. */
MEMORY_API memory_text_function_type memory_text_function(void)
{
	return memory_text_utf16;
}

/* The numbers 1 to count in an array the caller releases. */
MEMORY_API int* memory_numbers(int count)
{
	int* numbers = (int*)memory_hand_out((size_t)count * sizeof(int));
	int i;
	for (i = 0; i < count; ++i) numbers[i] = i + 1;
	return numbers;
}

MEMORY_API void memory_numbers_out(int count, int** numbers)
{
	int i;
	*numbers = (int*)memory_hand_out((size_t)count * sizeof(int));
	for (i = 0; i < count; ++i) (*numbers)[i] = (i + 1) * 10;
}

MEMORY_API void* memory_task_block(int size)
{
	void* block = memory_hand_out((size_t)size);
	memset(block, 0x5A, (size_t)size);
	return block;
}

/* ---- memory the program allocates and the library releases ---- */

/* Releases a block of the program. Returns 1 when it was a block of the task allocator; otherwise it is left alone. */
MEMORY_API int memory_take_task_block(void* block)
{
	memory_note(block);
	if (!memory_is_task_block(block)) return 0;
	memory_release_task_block(block);
	return 1;
}

/*
 * Text the library replaces, as native code does it with text it may keep: the text of the caller is released
 * and the caller releases the new one. Returns the length of the old text, or -1 when the old text was not a
 * block of the task allocator (and then nothing is replaced).
 */
MEMORY_API int memory_text_replace(memory_char16** text)
{
	int length = 0;
	if (!memory_is_task_block(*text)) return -1;

	while ((*text)[length] != 0) ++length;
	memory_release_task_block(*text);
	*text = memory_make_utf16("replaced", length);
	return length;
}

/* ---- structures with text ---- */

/* How many of the two texts are blocks of the task allocator. The library notes them (note 0, name 1). */
MEMORY_API int memory_entry_read(memory_entry entry)
{
	memory_note(entry.name);
	memory_note(entry.note);
	return memory_is_task_block(entry.name) + memory_is_task_block(entry.note);
}

MEMORY_API int memory_entry_length(const memory_entry* entry)
{
	int length = 0;
	while (entry->name[length] != 0) ++length;
	return length + (int)strlen(entry->note);
}

/*
 * Releases the texts of the entry and stores new ones, which whoever owns the entry releases (note 0, name 1
 * of what the library notes). Returns how many of the old texts were blocks of the task allocator; only
 * those are replaced.
 */
MEMORY_API int memory_entry_rename(memory_entry* entry)
{
	int count = 0;
	entry->id += 1;
	if (memory_is_task_block(entry->name))
	{
		memory_release_task_block(entry->name);
		entry->name = memory_make_utf16("name", entry->id);
		++count;
	}
	if (memory_is_task_block(entry->note))
	{
		memory_release_task_block(entry->note);
		entry->note = memory_make_utf8("note", entry->id);
		++count;
	}
	return count;
}

/* ---- arrays of text ---- */

/* How many of the texts are blocks of the task allocator. The library notes the first two (the second 0, the first 1). */
MEMORY_API int memory_texts_read(memory_char16** texts, int count)
{
	int known = 0;
	int i;
	for (i = 0; i < count; ++i)
	{
		if (i < 2) memory_note(texts[i]);
		known += memory_is_task_block(texts[i]);
	}
	return known;
}

/*
 * Releases the texts of the array and stores new ones in their place, except for the second, where it stores
 * none: whoever owns the array releases them (the last 0, the first 1 of what the library notes). Returns how
 * many of the old texts were blocks of the task allocator; a text that is something else stays.
 */
MEMORY_API int memory_texts_replace(char** texts, int count)
{
	int known = 0;
	int i;
	for (i = 0; i < count; ++i)
	{
		if (texts[i] != 0)
		{
			if (!memory_is_task_block(texts[i])) continue;
			memory_release_task_block(texts[i]);
			++known;
		}
		texts[i] = i == 1 ? 0 : memory_make_utf8("text", i);
	}
	return known;
}

/* ---- local memory (Marshal.AllocHGlobal), the C heap (NativeMemory) and aligned blocks ---- */

#if defined(_WIN32)

MEMORY_API void* memory_local_block(int size)
{
	void* block = LocalAlloc(LMEM_FIXED, (SIZE_T)size);
	memset(block, 0x5A, (size_t)size);
	return block;
}

/* A handle of local memory, which is not the address of the block: only LocalFree can release it. */
MEMORY_API void* memory_local_handle(int size)
{
	return LocalAlloc(LMEM_MOVEABLE, (SIZE_T)size);
}

MEMORY_API int memory_local_handle_released(void* handle)
{
	return LocalFlags(handle) == LMEM_INVALID_HANDLE;
}

/* Releases a block of the program. Returns 1 when it had at least the size and LocalFree took it. */
MEMORY_API int memory_take_local(void* block, int size)
{
	return LocalSize(block) >= (SIZE_T)size && LocalFree(block) == 0;
}

MEMORY_API void* memory_aligned_block(int size, int alignment)
{
	void* block = _aligned_malloc((size_t)size, (size_t)alignment);
	memset(block, 0x5A, (size_t)size);
	return block;
}

/* Releases an aligned block of the program. Returns 1 when it is aligned and has at least the size. */
MEMORY_API int memory_take_aligned(void* block, int size, int alignment)
{
	int right = ((size_t)block & ((size_t)alignment - 1)) == 0 && _aligned_msize(block, (size_t)alignment, 0) >= (size_t)size;
	_aligned_free(block);
	return right;
}

#else

MEMORY_API void* memory_local_block(int size)
{
	void* block = malloc((size_t)size);
	memset(block, 0x5A, (size_t)size);
	return block;
}

MEMORY_API void* memory_local_handle(int size)
{
	return malloc((size_t)size);
}

MEMORY_API int memory_local_handle_released(void* handle)
{
	return handle != 0;
}

MEMORY_API int memory_take_local(void* block, int size)
{
	(void)size;
	free(block);
	return 1;
}

/* Aligned blocks cross the border on Windows only: the program does not call these anywhere else. */
MEMORY_API void* memory_aligned_block(int size, int alignment)
{
	(void)size;
	(void)alignment;
	return 0;
}

MEMORY_API int memory_take_aligned(void* block, int size, int alignment)
{
	(void)block;
	(void)size;
	(void)alignment;
	return 0;
}

#endif

MEMORY_API void* memory_heap_block(int size)
{
	void* block = malloc((size_t)size);
	memset(block, 0x5A, (size_t)size);
	return block;
}

/* Releases a block of the program with free. Returns its first byte. */
MEMORY_API int memory_take_heap(void* block)
{
	int first = *(unsigned char*)block;
	free(block);
	return first;
}
