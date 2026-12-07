#include <stdio.h>
#include <gc.h>
#include "private/gcconfig.h"
int main(void) {
  printf("OS=%s MACH=%s ALIGN=%d WORDSZ=%d page_via_macro\n", OS_TYPE, MACH_TYPE, (int)ALIGNMENT, (int)CPP_WORDSZ);
#ifdef NACL
  printf("NACL defined\n");
#endif
#ifdef I386
  printf("I386 defined\n");
#endif
#ifdef X86_64
  printf("X86_64 defined\n");
#endif
#ifdef USE_MMAP
  printf("USE_MMAP\n");
#endif
#ifdef USE_MMAP_ANON
  printf("USE_MMAP_ANON\n");
#endif
  printf("before GC_INIT\n"); fflush(stdout);
  GC_INIT();
  printf("ok\n");
  return 0;
}
