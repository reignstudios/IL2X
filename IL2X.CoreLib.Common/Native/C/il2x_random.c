/*
 * IL2X random numbers of the operating system. See il2x_random.h.
 *
 * C has no source of numbers nobody can guess, so each platform has its own code:
 *
 *   Windows        Windows 7 and later: BCryptGenRandom of bcrypt.dll with the generator the system prefers.
 *                  Windows XP and Vista: RtlGenRandom (SystemFunction036 of advapi32.dll); Vista has
 *                  bcrypt.dll, but not the choice of the generator the system prefers. Which of the two a
 *                  program has is decided by its platform when it is compiled (IL2X_WINDOWS_HAS); neither
 *                  is tried when the other is missing. Like the other libraries of Windows the runtime
 *                  uses, the library is loaded when it is first needed and not linked.
 *   POSIX systems  the device /dev/urandom
 *   anything else  none: il2x_random_bytes returns 0. Platforms with a source add their own block below.
 *
 * Define IL2X_NO_RANDOM to build without any of this.
 */
#include "il2x_random.h"

#if defined(_WIN32) && !defined(IL2X_NO_RANDOM)

typedef il2x_native_int (__stdcall *il2x_random_farproc)(void);
typedef long (__stdcall *il2x_random_bcrypt)(void* algorithm, unsigned char* buffer, unsigned long count, unsigned long flags);
typedef unsigned char (__stdcall *il2x_random_rtl)(void* buffer, unsigned long count);

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* fileName);
__declspec(dllimport) il2x_random_farproc __stdcall GetProcAddress(void* module, const char* name);
#define IL2X_RANDOM_MODULE(library) (library)
#else
#define IL2X_RANDOM_MODULE(library) ((HMODULE)(library))
#endif

#define IL2X_RANDOM_SYSTEM_PREFERRED 0x00000002ul /* BCRYPT_USE_SYSTEM_PREFERRED_RNG */

/*
 * The functions, looked up once. Threads that get here at the same time look them up more than once and
 * store the same addresses, which does no harm.
 */
static il2x_random_bcrypt il2x_random_bcrypt_function = 0;
static il2x_random_rtl il2x_random_rtl_function = 0;
static il2x_bool il2x_random_loaded = 0;

static void il2x_random_load(void)
{
#if IL2X_WINDOWS_HAS(0x0601)
	void* library = (void*)LoadLibraryW(L"bcrypt.dll");
	if (library != 0) il2x_random_bcrypt_function = (il2x_random_bcrypt)GetProcAddress(IL2X_RANDOM_MODULE(library), "BCryptGenRandom");
#else
	void* library = (void*)LoadLibraryW(L"advapi32.dll");
	if (library != 0) il2x_random_rtl_function = (il2x_random_rtl)GetProcAddress(IL2X_RANDOM_MODULE(library), "SystemFunction036");
#endif
	il2x_random_loaded = 1;
}

il2x_bool il2x_random_bytes(il2x_u8* buffer, il2x_i32 count)
{
	if (count <= 0) return 1;
	if (!il2x_random_loaded) il2x_random_load();

	if (il2x_random_bcrypt_function != 0)
	{
		return (il2x_bool)(il2x_random_bcrypt_function(0, (unsigned char*)buffer, (unsigned long)count, IL2X_RANDOM_SYSTEM_PREFERRED) >= 0);
	}
	if (il2x_random_rtl_function != 0) return (il2x_bool)(il2x_random_rtl_function(buffer, (unsigned long)count) != 0);
	return 0;
}

#elif defined(__EMSCRIPTEN__) && !defined(IL2X_NO_RANDOM)

#include <stddef.h>

/*
 * Node under Windows has no /dev/urandom even with NODERAWFS. Emscripten has getentropy from 2.0.5 on
 * and maps it to Node crypto / Web Crypto. Fastcomp 1.40 (asm.js) has no getentropy, so the asm.js link
 * supplies il2x_em_getentropy via --js-library (HostedToolchain).
 *
 * The version of Emscripten comes from <emscripten/version.h> where that header exists (3.1.4 and later,
 * and the only source from 3.1.23 on) and from the command line of emcc before that (fastcomp included).
 * The header names the numbers in upper case; the lower case names are the older ones. A version that
 * has neither is older than 1.39.14.
 */
#if !defined(IL2X_EMSCRIPTEN_HAS_GETENTROPY)
#if defined(__has_include)
#if __has_include(<emscripten/version.h>)
#include <emscripten/version.h>
#endif
#endif
#if defined(__EMSCRIPTEN_MAJOR__)
#define IL2X_EMSCRIPTEN_VERSION (__EMSCRIPTEN_MAJOR__ * 10000 + __EMSCRIPTEN_MINOR__ * 100 + __EMSCRIPTEN_TINY__)
#elif defined(__EMSCRIPTEN_major__)
#define IL2X_EMSCRIPTEN_VERSION (__EMSCRIPTEN_major__ * 10000 + __EMSCRIPTEN_minor__ * 100 + __EMSCRIPTEN_tiny__)
#else
#define IL2X_EMSCRIPTEN_VERSION 0
#endif
#if IL2X_EMSCRIPTEN_VERSION >= 20005
#define IL2X_EMSCRIPTEN_HAS_GETENTROPY 1
#else
#define IL2X_EMSCRIPTEN_HAS_GETENTROPY 0
#endif
#endif

#if IL2X_EMSCRIPTEN_HAS_GETENTROPY
/* Declared here: <unistd.h> hides it from strict ISO C (-std=c89). */
int getentropy(void* buffer, size_t length);
#else
/* Implemented in the JS library the asm.js link adds (HostedToolchain). */
int il2x_em_getentropy(void* buffer, unsigned long count);
#endif

il2x_bool il2x_random_bytes(il2x_u8* buffer, il2x_i32 count)
{
	il2x_i32 done = 0;
	if (count <= 0) return 1;
	while (done != count)
	{
		il2x_i32 chunk = count - done;
		if (chunk > 256) chunk = 256; /* getentropy limit on several systems */
#if IL2X_EMSCRIPTEN_HAS_GETENTROPY
		if (getentropy(buffer + done, (size_t)chunk) != 0) return 0;
#else
		if (il2x_em_getentropy(buffer + done, (unsigned long)chunk) != 0) return 0;
#endif
		done += chunk;
	}
	return 1;
}

#elif defined(__native_client__) && !defined(IL2X_NO_RANDOM)

#include <stddef.h>
#include <nacl/nacl_random.h>

/*
 * IRT nacl-irt-random-0.1 via libnacl (nacl_secure_random). Requires an IRT matched to sel_ldr
 * (pepper_37 irt_core with pepper_37 sel_ldr); a mismatched irt_core can query the interface but
 * return EINVAL from get_random_bytes.
 */
il2x_bool il2x_random_bytes(il2x_u8* buffer, il2x_i32 count)
{
	il2x_i32 done = 0;
	if (count <= 0) return 1;
	while (done != count)
	{
		size_t written = 0;
		if (nacl_secure_random(buffer + done, (size_t)(count - done), &written) != 0 || written == 0) return 0;
		done += (il2x_i32)written;
	}
	return 1;
}

#elif (defined(__unix__) || defined(__unix) || defined(__APPLE__)) && !defined(IL2X_NO_RANDOM)

#include <errno.h>
#include <fcntl.h>
#include <unistd.h>

il2x_bool il2x_random_bytes(il2x_u8* buffer, il2x_i32 count)
{
	int device;
	il2x_i32 done = 0;

	if (count <= 0) return 1;

	do
	{
		device = open("/dev/urandom", O_RDONLY);
	}
	while (device < 0 && errno == EINTR);
	if (device < 0) return 0;

	while (done != count)
	{
		long received = (long)read(device, buffer + done, (size_t)(count - done));
		if (received > 0) done += (il2x_i32)received;
		else if (received == 0 || errno != EINTR) break;
	}

	close(device);
	return (il2x_bool)(done == count);
}

#else

il2x_bool il2x_random_bytes(il2x_u8* buffer, il2x_i32 count)
{
	(void)buffer;
	return (il2x_bool)(count <= 0);
}

#endif
