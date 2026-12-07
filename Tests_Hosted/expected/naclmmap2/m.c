#include <stdio.h>
#include <sys/mman.h>
#include <errno.h>
#include <stdint.h>
int main(void) {
  size_t page = 65536;
  void* last = (void*)0; /* HEAP_START default 0 */
  void* r = mmap(last, page, PROT_READ|PROT_WRITE, MAP_PRIVATE|MAP_ANONYMOUS, -1, 0);
  printf("mmap0=%p errno=%d\n", r, errno);
  /* second allocation like Boehm advancing last_addr */
  uintptr_t next = ((uintptr_t)r + page + page - 1) & ~(uintptr_t)(page - 1);
  void* r2 = mmap((void*)next, page, PROT_READ|PROT_WRITE, MAP_PRIVATE|MAP_ANONYMOUS, -1, 0);
  printf("mmap1 hint=%p got=%p errno=%d\n", (void*)next, r2, errno);
  /* large initial heap request like GC_INIT */
  void* big = mmap(0, 16*1024*1024, PROT_READ|PROT_WRITE, MAP_PRIVATE|MAP_ANONYMOUS, -1, 0);
  printf("mmap16m=%p errno=%d\n", big, errno);
  return 0;
}
