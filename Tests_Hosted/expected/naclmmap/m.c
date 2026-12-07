#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/mman.h>
#include <unistd.h>
#include <errno.h>
int main(void) {
  size_t page = 65536;
  void* p = mmap(0, page, PROT_READ|PROT_WRITE, MAP_PRIVATE|MAP_ANONYMOUS, -1, 0);
  printf("mmap=%p errno=%d\n", p, errno);
  if (p != MAP_FAILED) { memset(p, 1, 16); printf("write ok\n"); }
  void* s = sbrk(page);
  printf("sbrk=%p errno=%d\n", s, errno);
  void* m = malloc(4112);
  printf("malloc=%p\n", m);
  return 0;
}
