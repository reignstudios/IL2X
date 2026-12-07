#include <stdio.h>
#include <gc.h>
int main(void){ GC_INIT(); void*p=GC_MALLOC(16); printf("%p\n",p); return 0; }
