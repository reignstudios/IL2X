/*
 * IL2X runtime implementation. See il2x_runtime.h.
 *
 * Define IL2X_NO_STDIO to build without <stdio.h> (unhandled exceptions then end the program silently).
 */
#include "il2x_runtime.h"

#if defined(IL2X_THREAD_EMULATION)
#include "il2x_resumable.h"
#endif

#if defined(IL2X_DYNAMIC_CASTS)
#include "il2x_dynamic_cast.h"
#endif

#include <stdlib.h>
#include <string.h>
#include <math.h>

#ifndef IL2X_NO_STDIO
#include <stdio.h>
#endif

/* Exit code of a program that ends with an unhandled exception. */
#ifndef IL2X_UNHANDLED_EXCEPTION_EXIT_CODE
#define IL2X_UNHANDLED_EXCEPTION_EXIT_CODE 255
#endif

IL2X_THREAD_LOCAL il2x_exception_frame* il2x_exception_frame_top = 0;
IL2X_THREAD_LOCAL il2x_object* il2x_exception_current = 0;
#if defined(IL2X_SETJMP_PER_CALL)
/* the frame il2x_throw unwound to; read by the function of that frame right after its setjmp returns */
IL2X_THREAD_LOCAL il2x_exception_frame* il2x_exception_frame_landed = 0;
#endif

#if defined(IL2X_THREADS)
/* set on the thread that called il2x_runtime_init; a thread native code started reads 0 */
static IL2X_THREAD_LOCAL il2x_bool il2x_on_main_thread = 0;

il2x_bool il2x_thread_is_main(void)
{
	return il2x_on_main_thread;
}
#endif

/*
 * Collectors do not look into thread local storage, so this is not what keeps the object alive: the core
 * library holds the object of the main thread in a static field, the objects of the threads native code
 * started in a list, and the entry function of every other thread holds its object on the stack for as
 * long as the thread runs.
 */
static IL2X_THREAD_LOCAL il2x_object* il2x_thread_object = 0;

il2x_object* il2x_thread_get_object(void)
{
	return il2x_thread_object;
}

void il2x_thread_set_object(il2x_object* thread)
{
	il2x_thread_object = thread;
}

/* ---- thread static fields ---- */

#if defined(IL2X_THREAD_STATICS)

IL2X_THREAD_LOCAL char* il2x_thread_statics = 0;

/* What all thread static fields of the program take; only grows while the program starts, on the main thread. */
static size_t il2x_thread_statics_size = 0;

size_t il2x_thread_static_add(size_t size)
{
	size_t alignment = size >= 16 ? 16 : 8;
	size_t offset = (il2x_thread_statics_size + alignment - 1) / alignment * alignment;
	il2x_thread_statics_size = offset + size;
	return offset;
}

/*
 * The block starts at a multiple of 16 inside what the collector hands out, and the address the collector
 * gave lies in the pointer-sized word before it (not a reference to an object, so the collector passes over it).
 */
char* il2x_thread_statics_create(void)
{
	size_t size = il2x_thread_statics_size + 16 + sizeof(void*);
	char* memory = (char*)il2x_gc_alloc_roots(size);
	char* block;
	if (memory == 0)
	{
		fprintf(stderr, "Out of memory for the thread static fields of a thread\n");
		fflush(stderr);
		abort();
	}
	block = memory + sizeof(void*);
	block += (16 - (size_t)block % 16) % 16;
	*(void**)(block - sizeof(void*)) = memory;
	il2x_thread_statics = block;
	return block;
}

void il2x_thread_statics_release(void)
{
	char* block = il2x_thread_statics;
	if (block == 0) return;
	il2x_thread_statics = 0;
	il2x_gc_free_roots(*(void**)(block - sizeof(void*)));
}

#endif /* IL2X_THREAD_STATICS */

/* ---- startup ---- */

#if defined(IL2X_THREADS)
void il2x_thread_shutdown(void); /* il2x_thread.c, which is part of every program that starts threads */
#endif

#if defined(_WIN32) && !defined(__EMSCRIPTEN__) && !defined(__native_client__)
/* Declared here instead of including <windows.h> (see other runtime files). */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall GetCurrentProcess(void);
#if IL2X_WINDOWS_11
__declspec(dllimport) int __stdcall IsWow64Process2(void* process, unsigned short* processMachine, unsigned short* nativeMachine);
#else
__declspec(dllimport) void __stdcall GetNativeSystemInfo(void* info);
__declspec(dllimport) long __stdcall RegOpenKeyExA(void* key, const char* subKey, unsigned long options, unsigned long access, void** result);
__declspec(dllimport) long __stdcall RegQueryValueExA(void* key, const char* name, unsigned long* reserved, unsigned long* type, unsigned char* data, unsigned long* size);
__declspec(dllimport) long __stdcall RegCloseKey(void* key);
#endif
#endif
#if !IL2X_WINDOWS_11 && (defined(_MSC_VER) || defined(__clang__))
/* the registry functions of the check below; the program starts with it, so the library is linked and not loaded later */
#pragma comment(lib, "advapi32.lib")
#endif
#endif

#if (defined(__APPLE__) || defined(__linux__)) && !defined(__EMSCRIPTEN__) && !defined(__native_client__)
#include <sys/utsname.h>
#if defined(__linux__)
#include <unistd.h>
#endif
#if defined(__APPLE__)
/* <sys/sysctl.h> hides it under _POSIX_C_SOURCE (see il2x_platform.h). */
int sysctlbyname(const char* name, void* oldp, size_t* oldlenp, void* newp, size_t newlen);
#endif
#endif

/*
 * IL2X_TARGET_ARCH_* is what the compiler of IL2X says the program is built for, and the check below compares
 * it with the machine. So it has to be what the C compiler really builds for: a C compiler that was set up for
 * another processor (the x64 tools of Visual Studio on Windows ARM64) would otherwise make a program that
 * passes the check and runs emulated. Such a build does not compile.
 */
#if !defined(__EMSCRIPTEN__) && !defined(__native_client__)
#if defined(_M_ARM64EC)
#error "IL2X: ARM64EC is not supported; build for arm64"
#elif defined(_M_X64) || defined(_M_AMD64) || defined(__x86_64__) || defined(__amd64__)
#define IL2X_COMPILED_ARCH_X64 1
#elif defined(_M_IX86) || defined(__i386__)
#define IL2X_COMPILED_ARCH_X86 1
#elif defined(_M_ARM64) || defined(__aarch64__)
#define IL2X_COMPILED_ARCH_ARM64 1
#elif defined(_M_ARM) || defined(__arm__)
#define IL2X_COMPILED_ARCH_ARM 1
#elif defined(__riscv) && defined(__riscv_xlen) && __riscv_xlen == 64
#define IL2X_COMPILED_ARCH_RISCV64 1
#endif
#if (defined(IL2X_TARGET_ARCH_X64) && !defined(IL2X_COMPILED_ARCH_X64)) \
	|| (defined(IL2X_TARGET_ARCH_X86) && !defined(IL2X_COMPILED_ARCH_X86)) \
	|| (defined(IL2X_TARGET_ARCH_ARM64) && !defined(IL2X_COMPILED_ARCH_ARM64)) \
	|| (defined(IL2X_TARGET_ARCH_ARM) && !defined(IL2X_COMPILED_ARCH_ARM)) \
	|| (defined(IL2X_TARGET_ARCH_RISCV64) && !defined(IL2X_COMPILED_ARCH_RISCV64))
#error "IL2X: the C compiler builds for another processor architecture than the program was generated for (--arch)"
#endif
#if defined(IL2X_SKIP_NATIVE_ARCH_CHECK)
#error "IL2X: the check of the processor architecture cannot be turned off; a program runs only on the processor it was built for"
#endif
#endif

/*
 * Fail before GC init when the OS native CPU architecture is not the one this binary was built for
 * (including emulation: x64-on-ARM64, WOW64, Rosetta). Hosted guests (wasm, asm.js, NaCl) are native to
 * their VM or sandbox and have no check. A desktop build always has it: it goes by what the C compiler
 * builds for (IL2X_COMPILED_ARCH_*), so no definition that is left out or added takes it away.
 */
static void il2x_require_native_architecture(void)
{
#if defined(__EMSCRIPTEN__) || defined(__native_client__)
	return;
#elif defined(_WIN32)
	{
		/*
		 * Which processor the machine has is asked with what the Windows of the platform has, chosen when the
		 * program is compiled:
		 *
		 *   Windows 11       IsWow64Process2, which names the processor of the machine whatever the process is.
		 *   older platforms  GetNativeSystemInfo (Windows XP and later), which does the same for a 32 bit
		 *                    program on a 64 bit Windows. Such a program can still be started on a later
		 *                    Windows for ARM64, which emulates x86 and x64 and tells an emulated program that
		 *                    the machine has its processor. What the machine has is then read where Windows
		 *                    itself keeps it, with the registry functions every Windows has: the value
		 *                    PROCESSOR_ARCHITECTURE of the key below is the one of the system ("ARM64"),
		 *                    while the environment of an emulated process is given another.
		 */
#if !IL2X_WINDOWS_11
		typedef struct il2x_system_info
		{
			unsigned short wProcessorArchitecture;
			unsigned short wReserved;
			unsigned long dwPageSize;
			void* lpMinimumApplicationAddress;
			void* lpMaximumApplicationAddress;
			unsigned long* dwActiveProcessorMask;
			unsigned long dwNumberOfProcessors;
			unsigned long dwProcessorType;
			unsigned long dwAllocationGranularity;
			unsigned short wProcessorLevel;
			unsigned short wProcessorRevision;
		} il2x_system_info;
		il2x_system_info info;
#else
		unsigned short process_machine = 0;
#endif
		unsigned short native_machine = 0;
		const char* app_arch;
		const char* os_arch;

		/* IMAGE_FILE_MACHINE_* */
		enum { IL2X_IMAGE_FILE_MACHINE_I386 = 0x014c, IL2X_IMAGE_FILE_MACHINE_AMD64 = 0x8664,
			IL2X_IMAGE_FILE_MACHINE_ARMNT = 0x01c4, IL2X_IMAGE_FILE_MACHINE_ARM64 = 0xaa64 };

#if defined(IL2X_COMPILED_ARCH_X64)
		app_arch = "x64";
#elif defined(IL2X_COMPILED_ARCH_X86)
		app_arch = "x86";
#elif defined(IL2X_COMPILED_ARCH_ARM64)
		app_arch = "arm64";
#elif defined(IL2X_COMPILED_ARCH_ARM)
		app_arch = "arm";
#else
		/* a processor IL2X has no name for: nothing to compare */
		return;
#endif

#if IL2X_WINDOWS_11
		if (!IsWow64Process2(GetCurrentProcess(), &process_machine, &native_machine)) native_machine = 0;
#else
		memset(&info, 0, sizeof(info));
		info.wProcessorArchitecture = 0xffff;
		GetNativeSystemInfo(&info);
		/* PROCESSOR_ARCHITECTURE_* */
		if (info.wProcessorArchitecture == 9) native_machine = (unsigned short)IL2X_IMAGE_FILE_MACHINE_AMD64;
		else if (info.wProcessorArchitecture == 0) native_machine = (unsigned short)IL2X_IMAGE_FILE_MACHINE_I386;
		else if (info.wProcessorArchitecture == 12) native_machine = (unsigned short)IL2X_IMAGE_FILE_MACHINE_ARM64;
		else if (info.wProcessorArchitecture == 5) native_machine = (unsigned short)IL2X_IMAGE_FILE_MACHINE_ARMNT;
		else native_machine = 0;
#if !defined(IL2X_COMPILED_ARCH_ARM64)
		{
			/* HKEY_LOCAL_MACHINE, KEY_QUERY_VALUE; an ARM64 program is emulated nowhere and needs no second question */
			void* key = 0;
			char text[32];
			unsigned long size = (unsigned long)sizeof(text) - 1;
			unsigned long type = 0;
			if (RegOpenKeyExA((void*)(size_t)0x80000002UL, "SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Environment", 0, 0x0001, &key) == 0)
			{
				if (RegQueryValueExA(key, "PROCESSOR_ARCHITECTURE", 0, &type, (unsigned char*)text, &size) == 0 && (type == 1 || type == 2))
				{
					text[size < sizeof(text) ? size : sizeof(text) - 1] = 0;
					if (strcmp(text, "ARM64") == 0) native_machine = (unsigned short)IL2X_IMAGE_FILE_MACHINE_ARM64;
				}
				RegCloseKey(key);
			}
		}
#endif
#endif

		if (native_machine == IL2X_IMAGE_FILE_MACHINE_AMD64) os_arch = "x64";
		else if (native_machine == IL2X_IMAGE_FILE_MACHINE_I386) os_arch = "x86";
		else if (native_machine == IL2X_IMAGE_FILE_MACHINE_ARM64) os_arch = "arm64";
		else if (native_machine == IL2X_IMAGE_FILE_MACHINE_ARMNT) os_arch = "arm";
		else os_arch = "unknown";

#if defined(IL2X_COMPILED_ARCH_X64)
		if (native_machine == IL2X_IMAGE_FILE_MACHINE_AMD64) return;
#elif defined(IL2X_COMPILED_ARCH_X86)
		if (native_machine == IL2X_IMAGE_FILE_MACHINE_I386) return;
#elif defined(IL2X_COMPILED_ARCH_ARM64)
		if (native_machine == IL2X_IMAGE_FILE_MACHINE_ARM64) return;
#elif defined(IL2X_COMPILED_ARCH_ARM)
		if (native_machine == IL2X_IMAGE_FILE_MACHINE_ARMNT) return;
#endif
#ifndef IL2X_NO_STDIO
		fprintf(stderr, "IL2X: app is %s but OS native architecture is %s; native architecture required\n",
			app_arch, os_arch);
		fflush(stderr);
#endif
		exit(1);
	}
#elif defined(__APPLE__) || defined(__linux__)
	{
		/* uname reports the kernel's machine, so a 32 bit app on a 64 bit kernel fails; under Rosetta it
		 * reports x86_64, which sysctl.proc_translated exposes. */
		struct utsname name;
		const char* app_arch;
		const char* os_arch;

#if defined(IL2X_COMPILED_ARCH_X64)
		app_arch = "x64";
#elif defined(IL2X_COMPILED_ARCH_X86)
		app_arch = "x86";
#elif defined(IL2X_COMPILED_ARCH_ARM64)
		app_arch = "arm64";
#elif defined(IL2X_COMPILED_ARCH_ARM)
		app_arch = "arm";
#elif defined(IL2X_COMPILED_ARCH_RISCV64)
		app_arch = "riscv64";
#else
		return;
#endif

		if (uname(&name) != 0) return;
		if (strcmp(name.machine, "x86_64") == 0 || strcmp(name.machine, "amd64") == 0) os_arch = "x64";
		else if (strcmp(name.machine, "i386") == 0 || strcmp(name.machine, "i486") == 0
			|| strcmp(name.machine, "i586") == 0 || strcmp(name.machine, "i686") == 0) os_arch = "x86";
		else if (strcmp(name.machine, "aarch64") == 0 || strcmp(name.machine, "arm64") == 0) os_arch = "arm64";
		else if (strncmp(name.machine, "arm", 3) == 0) os_arch = "arm";
		else if (strcmp(name.machine, "riscv64") == 0) os_arch = "riscv64";
		else os_arch = "unknown";
#if defined(__APPLE__)
		{
			int translated = 0;
			size_t size = sizeof(translated);
			if (sysctlbyname("sysctl.proc_translated", &translated, &size, 0, 0) == 0 && translated == 1) os_arch = "arm64";
		}
#endif
#if defined(__linux__)
		{
			/*
			 * An emulator for single programs (QEMU user mode) answers uname with the machine it emulates, so
			 * the comparison below passes there. What it does not change is the name the kernel has for the
			 * process: that is the emulator (qemu-riscv64, ...), while the link to the program file is the one
			 * of the program. A program that is itself called qemu-... has that name in both and starts.
			 */
			char process[32];
			char file[1024];
			const char* base = file;
			size_t length = 0;
			long linked;
			size_t i;
			FILE* comm = fopen("/proc/self/comm", "r");
			if (comm != 0)
			{
				length = fread(process, 1, sizeof(process) - 1, comm);
				fclose(comm);
			}
			while (length != 0 && (process[length - 1] == '\n' || process[length - 1] == '\r')) --length;
			process[length] = 0;
			linked = (long)readlink("/proc/self/exe", file, sizeof(file) - 1);
			if (linked > 0 && length > 5 && strncmp(process, "qemu-", 5) == 0)
			{
				file[linked] = 0;
				for (i = 0; file[i] != 0; ++i) if (file[i] == '/') base = &file[i + 1];
				if (strncmp(base, process, length) != 0)
				{
#ifndef IL2X_NO_STDIO
					fprintf(stderr, "IL2X: app is %s but runs in the emulator %s; native architecture required\n", app_arch, process);
					fflush(stderr);
#endif
					exit(1);
				}
			}
		}
#endif
		if (strcmp(app_arch, os_arch) == 0) return;
#ifndef IL2X_NO_STDIO
		fprintf(stderr, "IL2X: app is %s but OS native architecture is %s; native architecture required\n",
			app_arch, os_arch);
		fflush(stderr);
#endif
		exit(1);
	}
#else
	(void)0;
#endif
}

/*
 * A program is built for a version of its system (--platform) and may use what that version has. Windows
 * refuses to start a program made for a newer Windows itself: the linker wrote the version into the program
 * file. Linux and macOS start it, so the program asks, before the collector is set up: the release of the
 * kernel on Linux ("6.6.36-generic", of which the platform names the number in front of the first point),
 * and the version of macOS ("26.7"). An answer that does not begin with a number is not judged, and neither
 * is the "10.16" a macOS from 11 on gives a program made with tools from before it.
 */
#if (defined(__linux__) && defined(IL2X_LINUX_KERNEL)) || (defined(__APPLE__) && defined(IL2X_MACOS_VERSION))
#if !defined(__EMSCRIPTEN__) && !defined(__native_client__)
#define IL2X_CHECKS_SYSTEM_VERSION 1
#define IL2X_VERSION_TEXT_OF(number) #number
#define IL2X_VERSION_TEXT(number) IL2X_VERSION_TEXT_OF(number)
static void il2x_require_system_version(void)
{
	char said[256];
	const char* text = said;
	int major = 0;
#if defined(__linux__)
	struct utsname name;
	if (uname(&name) != 0) return;
	strncpy(said, name.release, sizeof(said) - 1);
	said[sizeof(said) - 1] = 0;
#else
	size_t length = sizeof(said) - 1;
	if (sysctlbyname("kern.osproductversion", said, &length, 0, 0) != 0 || length == 0) return;
	said[length < sizeof(said) ? length : sizeof(said) - 1] = 0;
#endif
	while (*text >= '0' && *text <= '9' && major < 10000) major = major * 10 + (*text++ - '0');
	if (text == said) return;
#if defined(__linux__)
	if (major >= IL2X_LINUX_KERNEL) return;
#ifndef IL2X_NO_STDIO
	fprintf(stderr, "IL2X: this program was built for Linux with kernel " IL2X_VERSION_TEXT(IL2X_LINUX_KERNEL)
		" or later (--platform linux-standard-" IL2X_VERSION_TEXT(IL2X_LINUX_KERNEL) ") and this system has kernel %s\n", said);
	fflush(stderr);
#endif
#else
	if (major >= IL2X_MACOS_VERSION || major == 10) return;
#ifndef IL2X_NO_STDIO
	fprintf(stderr, "IL2X: this program was built for macOS " IL2X_VERSION_TEXT(IL2X_MACOS_VERSION)
		" or later (--platform mac-" IL2X_VERSION_TEXT(IL2X_MACOS_VERSION) ") and this system is macOS %s\n", said);
	fflush(stderr);
#endif
#endif
	exit(1);
}
#endif
#endif
#if !defined(IL2X_CHECKS_SYSTEM_VERSION)
#define il2x_require_system_version() ((void)0)
#endif

/*
 * Linux and macOS start a program with a low limit of open files and sockets that it may raise itself (256 on
 * macOS for a program a service started, 1024 on Linux), and .NET raises it to what the system allows when a
 * program starts. A server with a few hundred connections needs that. macOS refuses more than OPEN_MAX even
 * where the limit it reports has no end.
 */
#if (defined(__APPLE__) || defined(__linux__)) && !defined(__EMSCRIPTEN__) && !defined(__native_client__)
#include <sys/resource.h>
static void il2x_raise_open_file_limit(void)
{
	struct rlimit limit;
	rlim_t most;
	if (getrlimit(RLIMIT_NOFILE, &limit) != 0) return;
	most = limit.rlim_max;
#if defined(__APPLE__)
	if (most > 10240) most = 10240;
#endif
	if (limit.rlim_cur >= most) return;
	limit.rlim_cur = most;
	setrlimit(RLIMIT_NOFILE, &limit);
}
#else
#define il2x_raise_open_file_limit() ((void)0)
#endif

/*
 * A program built with SVE (--simd-extension sve) is built for registers of 128 bits: the compilers are told
 * that width (-msve-vector-bits=128), and Vector<T>, which the methods of System.Runtime.Intrinsics.Arm.Sve
 * work on, has 128 bits. A CPU can have wider registers, and Linux gives a thread the width it is asked for:
 * every CPU with SVE can run at 128 bits, a thread started later takes the width of the thread that starts
 * it, and the registers of NEON keep their content across the change. So the width is set here, on the
 * first thread, before anything of the program has run. Written for CPUs with wider registers and not run
 * on one: the Cortex-A720 it was tested on has 128 bits, where nothing is set.
 *
 * Windows has no call that sets the width, so there the program asks the CPU for it (the instruction RDVL;
 * the compiler, which was told the width, would answer svcntb() itself) and ends where it is not 128 bits.
 * Windows says whether it keeps the registers of SVE for a program at all (Windows 11 24H2 and later do,
 * on a CPU that has them).
 */
#if defined(__linux__) && defined(__aarch64__) && defined(__ARM_FEATURE_SVE)
#include <sys/prctl.h>
#if !defined(PR_SVE_SET_VL)
#define PR_SVE_SET_VL 50
#define PR_SVE_GET_VL 51
#endif
static void il2x_require_sve_width(void)
{
	/* the lower 16 bits are the width in bytes; an error when the CPU or the system has no SVE */
	int width = prctl(PR_SVE_GET_VL);
	if (width >= 0 && (width & 0xffff) != 16) width = prctl(PR_SVE_SET_VL, 16);
	if (width >= 0 && (width & 0xffff) == 16) return;
	fprintf(stderr, width < 0
		? "IL2X: this program was built with the SIMD extension sve, and this CPU or system has no SVE.\n"
		: "IL2X: this program was built for SVE registers of 128 bits, and the system did not set that width.\n");
	fflush(stderr);
	exit(1);
}
#elif defined(_WIN32) && defined(__aarch64__) && defined(__ARM_FEATURE_SVE)
#if !defined(PF_ARM_SVE_INSTRUCTIONS_AVAILABLE)
#define PF_ARM_SVE_INSTRUCTIONS_AVAILABLE 46
#endif
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) int __stdcall IsProcessorFeaturePresent(unsigned long feature);
#endif
static void il2x_require_sve_width(void)
{
	unsigned long long width = 0;
	if (IsProcessorFeaturePresent(PF_ARM_SVE_INSTRUCTIONS_AVAILABLE))
	{
		__asm__ volatile("rdvl %0, #1" : "=r"(width));
		if (width == 16) return;
	}
	fprintf(stderr, width == 0
		? "IL2X: this program was built with the SIMD extension sve, and this CPU or system has no SVE.\n"
		: "IL2X: this program was built for SVE registers of 128 bits, and this CPU has wider ones, which Windows cannot set to that width.\n");
	fflush(stderr);
	exit(1);
}
#else
#define il2x_require_sve_width() ((void)0)
#endif

/*
 * A program built with --simd-extension zvl256b has vector code for registers of at least 256 bits: the
 * compiler sets the length of a vector of 32 bytes without asking, and a CPU with narrower registers cuts that
 * length to what a register holds and computes with the first half of each vector, without a fault. So the
 * program asks the CPU for the width of its registers (the register vlenb, in bytes) before anything else
 * runs, and ends where it is too small.
 */
#if defined(__riscv) && defined(__riscv_zvl256b) && defined(IL2X_GNU_EXTENSIONS)
static void il2x_require_rvv_width(void)
{
	unsigned long width = 0;
	__asm__ volatile("csrr %0, vlenb" : "=r"(width));
	if (width >= 32) return;
	fprintf(stderr, "IL2X: this program was built with the SIMD extension zvl256b, for vector registers of at least 256 bits, and this CPU has registers of %lu bits.\n", width * 8);
	fflush(stderr);
	exit(1);
}
#else
#define il2x_require_rvv_width() ((void)0)
#endif

void il2x_runtime_init(void)
{
	il2x_require_native_architecture();
	il2x_require_system_version();
	il2x_require_sve_width();
	il2x_require_rvv_width();
	il2x_raise_open_file_limit();
	il2x_gc_init();
#if defined(IL2X_THREADS)
	il2x_on_main_thread = 1;
#endif
}

void il2x_runtime_shutdown(void)
{
#if defined(IL2X_THREADS)
	il2x_thread_shutdown();
#endif
	il2x_gc_shutdown();
}

/* ---- locks ---- */

#if defined(IL2X_THREADS)
#if defined(_WIN32)

#if IL2X_WINDOWS_HAS(0x0601)

/*
 * Windows 7 and later: slim reader/writer locks and condition variables. Windows Vista has both, but not
 * TryAcquireSRWLockExclusive, so a program for it has the locks of the part below.
 * Declared here instead of including <windows.h>, see il2x_time.c.
 */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void __stdcall AcquireSRWLockExclusive(void* lock);
__declspec(dllimport) int __stdcall TryAcquireSRWLockExclusive(void* lock);
__declspec(dllimport) void __stdcall ReleaseSRWLockExclusive(void* lock);
__declspec(dllimport) int __stdcall SleepConditionVariableSRW(void* condition, void* lock, unsigned long milliseconds, unsigned long flags);
__declspec(dllimport) void __stdcall WakeAllConditionVariable(void* condition);
#endif

void il2x_raw_mutex_lock(il2x_raw_mutex* mutex)
{
	AcquireSRWLockExclusive((void*)mutex);
}

void il2x_raw_mutex_unlock(il2x_raw_mutex* mutex)
{
	ReleaseSRWLockExclusive((void*)mutex);
}

int il2x_raw_mutex_try_lock(il2x_raw_mutex* mutex)
{
	return TryAcquireSRWLockExclusive((void*)mutex) != 0;
}

void il2x_mutex_lock(il2x_mutex* mutex)
{
	/*
	 * Contended waits are OS blocks — PortableGC counts them as BLOCKING for STW. After acquire,
	 * blocking_leave parks until !stop_requested before returning to RUNNING (never resume a mutator
	 * mid-collection). Do not use this for GC-internal locks; use il2x_raw_mutex instead.
	 */
	int block = il2x_gc_mutex_block_enter();
	AcquireSRWLockExclusive((void*)mutex);
	il2x_gc_mutex_block_leave(block);
}

void il2x_mutex_unlock(il2x_mutex* mutex)
{
	ReleaseSRWLockExclusive((void*)mutex);
}

il2x_bool il2x_condition_wait(il2x_condition* condition, il2x_mutex* mutex, il2x_i32 timeoutMilliseconds)
{
	/* 0xFFFFFFFF is INFINITE */
	unsigned long timeout = timeoutMilliseconds < 0 ? 0xFFFFFFFFUL : (unsigned long)timeoutMilliseconds;
	il2x_bool ok;
	il2x_gc_blocking_enter();
	ok = (il2x_bool)(SleepConditionVariableSRW((void*)condition, (void*)mutex, timeout, 0) != 0);
	il2x_gc_blocking_leave();
	return ok;
}

void il2x_condition_notify_all(il2x_condition* condition)
{
	WakeAllConditionVariable((void*)condition);
}

#else /* Windows XP and Vista */

#include "il2x_atomic.h"

/*
 * The lock is a critical section (every Windows has them), made when it is first taken: see il2x_mutex in
 * il2x_runtime.h. The condition is the condition variable of Windows on Vista, and on Windows XP, which has
 * none, the list of the threads that wait, each with an event of its own.
 */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void __stdcall InitializeCriticalSection(void* section);
__declspec(dllimport) void __stdcall EnterCriticalSection(void* section);
__declspec(dllimport) int __stdcall TryEnterCriticalSection(void* section);
__declspec(dllimport) void __stdcall LeaveCriticalSection(void* section);
__declspec(dllimport) int __stdcall SwitchToThread(void);
#if IL2X_WINDOWS_HAS(0x0600)
__declspec(dllimport) int __stdcall SleepConditionVariableCS(void* condition, void* section, unsigned long milliseconds);
__declspec(dllimport) void __stdcall WakeAllConditionVariable(void* condition);
#else
__declspec(dllimport) void* __stdcall CreateEventW(void* attributes, int manualReset, int initialState, const wchar_t* name);
__declspec(dllimport) int __stdcall SetEvent(void* event);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void* handle, unsigned long milliseconds);
__declspec(dllimport) void __stdcall Sleep(unsigned long milliseconds);
#endif
#endif

static void* il2x_mutex_section(il2x_mutex* mutex)
{
	if (*(volatile il2x_i32*)&mutex->ready != 2)
	{
		if (il2x_atomic_compare_exchange_i32(&mutex->ready, 1, 0) == 0)
		{
			InitializeCriticalSection((void*)&mutex->section);
			il2x_atomic_exchange_i32(&mutex->ready, 2);
		}
		else
		{
			/* another thread is making it, which takes no time */
			while (*(volatile il2x_i32*)&mutex->ready != 2) SwitchToThread();
		}
	}
	return (void*)&mutex->section;
}

void il2x_raw_mutex_lock(il2x_raw_mutex* mutex)
{
	EnterCriticalSection(il2x_mutex_section(mutex));
}

void il2x_raw_mutex_unlock(il2x_raw_mutex* mutex)
{
	LeaveCriticalSection((void*)&mutex->section);
}

int il2x_raw_mutex_try_lock(il2x_raw_mutex* mutex)
{
	return TryEnterCriticalSection(il2x_mutex_section(mutex)) != 0;
}

void il2x_mutex_lock(il2x_mutex* mutex)
{
	/* see the comment of the slim lock above */
	void* section = il2x_mutex_section(mutex);
	int block = il2x_gc_mutex_block_enter();
	EnterCriticalSection(section);
	il2x_gc_mutex_block_leave(block);
}

void il2x_mutex_unlock(il2x_mutex* mutex)
{
	LeaveCriticalSection((void*)&mutex->section);
}

#if IL2X_WINDOWS_HAS(0x0600)

il2x_bool il2x_condition_wait(il2x_condition* condition, il2x_mutex* mutex, il2x_i32 timeoutMilliseconds)
{
	/* 0xFFFFFFFF is INFINITE */
	unsigned long timeout = timeoutMilliseconds < 0 ? 0xFFFFFFFFUL : (unsigned long)timeoutMilliseconds;
	il2x_bool ok;
	il2x_gc_blocking_enter();
	ok = (il2x_bool)(SleepConditionVariableCS((void*)condition, (void*)&mutex->section, timeout) != 0);
	il2x_gc_blocking_leave();
	return ok;
}

void il2x_condition_notify_all(il2x_condition* condition)
{
	WakeAllConditionVariable((void*)condition);
}

#else

/*
 * Windows XP. A condition is the list of the threads that wait for it. Each has a record in its own frame
 * with an event; a notification takes the whole list, marks every record and sets its event. A thread whose
 * time ran out takes its record out of the list itself, unless a notification got there first. The lists of
 * all conditions are changed under one lock that is held for a few instructions and never while a thread
 * waits (il2x_condition_busy: 0 free, 1 taken).
 */
typedef struct il2x_condition_waiter
{
	struct il2x_condition_waiter* next;
	void* event;
	il2x_bool notified;
} il2x_condition_waiter;

static il2x_i32 il2x_condition_busy;

static void il2x_condition_lists_enter(void)
{
	while (il2x_atomic_exchange_i32(&il2x_condition_busy, 1) != 0) SwitchToThread();
}

static void il2x_condition_lists_leave(void)
{
	il2x_atomic_exchange_i32(&il2x_condition_busy, 0);
}

il2x_bool il2x_condition_wait(il2x_condition* condition, il2x_mutex* mutex, il2x_i32 timeoutMilliseconds)
{
	unsigned long timeout = timeoutMilliseconds < 0 ? 0xFFFFFFFFUL : (unsigned long)timeoutMilliseconds;
	il2x_condition_waiter waiter;
	il2x_condition_waiter** link;
	il2x_bool ok;

	il2x_gc_blocking_enter();
	waiter.notified = 0;
	waiter.event = CreateEventW(0, 1, 0, 0);
	if (waiter.event == 0)
	{
		/* the system has no handle left: a wait may end without a notification, and this one does, a moment later */
		LeaveCriticalSection((void*)&mutex->section);
		Sleep(1);
		EnterCriticalSection((void*)&mutex->section);
		il2x_gc_blocking_leave();
		return 1;
	}

	il2x_condition_lists_enter();
	waiter.next = (il2x_condition_waiter*)condition->state;
	condition->state = &waiter;
	il2x_condition_lists_leave();

	LeaveCriticalSection((void*)&mutex->section);
	WaitForSingleObject(waiter.event, timeout);

	il2x_condition_lists_enter();
	ok = waiter.notified;
	if (!ok)
	{
		/* the time ran out and no notification has taken the list: the record is still in it */
		for (link = (il2x_condition_waiter**)&condition->state; *link != 0; link = &(*link)->next)
		{
			if (*link == &waiter)
			{
				*link = waiter.next;
				break;
			}
		}
	}
	il2x_condition_lists_leave();
	CloseHandle(waiter.event);

	EnterCriticalSection((void*)&mutex->section);
	il2x_gc_blocking_leave();
	return ok;
}

void il2x_condition_notify_all(il2x_condition* condition)
{
	il2x_condition_waiter* waiter;
	il2x_condition_waiter* next;

	il2x_condition_lists_enter();
	waiter = (il2x_condition_waiter*)condition->state;
	condition->state = 0;
	for (; waiter != 0; waiter = next)
	{
		/* the record is gone once its thread runs again, which it does not before this lock is free */
		next = waiter->next;
		waiter->notified = 1;
		SetEvent(waiter->event);
	}
	il2x_condition_lists_leave();
}

#endif
#endif

#elif defined(IL2X_THREAD_EMULATION)

/* One OS thread: locks are no-ops. Monitor/wait-handle parks go through il2x_sync.c. */
void il2x_raw_mutex_lock(il2x_raw_mutex* mutex) { (void)mutex; }
void il2x_raw_mutex_unlock(il2x_raw_mutex* mutex) { (void)mutex; }
int il2x_raw_mutex_try_lock(il2x_raw_mutex* mutex) { (void)mutex; return 1; }
void il2x_mutex_lock(il2x_mutex* mutex) { (void)mutex; }
void il2x_mutex_unlock(il2x_mutex* mutex) { (void)mutex; }
il2x_bool il2x_condition_wait(il2x_condition* condition, il2x_mutex* mutex, il2x_i32 timeoutMilliseconds)
{
	/* Not used for Monitor/wait-handles under emulation (those park in il2x_sync.c). */
	(void)condition;
	(void)mutex;
	(void)timeoutMilliseconds;
	return 1;
}
void il2x_condition_notify_all(il2x_condition* condition) { (void)condition; }

#else

#include <time.h>
#include <errno.h>

void il2x_raw_mutex_lock(il2x_raw_mutex* mutex)
{
	pthread_mutex_lock(&mutex->state);
}

void il2x_raw_mutex_unlock(il2x_raw_mutex* mutex)
{
	pthread_mutex_unlock(&mutex->state);
}

int il2x_raw_mutex_try_lock(il2x_raw_mutex* mutex)
{
	return pthread_mutex_trylock(&mutex->state) == 0;
}

void il2x_mutex_lock(il2x_mutex* mutex)
{
	int block = il2x_gc_mutex_block_enter();
	pthread_mutex_lock(&mutex->state);
	il2x_gc_mutex_block_leave(block);
}

void il2x_mutex_unlock(il2x_mutex* mutex)
{
	pthread_mutex_unlock(&mutex->state);
}

il2x_bool il2x_condition_wait(il2x_condition* condition, il2x_mutex* mutex, il2x_i32 timeoutMilliseconds)
{
	struct timespec end;
	il2x_bool ok;

	il2x_gc_blocking_enter();
	if (timeoutMilliseconds < 0 || clock_gettime(CLOCK_REALTIME, &end) != 0)
	{
		pthread_cond_wait(&condition->state, &mutex->state);
		il2x_gc_blocking_leave();
		return 1;
	}

	end.tv_sec += (time_t)(timeoutMilliseconds / 1000);
	end.tv_nsec += (long)(timeoutMilliseconds % 1000) * 1000000L;
	if (end.tv_nsec >= 1000000000L)
	{
		end.tv_sec += 1;
		end.tv_nsec -= 1000000000L;
	}
	ok = (il2x_bool)(pthread_cond_timedwait(&condition->state, &mutex->state, &end) != ETIMEDOUT);
	il2x_gc_blocking_leave();
	return ok;
}

void il2x_condition_notify_all(il2x_condition* condition)
{
	pthread_cond_broadcast(&condition->state);
}

#endif
#endif

/* ---- static constructors ---- */

/*
 * A static constructor runs once. One that ends with an exception has failed for good, as in .NET: the
 * exception is wrapped in a TypeInitializationException (il2x_static_init_failure, a function of the core
 * library), which is kept in the variable the type has for it and thrown at this access and at every later
 * one. The flag of such a type stays unset, so those accesses come back to il2x_static_init.
 *
 * With threads the constructor runs on the first thread that needs the type. Other threads that need the type
 * wait until it has finished, with the two exceptions .NET makes as well:
 *
 *   - The thread that runs the constructor needs the type again (a constructor that calls a method of its own
 *     class, two types that need each other): it carries on with what is initialized so far.
 *   - Waiting would never end because the thread running the constructor is itself waiting, directly or through
 *     other threads, for a constructor this thread runs: this thread carries on as well.
 */

typedef struct il2x_static_init_thread il2x_static_init_thread;

/* One static constructor that is running. Lives on the stack of the thread that runs it. */
typedef struct il2x_static_init_record
{
	struct il2x_static_init_record* next;     /* in the list of all running constructors */
	struct il2x_static_init_record* previous; /* constructor the same thread was running when it started this one */
	il2x_static_init_thread* owner;
	il2x_bool* flag;
	il2x_object** failure;                    /* where the exception of a failed constructor is kept */
	const char* name;                         /* of the type, for that exception */
	il2x_exception_frame* frame;              /* innermost protected region when the constructor started */
	il2x_bool wrapping;                       /* the exception of the constructor is being wrapped */
} il2x_static_init_record;

#if !defined(IL2X_THREADS)

/* innermost constructor that is running */
static il2x_static_init_record* il2x_static_init_current = 0;
#define IL2X_STATIC_INIT_CURRENT() il2x_static_init_current

void il2x_static_init_failed(il2x_object* exception)
{
	il2x_static_init_record* record = il2x_static_init_current;
	il2x_gc_add_roots(record->failure, record->failure + 1);
	*record->failure = exception;
	*record->flag = 0;
	il2x_static_init_current = record->previous;
}

il2x_object* il2x_static_init(il2x_bool* flag, il2x_object** failure, void (*constructor)(void), const char* name)
{
	il2x_static_init_record record;
	if (*failure != 0) return *failure;

	record.previous = il2x_static_init_current;
	record.flag = flag;
	record.failure = failure;
	record.name = name;
	record.frame = il2x_exception_frame_top;
	record.wrapping = 0;
	il2x_static_init_current = &record;
	/* set first: a constructor that needs its own type again carries on with what is initialized so far */
	*flag = 1;
	constructor();
	/* a constructor that failed without unwinding past this function was taken off by il2x_static_init_failed */
	if (il2x_static_init_current != &record) return *failure;
	il2x_static_init_current = record.previous;
	return 0;
}

#else

struct il2x_static_init_thread
{
	il2x_static_init_record* running; /* innermost constructor this thread runs */
	il2x_static_init_record* waiting; /* constructor of another thread this thread waits for */
};

#if defined(IL2X_THREAD_EMULATION)
/* sync_phase value in il2x_sync.c — keep in sync with IL2X_SYNC_PHASE_STATIC_INIT. */
#define IL2X_STATIC_INIT_SYNC_PHASE 6

/*
 * One OS thread: TLS is shared across logical threads. Store bookkeeping on the
 * logical resumable thread (same layout as il2x_static_init_thread).
 */
static il2x_static_init_thread* il2x_static_init_self_ptr(void)
{
	il2x_resumable_thread* t = il2x_resumable_current();
	if (t == 0)
	{
		il2x_resumable_init();
		t = il2x_resumable_current();
	}
	if (t == 0)
	{
		fputs("IL2X: static init without logical thread\n", stderr);
		exit(1);
	}
	return (il2x_static_init_thread*)&t->static_init_running;
}
#else
static IL2X_THREAD_LOCAL il2x_static_init_thread il2x_static_init_self = { 0, 0 };
#define il2x_static_init_self_ptr() (&il2x_static_init_self)
#endif
#define IL2X_STATIC_INIT_CURRENT() (il2x_static_init_self_ptr()->running)

/* Guards the list, the fields of all records and threads, and the exceptions of failed constructors. */
static il2x_mutex il2x_static_init_mutex = IL2X_MUTEX_INIT;
static il2x_condition il2x_static_init_finished = IL2X_CONDITION_INIT;
static il2x_static_init_record* il2x_static_init_running = 0;

#if defined(IL2X_STATIC_INIT_ATOMIC)
#define IL2X_STATIC_INIT_SET(flag) __atomic_store_n(flag, 1, __ATOMIC_RELEASE)
#else
/* either the processor keeps writes in order, or the flag is only read under the lock */
#define IL2X_STATIC_INIT_SET(flag) (*(flag) = 1)
#endif

#if !defined(IL2X_STATIC_INIT_ATOMIC) && !defined(IL2X_STATIC_INIT_ORDERED)
il2x_bool il2x_static_init_done(il2x_bool* flag)
{
	il2x_bool done;
	il2x_mutex_lock(&il2x_static_init_mutex);
	done = *flag;
	il2x_mutex_unlock(&il2x_static_init_mutex);
	return done;
}
#endif

/*
 * The innermost constructor of this thread has ended: it is done, or it has failed with the exception. Wakes
 * the threads waiting for it, which find the flag set or the exception.
 */
static void il2x_static_init_finish(il2x_object* exception)
{
	il2x_static_init_thread* self = il2x_static_init_self_ptr();
	il2x_static_init_record* record = self->running;
	il2x_static_init_record** link;

	if (exception != 0) il2x_gc_add_roots(record->failure, record->failure + 1);
	il2x_mutex_lock(&il2x_static_init_mutex);
	for (link = &il2x_static_init_running; *link != record; link = &(*link)->next)
	{
	}
	*link = record->next;
	self->running = record->previous;
	if (exception != 0) *record->failure = exception;
	else IL2X_STATIC_INIT_SET(record->flag);
#if defined(IL2X_THREAD_EMULATION)
	il2x_emulation_wake_static_init();
#else
	il2x_condition_notify_all(&il2x_static_init_finished);
#endif
	il2x_mutex_unlock(&il2x_static_init_mutex);
}

void il2x_static_init_failed(il2x_object* exception)
{
	il2x_static_init_finish(exception);
}

il2x_object* il2x_static_init(il2x_bool* flag, il2x_object** failure, void (*constructor)(void), const char* name)
{
	il2x_static_init_thread* self = il2x_static_init_self_ptr();
#if defined(IL2X_THREAD_EMULATION)
	il2x_resumable_thread* rt = il2x_resumable_current();
#endif
	il2x_static_init_record record;
	il2x_static_init_record* other;
	il2x_static_init_thread* thread;

	il2x_mutex_lock(&il2x_static_init_mutex);
	while (1)
	{
		/* done, or failed: by another thread while this one waited, or at an earlier access */
		if (*flag || *failure != 0)
		{
			il2x_object* failed = *flag ? 0 : *failure;
			self->waiting = 0;
#if defined(IL2X_THREAD_EMULATION)
			if (rt != 0 && rt->sync_phase == IL2X_STATIC_INIT_SYNC_PHASE)
				rt->sync_phase = 0;
#endif
			il2x_mutex_unlock(&il2x_static_init_mutex);
			return failed;
		}

		for (other = il2x_static_init_running; other != 0 && other->flag != flag; other = other->next)
		{
		}
		if (other == 0) break;

		/* follow who waits for whom from the thread that runs the constructor: ending up here means a deadlock */
		for (thread = other->owner; thread != self && thread->waiting != 0; thread = thread->waiting->owner)
		{
		}
		if (thread == self)
		{
			il2x_mutex_unlock(&il2x_static_init_mutex);
			return 0;
		}

		self->waiting = other;
#if defined(IL2X_THREAD_EMULATION)
		/*
		 * Park and return; emit re-enters EnsureStaticInit / il2x_static_init after the
		 * constructor finishes (or after a spurious wake). Do not busy-spin on the no-op
		 * condition_wait — that starves the constructor's Sleep on the same OS thread.
		 */
		if (rt != 0) rt->sync_phase = IL2X_STATIC_INIT_SYNC_PHASE;
		il2x_emulation_park_sync(-1);
		il2x_mutex_unlock(&il2x_static_init_mutex);
		return 0;
#else
		il2x_condition_wait(&il2x_static_init_finished, &il2x_static_init_mutex, -1);
		self->waiting = 0;
#endif
	}

#if defined(IL2X_THREAD_EMULATION)
	if (rt != 0 && rt->sync_phase == IL2X_STATIC_INIT_SYNC_PHASE)
		rt->sync_phase = 0;
	self->waiting = 0;
#endif

	record.next = il2x_static_init_running;
	record.previous = self->running;
	record.owner = self;
	record.flag = flag;
	record.failure = failure;
	record.name = name;
	record.frame = il2x_exception_frame_top;
	record.wrapping = 0;
	il2x_static_init_running = &record;
	self->running = &record;
	il2x_mutex_unlock(&il2x_static_init_mutex);

	constructor();
	/* a constructor that failed without unwinding past this function was taken off by il2x_static_init_failed */
	if (self->running != &record) return *failure;
	il2x_static_init_finish(0);
	return 0;
}

#endif

/*
 * An exception unwinds to the frame (il2x_throw): the static constructors of this thread that started inside
 * the protected region of that frame are left by it and have failed. The exception that goes on is the
 * TypeInitializationException of the outermost of them.
 */
static il2x_object* il2x_static_init_unwind(il2x_exception_frame* frame, il2x_object* exception)
{
	il2x_static_init_record* record;
	while ((record = IL2X_STATIC_INIT_CURRENT()) != 0 && record->frame == frame)
	{
		if (!record->wrapping)
		{
			record->wrapping = 1;
#if defined(IL2X_PORTABLE_GC)
			/* nothing else holds the object while the other one is created */
			il2x_gc_set_thrown(exception);
#endif
			/* when this throws (no memory), il2x_throw comes by here again and the type fails with that exception as it is */
			exception = il2x_static_init_failure((void*)record->name, exception);
		}
#if defined(IL2X_PORTABLE_GC)
		/* and nothing holds this one until it is in the variable of the type */
		il2x_gc_set_thrown(exception);
#endif
		il2x_static_init_failed(exception);
	}
	return exception;
}

/* ---- exceptions ---- */

il2x_exception_message_function il2x_exception_message = 0;

static void il2x_unhandled_exception(il2x_object* exception)
{
#ifndef IL2X_NO_STDIO
	const char* name = exception->type->name;
	il2x_i32 length = 0;
	const il2x_char* message = il2x_exception_message != 0 ? il2x_exception_message(exception, &length) : 0;
	fflush(stdout);
	fputs("Unhandled exception. ", stderr);
	fputs(name != 0 ? name : "(type names are stripped)", stderr);
	if (message != 0 && length > 0)
	{
		il2x_i32 i;
		fputs(": ", stderr);
		for (i = 0; i != length; ++i)
		{
			/* UTF-8 of each code unit; the halves of a surrogate pair are not combined, they show as '?' */
			unsigned long c = message[i];
			if (c >= 0xD800UL && c <= 0xDFFFUL) c = '?';
#if defined(_WIN32)
			/* the stream is a text one, which writes "\r\n" for '\n': the '\r' of a "\r\n" is left to it */
			if (c == '\r' && i + 1 != length && message[i + 1] == '\n') continue;
#endif
			if (c < 0x80UL)
			{
				fputc((int)c, stderr);
			}
			else if (c < 0x800UL)
			{
				fputc((int)(0xC0UL | (c >> 6)), stderr);
				fputc((int)(0x80UL | (c & 0x3FUL)), stderr);
			}
			else
			{
				fputc((int)(0xE0UL | (c >> 12)), stderr);
				fputc((int)(0x80UL | ((c >> 6) & 0x3FUL)), stderr);
				fputc((int)(0x80UL | (c & 0x3FUL)), stderr);
			}
		}
	}
	fputc('\n', stderr);
	fflush(stderr);
#else
	(void)exception;
#endif
	exit(IL2X_UNHANDLED_EXCEPTION_EXIT_CODE);
}

/* IL2X.Runtime.CallbackFrame, four words, is what generated code reserves for a frame */
typedef char il2x_callback_frame_fits[sizeof(il2x_callback_frame) <= 4 * sizeof(void*) ? 1 : -1];

void il2x_callback_enter(void* memory)
{
	il2x_callback_frame* frame = (il2x_callback_frame*)memory;
	il2x_gc_callback_enter(&frame->gc);
	frame->exception_frame = il2x_exception_frame_top;
	il2x_exception_frame_top = 0;
}

void il2x_callback_leave(void* memory)
{
	il2x_callback_frame* frame = (il2x_callback_frame*)memory;
	il2x_exception_frame_top = frame->exception_frame;
	il2x_gc_callback_leave(&frame->gc);
}

void il2x_throw(il2x_object* exception)
{
	il2x_exception_frame* frame;

	/* throwing null raises NullReferenceException; the helper re-enters il2x_throw and does not return */
	if (exception == 0) il2x_throw_null_reference();

	frame = il2x_exception_frame_top;
	exception = il2x_static_init_unwind(frame, exception);
	if (frame == 0) il2x_unhandled_exception(exception);

	il2x_exception_frame_top = frame->previous;
	il2x_exception_current = exception;
#if defined(IL2X_PORTABLE_GC)
	/* Shadow unwind may drop the thrower's frame; keep the object rooted across longjmp. */
	il2x_gc_set_thrown(exception);
#endif
	il2x_gc_unwind_shadow(frame->gc_shadow);
#if defined(IL2X_SETJMP_PER_CALL)
	il2x_exception_frame_landed = frame;
#endif
	longjmp(frame->context, 1);
}

/* ---- allocation ---- */

void* il2x_allocate(size_t size, int noReferences)
{
	void* memory;
#if defined(IL2X_FINALIZERS) && defined(IL2X_THREADS)
	/* an earlier collection found finalizers to run: their thread is told here, where nothing is half made */
	if (il2x_gc_finalizers_due) il2x_finalizers_wake();
#endif
	memory = noReferences ? il2x_gc_alloc_atomic(size) : il2x_gc_alloc(size);
	if (memory == 0) il2x_throw_out_of_memory();
	return memory;
}

il2x_object* il2x_new_object(const il2x_type* type)
{
	il2x_object* object;
#if defined(IL2X_FINALIZERS)
	if ((type->flags & IL2X_TYPE_FINALIZABLE) != 0) il2x_finalizers_poll();
#endif
	object = (il2x_object*)il2x_allocate(type->size, (type->flags & IL2X_TYPE_NO_REFERENCES) != 0);
	object->type = type;
#if defined(IL2X_FINALIZERS)
	if ((type->flags & IL2X_TYPE_FINALIZABLE) != 0) il2x_gc_finalizer_add(object);
#endif
	return object;
}

il2x_array* il2x_new_array(const il2x_type* arrayType, il2x_native_int length)
{
	il2x_array* array;
	size_t maxLength;

	if (length < 0) il2x_throw_overflow();

	/* lengths are limited to what fits in the header and what can be allocated without overflowing size_t */
	maxLength = ((size_t)-1 - sizeof(il2x_array_header)) / (arrayType->elementSize != 0 ? arrayType->elementSize : 1);
	if (maxLength > 0x7FFFFFFF) maxLength = 0x7FFFFFFF;
	if ((size_t)length > maxLength) il2x_throw_out_of_memory();

	array = (il2x_array*)il2x_allocate(
		sizeof(il2x_array_header) + (size_t)length * arrayType->elementSize,
		(arrayType->flags & IL2X_TYPE_NO_REFERENCES) != 0);
	array->object.type = arrayType;
	array->length = (il2x_i32)length;
	return array;
}

/* ---- type checks ---- */

il2x_bool il2x_type_is_a(const il2x_type* type, const il2x_type* target)
{
	const il2x_type* current;
	il2x_u32 i;

	if (type == target) return 1;
	if ((target->flags & IL2X_TYPE_INTERFACE) != 0)
	{
		for (i = 0; i != type->interfaceCount; ++i)
		{
			if (type->interfaces[i].interfaceType == target) return 1;
		}
		return 0;
	}

	if ((target->flags & IL2X_TYPE_ARRAY) != 0)
	{
		/* array covariance: an array of references is an array of everything its elements are */
		return (type->flags & IL2X_TYPE_ARRAY) != 0
			&& ((type->flags ^ target->flags) & IL2X_TYPE_RANK_MASK) == 0
			&& type->elementType != 0 && target->elementType != 0
			&& ((type->elementType->flags | target->elementType->flags) & IL2X_TYPE_VALUE_TYPE) == 0
			&& il2x_type_is_a(type->elementType, target->elementType);
	}

	for (current = type->baseType; current != 0; current = current->baseType)
	{
		if (current == target) return 1;
	}
	return 0;
}
il2x_object* il2x_is_instance_of_class(il2x_object* object, const il2x_type* type)
{
	const il2x_type* current;
	if (object == 0) return 0;
	for (current = object->type; current != 0; current = current->baseType)
	{
		if (current == type) return object;
	}
	return 0;
}

il2x_object* il2x_is_instance_of_interface(il2x_object* object, const il2x_type* interfaceType)
{
	const il2x_type* type;
	il2x_u32 i;
	if (object == 0) return 0;
	type = object->type;
	for (i = 0; i != type->interfaceCount; ++i)
	{
		if (type->interfaces[i].interfaceType == interfaceType) return object;
	}
#if defined(IL2X_DYNAMIC_CASTS)
	if ((type->flags & IL2X_TYPE_DYNAMIC) != 0 && il2x_dynamic_cast_is_implemented(object, interfaceType, 0)) return object;
#endif
	return 0;
}

il2x_object* il2x_is_instance_of_exact(il2x_object* object, const il2x_type* type)
{
	return (object != 0 && object->type == type) ? object : 0;
}

il2x_object* il2x_is_instance_of_array(il2x_object* object, const il2x_type* arrayType)
{
	return (object != 0 && (object->type == arrayType || il2x_type_is_a(object->type, arrayType))) ? object : 0;
}

il2x_object* il2x_cast_array(il2x_object* object, const il2x_type* arrayType)
{
	if (object != 0 && object->type != arrayType && !il2x_type_is_a(object->type, arrayType)) il2x_throw_invalid_cast();
	return object;
}

il2x_object* il2x_cast_class(il2x_object* object, const il2x_type* type)
{
	if (object != 0 && il2x_is_instance_of_class(object, type) == 0) il2x_throw_invalid_cast();
	return object;
}

il2x_object* il2x_cast_interface(il2x_object* object, const il2x_type* interfaceType)
{
#if defined(IL2X_DYNAMIC_CASTS)
	const il2x_type* type;
	il2x_u32 i;
	if (object == 0) return 0;
	type = object->type;
	for (i = 0; i != type->interfaceCount; ++i)
	{
		if (type->interfaces[i].interfaceType == interfaceType) return object;
	}
	/* the object is told that the cast throws when it says no, so that it can throw something of its own */
	if ((type->flags & IL2X_TYPE_DYNAMIC) == 0 || !il2x_dynamic_cast_is_implemented(object, interfaceType, 1)) il2x_throw_invalid_cast();
#else
	if (object != 0 && il2x_is_instance_of_interface(object, interfaceType) == 0) il2x_throw_invalid_cast();
#endif
	return object;
}

il2x_object* il2x_cast_exact(il2x_object* object, const il2x_type* type)
{
	if (object != 0 && object->type != type) il2x_throw_invalid_cast();
	return object;
}

il2x_object* il2x_unbox(il2x_object* object, const il2x_type* type)
{
	if (object == 0) il2x_throw_null_reference();
	if (object->type != type)
	{
		/* like .NET: an enum unboxes as its underlying type, and that type or another enum of it as the enum */
		const il2x_type* boxed = object->type;
		if ((boxed->flags & IL2X_TYPE_ENUM) != 0) boxed = boxed->elementType;
		if ((type->flags & IL2X_TYPE_ENUM) != 0) type = type->elementType;
		if (boxed != type || type == 0) il2x_throw_invalid_cast();
	}
	return object;
}

const il2x_fnptr* il2x_interface_methods(il2x_object* object, const il2x_type* interfaceType)
{
	const il2x_type* type;
	il2x_u32 i;
	if (object == 0) il2x_throw_null_reference();
	type = object->type;
	for (i = 0; i != type->interfaceCount; ++i)
	{
		if (type->interfaces[i].interfaceType == interfaceType) return type->interfaces[i].methods;
	}
#if defined(IL2X_DYNAMIC_CASTS)
	if ((type->flags & IL2X_TYPE_DYNAMIC) != 0) return il2x_dynamic_cast_methods(object, interfaceType);
#endif
	il2x_throw_invalid_cast();
	return 0;
}

/* ---- arithmetic ---- */

/*
 * Division overflow (minimum / -1) throws OverflowException like .NET does.
 * The remainder of that operation is defined as 0 here; .NET leaves it platform dependent.
 */

il2x_i32 il2x_div_i32(il2x_i32 left, il2x_i32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1)
	{
		if (left == (-2147483647 - 1)) il2x_throw_overflow();
		return -left;
	}
	return left / right;
}

il2x_i32 il2x_rem_i32(il2x_i32 left, il2x_i32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1) return 0;
	return left % right;
}

il2x_u32 il2x_div_u32(il2x_u32 left, il2x_u32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left / right;
}

il2x_u32 il2x_rem_u32(il2x_u32 left, il2x_u32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left % right;
}

il2x_i64 il2x_div_i64(il2x_i64 left, il2x_i64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1)
	{
		if (left == (-IL2X_I64_C(9223372036854775807) - 1)) il2x_throw_overflow();
		return -left;
	}
	return left / right;
}

il2x_i64 il2x_rem_i64(il2x_i64 left, il2x_i64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1) return 0;
	return left % right;
}

il2x_u64 il2x_div_u64(il2x_u64 left, il2x_u64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left / right;
}

il2x_u64 il2x_rem_u64(il2x_u64 left, il2x_u64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left % right;
}

/* ---- checked arithmetic ---- */

#define IL2X_I32_MAX 2147483647
#define IL2X_I32_MIN (-2147483647 - 1)
#define IL2X_U32_MAX 0xFFFFFFFFU
#define IL2X_I64_MAX IL2X_I64_C(9223372036854775807)
#define IL2X_I64_MIN (-IL2X_I64_C(9223372036854775807) - 1)
#define IL2X_U64_MAX IL2X_U64_C(18446744073709551615)

il2x_i32 il2x_add_ovf_i32(il2x_i32 left, il2x_i32 right)
{
	if (right >= 0 ? left > IL2X_I32_MAX - right : left < IL2X_I32_MIN - right) il2x_throw_overflow();
	return left + right;
}

il2x_i32 il2x_sub_ovf_i32(il2x_i32 left, il2x_i32 right)
{
	if (right >= 0 ? left < IL2X_I32_MIN + right : left > IL2X_I32_MAX + right) il2x_throw_overflow();
	return left - right;
}

il2x_i32 il2x_mul_ovf_i32(il2x_i32 left, il2x_i32 right)
{
	il2x_i64 result = (il2x_i64)left * (il2x_i64)right;
	if (result > IL2X_I32_MAX || result < IL2X_I32_MIN) il2x_throw_overflow();
	return (il2x_i32)result;
}

il2x_u32 il2x_add_ovf_u32(il2x_u32 left, il2x_u32 right)
{
	if (left > IL2X_U32_MAX - right) il2x_throw_overflow();
	return left + right;
}

il2x_u32 il2x_sub_ovf_u32(il2x_u32 left, il2x_u32 right)
{
	if (left < right) il2x_throw_overflow();
	return left - right;
}

il2x_u32 il2x_mul_ovf_u32(il2x_u32 left, il2x_u32 right)
{
	il2x_u64 result = (il2x_u64)left * (il2x_u64)right;
	if (result > IL2X_U32_MAX) il2x_throw_overflow();
	return (il2x_u32)result;
}

il2x_i64 il2x_add_ovf_i64(il2x_i64 left, il2x_i64 right)
{
	if (right >= 0 ? left > IL2X_I64_MAX - right : left < IL2X_I64_MIN - right) il2x_throw_overflow();
	return left + right;
}

il2x_i64 il2x_sub_ovf_i64(il2x_i64 left, il2x_i64 right)
{
	if (right >= 0 ? left < IL2X_I64_MIN + right : left > IL2X_I64_MAX + right) il2x_throw_overflow();
	return left - right;
}

il2x_i64 il2x_mul_ovf_i64(il2x_i64 left, il2x_i64 right)
{
	if (left == 0 || right == 0) return 0;
	if (left > 0)
	{
		if (right > 0 ? left > IL2X_I64_MAX / right : right < IL2X_I64_MIN / left) il2x_throw_overflow();
	}
	else
	{
		if (right > 0 ? left < IL2X_I64_MIN / right : right < IL2X_I64_MAX / left) il2x_throw_overflow();
	}
	return left * right;
}

il2x_u64 il2x_add_ovf_u64(il2x_u64 left, il2x_u64 right)
{
	if (left > IL2X_U64_MAX - right) il2x_throw_overflow();
	return left + right;
}

il2x_u64 il2x_sub_ovf_u64(il2x_u64 left, il2x_u64 right)
{
	if (left < right) il2x_throw_overflow();
	return left - right;
}

il2x_u64 il2x_mul_ovf_u64(il2x_u64 left, il2x_u64 right)
{
	if (left != 0 && right > IL2X_U64_MAX / left) il2x_throw_overflow();
	return left * right;
}

/* native integers are as wide as one of the two fixed sizes; the test is a constant the C compiler folds */
il2x_native_int il2x_add_ovf_native_int(il2x_native_int left, il2x_native_int right)
{
	return sizeof(il2x_native_int) == 4 ? (il2x_native_int)il2x_add_ovf_i32((il2x_i32)left, (il2x_i32)right) : (il2x_native_int)il2x_add_ovf_i64((il2x_i64)left, (il2x_i64)right);
}

il2x_native_int il2x_sub_ovf_native_int(il2x_native_int left, il2x_native_int right)
{
	return sizeof(il2x_native_int) == 4 ? (il2x_native_int)il2x_sub_ovf_i32((il2x_i32)left, (il2x_i32)right) : (il2x_native_int)il2x_sub_ovf_i64((il2x_i64)left, (il2x_i64)right);
}

il2x_native_int il2x_mul_ovf_native_int(il2x_native_int left, il2x_native_int right)
{
	return sizeof(il2x_native_int) == 4 ? (il2x_native_int)il2x_mul_ovf_i32((il2x_i32)left, (il2x_i32)right) : (il2x_native_int)il2x_mul_ovf_i64((il2x_i64)left, (il2x_i64)right);
}

il2x_native_uint il2x_add_ovf_native_uint(il2x_native_uint left, il2x_native_uint right)
{
	return sizeof(il2x_native_uint) == 4 ? (il2x_native_uint)il2x_add_ovf_u32((il2x_u32)left, (il2x_u32)right) : (il2x_native_uint)il2x_add_ovf_u64((il2x_u64)left, (il2x_u64)right);
}

il2x_native_uint il2x_sub_ovf_native_uint(il2x_native_uint left, il2x_native_uint right)
{
	return sizeof(il2x_native_uint) == 4 ? (il2x_native_uint)il2x_sub_ovf_u32((il2x_u32)left, (il2x_u32)right) : (il2x_native_uint)il2x_sub_ovf_u64((il2x_u64)left, (il2x_u64)right);
}

il2x_native_uint il2x_mul_ovf_native_uint(il2x_native_uint left, il2x_native_uint right)
{
	return sizeof(il2x_native_uint) == 4 ? (il2x_native_uint)il2x_mul_ovf_u32((il2x_u32)left, (il2x_u32)right) : (il2x_native_uint)il2x_mul_ovf_u64((il2x_u64)left, (il2x_u64)right);
}

/* The smallest and largest value of the integer type a checked conversion goes to. */
static il2x_i64 il2x_conv_minimum(int range)
{
	switch (range)
	{
		case IL2X_CONV_I1: return -128;
		case IL2X_CONV_I2: return -32768;
		case IL2X_CONV_I4: return IL2X_I32_MIN;
		case IL2X_CONV_I8: return IL2X_I64_MIN;
		case IL2X_CONV_I: return sizeof(il2x_native_int) == 4 ? (il2x_i64)IL2X_I32_MIN : IL2X_I64_MIN;
		default: return 0;
	}
}

static il2x_u64 il2x_conv_maximum(int range)
{
	switch (range)
	{
		case IL2X_CONV_I1: return 127;
		case IL2X_CONV_U1: return 255;
		case IL2X_CONV_I2: return 32767;
		case IL2X_CONV_U2: return 65535;
		case IL2X_CONV_I4: return IL2X_I32_MAX;
		case IL2X_CONV_U4: return IL2X_U32_MAX;
		case IL2X_CONV_I8: return (il2x_u64)IL2X_I64_MAX;
		case IL2X_CONV_I: return sizeof(il2x_native_int) == 4 ? (il2x_u64)IL2X_I32_MAX : (il2x_u64)IL2X_I64_MAX;
		case IL2X_CONV_U: return sizeof(il2x_native_uint) == 4 ? (il2x_u64)IL2X_U32_MAX : IL2X_U64_MAX;
		default: return IL2X_U64_MAX;
	}
}

il2x_i64 il2x_conv_ovf_i64(il2x_i64 value, int range)
{
	if (value < il2x_conv_minimum(range) || (value > 0 && (il2x_u64)value > il2x_conv_maximum(range))) il2x_throw_overflow();
	return value;
}

il2x_u64 il2x_conv_ovf_u64(il2x_u64 value, int range)
{
	if (value > il2x_conv_maximum(range)) il2x_throw_overflow();
	return value;
}

il2x_f64 il2x_conv_ovf_f64(il2x_f64 value, int range)
{
	/* the bounds are the first values outside of the range that a double represents exactly; NaN fails both tests */
	il2x_f64 minimum = (il2x_f64)il2x_conv_minimum(range);
	il2x_f64 maximum = (il2x_f64)il2x_conv_maximum(range);
	il2x_bool fits;
	if (range == IL2X_CONV_I8 || range == IL2X_CONV_U8 || ((range == IL2X_CONV_I || range == IL2X_CONV_U) && sizeof(il2x_native_int) == 8))
	{
		/* the largest value rounds up to a power of two as a double, which is already outside */
		fits = (il2x_bool)(value < maximum && (minimum == 0 ? value > -1.0 : value >= minimum));
	}
	else
	{
		fits = (il2x_bool)(value < maximum + 1.0 && value > minimum - 1.0);
	}
	if (!fits) il2x_throw_overflow();
	return value;
}

il2x_f64 il2x_rem_f64(il2x_f64 left, il2x_f64 right)
{
	return fmod(left, right);
}

/* volatile keeps compilers from folding (and rejecting) the divisions by zero */
static volatile il2x_f64 il2x_f64_zero = 0.0;

/*
 * The bits of the two NaN constants. asm.js has no way to write a NaN with a sign: a constant the compiler
 * knows becomes the NaN of JavaScript in the script, and an engine reads that without the sign (Firefox:
 * 7FF8000000000000 for double.NaN). Bits the compiler cannot know are read from memory when the program runs,
 * and memory and the compiled module keep them. So there, and only there, they are in volatile variables.
 */
#if defined(__asmjs__)
static volatile il2x_u64 il2x_f64_nan_bits = IL2X_U64_C(0xFFF8000000000000);
static volatile il2x_u32 il2x_f32_nan_bits = 0xFFC00000u;
#define IL2X_NAN_BITS(variable_, constant_) (variable_)
#else
#define IL2X_NAN_BITS(variable_, constant_) (constant_)
#endif

il2x_f64 il2x_f64_nan(void)
{
	/*
	 * double.NaN of .NET, bit for bit on every processor: the quiet NaN with the sign set. Dividing zero by
	 * zero gives that one on x86 only; ARM and RISC-V give the quiet NaN without the sign.
	 */
	il2x_u64 bits = IL2X_NAN_BITS(il2x_f64_nan_bits, IL2X_U64_C(0xFFF8000000000000));
	il2x_f64 value;
	memcpy(&value, &bits, sizeof(value));
	return value;
}

il2x_f32 il2x_f32_nan(void)
{
	/*
	 * float.NaN of .NET (FFC00000). Not the double converted: RISC-V gives the quiet NaN without the sign
	 * for every operation that has a NaN as its result, the conversion included.
	 */
	il2x_u32 bits = IL2X_NAN_BITS(il2x_f32_nan_bits, 0xFFC00000u);
	il2x_f32 value;
	memcpy(&value, &bits, sizeof(value));
	return value;
}

il2x_f64 il2x_f64_infinity(void)
{
	return 1.0 / il2x_f64_zero;
}

/* memcpy is the one way of reinterpreting a value that is valid C for every compiler and aliasing rule */

il2x_i64 il2x_f64_to_bits(il2x_f64 value)
{
	il2x_i64 bits;
	memcpy(&bits, &value, sizeof(bits));
	return bits;
}

il2x_f64 il2x_f64_from_bits(il2x_i64 bits)
{
	il2x_f64 value;
	memcpy(&value, &bits, sizeof(value));
	return value;
}

il2x_i32 il2x_f32_to_bits(il2x_f32 value)
{
	il2x_i32 bits;
	memcpy(&bits, &value, sizeof(bits));
	return bits;
}

il2x_f32 il2x_f32_from_bits(il2x_i32 bits)
{
	il2x_f32 value;
	memcpy(&value, &bits, sizeof(value));
	return value;
}

/* ---- helpers behind IL2X.Runtime.RuntimeNative ---- */

const char* il2x_object_type_name(il2x_object* object)
{
	const char* name = object->type->name;
	return name != 0 ? name : "";
}

il2x_i32 il2x_object_hash_code(il2x_object* object)
{
	/* objects never move, so the address identifies the object; the low alignment bits carry no information */
	size_t address = (size_t)object;
	return (il2x_i32)((address >> 3) ^ (address >> 19));
}

const il2x_type* il2x_object_type(il2x_object* object)
{
	return object->type;
}

static void* volatile il2x_keep_alive_sink;

void il2x_keep_alive(il2x_object* object)
{
	/* a store to a volatile is never dropped, not even by a compiler that sees this function from the caller */
	il2x_keep_alive_sink = object;
	il2x_keep_alive_sink = 0;
}

il2x_object* il2x_object_clone(il2x_object* object)
{
	const il2x_type* type = object->type;
	il2x_object* result;

	if ((type->flags & IL2X_TYPE_ARRAY) != 0) return (il2x_object*)il2x_array_clone((il2x_array*)object);

	/* the size of the type is the size of the allocation: everything behind the header is copied */
	result = il2x_new_object(type);
	if (type->size > sizeof(il2x_object))
	{
		memcpy((il2x_u8*)result + sizeof(il2x_object), (il2x_u8*)object + sizeof(il2x_object), type->size - sizeof(il2x_object));
	}
	return result;
}

il2x_bool il2x_array_copy(il2x_array* source, il2x_i32 sourceIndex, il2x_array* destination, il2x_i32 destinationIndex, il2x_i32 length)
{
	size_t elementSize;
	const il2x_type* sourceType = source->object.type;
	const il2x_type* destinationType = destination->object.type;
	if (sourceType != destinationType && !il2x_type_is_a(sourceType, destinationType))
	{
		/* into an array of something more derived: every element that is copied has to be of that type */
		il2x_object** elements;
		il2x_i32 i;
		if (!il2x_type_is_a(destinationType, sourceType)) return 0;

		elements = (il2x_object**)IL2X_ARRAY_ELEMENTS(source) + sourceIndex;
		for (i = 0; i != length; ++i)
		{
			if (elements[i] != 0 && !il2x_type_is_a(elements[i]->type, destinationType->elementType)) il2x_throw_invalid_cast();
		}
	}
	elementSize = source->object.type->elementSize;
	memmove(
		IL2X_ARRAY_ELEMENTS(destination) + (size_t)destinationIndex * elementSize,
		IL2X_ARRAY_ELEMENTS(source) + (size_t)sourceIndex * elementSize,
		(size_t)length * elementSize);
	return 1;
}

il2x_array* il2x_array_clone(il2x_array* array)
{
	/* an array of either kind: everything in front of the elements (header, lengths of the dimensions) is copied with them */
	const il2x_type* type = array->object.type;
	size_t size = type->size + (size_t)array->length * type->elementSize;
	il2x_array* clone = (il2x_array*)il2x_allocate(size, (type->flags & IL2X_TYPE_NO_REFERENCES) != 0);
	memcpy(clone, array, size);
	return clone;
}

void il2x_array_clear(il2x_array* array, il2x_i32 index, il2x_i32 length)
{
	size_t elementSize = array->object.type->elementSize;
	memset(IL2X_ARRAY_ELEMENTS(array) + (size_t)index * elementSize, 0, (size_t)length * elementSize);
}
