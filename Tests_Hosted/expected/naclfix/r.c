#include <stdio.h>
#include <nacl/nacl_random.h>
int main(void) {
  unsigned char b[32];
  size_t n = 0;
  int rc = nacl_secure_random(b, sizeof b, &n);
  printf("rc=%d n=%lu b0=%u b1=%u\n", rc, (unsigned long)n, b[0], b[1]);
  return rc == 0 && n == 32 ? 0 : 1;
}
