/*
 * The native code of the GcMutatorBench test: what the program was built as. A program cannot ask (asm.js and
 * WebAssembly both report a browser with the architecture Wasm), the C compiler knows.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project). To run the program on .NET the same file is built as a DLL:
 *   cl /LD /DTARGET_DLL Target.c
 */
#if defined(TARGET_DLL)
#define TARGET_API __declspec(dllexport)
#else
#define TARGET_API
#endif

/* 1 for asm.js, the output of the fastcomp Emscripten compiler, and 0 for everything else. */
TARGET_API int bench_is_asmjs(void)
{
#if defined(__asmjs__)
	return 1;
#else
	return 0;
#endif
}
