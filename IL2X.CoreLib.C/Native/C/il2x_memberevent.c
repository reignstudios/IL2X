/*
 * IL2X event descriptions: reads the table of the events of the reflectable types the compiler emits with the program.
 */
#include "il2x_memberevent.h"

il2x_i32 il2x_member_event_count(il2x_i32 row)
{
	return (il2x_i32)il2x_member_events[row].count;
}

const char* il2x_member_event_name(il2x_i32 row, il2x_i32 index)
{
	return il2x_member_events[row].events[index].name;
}

il2x_i32 il2x_member_event_adder(il2x_i32 row, il2x_i32 index)
{
	return il2x_member_events[row].events[index].adder;
}

il2x_i32 il2x_member_event_remover(il2x_i32 row, il2x_i32 index)
{
	return il2x_member_events[row].events[index].remover;
}
