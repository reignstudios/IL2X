#include <stdio.h>
#include <errno.h>
#include <string.h>
#include <sys/mman.h>
#include "private/gcconfig.h"
/* Mimic GC_unix_mmap_get_mem */
#ifndef HBLKSIZE
/* from gc_priv typically 4096 */
#endif
int main(void) {
  size_t page = GETPAGESIZE();
  size_t hblk = 4096;
  size_t bytes = 16 * hblk; /* MINHINCR often 16 */
  size_t round = (bytes + page - 1) & ~(page - 1);
  printf("page=%lu round=%lu HBLK-align check\n", (unsigned long)page, (unsigned long)round);
  void* result = mmap(0, round, PROT_READ|PROT_WRITE, MAP_PRIVATE|MAP_ANONYMOUS, -1, 0);
  printf("mmap=%p errno=%d %s\n", result, errno, strerror(errno));
  if (result != MAP_FAILED) {
    printf("aligned_to_hblk=%d\n", ((unsigned long)result % hblk) == 0);
  }
  /* With PROT_EXEC like GC may request */
  void* ex = mmap(0, round, PROT_READ|PROT_WRITE|PROT_EXEC, MAP_PRIVATE|MAP_ANONYMOUS, -1, 0);
  printf("mmap_exec=%p errno=%d %s\n", ex, errno, strerror(errno));
  return 0;
}
