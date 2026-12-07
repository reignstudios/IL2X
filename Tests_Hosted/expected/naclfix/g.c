#include <stdio.h>
#include <gc.h>
int main(void) {
  GC_INIT();
  void* p = GC_MALLOC(100);
  printf("hello boehm %p\n", p);
  return p ? 0 : 1;
}
