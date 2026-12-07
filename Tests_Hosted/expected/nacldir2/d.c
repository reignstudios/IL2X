#include <stdio.h>
#include <unistd.h>
#include <dirent.h>
#include <sys/stat.h>
#include <string.h>
#include <errno.h>
int main(void) {
  char cwd[1024];
  printf("cwd=%s\n", getcwd(cwd, sizeof cwd) ? cwd : "?");
  /* recreate nested like FileSystem */
  mkdir("il2x_file_system_test", 0777);
  mkdir("il2x_file_system_test/a", 0777);
  mkdir("il2x_file_system_test/a/b", 0777);
  mkdir("il2x_file_system_test/a/b/c", 0777);
  FILE* f = fopen("il2x_file_system_test/one.txt", "wb"); if(f){fputs("1",f);fclose(f);}
  /* unicode-ish name as UTF-8 */
  f = fopen("il2x_file_system_test/t\xC3\xA9st.txt", "wb"); if(f){fputs("8",f);fclose(f);}
  DIR* d = opendir("il2x_file_system_test");
  printf("opendir=%p\n", (void*)d);
  if (!d) return 1;
  struct dirent* e;
  while ((e = readdir(d))) {
    char path[512];
    struct stat st;
    snprintf(path, sizeof path, "il2x_file_system_test/%s", e->d_name);
    int s = stat(path, &st);
    printf("entry='%s' stat=%d errno=%d mode=%o\n", e->d_name, s, errno, (unsigned)st.st_mode);
  }
  closedir(d);
  return 0;
}
