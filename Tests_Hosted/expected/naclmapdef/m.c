#include <stdio.h>
#include <sys/mman.h>
int main(void) {
#ifdef MAP_ANONYMOUS
  printf("MAP_ANONYMOUS=%d\n", MAP_ANONYMOUS);
#else
  printf("no MAP_ANONYMOUS\n");
#endif
#ifdef MAP_ANON
  printf("MAP_ANON=%d\n", MAP_ANON);
#else
  printf("no MAP_ANON\n");
#endif
  return 0;
}
