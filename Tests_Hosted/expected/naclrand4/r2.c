#include <stdio.h>
#include <string.h>
#include <irt.h>
extern size_t (*__nacl_irt_query)(const char *interface_ident, void *table, size_t tablesize);
int main(void) {
  struct nacl_irt_random r;
  unsigned char b[256];
  size_t got;
  int i, rc;
  memset(&r,0,sizeof r);
  __nacl_irt_query(NACL_IRT_RANDOM_v0_1, &r, sizeof r);
  for (i = 0; i < 8; i++) b[i] = 0xAA;
  got = 99;
  rc = r.get_random_bytes(b, 8, &got);
  printf("rc=%d got=%lu bytes=", rc, (unsigned long)got);
  for (i = 0; i < 8; i++) printf("%02x", b[i]);
  printf("\n");
  return 0;
}
