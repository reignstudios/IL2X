/*
 * The host application of the LibraryArguments tests: a C program that is linked with the test program, which
 * IL2X built as a library, and gives it arguments with characters outside ASCII: U+00E9 (e with acute),
 * U+20AC (the euro sign) and U+1F600, a character outside the basic plane, which is four bytes of UTF-8 and
 * two units of UTF-16. One argument is empty. The program prints what arrived as numbers.
 *
 * As it is, the host calls IL2X_Main with the texts as UTF-8, which is what that function takes on every
 * system. With HOST_WIDE (HostWide.c of LibraryArgumentsWide) it calls IL2X_MainW with the same texts as
 * UTF-16, which a library for Windows has besides.
 *
 * The host calls the entry point on its first thread and needs no other. 'il2x test' builds this file with
 * the compiler of the run (the LibraryHost item of the project).
 */
#include <stdio.h>
#include "il2x_library.h"

#if defined(HOST_WIDE) && defined(_WIN32)

static wchar_t host_program[] = L"LibraryArguments";
static wchar_t host_plain[] = L"plain";
static wchar_t host_accent[] = { 'c', 'a', 'f', 0x00E9, 0 };
static wchar_t host_euro[] = { 0x20AC, ' ', '5', 0 };
static wchar_t host_outside[] = { 's', 'm', 'i', 'l', 'e', ' ', 0xD83D, 0xDE00, '!', 0 };
static wchar_t host_empty[] = { 0 };

int main(void)
{
	wchar_t* arguments[7];
	int result;
	arguments[0] = host_program;
	arguments[1] = host_plain;
	arguments[2] = host_accent;
	arguments[3] = host_euro;
	arguments[4] = host_outside;
	arguments[5] = host_empty;
	arguments[6] = 0;

	printf("host: calls the entry point with 5 arguments\n");
	fflush(stdout);
	result = IL2X_MainW(6, arguments);
	printf("host: the entry point returned %d\n", result);
	return result;
}

#else

static char host_program[] = "LibraryArguments";
static char host_plain[] = "plain";
static char host_accent[] = "caf\xC3\xA9";
static char host_euro[] = "\xE2\x82\xAC 5";
static char host_outside[] = "smile \xF0\x9F\x98\x80!";
static char host_empty[] = "";

int main(void)
{
	char* arguments[7];
	int result;
	arguments[0] = host_program;
	arguments[1] = host_plain;
	arguments[2] = host_accent;
	arguments[3] = host_euro;
	arguments[4] = host_outside;
	arguments[5] = host_empty;
	arguments[6] = 0;

	printf("host: calls the entry point with 5 arguments\n");
	fflush(stdout);
	result = IL2X_Main(6, arguments);
	printf("host: the entry point returned %d\n", result);
	return result;
}

#endif
