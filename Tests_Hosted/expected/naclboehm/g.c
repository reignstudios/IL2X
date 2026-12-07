#include <stdio.h>
#include <gc.h>
int main(void) {
  /* Cap heap early so GC_INIT does not try to reserve a huge arena under sel_ldr. */
  GC_set_max_heap_size(8 * 1024 * 1024);
  printf("before init\n"); fflush(stdout);
  GC_INIT();
  printf("after init\n"); fflush(stdout);
  void* p = GC_MALLOC(100);
  printf("alloc=%p\n", p); fflush(stdout);
  return p ? 0 : 1;
}
