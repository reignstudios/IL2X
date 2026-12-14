/*
 * IL2X event descriptions: what asking a type for its events (System.Reflection.EventInfo) is built on.
 *
 * A program that was published with assemblies or types as reflectable (--reflect) and that asks a type it
 * only knows at run time for its events (it calls il2x_member_event_count, which the compiler looks for)
 * carries a table with the events of each of those types. The table is emitted with the program and has
 * the rows of the member table (il2x_member.h).
 */
#ifndef IL2X_MEMBEREVENT_H
#define IL2X_MEMBEREVENT_H

#include "il2x_member.h"

typedef struct il2x_event
{
	const char* name;                      /* UTF-8, or 0 when names are stripped */
	il2x_i32 adder;                        /* rows of il2x_methods (il2x_method.h); -1 for an event without one */
	il2x_i32 remover;
} il2x_event;

typedef struct il2x_events
{
	il2x_u32 count;                        /* the events the type declares, in the order of the metadata */
	const il2x_event* events;              /* one without described accessors has -1 for both */
} il2x_events;

/* Emitted with the program: a row for each row of il2x_member_table. */
extern const il2x_events il2x_member_events[];

il2x_i32 il2x_member_event_count(il2x_i32 row);
const char* il2x_member_event_name(il2x_i32 row, il2x_i32 index);               /* 0 when names are stripped */
il2x_i32 il2x_member_event_adder(il2x_i32 row, il2x_i32 index);                 /* -1 without one */
il2x_i32 il2x_member_event_remover(il2x_i32 row, il2x_i32 index);               /* -1 without one */

#endif
