#include <stdio.h>
#include <unistd.h>
#include <fcntl.h>
#include <errno.h>
#include <string.h>
int main(void) {
  int fd = open("t.txt", O_CREAT|O_RDWR|O_TRUNC, 0666);
  write(fd, "hello", 5);
  int a = ftruncate(fd, 2);
  printf("ftruncate fd=%d errno=%d %s\n", a, errno, strerror(errno));
  close(fd);
  int b = truncate("t.txt", 1);
  printf("truncate path=%d errno=%d %s\n", b, errno, strerror(errno));
  return 0;
}
