#include <stdio.h>
#include <string.h>
#include <irt.h>
extern size_t (*__nacl_irt_query)(const char *interface_ident, void *table, size_t tablesize);
int main(void) {
  struct nacl_irt_random r;
  unsigned char b[32];
  size_t got = 0;
  int rc;
  memset(&r, 0, sizeof r);
  size_t n = __nacl_irt_query(NACL_IRT_RANDOM_v0_1, &r, sizeof r);
  printf("n=%lu sizeof=%lu fn=%p\n", (unsigned long)n, (unsigned long)sizeof r, (void*)r.get_random_bytes);
  fflush(stdout);
  if (!r.get_random_bytes) return 1;
  rc = r.get_random_bytes(b, 32, &got);
  printf("direct rc=%d got=%lu b0=%u\n", rc, (unsigned long)got, b[0]);
  fflush(stdout);
  /* try smaller */
  got = 0;
  rc = r.get_random_bytes(b, 1, &got);
  printf("1byte rc=%d got=%lu\n", rc, (unsigned long)got);
  fflush(stdout);
  return 0;
}
