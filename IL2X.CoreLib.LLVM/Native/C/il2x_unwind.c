#include "il2x_unwind.h"

#include <stdlib.h>

#if defined(_WIN32)

/*
 * The code of an exception of IL2X: what the Microsoft compilers use for exceptions of a language (0xE0
 * and three letters, here "ILX"). A handler of the program only takes exceptions with this code; an
 * access violation or an exception of C++ passes through it.
 */
#define IL2X_UNWIND_CODE 0xE0494C58UL

/* EXCEPTION_NONCONTINUABLE: no handler may say that the program goes on behind the throw */
#define IL2X_UNWIND_NONCONTINUABLE 1UL

/* Declared here instead of including <windows.h>, see il2x_time.c. The layouts are those of Win64. */
typedef struct il2x_unwind_record
{
	unsigned long code;
	unsigned long flags;
	struct il2x_unwind_record* record;
	void* address;
	unsigned long count;
	il2x_native_uint information[15];
} il2x_unwind_record;

typedef struct il2x_unwind_pointers
{
	il2x_unwind_record* record;
	void* context;
} il2x_unwind_pointers;

typedef char il2x_unwind_record_layout[offsetof(il2x_unwind_record, information) == 32 && sizeof(unsigned long) == 4 ? 1 : -1];

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void __stdcall RaiseException(unsigned long code, unsigned long flags, unsigned long count, const il2x_native_uint* arguments);
#endif

volatile il2x_bool il2x_unwind_handlers_run = 1;

void il2x_unwind_throw(il2x_object* exception)
{
	il2x_native_uint arguments[1];

	/* the helper throws the NullReferenceException and does not return */
	if (exception == 0) il2x_throw_null_reference();

#if defined(IL2X_PORTABLE_GC)
	/* the object stays alive whatever the code that runs on the way to the handler does with the stack */
	il2x_gc_set_thrown(exception);
#endif
	arguments[0] = (il2x_native_uint)exception;
	RaiseException(IL2X_UNWIND_CODE, IL2X_UNWIND_NONCONTINUABLE, 1, arguments);
	abort();
}

il2x_object* il2x_unwind_thrown(void* information)
{
	il2x_unwind_record* record = ((il2x_unwind_pointers*)information)->record;
	if (record->code != IL2X_UNWIND_CODE || record->count != 1) return 0;
	return (il2x_object*)record->information[0];
}

#else

/*
 * ---- the unwinder of the Itanium C++ ABI ----
 *
 * Declared here and not taken from <unwind.h>: the header is one of the compiler, and its types differ in
 * details between the compilers and the two unwinders (the one of GCC, and libunwind of LLVM) while the
 * functions are the same.
 */
#include <string.h>

typedef struct il2x_unwind_exception il2x_unwind_exception;

/* _Unwind_Exception: two words of the language, two of the unwinder, aligned as the largest type of the machine */
struct il2x_unwind_exception
{
	il2x_u64 exception_class;
	void (*cleanup)(int reason, il2x_unwind_exception* exception);
	il2x_native_uint private_1;
	il2x_native_uint private_2;
} __attribute__((aligned));

extern int _Unwind_RaiseException(il2x_unwind_exception* exception);
extern il2x_native_uint _Unwind_GetLanguageSpecificData(void* context);
extern il2x_native_uint _Unwind_GetRegionStart(void* context);
extern il2x_native_uint _Unwind_GetIPInfo(void* context, int* before);
extern il2x_native_uint _Unwind_GetCFA(void* context);
extern il2x_native_uint _Unwind_GetDataRelBase(void* context);
extern il2x_native_uint _Unwind_GetTextRelBase(void* context);
extern void _Unwind_SetGR(void* context, int index, il2x_native_uint value);
extern void _Unwind_SetIP(void* context, il2x_native_uint value);

/* _Unwind_Action */
#define IL2X_UA_SEARCH_PHASE 1
#define IL2X_UA_CLEANUP_PHASE 2
#define IL2X_UA_HANDLER_FRAME 4
#define IL2X_UA_FORCE_UNWIND 8

/* _Unwind_Reason_Code */
#define IL2X_URC_FATAL_PHASE1_ERROR 3
#define IL2X_URC_HANDLER_FOUND 6
#define IL2X_URC_INSTALL_CONTEXT 7
#define IL2X_URC_CONTINUE_UNWIND 8

/* "IL2X" and the language, as the exception class of the ABI: an exception of another language passes the handlers of the program */
#define IL2X_UNWIND_CLASS (((il2x_u64)0x494C3258UL << 32) | (il2x_u64)0x434C5200UL)

/*
 * An exception on its way. The unwinder is given the address of 'unwind', which is the first member.
 */
typedef struct il2x_unwind_header
{
	il2x_unwind_exception unwind;
	il2x_object* object;
	/* the other exceptions of the thread that are on their way, the newest first */
	struct il2x_unwind_header* next;
	/* what the search found, for the second pass: where the handler is and which one it is */
	il2x_native_uint landing;
	il2x_native_int selector;
	/* the stack pointer of the function the exception has last arrived in, and whether it has arrived anywhere */
	il2x_native_uint landed_at;
	int landed;
} il2x_unwind_header;

static IL2X_THREAD_LOCAL il2x_unwind_header* il2x_unwind_flying = 0;

/* the arrays of il2x_unwind_frame_push of the thread, the one of the innermost function first */
static IL2X_THREAD_LOCAL void** il2x_unwind_frames = 0;

void il2x_unwind_frame_push(void** frame)
{
	frame[0] = (void*)il2x_unwind_frames;
	il2x_unwind_frames = frame;
}

void il2x_unwind_frame_pop(void** frame)
{
	il2x_unwind_frames = (void**)frame[0];
}

static void il2x_unwind_forget(il2x_unwind_header* header)
{
	il2x_unwind_header** link = &il2x_unwind_flying;
	while (*link != 0 && *link != header) link = &(*link)->next;
	if (*link != 0) *link = header->next;
}

/* another language has caught the exception and is done with it */
static void il2x_unwind_dispose(int reason, il2x_unwind_exception* exception)
{
	(void)reason;
	il2x_unwind_forget((il2x_unwind_header*)exception);
	free(exception);
}

void il2x_unwind_throw(il2x_object* exception)
{
	il2x_unwind_header* header;
	/* the unwinder keeps the object nowhere the collector looks: it is found here while the handler is looked for */
	il2x_object* volatile kept = exception;

	/* the helper throws the NullReferenceException and does not return */
	if (exception == 0) il2x_throw_null_reference();

	header = (il2x_unwind_header*)malloc(sizeof(il2x_unwind_header));
	if (header == 0) abort();
	memset(header, 0, sizeof(il2x_unwind_header));
	header->unwind.exception_class = IL2X_UNWIND_CLASS;
	header->unwind.cleanup = il2x_unwind_dispose;
	header->object = exception;
	header->next = il2x_unwind_flying;
	il2x_unwind_flying = header;

#if defined(IL2X_PORTABLE_GC)
	/* and here once the functions between the throw and the handler are gone */
	il2x_gc_set_thrown(exception);
#endif
	_Unwind_RaiseException(&header->unwind);

	/* it only comes back when no function on the stack takes the exception */
	il2x_unwind_forget(header);
	free(header);
	il2x_exception_frame_top = 0;
	il2x_throw(kept);
	abort();
}

il2x_object* il2x_unwind_thrown(void* information)
{
	return ((il2x_unwind_header*)information)->object;
}

void il2x_unwind_landed(void* exception)
{
	il2x_unwind_header* header = (il2x_unwind_header*)exception;
	il2x_unwind_header** link = &il2x_unwind_flying;
	il2x_exception_current = header->object;

	/*
	 * The exceptions that were on their way through this function or a function it called, and were replaced
	 * by this one (thrown by a finally block that ran for them), never go on: nobody else frees them.
	 */
	while (*link != 0)
	{
		il2x_unwind_header* other = *link;
		if (other == header || (other->landed && other->landed_at <= header->landed_at))
		{
			*link = other->next;
			if (other != header) free(other);
		}
		else
		{
			link = &other->next;
		}
	}
	free(header);
}

/* ---- the tables of a function (the "language specific data area" Clang and GCC write for C++) ---- */

static il2x_native_uint il2x_unwind_uleb(const unsigned char** at)
{
	il2x_native_uint result = 0;
	unsigned shift = 0;
	unsigned char byte;
	do
	{
		byte = *(*at)++;
		result |= (il2x_native_uint)(byte & 0x7F) << shift;
		shift += 7;
	} while (byte & 0x80);
	return result;
}

static il2x_native_int il2x_unwind_sleb(const unsigned char** at)
{
	il2x_native_uint result = 0;
	unsigned shift = 0;
	unsigned char byte;
	do
	{
		byte = *(*at)++;
		result |= (il2x_native_uint)(byte & 0x7F) << shift;
		shift += 7;
	} while (byte & 0x80);
	if ((byte & 0x40) && shift < sizeof(result) * 8) result |= ~(il2x_native_uint)0 << shift;
	return (il2x_native_int)result;
}

#define IL2X_EH_OMIT 0xFF

/* The size of a value of an encoding that has one (the entries of the table of types). */
static unsigned il2x_unwind_size(unsigned char encoding)
{
	switch (encoding & 0x0F)
	{
		case 0x00: return (unsigned)sizeof(void*);
		case 0x02: case 0x0A: return 2;
		case 0x03: case 0x0B: return 4;
		case 0x04: case 0x0C: return 8;
		default: abort();
	}
}

/* A value of the tables, in one of the encodings of DWARF (DW_EH_PE_*). */
static il2x_native_uint il2x_unwind_read(const unsigned char** at, unsigned char encoding, void* context)
{
	const unsigned char* start = *at;
	il2x_native_uint result;
	if (encoding == IL2X_EH_OMIT) return 0;
	switch (encoding & 0x0F)
	{
		case 0x00: { void* value; memcpy(&value, start, sizeof(value)); result = (il2x_native_uint)value; *at = start + sizeof(value); break; }
		case 0x01: result = il2x_unwind_uleb(at); break;
		case 0x09: result = (il2x_native_uint)il2x_unwind_sleb(at); break;
		case 0x02: { il2x_u16 value; memcpy(&value, start, 2); result = value; *at = start + 2; break; }
		case 0x03: { il2x_u32 value; memcpy(&value, start, 4); result = value; *at = start + 4; break; }
		case 0x04: { il2x_u64 value; memcpy(&value, start, 8); result = (il2x_native_uint)value; *at = start + 8; break; }
		case 0x0A: { il2x_i16 value; memcpy(&value, start, 2); result = (il2x_native_uint)(il2x_native_int)value; *at = start + 2; break; }
		case 0x0B: { il2x_i32 value; memcpy(&value, start, 4); result = (il2x_native_uint)(il2x_native_int)value; *at = start + 4; break; }
		case 0x0C: { il2x_i64 value; memcpy(&value, start, 8); result = (il2x_native_uint)value; *at = start + 8; break; }
		default: abort();
	}
	/* a zero stays one: no address */
	if (result == 0) return 0;
	switch (encoding & 0x70)
	{
		case 0x00: break;
		case 0x10: result += (il2x_native_uint)start; break;
		case 0x20: result += _Unwind_GetTextRelBase(context); break;
		case 0x30: result += _Unwind_GetDataRelBase(context); break;
		case 0x40: result += _Unwind_GetRegionStart(context); break;
		default: abort();
	}
	if (encoding & 0x80)
	{
		void* value;
		memcpy(&value, (const void*)result, sizeof(value));
		result = (il2x_native_uint)value;
	}
	return result;
}

typedef int (*il2x_unwind_filter)(void* information, void* frame);

/* The array a function with filters has named, for the function whose stack pointer is given: the first that is not below it. */
static void** il2x_unwind_frame_of(il2x_native_uint stack)
{
	void** frame = il2x_unwind_frames;
	while (frame != 0 && (il2x_native_uint)frame < stack) frame = (void**)frame[0];
	return frame;
}

int il2x_unwind_personality(int version, int actions, il2x_u64 exception_class, void* exception, void* context)
{
	il2x_unwind_header* header = exception_class == IL2X_UNWIND_CLASS ? (il2x_unwind_header*)exception : 0;
	const unsigned char* at = (const unsigned char*)_Unwind_GetLanguageSpecificData(context);
	const unsigned char* types = 0;
	const unsigned char* action_table;
	const unsigned char* action = 0;
	il2x_native_uint start, address, landing_base, landing = 0, stack;
	il2x_native_int selector = 0;
	unsigned char encoding, types_encoding, sites_encoding;
	int before = 0, found = 0, cleanup = 0, handler = 0;

	if (version != 1) return IL2X_URC_FATAL_PHASE1_ERROR;
	if (at == 0) return IL2X_URC_CONTINUE_UNWIND;
	stack = _Unwind_GetCFA(context);

	if ((actions & IL2X_UA_HANDLER_FRAME) != 0 && header != 0)
	{
		/* the search has asked the handlers of this function, and a filter is asked once */
		landing = header->landing;
		selector = header->selector;
	}
	else
	{
		start = _Unwind_GetRegionStart(context);
		address = _Unwind_GetIPInfo(context, &before);
		/* the address is the one behind the call: the call itself is what the table lists */
		if (!before) address -= 1;

		encoding = *at++;
		landing_base = encoding != IL2X_EH_OMIT ? il2x_unwind_read(&at, encoding, context) : start;
		types_encoding = *at++;
		if (types_encoding != IL2X_EH_OMIT)
		{
			il2x_native_uint offset = il2x_unwind_uleb(&at);
			types = at + offset;
		}
		sites_encoding = *at++;
		{
			il2x_native_uint length = il2x_unwind_uleb(&at);
			action_table = at + length;
		}

		/* the calls of the function, in the order of their addresses */
		while (at < action_table)
		{
			il2x_native_uint site_start = il2x_unwind_read(&at, sites_encoding, 0);
			il2x_native_uint site_length = il2x_unwind_read(&at, sites_encoding, 0);
			il2x_native_uint site_landing = il2x_unwind_read(&at, sites_encoding, 0);
			il2x_native_uint site_action = il2x_unwind_uleb(&at);
			if (address < start + site_start) break;
			if (address < start + site_start + site_length)
			{
				if (site_landing != 0)
				{
					found = 1;
					landing = landing_base + site_landing;
					if (site_action != 0) action = action_table + site_action - 1;
				}
				break;
			}
		}
		if (!found) return IL2X_URC_CONTINUE_UNWIND;

		/* what the landing pad of the call does: its catches, innermost first, and whether it has anything to run for an exception that passes */
		if (action == 0)
		{
			cleanup = 1;
		}
		else
		{
			for (;;)
			{
				const unsigned char* next;
				il2x_native_int filter = il2x_unwind_sleb(&action);
				il2x_native_int distance;
				next = action;
				distance = il2x_unwind_sleb(&next);
				if (filter == 0)
				{
					cleanup = 1;
				}
				else if (filter > 0 && header != 0 && (actions & IL2X_UA_SEARCH_PHASE) != 0)
				{
					/* the type a catch names is the question it asks */
					const unsigned char* entry = types - (il2x_native_uint)filter * il2x_unwind_size(types_encoding);
					il2x_unwind_filter question = (il2x_unwind_filter)il2x_unwind_read(&entry, types_encoding, context);
					if (question != 0 && question(header, il2x_unwind_frame_of(stack)) != 0)
					{
						handler = 1;
						selector = filter;
						break;
					}
				}
				if (distance == 0) break;
				action += distance;
			}
		}

		if ((actions & IL2X_UA_SEARCH_PHASE) != 0)
		{
			if (!handler) return IL2X_URC_CONTINUE_UNWIND;
			header->landing = landing;
			header->selector = selector;
			return IL2X_URC_HANDLER_FOUND;
		}

		/* the second pass, in a function that does not take the exception: only what it has to run */
		if (!cleanup) return IL2X_URC_CONTINUE_UNWIND;
		selector = 0;
	}

	/* The functions below this one are gone, and so are the arrays their filters were given. */
	while (il2x_unwind_frames != 0 && (il2x_native_uint)il2x_unwind_frames < stack) il2x_unwind_frames = (void**)il2x_unwind_frames[0];
	if (header != 0)
	{
		header->landed = 1;
		header->landed_at = stack;
#if defined(IL2X_PORTABLE_GC)
		/* another exception may have been thrown and caught since the throw: this one is the one on its way */
		il2x_gc_set_thrown(header->object);
#endif
	}

	_Unwind_SetGR(context, __builtin_eh_return_data_regno(0), (il2x_native_uint)exception);
	_Unwind_SetGR(context, __builtin_eh_return_data_regno(1), (il2x_native_uint)selector);
	_Unwind_SetIP(context, landing);
	return IL2X_URC_INSTALL_CONTEXT;
}

#endif

/*
 * The catch takes the exception. The handler reads it here when the stack is unwound; the finally blocks
 * that run before that put back what they found here (the code generated for them does).
 */
void il2x_unwind_take(il2x_object* exception)
{
	il2x_exception_current = exception;
}

static int il2x_unwind_taken(il2x_object* exception)
{
	il2x_unwind_take(exception);
	return 1;
}

int il2x_unwind_catch_all(void* information, void* frame)
{
	il2x_object* exception = il2x_unwind_thrown(information);
	(void)frame;
	return exception != 0 ? il2x_unwind_taken(exception) : 0;
}

int il2x_unwind_catch_class(void* information, const il2x_type* type)
{
	il2x_object* exception = il2x_unwind_thrown(information);
	return exception != 0 && il2x_is_instance_of_class(exception, type) != 0 ? il2x_unwind_taken(exception) : 0;
}

int il2x_unwind_catch_interface(void* information, const il2x_type* type)
{
	il2x_object* exception = il2x_unwind_thrown(information);
	return exception != 0 && il2x_is_instance_of_interface(exception, type) != 0 ? il2x_unwind_taken(exception) : 0;
}

il2x_object* il2x_unwind_caught(void)
{
	il2x_object* exception = il2x_exception_current;
	/* what il2x_throw does before it jumps: the functions the exception left no longer retain anything */
	il2x_gc_unwind_shadow(0);
	return exception;
}

void il2x_unwind_unhandled(void)
{
	il2x_object* exception = il2x_unwind_caught();
	/* without a frame to jump to, il2x_throw reports the exception and ends the program */
	il2x_exception_frame_top = 0;
	il2x_throw(exception);
}
