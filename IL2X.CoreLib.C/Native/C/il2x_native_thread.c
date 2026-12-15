/*
 * IL2X threads that native code started. See il2x_native_thread.h.
 */
#include "il2x_native_thread.h"

#if defined(IL2X_THREADS) && !defined(IL2X_THREAD_EMULATION)

/* System.Threading.Thread.Detach of the core library */
static void (*il2x_thread_detaching)(void) = 0;

void il2x_thread_on_detach(il2x_fnptr detach)
{
	il2x_thread_detaching = (void (*)(void))detach;
}

void il2x_thread_detach(void)
{
	il2x_callback_frame frame;

	/*
	 * What the program does for a thread that ends is code of the program, so the thread comes in like
	 * for any other call from native code. The collector tells whether this is a thread native code
	 * started with nothing of the program on its stack; every other thread goes back as it came.
	 */
	il2x_callback_enter(&frame);
	if (!frame.gc.attached)
	{
		il2x_callback_leave(&frame);
		return;
	}

	if (il2x_thread_detaching != 0) il2x_thread_detaching();

	/* the end of a thread the program started (il2x_thread.c), in the same order */
	il2x_thread_set_object(0);
#if defined(IL2X_THREAD_STATICS)
	il2x_thread_statics_release();
#endif
	il2x_exception_frame_top = frame.exception_frame;
	il2x_gc_thread_detach();
}

#else

void il2x_thread_detach(void)
{
}

#endif
