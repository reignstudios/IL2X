/*
 * IL2X exceptions through the unwinder of the system (LLVM target).
 *
 * The other targets keep a chain of frames with a setjmp each, and il2x_throw jumps to the innermost one
 * (il2x_runtime.h). The functions the LLVM target generates have none of that: a throw hands the exception
 * to the unwinder of the system, which finds the handler in the tables every function has for unwinding.
 * Entering a try block costs nothing that way, and the unwinder works in two passes like .NET: it first
 * asks the handlers on the stack, innermost first, whether they take the exception, and then runs the
 * finally blocks up to the one that does.
 *
 * Windows: a throw raises an exception of the system (RaiseException). What the IR of a function says
 * about its handlers is the same as what Clang writes for __try, __except and __finally of C, and the
 * handler of C reads the tables (__C_specific_handler).
 *
 * Every other system (the unwinder of the Itanium C++ ABI: Linux, macOS): a throw is _Unwind_RaiseException
 * with a header of IL2X's own in front of the object. The IR of a function has landing pads, and the one
 * who reads its tables is a function of this file (il2x_unwind_personality). What a landing pad names as
 * the "type" it catches is the address of the same question a catch asks on Windows (a function), which
 * that function calls while the unwinder looks for the handler.
 *
 * The frames of il2x_runtime.h stay empty in such a program, and il2x_throw is only called to report an
 * exception nothing caught (il2x_unwind_unhandled).
 */
#ifndef IL2X_UNWIND_H
#define IL2X_UNWIND_H

#include "il2x_runtime.h"

/* Throws the exception. Throwing null throws NullReferenceException, as in il2x_throw. */
IL2X_NORETURN void il2x_unwind_throw(il2x_object* exception);

/*
 * What a catch asks while the system looks for the handler of an exception (the filter of __except):
 * 'information' is what the system gives a filter (EXCEPTION_POINTERS on Windows; the header of the
 * exception where il2x_unwind_personality asks). The result is 1 when the catch
 * takes the exception, an exception of IL2X of the class or with the interface, and 0 when the search goes
 * on. A catch that takes it finds the object with il2x_unwind_caught once the stack is unwound.
 */
int il2x_unwind_catch_all(void* information, void* frame);
int il2x_unwind_catch_class(void* information, const il2x_type* type);
int il2x_unwind_catch_interface(void* information, const il2x_type* type);

/*
 * Always 1, and read as volatile by the code that runs a finally block for an exception, which asks it
 * whether to run the block. The question keeps a way around the call of the block in the code, and with it
 * the place where the exception goes on afterwards: LLVM reads from that place which try blocks the block
 * lies in. A block that always throws would otherwise have none, its exception would look for its handler
 * in the caller, and the catch and finally blocks around it in the same function would be passed over.
 */
extern volatile il2x_bool il2x_unwind_handlers_run;

/*
 * For a region with filters (catch ... when), whose question is a function generated with the program:
 * the object of the exception the system asks about, null for an exception that is not one of IL2X, and
 * the note that the region takes it (what the three functions above do when they say 1).
 */
il2x_object* il2x_unwind_thrown(void* information);
void il2x_unwind_take(il2x_object* exception);

/* The exception a catch has just taken: called first thing where the handler starts. */
il2x_object* il2x_unwind_caught(void);

#if !defined(_WIN32)
/*
 * Who reads the tables of a function with handlers when an exception passes (its personality function).
 * Nothing calls it by name.
 */
int il2x_unwind_personality(int version, int actions, il2x_u64 exception_class, void* exception, void* context);

/*
 * Called where an exception has arrived at the catch that takes it, with what the landing pad was given:
 * the object becomes il2x_exception_current, where il2x_unwind_caught reads it, and the header is freed.
 */
void il2x_unwind_landed(void* exception);

/*
 * A function with filters (catch ... when) names the memory its filter functions use: 'frame' is an array
 * of pointers in its own frame, whose first element belongs to this file and whose others are the
 * addresses. A filter function is given the array of the function it belongs to as its second argument.
 * The function takes the array out again before it returns; when an exception leaves it, this file does.
 */
void il2x_unwind_frame_push(void** frame);
void il2x_unwind_frame_pop(void** frame);
#endif

/*
 * The end of a function the runtime or native code calls with nothing of the program below it on the
 * stack (the entry point, the method of a thread, a method native code calls): the exception that arrived
 * there is reported as il2x_throw reports one without a frame to go to, and the program ends.
 */
IL2X_NORETURN void il2x_unwind_unhandled(void);

#endif
