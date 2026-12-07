#include <stdio.h>
#include <pthread.h>
#include <errno.h>
#include <string.h>
#include <gc.h>
static void* t(void* p){ *(int*)p = 7; return 0; }
int main(void) {
  GC_set_max_heap_size(64u*1024u*1024u);
  GC_INIT();
  GC_allow_register_threads();
  pthread_t th; int v=0;
  int rc = pthread_create(&th, 0, t, &v);
  printf("create=%d %s\n", rc, strerror(rc));
  if (rc==0) { pthread_join(th,0); printf("v=%d\n", v); }
  return rc==0 && v==7 ? 0 : 1;
}
