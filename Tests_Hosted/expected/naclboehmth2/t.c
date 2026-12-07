#include <stdio.h>
#include <pthread.h>
#include <errno.h>
#include <string.h>
#include <gc.h>
static void* t(void* p){
  struct GC_stack_base sb;
  GC_get_stack_base(&sb);
  GC_register_my_thread(&sb);
  *(int*)p = 7;
  GC_unregister_my_thread();
  return 0;
}
int main(void) {
  GC_set_max_heap_size(128u*1024u*1024u);
  GC_INIT();
  GC_allow_register_threads();
  pthread_attr_t a; pthread_t th; int v=0; size_t sz=0;
  pthread_attr_init(&a);
  pthread_attr_setdetachstate(&a, PTHREAD_CREATE_DETACHED);
  pthread_attr_getstacksize(&a, &sz);
  printf("default_stack=%lu\n", (unsigned long)sz);
  if (sz < 1024ul*1024ul) pthread_attr_setstacksize(&a, 1024ul*1024ul);
  int rc = pthread_create(&th, &a, t, &v);
  printf("create=%d %s\n", rc, strerror(rc));
  pthread_attr_destroy(&a);
  if (rc==0) {
    /* detached: spin */
    int i; for(i=0;i<10000000 && v!=7;i++) {}
    printf("v=%d\n", v);
  }
  return rc==0 && v==7 ? 0 : 1;
}
