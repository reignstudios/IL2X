#include <stdio.h>
#include <nacl/nacl_random.h>
int main(void) {
  unsigned char a[32], b[32];
  size_t na=0, nb=0;
  int ra = nacl_secure_random(a, 32, &na);
  int rb = nacl_secure_random(b, 32, &nb);
  int diff = 0, i;
  for (i=0;i<32;i++) diff += a[i]!=b[i];
  printf("ra=%d na=%lu rb=%d nb=%lu diff=%d\n", ra, (unsigned long)na, rb, (unsigned long)nb, diff);
  return ra==0 && rb==0 && na==32 && nb==32 && diff>0 ? 0 : 1;
}
