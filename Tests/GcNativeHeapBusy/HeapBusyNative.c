/*
 * The native code of the GcNativeHeapBusy test: a function that does nothing but take memory from the heap of
 * the C library and give it back.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project), so its malloc and free are the ones the collector uses.
 */
#include <stddef.h>
#include <stdlib.h>

/* takes and gives back 'count' blocks of changing sizes; returns how many of them held what was written */
int heap_busy_rounds(int count)
{
	/*
	 * The compiler cannot know what it reads back from a volatile place, so it keeps malloc and free. The
	 * place is a local: several threads are in this function at a time.
	 */
	unsigned char* volatile kept;
	int intact = 0;
	int i;
	for (i = 0; i != count; ++i)
	{
		size_t size = 16 + (size_t)(i % 61) * 24;
		unsigned char* block = (unsigned char*)malloc(size);
		if (block == 0) continue;
		block[0] = (unsigned char)i;
		block[size - 1] = (unsigned char)(i + 1);
		kept = block;
		block = kept;
		if (block[0] == (unsigned char)i && block[size - 1] == (unsigned char)(i + 1)) ++intact;
		free(block);
	}
	return intact;
}
