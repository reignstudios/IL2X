/* il2x-jit: the compile step of a package of --jit (IL2X, LLVM target; Windows on x64).

     il2x-jit.exe <program>.il2x-ir <output file> [--background]

   Reads the program as LLVM bitcode, compiles it for the processor of this machine with the LLVM-C.dll that
   lies next to this file, and writes the result: a header, the names the code needs from outside, and the
   object file LLVM produced. The program that loads the result places the object file itself.

   The output is written under another name and renamed when it is complete, so a file with the name of the
   output is always a whole one: an error, a crash or a kill leaves no output, or the one that was there.

   Exit codes: 0 the output was written; 2 wrong arguments; 3 the program file cannot be read or is damaged;
   4 LLVM is missing, is another version or failed; 5 the processor lacks an instruction set the program
   was built for; 6 LLVM produced something the loader does not read; 7 the output cannot be written.
   Every failure says what happened on the standard error stream.

   --background is how the loader of a program starts it for its cache (il2x_jit_loader.c): at the lowest
   priority, one run for an output at a time, and with a file <output>.attempts that keeps a line for every
   start and for a failure that would repeat (exit codes 3 to 6), which a run that writes the output removes.

   This file is carried inside the compiler and built by the Clang of the toolset when a program is published
   with --jit. Visual Studio ships no headers for LLVM-C.dll, so the functions it uses are declared here. */
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <bcrypt.h>
#include <stdarg.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define EXIT_ARGUMENTS 2
#define EXIT_PROGRAM 3
#define EXIT_LLVM 4
#define EXIT_PROCESSOR 5
#define EXIT_OBJECT 6
#define EXIT_OUTPUT 7

typedef unsigned char byte;
typedef unsigned int u32;
typedef unsigned long long u64;

/* ---- the two file formats (all numbers little-endian) ---------------------------------------------------- */

/* <program>.il2x-ir, written by the compiler (LlvmJitPackage):
     0  8  "IL2X-IR", zero      8  4  format      12  4  size of the header      16  8  length of the bitcode
    24 32  SHA-256 of the bitcode      56 12  version of the LLVM that wrote it      68 12  zero */
#define PROGRAM_FORMAT 1u
#define PROGRAM_HEADER_SIZE 80u

/* The output:
     0  8  "IL2X-JIT"
     8  4  format
    12  4  size of this header
    16  8  length of the file
    24 32  SHA-256 of the file, taken with these 32 bytes zero
    56 32  SHA-256 of the bitcode the code was made from
    88 12  version of the LLVM that made it: major, minor, patch
   100  4  number of names the code needs from outside
   104  8  where the names begin        112  8  their length in bytes
   120  8  where the object file begins 128  8  its length
   136 24  the processor the code is for, as LLVM names it, zero-padded
   Each name: one byte kind (OUTSIDE_*), one zero byte, two bytes length, the name, a zero byte.
   The object file is a COFF object for x64, as LLVM writes it; it begins at a multiple of 16. */
#define OUTPUT_FORMAT 1u
#define OUTPUT_HEADER_SIZE 160u

#define OUTSIDE_FUNCTION 1   /* a function: its address, reached through a jump when it is far away */
#define OUTSIDE_DATA 2       /* a variable: its own address */
#define OUTSIDE_POINTER 3    /* "__imp_NAME" of the object file: the address of a pointer to NAME; the name is NAME */

/* ---- ending ----------------------------------------------------------------------------------------------- */

static wchar_t* temporaryPath = 0;
static HANDLE temporaryFile = INVALID_HANDLE_VALUE;

/* --background: the file that says how often the compile step was started for this output and whether it
   failed in a way that would repeat (<output>.attempts). The program that starts it reads the file before
   it starts it again. */
static wchar_t* attemptsPath = 0;

static void attempts_add(const char* line)
{
	HANDLE file;
	DWORD written;
	if (attemptsPath == 0) return;
	file = CreateFileW(attemptsPath, FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, 0, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, 0);
	if (file == INVALID_HANDLE_VALUE) return;
	WriteFile(file, line, (DWORD)strlen(line), &written, 0);
	WriteFile(file, "\n", 1, &written, 0);
	CloseHandle(file);
}

static void fail(int code, const char* format, ...)
{
	char text[1024], line[1100];
	va_list arguments;
	va_start(arguments, format);
	vsnprintf(text, sizeof(text), format, arguments);
	va_end(arguments);
	fprintf(stderr, "il2x-jit: %s\n", text);
	/* what the same program on the same machine would run into again; not a disk that is full */
	if (code == 3 || code == 4 || code == 5 || code == 6)
	{
		snprintf(line, sizeof(line), "failed: %s", text);
		attempts_add(line);
	}
	if (temporaryFile != INVALID_HANDLE_VALUE) CloseHandle(temporaryFile);
	if (temporaryPath != 0) DeleteFileW(temporaryPath);
	fflush(stderr);
	ExitProcess((UINT)code);
}

static void* allocate(size_t size)
{
	void* memory = calloc(1, size ? size : 1);
	if (memory == 0) fail(EXIT_LLVM, "out of memory");
	return memory;
}

static double clock_ms(void)
{
	static LARGE_INTEGER frequency;
	LARGE_INTEGER now;
	if (frequency.QuadPart == 0) QueryPerformanceFrequency(&frequency);
	QueryPerformanceCounter(&now);
	return (double)now.QuadPart * 1000.0 / (double)frequency.QuadPart;
}

static u32 read32(const byte* at) { return (u32)at[0] | (u32)at[1] << 8 | (u32)at[2] << 16 | (u32)at[3] << 24; }
static u64 read64(const byte* at) { return (u64)read32(at) | (u64)read32(at + 4) << 32; }
static void write16(byte* at, u32 value) { at[0] = (byte)value; at[1] = (byte)(value >> 8); }
static void write32(byte* at, u32 value) { write16(at, value); write16(at + 2, value >> 16); }
static void write64(byte* at, u64 value) { write32(at, (u32)value); write32(at + 4, (u32)(value >> 32)); }

static void sha256(const byte* data, size_t length, byte* hash)
{
	BCRYPT_ALG_HANDLE algorithm = 0;
	BCRYPT_HASH_HANDLE state = 0;
	int ok = BCryptOpenAlgorithmProvider(&algorithm, BCRYPT_SHA256_ALGORITHM, 0, 0) >= 0
		&& BCryptCreateHash(algorithm, &state, 0, 0, 0, 0, 0) >= 0;
	while (ok && length != 0)
	{
		ULONG part = length > 0x40000000u ? 0x40000000u : (ULONG)length;
		ok = BCryptHashData(state, (PUCHAR)data, part, 0) >= 0;
		data += part;
		length -= part;
	}
	ok = ok && BCryptFinishHash(state, hash, 32, 0) >= 0;
	if (state != 0) BCryptDestroyHash(state);
	if (algorithm != 0) BCryptCloseAlgorithmProvider(algorithm, 0);
	if (!ok) fail(EXIT_PROGRAM, "Windows could not compute a SHA-256 hash");
}

/* ---- LLVM ------------------------------------------------------------------------------------------------- */

typedef void* LLVMRef;
#define LLVM_FUNCTIONS(X) \
	X(void, LLVMGetVersion, (unsigned*, unsigned*, unsigned*)) \
	X(LLVMRef, LLVMContextCreate, (void)) \
	X(void, LLVMContextSetDiagnosticHandler, (LLVMRef, void (*)(LLVMRef, void*), void*)) \
	X(int, LLVMGetDiagInfoSeverity, (LLVMRef)) \
	X(char*, LLVMGetDiagInfoDescription, (LLVMRef)) \
	X(void, LLVMDisposeMessage, (char*)) \
	X(LLVMRef, LLVMCreateMemoryBufferWithMemoryRange, (const char*, size_t, const char*, int)) \
	X(const char*, LLVMGetBufferStart, (LLVMRef)) \
	X(size_t, LLVMGetBufferSize, (LLVMRef)) \
	X(int, LLVMParseBitcodeInContext2, (LLVMRef, LLVMRef, LLVMRef*)) \
	X(void, LLVMInitializeX86TargetInfo, (void)) \
	X(void, LLVMInitializeX86Target, (void)) \
	X(void, LLVMInitializeX86TargetMC, (void)) \
	X(void, LLVMInitializeX86AsmPrinter, (void)) \
	X(void, LLVMInitializeX86AsmParser, (void)) \
	X(char*, LLVMGetHostCPUName, (void)) \
	X(char*, LLVMGetHostCPUFeatures, (void)) \
	X(const char*, LLVMGetTarget, (LLVMRef)) \
	X(int, LLVMGetTargetFromTriple, (const char*, LLVMRef*, char**)) \
	X(LLVMRef, LLVMCreateTargetMachine, (LLVMRef, const char*, const char*, const char*, int, int, int)) \
	X(LLVMRef, LLVMGetFirstFunction, (LLVMRef)) \
	X(LLVMRef, LLVMGetNextFunction, (LLVMRef)) \
	X(LLVMRef, LLVMGetFirstGlobal, (LLVMRef)) \
	X(LLVMRef, LLVMGetNextGlobal, (LLVMRef)) \
	X(LLVMRef, LLVMGetFirstGlobalAlias, (LLVMRef)) \
	X(LLVMRef, LLVMGetNextGlobalAlias, (LLVMRef)) \
	X(LLVMRef, LLVMGetNamedGlobal, (LLVMRef, const char*)) \
	X(int, LLVMIsDeclaration, (LLVMRef)) \
	X(const char*, LLVMGetValueName2, (LLVMRef, size_t*)) \
	X(int, LLVMGetLinkage, (LLVMRef)) \
	X(void, LLVMSetLinkage, (LLVMRef, int)) \
	X(void, LLVMSetComdat, (LLVMRef, LLVMRef)) \
	X(void, LLVMSetVisibility, (LLVMRef, int)) \
	X(void, LLVMSetDLLStorageClass, (LLVMRef, int)) \
	X(LLVMRef, LLVMGetStringAttributeAtIndex, (LLVMRef, unsigned, const char*, unsigned)) \
	X(const char*, LLVMGetStringAttributeValue, (LLVMRef, unsigned*)) \
	X(void, LLVMAddTargetDependentFunctionAttr, (LLVMRef, const char*, const char*)) \
	X(LLVMRef, LLVMCreatePassBuilderOptions, (void)) \
	X(LLVMRef, LLVMRunPasses, (LLVMRef, const char*, LLVMRef, LLVMRef)) \
	X(char*, LLVMGetErrorMessage, (LLVMRef)) \
	X(int, LLVMTargetMachineEmitToMemoryBuffer, (LLVMRef, LLVMRef, int, char**, LLVMRef*))

#define DECLARE(result, name, parameters) static result (*name) parameters;
LLVM_FUNCTIONS(DECLARE)
#undef DECLARE

#define LLVM_LINKAGE_AVAILABLE_EXTERNALLY 1
#define LLVM_LINKAGE_APPENDING 7
#define LLVM_LINKAGE_INTERNAL 8
#define LLVM_LINKAGE_PRIVATE 9
#define LLVM_FUNCTION_INDEX 0xFFFFFFFFu

/* The LLVM-C.dll next to this program. */
static void llvm_load(void)
{
	wchar_t path[32768];
	DWORD length = GetModuleFileNameW(0, path, 32000);
	HMODULE library;
	while (length > 0 && path[length - 1] != L'\\' && path[length - 1] != L'/') length--;
	wcscpy(path + length, L"LLVM-C.dll");
	library = LoadLibraryExW(path, 0, LOAD_WITH_ALTERED_SEARCH_PATH);
	if (library == 0) fail(EXIT_LLVM, "LLVM-C.dll next to il2x-jit.exe could not be loaded (Windows error %lu)", GetLastError());
#define FIND(result, name, parameters) \
	name = (result (*) parameters)(void*)GetProcAddress(library, #name); \
	if (name == 0) fail(EXIT_LLVM, "LLVM-C.dll has no function %s: it is not the LLVM this program was built for", #name);
	LLVM_FUNCTIONS(FIND)
#undef FIND
}

/* Without a handler of its own LLVM prints an error and ends the process, with its own exit code. */
static int llvmErrors = 0;
static void on_diagnostic(LLVMRef diagnostic, void* context)
{
	char* text;
	(void)context;
	if (LLVMGetDiagInfoSeverity(diagnostic) != 0) return;   /* 0: an error */
	text = LLVMGetDiagInfoDescription(diagnostic);
	fprintf(stderr, "il2x-jit: LLVM: %s\n", text);
	LLVMDisposeMessage(text);
	llvmErrors++;
}

static int has_prefix(const char* text, size_t length, const char* prefix)
{
	size_t prefixLength = strlen(prefix);
	return length >= prefixLength && memcmp(text, prefix, prefixLength) == 0;
}

/* Everything but the entry point becomes internal, as the link of the ordinary build makes it: nothing
   outside the module names anything in it, so LLVM may drop what nothing uses and copy a function into
   its callers. */
static void make_internal(LLVMRef value)
{
	size_t length;
	const char* name;
	int linkage;
	if (LLVMIsDeclaration(value)) return;
	name = LLVMGetValueName2(value, &length);
	if (has_prefix(name, length, "llvm.")) return;                 /* what LLVM itself reads by name */
	if (length == 5 && memcmp(name, "wmain", 5) == 0) return;
	linkage = LLVMGetLinkage(value);
	if (linkage == LLVM_LINKAGE_INTERNAL || linkage == LLVM_LINKAGE_PRIVATE || linkage == LLVM_LINKAGE_APPENDING
		|| linkage == LLVM_LINKAGE_AVAILABLE_EXTERNALLY) return;
	LLVMSetComdat(value, 0);
	LLVMSetLinkage(value, LLVM_LINKAGE_INTERNAL);
	LLVMSetVisibility(value, 0);
	LLVMSetDLLStorageClass(value, 0);
}

/* A function was built for instruction sets (the SIMD level of the build): the processor must have them,
   because the program was told at build time that it has them. Names LLVM does not report for the
   processor at all are taken as present. */
static void require_features(const char* built, unsigned builtLength, const char* processor, const char* processorName)
{
	unsigned start = 0, end;
	char feature[80];
	for (; start < builtLength; start = end + 1)
	{
		const char* found;
		size_t length;
		for (end = start; end < builtLength && built[end] != ','; end++) { }
		if (built[start] != '+' || end - start >= sizeof(feature) - 1) continue;
		length = end - start;
		feature[0] = '-';
		memcpy(feature + 1, built + start + 1, length - 1);
		feature[length] = 0;
		for (found = strstr(processor, feature); found != 0; found = strstr(found + 1, feature))
		{
			if ((found == processor || found[-1] == ',') && (found[length] == ',' || found[length] == 0))
				fail(EXIT_PROCESSOR, "this processor (%s) does not have '%s', which the program was built for (its SIMD level)", processorName, feature + 1);
		}
	}
}

/* ---- the object file -------------------------------------------------------------------------------------- */

typedef struct { byte kind; const char* name; } outside_name;

static const char* symbol_name(const byte* symbol, const char* strings, char* buffer)
{
	if (read32(symbol) != 0)
	{
		memcpy(buffer, symbol, 8);
		buffer[8] = 0;
		return buffer;
	}
	return strings + read32(symbol + 4);
}

/* Checks that the object file is one the loader reads, and lists the names it takes from outside. LLVM does
   not say of a name it only uses whether it is a function, so the module is asked: a name that is a
   variable there is data, and so are the two names code generation uses on its own for data. */
static outside_name* read_object(const byte* object, size_t size, LLVMRef module, u32* count)
{
	u32 sectionCount, symbolCount, index, relocation;
	const byte* sections;
	const byte* symbols;
	const char* strings;
	outside_name* names;
	char buffer[9];

	if (size < 20 || object[0] != 0x64 || object[1] != 0x86)
		fail(EXIT_OBJECT, "LLVM did not write an object file for x64 of the usual form (a program with more than 65279 sections gets another form, which is not read yet)");
	sectionCount = object[2] | (u32)object[3] << 8;
	symbols = object + read32(object + 8);
	symbolCount = read32(object + 12);
	sections = object + 20 + (object[16] | (u32)object[17] << 8);
	strings = (const char*)symbols + (size_t)symbolCount * 18;
	if ((size_t)(sections - object) + (size_t)sectionCount * 40 > size || (size_t)((const byte*)strings - object) > size)
		fail(EXIT_OBJECT, "the object file LLVM wrote is not complete");

	for (index = 0; index < sectionCount; index++)
	{
		const byte* section = sections + (size_t)index * 40;
		u32 rawSize = read32(section + 16), rawAt = read32(section + 20), relocationsAt = read32(section + 24);
		u32 relocations = section[32] | (u32)section[33] << 8, flags = read32(section + 36), first = 0, i;
		const char* name;
		memcpy(buffer, section, 8);
		buffer[8] = 0;
		name = buffer[0] == '/' ? strings + atoi(buffer + 1) : buffer;

		/* what is not loaded: removed from the link, information for the linker, debug information */
		if (flags & (0x00000800u | 0x00000200u | 0x02000000u)) continue;
		if (rawSize == 0) continue;
		if (strncmp(name, ".CRT", 4) == 0) fail(EXIT_OBJECT, "the program has initializers of the C library (section %s), which the loader does not run", name);
		if (strncmp(name, ".tls", 4) == 0)
		{
			/* the loader gives thread-local variables memory that starts as zero */
			if (!(flags & 0x00000080u) && rawAt != 0)
			{
				for (i = 0; i < rawSize; i++)
					if (object[rawAt + i] != 0) fail(EXIT_OBJECT, "the program has a thread-local variable that starts with a value other than zero");
			}
			continue;
		}
		if ((flags & 0x01000000u) && relocations == 0xFFFF)
		{
			relocations = read32(object + relocationsAt);
			first = 1;
		}
		for (relocation = first; relocation < relocations; relocation++)
		{
			const byte* entry = object + relocationsAt + (size_t)relocation * 10;
			u32 type = entry[8] | (u32)entry[9] << 8;
			/* ADDR64, ADDR32NB, REL32 and REL32_1 to REL32_5, SECREL (to thread-local variables) */
			if (!(type == 1 || type == 3 || (type >= 4 && type <= 9) || type == 11))
				fail(EXIT_OBJECT, "section %s has a relocation of type %u, which the loader does not know", name, type);
		}
	}

	names = (outside_name*)allocate(((size_t)symbolCount + 1) * sizeof(outside_name));
	*count = 0;
	for (index = 0; index < symbolCount; index++)
	{
		const byte* symbol = symbols + (size_t)index * 18;
		int section = (short)(symbol[12] | (u32)symbol[13] << 8);
		byte storage = symbol[16], auxiliary = symbol[17];
		if (section == 0 && storage == 2 /* external */)
		{
			const char* name = symbol_name(symbol, strings, buffer);
			outside_name* outside = &names[(*count)++];
			if (read32(symbol + 8) != 0) fail(EXIT_OBJECT, "the object file has a common symbol (%s), which the loader does not place", name);
			if (strncmp(name, "__imp_", 6) == 0)
			{
				outside->kind = OUTSIDE_POINTER;
				outside->name = _strdup(name + 6);
			}
			else
			{
				int isData = strcmp(name, "_tls_index") == 0 || strcmp(name, "_fltused") == 0 || LLVMGetNamedGlobal(module, name) != 0;
				outside->kind = isData ? OUTSIDE_DATA : OUTSIDE_FUNCTION;
				outside->name = _strdup(name);
			}
		}
		else if (storage == 105 /* weak external */)
		{
			fail(EXIT_OBJECT, "the object file has a weak symbol (%s), which the loader does not resolve", symbol_name(symbol, strings, buffer));
		}
		index += auxiliary;
	}
	return names;
}

/* ---- files ------------------------------------------------------------------------------------------------ */

static byte* read_file(const wchar_t* path, size_t* size)
{
	HANDLE file = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_DELETE, 0, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, 0);
	LARGE_INTEGER length;
	byte* data;
	size_t done = 0;
	if (file == INVALID_HANDLE_VALUE) fail(EXIT_PROGRAM, "%ls cannot be opened (Windows error %lu)", path, GetLastError());
	if (!GetFileSizeEx(file, &length) || length.QuadPart > 0x7FFFFFFF) fail(EXIT_PROGRAM, "%ls is too large", path);
	data = (byte*)allocate((size_t)length.QuadPart);
	while (done < (size_t)length.QuadPart)
	{
		DWORD part = 0;
		if (!ReadFile(file, data + done, (DWORD)((size_t)length.QuadPart - done), &part, 0) || part == 0)
			fail(EXIT_PROGRAM, "%ls cannot be read (Windows error %lu)", path, GetLastError());
		done += part;
	}
	CloseHandle(file);
	*size = done;
	return data;
}

/* What an earlier run that was ended left behind. A run that is still going keeps its file open, and
   Windows then refuses to delete it. */
static void remove_leftovers(const wchar_t* output)
{
	size_t length = wcslen(output), directory = length;
	wchar_t* pattern = (wchar_t*)allocate((length + 16) * sizeof(wchar_t));
	WIN32_FIND_DATAW found;
	HANDLE search;
	swprintf(pattern, length + 16, L"%ls.*.tmp", output);
	while (directory > 0 && output[directory - 1] != L'\\' && output[directory - 1] != L'/') directory--;
	search = FindFirstFileW(pattern, &found);
	if (search == INVALID_HANDLE_VALUE) return;
	do
	{
		size_t nameLength = wcslen(found.cFileName);
		wchar_t* path = (wchar_t*)allocate((directory + nameLength + 1) * sizeof(wchar_t));
		memcpy(path, output, directory * sizeof(wchar_t));
		memcpy(path + directory, found.cFileName, (nameLength + 1) * sizeof(wchar_t));
		DeleteFileW(path);
	}
	while (FindNextFileW(search, &found));
	FindClose(search);
}

static void write_output(const wchar_t* output, const byte* data, size_t size)
{
	size_t length = wcslen(output), done = 0, renameSize;
	FILE_RENAME_INFO* rename;
	temporaryPath = (wchar_t*)allocate((length + 32) * sizeof(wchar_t));
	swprintf(temporaryPath, length + 32, L"%ls.%lu.tmp", output, GetCurrentProcessId());
	temporaryFile = CreateFileW(temporaryPath, GENERIC_WRITE | DELETE, 0, 0, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, 0);
	if (temporaryFile == INVALID_HANDLE_VALUE)
	{
		DWORD error = GetLastError();
		temporaryPath = 0;   /* nothing of this run to remove */
		fail(EXIT_OUTPUT, "%ls cannot be written (Windows error %lu)", output, error);
	}
	while (done < size)
	{
		DWORD part = 0;
		if (!WriteFile(temporaryFile, data + done, size - done > 0x10000000u ? 0x10000000u : (DWORD)(size - done), &part, 0))
			fail(EXIT_OUTPUT, "%ls cannot be written (Windows error %lu)", output, GetLastError());
		done += part;
	}
	/* on the disk before it gets its name: a file with the name of the output is a whole one after a power cut too */
	if (!FlushFileBuffers(temporaryFile)) fail(EXIT_OUTPUT, "%ls cannot be written (Windows error %lu)", output, GetLastError());

	/* Renamed while it is still open: until it has its name no other run can take the file for a leftover.
	   The rename replaces an output that is there in one step. */
	renameSize = sizeof(FILE_RENAME_INFO) + (length + 1) * sizeof(wchar_t);
	rename = (FILE_RENAME_INFO*)allocate(renameSize);
	rename->ReplaceIfExists = TRUE;
	rename->FileNameLength = (DWORD)(length * sizeof(wchar_t));
	memcpy(rename->FileName, output, (length + 1) * sizeof(wchar_t));
	if (!SetFileInformationByHandle(temporaryFile, FileRenameInfo, rename, (DWORD)renameSize))
		fail(EXIT_OUTPUT, "%ls cannot be put in place (Windows error %lu)", output, GetLastError());
	temporaryPath = 0;
	CloseHandle(temporaryFile);
	temporaryFile = INVALID_HANDLE_VALUE;
}

/* ---- the run ---------------------------------------------------------------------------------------------- */

int wmain(int argc, wchar_t** argv)
{
	byte* program;
	const byte* bitcode;
	byte* output;
	byte hash[32];
	size_t programSize, bitcodeSize, objectSize, namesSize = 0, outputSize, at;
	u64 bitcodeLength;
	u32 headerSize, nameCount = 0, index;
	unsigned major, minor, patch;
	LLVMRef context, buffer, module = 0, target = 0, machine, function, value, objectBuffer = 0, error;
	char* message = 0;
	char* processor;
	char* features;
	const char* triple;
	const char* lastBuilt = 0;
	const byte* object;
	outside_name* names;
	wchar_t* outputPath;
	double start = clock_ms(), read, optimized, generated;

	if (argc != 3 && !(argc == 4 && wcscmp(argv[3], L"--background") == 0))
	{
		fputs("il2x-jit: compiles a program published with --jit for the processor of this machine.\n"
			"usage: il2x-jit.exe <program>.il2x-ir <output file> [--background]\n", stderr);
		return EXIT_ARGUMENTS;
	}
	{
		/* the whole path: the rename takes no path that is relative to the current directory */
		DWORD pathLength = GetFullPathNameW(argv[2], 0, 0, 0);
		outputPath = (wchar_t*)allocate(((size_t)pathLength + 1) * sizeof(wchar_t));
		if (pathLength == 0 || GetFullPathNameW(argv[2], pathLength + 1, outputPath, 0) == 0) fail(EXIT_OUTPUT, "%ls is not a path", argv[2]);
	}
	if (argc == 4)
	{
		/* Started by a program for its cache, while the program runs: one compile step for an output at a
		   time (a second one ends at once; the file goes away with this process, however it ends), with the
		   processor, the disk and the memory only when nothing else wants them, and a note of the start. */
		size_t length = wcslen(outputPath);
		wchar_t* lockPath = (wchar_t*)allocate((length + 16) * sizeof(wchar_t));
		HANDLE lock;
		swprintf(lockPath, length + 16, L"%ls.lock", outputPath);
		lock = CreateFileW(lockPath, GENERIC_WRITE, 0, 0, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL | FILE_FLAG_DELETE_ON_CLOSE, 0);
		if (lock == INVALID_HANDLE_VALUE && GetLastError() == ERROR_SHARING_VIOLATION)
		{
			fputs("il2x-jit: another il2x-jit.exe is compiling for this output\n", stderr);
			return 0;
		}
		/* a folder that takes no file: said before the work, since no note of this start can be kept either */
		if (lock == INVALID_HANDLE_VALUE) fail(EXIT_OUTPUT, "%ls cannot be written (Windows error %lu)", outputPath, GetLastError());
		SetPriorityClass(GetCurrentProcess(), PROCESS_MODE_BACKGROUND_BEGIN);
		attemptsPath = (wchar_t*)allocate((length + 16) * sizeof(wchar_t));
		swprintf(attemptsPath, length + 16, L"%ls.attempts", outputPath);
		attempts_add("started");
	}

	/* ---- the program ---- */
	program = read_file(argv[1], &programSize);
	if (programSize < PROGRAM_HEADER_SIZE || memcmp(program, "IL2X-IR\0", 8) != 0) fail(EXIT_PROGRAM, "%ls is not a program of --jit", argv[1]);
	if (read32(program + 8) != PROGRAM_FORMAT) fail(EXIT_PROGRAM, "%ls has format %u; this il2x-jit.exe reads format %u", argv[1], read32(program + 8), PROGRAM_FORMAT);
	headerSize = read32(program + 12);
	bitcodeLength = read64(program + 16);
	if (headerSize < PROGRAM_HEADER_SIZE || headerSize > programSize || bitcodeLength != programSize - headerSize)
		fail(EXIT_PROGRAM, "%ls is damaged: it is not as long as it says", argv[1]);
	bitcode = program + headerSize;
	bitcodeSize = (size_t)bitcodeLength;
	sha256(bitcode, bitcodeSize, hash);
	if (memcmp(hash, program + 24, 32) != 0) fail(EXIT_PROGRAM, "%ls is damaged: its content does not have the hash it names", argv[1]);

	/* ---- LLVM, the one the bitcode was written by ---- */
	llvm_load();
	LLVMGetVersion(&major, &minor, &patch);
	if (major != read32(program + 56) || minor != read32(program + 60) || patch != read32(program + 64))
		fail(EXIT_LLVM, "LLVM-C.dll is LLVM %u.%u.%u, the program was written by LLVM %u.%u.%u", major, minor, patch,
			read32(program + 56), read32(program + 60), read32(program + 64));
	LLVMInitializeX86TargetInfo();
	LLVMInitializeX86Target();
	LLVMInitializeX86TargetMC();
	LLVMInitializeX86AsmPrinter();
	LLVMInitializeX86AsmParser();

	context = LLVMContextCreate();
	LLVMContextSetDiagnosticHandler(context, on_diagnostic, 0);
	buffer = LLVMCreateMemoryBufferWithMemoryRange((const char*)bitcode, bitcodeSize, "program", 0);
	if (LLVMParseBitcodeInContext2(context, buffer, &module) || module == 0) fail(EXIT_PROGRAM, "LLVM cannot read the bitcode of %ls", argv[1]);
	triple = LLVMGetTarget(module);
	if (strncmp(triple, "x86_64-", 7) != 0) fail(EXIT_PROGRAM, "the program is for %s, not for x64", triple);
	if (LLVMGetTargetFromTriple(triple, &target, &message)) fail(EXIT_LLVM, "LLVM has no target %s: %s", triple, message);
	read = clock_ms();

	/* ---- for this processor, and one entry point ---- */
	processor = LLVMGetHostCPUName();
	features = LLVMGetHostCPUFeatures();
	for (function = LLVMGetFirstFunction(module); function != 0; function = LLVMGetNextFunction(function))
	{
		LLVMRef attribute;
		if (LLVMIsDeclaration(function)) continue;
		attribute = LLVMGetStringAttributeAtIndex(function, LLVM_FUNCTION_INDEX, "target-features", 15);
		if (attribute != 0)
		{
			unsigned length;
			const char* built = LLVMGetStringAttributeValue(attribute, &length);
			if (built != lastBuilt) require_features(built, length, features, processor);   /* the functions share few texts */
			lastBuilt = built;
		}
		LLVMAddTargetDependentFunctionAttr(function, "target-cpu", processor);
		LLVMAddTargetDependentFunctionAttr(function, "tune-cpu", processor);
		LLVMAddTargetDependentFunctionAttr(function, "target-features", features);
		make_internal(function);
	}
	for (value = LLVMGetFirstGlobal(module); value != 0; value = LLVMGetNextGlobal(value)) make_internal(value);
	for (value = LLVMGetFirstGlobalAlias(module); value != 0; value = LLVMGetNextGlobalAlias(value)) make_internal(value);

	/* code generation at the level of -O2, relocation model and code model as Clang has them for Windows */
	machine = LLVMCreateTargetMachine(target, triple, processor, features, 2, 0, 0);
	if (machine == 0) fail(EXIT_LLVM, "LLVM has no code generator for %s", triple);

	error = LLVMRunPasses(module, "default<O2>", machine, LLVMCreatePassBuilderOptions());
	if (error != 0) fail(EXIT_LLVM, "LLVM could not optimize the program: %s", LLVMGetErrorMessage(error));
	optimized = clock_ms();

	if (LLVMTargetMachineEmitToMemoryBuffer(machine, module, 1 /* an object file */, &message, &objectBuffer)) fail(EXIT_LLVM, "LLVM could not generate code: %s", message);
	if (llvmErrors != 0) fail(EXIT_LLVM, "LLVM reported errors");
	generated = clock_ms();
	object = (const byte*)LLVMGetBufferStart(objectBuffer);
	objectSize = LLVMGetBufferSize(objectBuffer);

	/* ---- the output, in memory first ---- */
	names = read_object(object, objectSize, module, &nameCount);
	for (index = 0; index < nameCount; index++) namesSize += 4 + strlen(names[index].name) + 1;
	at = (OUTPUT_HEADER_SIZE + namesSize + 15) & ~(size_t)15;
	outputSize = at + objectSize;
	output = (byte*)allocate(outputSize);
	memcpy(output, "IL2X-JIT", 8);
	write32(output + 8, OUTPUT_FORMAT);
	write32(output + 12, OUTPUT_HEADER_SIZE);
	write64(output + 16, outputSize);
	memcpy(output + 56, hash, 32);
	write32(output + 88, major);
	write32(output + 92, minor);
	write32(output + 96, patch);
	write32(output + 100, nameCount);
	write64(output + 104, OUTPUT_HEADER_SIZE);
	write64(output + 112, namesSize);
	write64(output + 120, at);
	write64(output + 128, objectSize);
	strncpy((char*)output + 136, processor, 23);
	{
		byte* name = output + OUTPUT_HEADER_SIZE;
		for (index = 0; index < nameCount; index++)
		{
			size_t length = strlen(names[index].name);
			if (length > 0xFFFF) fail(EXIT_OBJECT, "a name the code needs from outside is longer than 65535 bytes");
			name[0] = names[index].kind;
			write16(name + 2, (u32)length);
			memcpy(name + 4, names[index].name, length);
			name += 4 + length + 1;
		}
	}
	memcpy(output + at, object, objectSize);
	sha256(output, outputSize, output + 24);   /* the place of the hash is still zero */

	remove_leftovers(outputPath);
	write_output(outputPath, output, outputSize);
	if (attemptsPath != 0) DeleteFileW(attemptsPath);

	printf("il2x-jit: %ls: %llu bytes for %s (LLVM %u.%u.%u), %u names from outside; read %.0f ms, optimized %.0f ms, generated code %.0f ms\n",
		outputPath, (u64)outputSize, processor, major, minor, patch, nameCount, read - start, optimized - read, generated - optimized);
	return 0;
}
