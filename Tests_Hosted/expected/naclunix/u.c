#include <stdio.h>
int main(void) {
#if defined(__unix__)
  puts("unix");
#endif
#if defined(__unix)
  puts("unix2");
#endif
#if defined(__native_client__)
  puts("nacl");
#endif
#if defined(__APPLE__)
  puts("apple");
#endif
  return 0;
}
