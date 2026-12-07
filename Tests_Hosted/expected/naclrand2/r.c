#include <stdio.h>
#include <string.h>
#include <errno.h>
#include <irt.h>
int main(void) {
  struct nacl_irt_random r;
  size_t got = 0;
  unsigned char b[32];
  memset(&r, 0, sizeof r);
  size_t n = __nacl_irt_query(NACL_IRT_RANDOM_v0_1, &r, sizeof r);
  printf("query=%lu get_random=%p\n", (unsigned long)n, (void*)r.get_random_bytes);
  if (n == sizeof r && r.get_random_bytes) {
    int rc = r.get_random_bytes(b, sizeof b, &got);
    printf("irt rc=%d got=%lu b0=%u\n", rc, (unsigned long)got, b[0]);
    return rc == 0 && got == 32 ? 0 : 2;
  }
  return 1;
}
