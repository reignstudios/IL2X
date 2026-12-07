#include <stdio.h>
#include <sys/stat.h>
#include <unistd.h>
#include <fcntl.h>
int main(void) {
  int mk = mkdir("il2x_nacl_fs_test", 0777);
  int fd = open("il2x_nacl_fs_test/a.txt", O_CREAT|O_WRONLY|O_TRUNC, 0666);
  int wr = fd>=0 ? (int)write(fd, "hi", 2) : -1;
  if (fd>=0) close(fd);
  int tr = open("il2x_nacl_fs_test/a.txt", O_RDWR);
  int ft = tr>=0 ? ftruncate(tr, 1) : -1;
  if (tr>=0) close(tr);
  printf("mkdir=%d open=%d wr=%d ftruncate=%d\n", mk, fd, wr, ft);
  return (mk==0 && fd>=0 && wr==2 && ft==0) ? 0 : 1;
}
