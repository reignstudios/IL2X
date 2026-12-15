/*
 * The native code of the NativeCallRoots test: a function that stays inside native code for a while and
 * keeps writing over the part of the stack below it, where functions that have returned leave what they
 * had. A collector that looks there for the registers of the code that called this function finds nothing.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project). For the expected output the same file is built as a DLL,
 * which the program loads when it runs on .NET:
 *   cl /LD /DROOTS_DLL Roots.c
 */
#if defined(ROOTS_DLL)
#define ROOTS_API __declspec(dllexport)
#else
#define ROOTS_API
#endif

#if defined(_MSC_VER)
#define ROOTS_NOINLINE __declspec(noinline)
#elif defined(__GNUC__)
#define ROOTS_NOINLINE __attribute__((noinline))
#else
#define ROOTS_NOINLINE
#endif

#define ROOTS_PAD 4096

/* Everything the functions use lies here and not in locals: a local that lives across a call makes the
 * compiler save a register of the caller in this frame, and then the collector finds it there. */
static void (*roots_pause)(void);
static volatile int roots_go;
static volatile int roots_fill;

ROOTS_API void roots_set_pause(void (*pause)(void))
{
	roots_pause = pause;
}

ROOTS_API void roots_release(int go)
{
	roots_go = go;
}

ROOTS_NOINLINE static void roots_scrub(void)
{
	volatile unsigned char pad[ROOTS_PAD];
	int i;
	for (i = 0; i < ROOTS_PAD; i++) pad[i] = (unsigned char)roots_fill;
	roots_fill = pad[ROOTS_PAD / 2] + 1;
}

/* Returns when roots_release(1) was called. Between two looks it gives other threads a turn through pause. */
ROOTS_API int roots_wait(void)
{
	while (!roots_go)
	{
		roots_pause();
		roots_scrub();
		roots_scrub();
		roots_scrub();
		roots_scrub();
	}
	return 7;
}
