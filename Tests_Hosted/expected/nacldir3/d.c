#include <stdio.h>
#include <errno.h>
#include <string.h>
#include <sys/stat.h>
#include <dirent.h>
int main(void) {
  int r = mkdir("il2x_file_system_test/a/b/c", 0777);
  printf("mkdir nested=%d errno=%d %s\n", r, errno, strerror(errno));
  r = mkdir("il2x_file_system_test", 0777);
  printf("mkdir root=%d errno=%d\n", r, errno);
  r = mkdir("il2x_file_system_test/a", 0777);
  printf("mkdir a=%d\n", r);
  r = mkdir("il2x_file_system_test/a/b", 0777);
  printf("mkdir b=%d\n", r);
  r = mkdir("il2x_file_system_test/a/b/c", 0777);
  printf("mkdir c=%d\n", r);
  DIR* d = opendir("il2x_file_system_test");
  printf("open root=%p\n", (void*)d);
  if (d) { struct dirent* e; while((e=readdir(d))) printf(" %s\n", e->d_name); closedir(d); }
  return 0;
}
