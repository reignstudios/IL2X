#include <stdio.h>
#include <fcntl.h>
#include <unistd.h>
int main(void) {
  int fd = open("/dev/urandom", O_RDONLY);
  unsigned char b[8];
  int n = fd >= 0 ? (int)read(fd, b, 8) : -1;
  printf("fd=%d n=%d\n", fd, n);
  return fd >= 0 && n == 8 ? 0 : 1;
}
