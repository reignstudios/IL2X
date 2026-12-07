#include <stdio.h>
#include <errno.h>
#include <string.h>
int main(void){ errno=75; printf("%d %s\n", errno, strerror(75)); return 0; }
