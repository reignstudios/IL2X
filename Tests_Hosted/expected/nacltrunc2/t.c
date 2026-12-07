#include <stdio.h>
#include <unistd.h>
#include <fcntl.h>
#include <sys/stat.h>
#include <errno.h>
#include <string.h>
static long sz(const char* p){ struct stat st; if(stat(p,&st)) return -1; return (long)st.st_size; }
int main(void) {
  FILE* f = fopen("t.txt","wb+");
  fwrite("hello",1,5,f); fflush(f);
  printf("before=%ld\n", sz("t.txt"));
  int b = truncate("t.txt", 2);
  printf("truncate=%d errno=%d size=%ld\n", b, errno, sz("t.txt"));
  /* reopen and check */
  fclose(f);
  f = fopen("t.txt","rb");
  char buf[8]={0}; size_t n=fread(buf,1,8,f);
  printf("read n=%d '%s'\n", (int)n, buf);
  fclose(f);
  return b==0 && sz("t.txt")==2 ? 0 : 1;
}
