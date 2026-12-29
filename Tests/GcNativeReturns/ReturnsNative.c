/*
 * The native code of the GcNativeReturns test: a function that returns at once, so that the threads of the
 * test spend their time leaving for native code and coming back.
 *
 * 'il2x test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project).
 */
int returns_add(int a, int b)
{
	return a + b;
}
