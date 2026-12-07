#include <stdio.h>
#include <pthread.h>
static void* t(void* p){ *(int*)p = 42; return 0; }
int main(void){
  pthread_t th; int v=0;
  int rc = pthread_create(&th, 0, t, &v);
  if (rc) { printf("create=%d\n", rc); return 1; }
  pthread_join(th, 0);
  printf("v=%d\n", v);
  return v==42?0:1;
}
