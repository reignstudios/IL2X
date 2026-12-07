#include <stdio.h>
#include <dirent.h>
#include <errno.h>
#include <string.h>
#include <sys/stat.h>
static void list(const char* p) {
  DIR* d = opendir(p);
  printf("opendir('%s')=%p errno=%d\n", p, (void*)d, errno);
  if (!d) return;
  errno = 0;
  struct dirent* e;
  while ((e = readdir(d))) printf("  '%s'\n", e->d_name);
  printf("  done errno=%d %s\n", errno, strerror(errno));
  closedir(d);
}
int main(void) {
  mkdir("t", 0777);
  FILE* f = fopen("t/ascii.txt", "wb"); if (f) { fputs("a", f); fclose(f); }
  list("t");
  /* UTF-8 e-acute only */
  f = fopen("t/t\xC3\xA9st.txt", "wb"); if (f) { fputs("b", f); fclose(f); }
  list("t");
  /* smart quotes U+2019 as UTF-8 E2 80 99 */
  f = fopen("t/q\xE2\x80\x99q.txt", "wb"); if (f) { fputs("c", f); fclose(f); }
  list("t");
  return 0;
}
