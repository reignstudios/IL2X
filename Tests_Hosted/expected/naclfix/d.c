#include <stdio.h>
#include <dirent.h>
#include <sys/stat.h>
#include <unistd.h>
#include <errno.h>
#include <string.h>
int main(void) {
  int mk = mkdir("dtest", 0777);
  FILE* f = fopen("dtest/a.txt", "wb");
  if (f) { fputs("hi", f); fclose(f); }
  DIR* d = opendir("dtest");
  printf("mkdir=%d opendir=%p errno=%d %s\n", mk, (void*)d, errno, strerror(errno));
  if (d) {
    struct dirent* e;
    while ((e = readdir(d)) != 0) printf("entry=%s\n", e->d_name);
    closedir(d);
  }
  return d ? 0 : 1;
}
