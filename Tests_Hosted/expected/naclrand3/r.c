#include <stdio.h>
#include <string.h>
#include <irt.h>
#include <nacl/nacl_random.h>
extern size_t (*__nacl_irt_query)(const char *interface_ident, void *table, size_t tablesize);
int main(void) {
  printf("query_fn=%p\n", (void*)__nacl_irt_query); fflush(stdout);
  if (!__nacl_irt_query) { printf("no query\n"); return 3; }
  struct nacl_irt_random r;
  memset(&r, 0, sizeof r);
  size_t n = __nacl_irt_query(NACL_IRT_RANDOM_v0_1, &r, sizeof r);
  printf("query_sz=%lu fn=%p\n", (unsigned long)n, (void*)r.get_random_bytes); fflush(stdout);
  unsigned char b[16]; size_t got=0;
  int rc = nacl_secure_random(b, sizeof b, &got);
  printf("secure rc=%d got=%lu\n", rc, (unsigned long)got); fflush(stdout);
  return 0;
}
