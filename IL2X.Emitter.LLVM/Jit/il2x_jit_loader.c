/* The loader of --jit (IL2X, LLVM target; Windows on x64): the executable of a program built with the option.

   The executable holds no code of the program. It is this file, the C library and the functions of Windows
   and of other libraries the program uses, and a table of their addresses (il2x_jit_program.c). The code of
   the program is what il2x-jit.exe makes of the bitcode next to the executable for the processor of this
   machine, kept in a cache. The loader looks for that entry; when it is missing, damaged or of another
   build, it runs il2x-jit.exe, waits for it, and goes on. Then it places the object file in memory and runs
   its wmain.

   Nothing stands in for the compiled code: whatever keeps it from running (a file that is missing next to
   the executable, a compile step that fails, a processor below the level the program was built for, a cache
   folder that cannot be used, code that cannot be placed) ends the program with one line on the standard
   error stream and the exit code EXIT_CANNOT_START. A program that has to run without all this is published
   without --jit.

   The environment: IL2X_JIT_CACHE=<folder> names the cache (the default is %LOCALAPPDATA%\IL2X\cache);
   IL2X_JIT_LOG=1 says on the standard error stream what was done. A process that runs elevated or as a
   service does not use the cache, since what an ordinary process can write there would be run with its
   rights: it has the program compiled at every start and takes the code through a pipe.

   The formats of the two files are described in il2x_jit.c. This file is carried inside the compiler and
   compiled by the Clang of the toolset when a program is published with --jit. */
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <intrin.h>
#include <stdarg.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

/* ---- what the build says about the program (il2x_jit_program.c) ------------------------------------------ */

typedef struct { const char* name; void* address; unsigned char kind; } il2x_jit_name;   /* kind: 1 a function, 2 data */
extern const unsigned char il2x_jit_program_hash[32];
extern const unsigned il2x_jit_llvm_version[3];
extern const unsigned il2x_jit_optimization_level;   /* 2 or 3: the level the compile step optimizes at */
extern const wchar_t il2x_jit_program_name[];
extern const unsigned il2x_jit_name_count;
extern const il2x_jit_name il2x_jit_names[];    /* sorted by name */

/* The other way round: the functions of the program that code of the executable calls by name (a static
   library that calls back into the program). The executable has a jump for each, through a place that gets
   the address of the function when the code of the program is in memory. */
typedef struct { const char* name; void** place; } il2x_jit_inside_name;
extern const unsigned il2x_jit_inside_count;
extern const il2x_jit_inside_name il2x_jit_inside[];

typedef int (*program_entry)(int, wchar_t**, wchar_t**);

#define ENTRY_FORMAT 1u          /* the format of the output of il2x-jit.exe this loader reads */
#define ENTRY_HEADER_SIZE 160u
#define LOADER_VERSION 1u        /* part of the key: raised when the loader places code differently */
#define EXIT_CANNOT_START 125    /* the exit code of a program whose compiled code could not be run */

/* The thread-local variables of the program live in this block, which every thread of the process gets
   with the thread-local data of the executable. A program that needs more does not start. */
#define TLS_SIZE 1024
static __declspec(thread) __declspec(align(16)) char tlsBlock[TLS_SIZE];
extern unsigned long _tls_index;

/* ---- saying what happens ---------------------------------------------------------------------------------- */

static int logging = 0;
static char reason[512];

/* Text with %s, %ls (as UTF-8), %u, %lu, %d, %p and %% in it: all the loader says. The printf family of the
   C library is not used, so that it is in the executable only when the program itself needs it. */
static size_t text_format(char* buffer, size_t size, const char* format, va_list arguments)
{
	size_t at = 0;
	char number[32];
	const char* digits = "0123456789ABCDEF";
	for (; *format != 0 && at + 1 < size; format++)
	{
		const char* text = 0;
		if (*format != '%') { buffer[at++] = *format; continue; }
		format++;
		if (*format == 'l' && format[1] == 's')
		{
			const wchar_t* wide = va_arg(arguments, const wchar_t*);
			int written = WideCharToMultiByte(CP_UTF8, 0, wide, -1, buffer + at, (int)(size - at - 1), 0, 0);
			format++;
			if (written > 0) at += (size_t)written - 1; else at = size - 1;     /* it does not fit: the text ends here */
			continue;
		}
		if (*format == 's') text = va_arg(arguments, const char*);
		else if (*format == '%') text = "%";
		else if (*format == 'p')
		{
			uintptr_t value = (uintptr_t)va_arg(arguments, void*);
			int index;
			for (index = 0; index < 16; index++) number[index] = digits[(value >> (60 - index * 4)) & 15];
			number[16] = 0;
			text = number;
		}
		else
		{
			/* %u, %lu (both 32 bits here), %d */
			unsigned value;
			int index = 31, negative = 0;
			if (*format == 'l') format++;
			value = va_arg(arguments, unsigned);
			if (*format == 'd' && (int)value < 0) { negative = 1; value = 0u - value; }
			number[index] = 0;
			do { number[--index] = (char)('0' + value % 10); value /= 10; } while (value != 0);
			if (negative) number[--index] = '-';
			text = number + index;
		}
		while (text != 0 && *text != 0 && at + 1 < size) buffer[at++] = *text++;
	}
	buffer[at] = 0;
	return at;
}

static size_t text_print(char* buffer, size_t size, const char* format, ...)
{
	size_t length;
	va_list arguments;
	va_start(arguments, format);
	length = text_format(buffer, size, format, arguments);
	va_end(arguments);
	return length;
}

static void text_write(const char* text, size_t length)
{
	DWORD written;
	WriteFile(GetStdHandle(STD_ERROR_HANDLE), text, (DWORD)length, &written, 0);
}

static void note(const char* format, ...)
{
	char text[2048];
	size_t length;
	va_list arguments;
	if (!logging) return;
	va_start(arguments, format);
	memcpy(text, "il2x jit: ", 10);
	length = 10 + text_format(text + 10, sizeof(text) - 12, format, arguments);
	va_end(arguments);
	text[length++] = '\n';
	text_write(text, length);
}

/* The program cannot run: one line that says why and names the file or folder, and the exit code. */
__declspec(noreturn) static void die(const char* format, ...)
{
	char text[2560];
	size_t length;
	va_list arguments;
	length = text_print(text, sizeof(text) - 2, "%ls: cannot start: ", il2x_jit_program_name);
	va_start(arguments, format);
	length += text_format(text + length, sizeof(text) - 2 - length, format, arguments);
	va_end(arguments);
	text[length++] = '\n';
	text_write(text, length);
	ExitProcess(EXIT_CANNOT_START);
}

/* Why an entry is not used; always returns 0. */
static int refuse(const char* format, ...)
{
	va_list arguments;
	va_start(arguments, format);
	text_format(reason, sizeof(reason), format, arguments);
	va_end(arguments);
	return 0;
}

static double clock_ms(void)
{
	static LARGE_INTEGER frequency;
	LARGE_INTEGER now;
	if (frequency.QuadPart == 0) QueryPerformanceFrequency(&frequency);
	QueryPerformanceCounter(&now);
	return (double)now.QuadPart * 1000.0 / (double)frequency.QuadPart;
}

/* ---- SHA-256, from Windows (bcrypt.dll is loaded only when the loader is at work) ------------------------- */

typedef LONG (WINAPI *bcrypt_open)(void**, const wchar_t*, const wchar_t*, ULONG);
typedef LONG (WINAPI *bcrypt_create)(void*, void**, void*, ULONG, void*, ULONG, ULONG);
typedef LONG (WINAPI *bcrypt_data)(void*, const void*, ULONG, ULONG);
typedef LONG (WINAPI *bcrypt_finish)(void*, void*, ULONG, ULONG);
typedef LONG (WINAPI *bcrypt_destroy)(void*);

static void* hashAlgorithm = 0;
static bcrypt_create hashCreate;
static bcrypt_data hashData;
static bcrypt_finish hashFinish;
static bcrypt_destroy hashDestroy;

static int hash_available(void)
{
	HMODULE library;
	bcrypt_open open;
	if (hashAlgorithm != 0) return 1;
	library = LoadLibraryExW(L"bcrypt.dll", 0, LOAD_LIBRARY_SEARCH_SYSTEM32);
	if (library == 0) return 0;
	open = (bcrypt_open)(void*)GetProcAddress(library, "BCryptOpenAlgorithmProvider");
	hashCreate = (bcrypt_create)(void*)GetProcAddress(library, "BCryptCreateHash");
	hashData = (bcrypt_data)(void*)GetProcAddress(library, "BCryptHashData");
	hashFinish = (bcrypt_finish)(void*)GetProcAddress(library, "BCryptFinishHash");
	hashDestroy = (bcrypt_destroy)(void*)GetProcAddress(library, "BCryptDestroyHash");
	if (open == 0 || hashCreate == 0 || hashData == 0 || hashFinish == 0 || hashDestroy == 0) return 0;
	return open(&hashAlgorithm, L"SHA256", 0, 0) >= 0 && hashAlgorithm != 0;
}

/* The hash of up to three parts, one after the other. */
static int sha256(const void* first, size_t firstSize, const void* second, size_t secondSize, const void* third, size_t thirdSize, uint8_t* hash)
{
	const void* parts[3];
	size_t sizes[3];
	void* state = 0;
	int index, done = 1;
	parts[0] = first; parts[1] = second; parts[2] = third;
	sizes[0] = firstSize; sizes[1] = secondSize; sizes[2] = thirdSize;
	if (!hash_available() || hashCreate(hashAlgorithm, &state, 0, 0, 0, 0, 0) < 0) return 0;
	for (index = 0; index < 3 && done; index++)
	{
		const uint8_t* at = (const uint8_t*)parts[index];
		size_t left = sizes[index];
		while (left != 0 && done)
		{
			ULONG part = left > 0x40000000u ? 0x40000000u : (ULONG)left;
			done = hashData(state, at, part, 0) >= 0;
			at += part;
			left -= part;
		}
	}
	if (done) done = hashFinish(state, hash, 32, 0) >= 0;
	hashDestroy(state);
	return done;
}

/* ---- the processor: part of the key of an entry ----------------------------------------------------------- */

__attribute__((target("xsave"))) static uint64_t extended_state(void)
{
	return _xgetbv(0);
}

/* Everything the code LLVM generates for "this processor" can depend on: who made it, which one it is, the
   instruction sets it has, and which of their registers Windows keeps for a thread. LLVM is not asked: to
   load it would cost more than the whole start. */
static void processor_identity(uint32_t* identity /* 24 numbers */)
{
	int registers[4];
	unsigned highest, highestExtended;
	memset(identity, 0, 24 * sizeof(uint32_t));
	__cpuid(registers, 0);
	highest = (unsigned)registers[0];
	identity[0] = (uint32_t)registers[1]; identity[1] = (uint32_t)registers[3]; identity[2] = (uint32_t)registers[2];   /* the maker */
	if (highest >= 1)
	{
		__cpuid(registers, 1);
		identity[3] = (uint32_t)registers[0];    /* family, model, stepping */
		identity[4] = (uint32_t)registers[2];
		identity[5] = (uint32_t)registers[3];
		if (registers[2] & (1 << 27))            /* Windows uses XSAVE: which registers it keeps */
		{
			uint64_t kept = extended_state();
			identity[6] = (uint32_t)kept;
			identity[7] = (uint32_t)(kept >> 32);
		}
	}
	if (highest >= 7)
	{
		__cpuidex(registers, 7, 0);
		identity[8] = (uint32_t)registers[1]; identity[9] = (uint32_t)registers[2]; identity[10] = (uint32_t)registers[3];
		if (registers[0] >= 1)
		{
			__cpuidex(registers, 7, 1);
			identity[11] = (uint32_t)registers[0]; identity[12] = (uint32_t)registers[1]; identity[13] = (uint32_t)registers[3];
		}
	}
	if (highest >= 0xD)
	{
		__cpuidex(registers, 0xD, 1);
		identity[14] = (uint32_t)registers[0];
	}
	if (highest >= 0x24)
	{
		__cpuidex(registers, 0x24, 0);
		identity[15] = (uint32_t)registers[1];
	}
	__cpuid(registers, (int)0x80000000u);
	highestExtended = (unsigned)registers[0];
	if (highestExtended >= 0x80000001u)
	{
		__cpuid(registers, (int)0x80000001u);
		identity[16] = (uint32_t)registers[2]; identity[17] = (uint32_t)registers[3];
	}
	if (highestExtended >= 0x80000008u)
	{
		__cpuid(registers, (int)0x80000008u);
		identity[18] = (uint32_t)registers[1];
	}
}

/* ---- whose process this is -------------------------------------------------------------------------------- */

/* Elevated, or a service (session 0): such a process runs nothing an ordinary one could have written. When
   Windows does not say, the answer is yes. */
static int is_privileged(void)
{
	typedef BOOL (WINAPI *open_token)(HANDLE, DWORD, HANDLE*);
	typedef BOOL (WINAPI *token_information)(HANDLE, int, void*, DWORD, DWORD*);
	HMODULE base = GetModuleHandleW(L"kernelbase.dll");
	open_token open = base ? (open_token)(void*)GetProcAddress(base, "OpenProcessToken") : 0;
	token_information information = base ? (token_information)(void*)GetProcAddress(base, "GetTokenInformation") : 0;
	HANDLE token = 0;
	DWORD session = 0, elevated = 1, size = 0;
	if (!ProcessIdToSessionId(GetCurrentProcessId(), &session) || session == 0) return 1;
	if (open == 0 || information == 0 || !open(GetCurrentProcess(), 0x0008 /* TOKEN_QUERY */, &token)) return 1;
	if (!information(token, 20 /* TokenElevation */, &elevated, sizeof(elevated), &size)) elevated = 1;
	CloseHandle(token);
	return elevated != 0;
}

/* ---- the object file -------------------------------------------------------------------------------------- */

#define KIND_SKIP 0
#define KIND_CODE 1
#define KIND_READ 2
#define KIND_WRITE 3
#define KIND_UNWIND 4
#define KIND_TLS 5

typedef struct
{
	const uint8_t* data;
	size_t size;
	const IMAGE_FILE_HEADER* header;
	const IMAGE_SECTION_HEADER* sections;
	const uint8_t* symbols;
	uint32_t symbolCount;
	const char* strings;
	size_t stringsSize;
	uint8_t** address;       /* of each section: where it lies; for thread-local data its place in that data */
	uint8_t* kind;           /* of each section */
	uint8_t** outside;       /* of each symbol the object does not define: its address, once it is known */

	uint8_t* base;
	size_t imageSize, codeSize, readSize, writeSize, unwindSize, tlsSize;
	uint8_t* code;
	uint8_t* read;
	uint8_t* write;
	uint8_t* stubs;
	uint8_t* slots;
	uint8_t* unwind;
	size_t stubCount, slotCount, capacity;
	uint32_t tlsOffset;
	size_t relocations;
} image;

static size_t align_up(size_t value, size_t alignment)
{
	return (value + alignment - 1) & ~(alignment - 1);
}

static const IMAGE_SYMBOL* symbol_at(const image* loaded, uint32_t index)
{
	return (const IMAGE_SYMBOL*)(loaded->symbols + (size_t)index * 18);
}

/* The name of a symbol; 0 when the object file is damaged. */
static const char* symbol_name(const image* loaded, const IMAGE_SYMBOL* symbol, char* buffer)
{
	if (symbol->N.Name.Short != 0)
	{
		memcpy(buffer, symbol->N.ShortName, 8);
		buffer[8] = 0;
		return buffer;
	}
	if (symbol->N.Name.Long >= loaded->stringsSize) return 0;
	return loaded->strings + symbol->N.Name.Long;
}

static const char* section_name(const image* loaded, const IMAGE_SECTION_HEADER* section, char* buffer)
{
	memcpy(buffer, section->Name, 8);
	buffer[8] = 0;
	if (buffer[0] == '/')
	{
		size_t at = (size_t)atoi(buffer + 1);
		return at < loaded->stringsSize ? loaded->strings + at : buffer;
	}
	return buffer;
}

static size_t section_alignment(const IMAGE_SECTION_HEADER* section)
{
	unsigned field = (section->Characteristics >> 20) & 0xF;
	return field == 0 ? 16 : (size_t)1 << (field - 1);
}

static const il2x_jit_name* name_find(const char* name)
{
	unsigned low = 0, high = il2x_jit_name_count;
	while (low < high)
	{
		unsigned middle = low + (high - low) / 2;
		int order = strcmp(il2x_jit_names[middle].name, name);
		if (order == 0) return &il2x_jit_names[middle];
		if (order < 0) low = middle + 1; else high = middle;
	}
	return 0;
}

/* A function outside the image is reached through a jump inside it: the image can lie more than 2 GB from
   the function, and the unwind tables name a handler by its distance from the start of the image. */
static uint8_t* image_stub(image* loaded, void* target)
{
	uint8_t* stub = loaded->stubs + loaded->stubCount++ * 16;
	stub[0] = 0xFF; stub[1] = 0x25; stub[2] = 0x02; stub[3] = 0; stub[4] = 0; stub[5] = 0;   /* jmp [rip+2] */
	stub[6] = 0x0F; stub[7] = 0x0B;                                                             /* ud2 */
	memcpy(stub + 8, &target, 8);
	return stub;
}

static uint8_t* image_slot(image* loaded, uint64_t value)
{
	uint8_t* slot = loaded->slots + loaded->slotCount++ * 8;
	memcpy(slot, &value, 8);
	return slot;
}

/* The address of a name the object file does not define; 0 with the reason when this executable has none. */
static uint8_t* outside_address(image* loaded, const char* name)
{
	const il2x_jit_name* known;
	if (loaded->stubCount >= loaded->capacity || loaded->slotCount >= loaded->capacity) { refuse("internal: no room for '%s'", name); return 0; }
	if (strcmp(name, "_tls_index") == 0) return image_slot(loaded, _tls_index);    /* the thread-local data of the executable */
	if (strcmp(name, "_fltused") == 0) return image_slot(loaded, 0x9875);
	if (strncmp(name, "__imp_", 6) == 0)
	{
		/* the address of a pointer to the function */
		known = name_find(name + 6);
		if (known == 0 || known->kind != 1) { refuse("the code needs '%s', which this executable has no address for", name); return 0; }
		return image_slot(loaded, (uint64_t)(uintptr_t)known->address);
	}
	known = name_find(name);
	if (known == 0) { refuse("the code needs '%s', which this executable has no address for", name); return 0; }
	return known->kind == 1 ? image_stub(loaded, known->address) : (uint8_t*)known->address;
}

/* The address a relocation points at: 1, or 0 with the reason. */
static int symbol_address(image* loaded, uint32_t index, uint8_t** address, int* isTls)
{
	const IMAGE_SYMBOL* symbol;
	char buffer[9];
	const char* name;
	*isTls = 0;
	if (index >= loaded->symbolCount) return refuse("the object file is damaged: a relocation names symbol %u", index);
	symbol = symbol_at(loaded, index);
	if (symbol->SectionNumber > 0)
	{
		int section = symbol->SectionNumber - 1;
		if (section >= loaded->header->NumberOfSections) return refuse("the object file is damaged: a symbol in section %d", section);
		if (loaded->kind[section] == KIND_SKIP) return refuse("a relocation points into a section that is not loaded");
		*isTls = loaded->kind[section] == KIND_TLS;
		*address = loaded->address[section] + symbol->Value;
		return 1;
	}
	if (symbol->SectionNumber == IMAGE_SYM_ABSOLUTE) { *address = (uint8_t*)(uintptr_t)symbol->Value; return 1; }
	if (symbol->SectionNumber != 0 || symbol->StorageClass != IMAGE_SYM_CLASS_EXTERNAL || symbol->Value != 0)
		return refuse("the object file has a symbol of a form the loader does not place (section %d, class %d)", symbol->SectionNumber, symbol->StorageClass);
	if (loaded->outside[index] == 0)
	{
		name = symbol_name(loaded, symbol, buffer);
		if (name == 0) return refuse("the object file is damaged: the name of a symbol");
		loaded->outside[index] = outside_address(loaded, name);
		if (loaded->outside[index] == 0) return 0;
	}
	*address = loaded->outside[index];
	return 1;
}

static int compare_functions(const void* left, const void* right)
{
	DWORD a = ((const RUNTIME_FUNCTION*)left)->BeginAddress, b = ((const RUNTIME_FUNCTION*)right)->BeginAddress;
	return a < b ? -1 : a > b ? 1 : 0;
}

/* Memory for the image, near the executable where there is room: data of the executable the code names
   directly is then within reach. */
static uint8_t* image_allocate(size_t size)
{
	uint8_t* module = (uint8_t*)GetModuleHandleW(0);
	uint8_t* at = module;
	uint8_t* end = module + 0x70000000u;
	MEMORY_BASIC_INFORMATION information;
	while (at < end && VirtualQuery(at, &information, sizeof(information)) == sizeof(information))
	{
		uint8_t* start = (uint8_t*)align_up((size_t)information.BaseAddress, 0x10000);
		uint8_t* regionEnd = (uint8_t*)information.BaseAddress + information.RegionSize;
		if (information.State == MEM_FREE && start < regionEnd && (size_t)(regionEnd - start) >= size)
		{
			uint8_t* memory = (uint8_t*)VirtualAlloc(start, size, MEM_RESERVE | MEM_COMMIT, PAGE_READWRITE);
			if (memory != 0) return memory;
		}
		at = regionEnd;
	}
	return (uint8_t*)VirtualAlloc(0, size, MEM_RESERVE | MEM_COMMIT, PAGE_READWRITE);
}

/* Places the object file in memory, ready to run: 1 and the entry point, or 0 with the reason and nothing
   left behind. */
static int image_load(image* loaded, const uint8_t* data, size_t size, program_entry* entry)
{
	size_t codeSize = 0, readSize = 0, unwindSize = 0, writeSize = 0, tlsSize = 0, undefined = 0, page = 4096;
	int s, sectionCount;
	uint32_t i;
	DWORD old;
	char buffer[9];
	HANDLE heap = GetProcessHeap();
	uint8_t* wmainAddress = 0;
	unsigned j;

	memset(loaded, 0, sizeof(*loaded));
	loaded->data = data;
	loaded->size = size;
	loaded->header = (const IMAGE_FILE_HEADER*)data;
	if (size < sizeof(IMAGE_FILE_HEADER) || loaded->header->Machine != IMAGE_FILE_MACHINE_AMD64) return refuse("not an object file for x64");
	sectionCount = loaded->header->NumberOfSections;
	loaded->symbolCount = loaded->header->NumberOfSymbols;
	if (sizeof(IMAGE_FILE_HEADER) + (size_t)loaded->header->SizeOfOptionalHeader + (size_t)sectionCount * sizeof(IMAGE_SECTION_HEADER) > size
		|| (size_t)loaded->header->PointerToSymbolTable + (size_t)loaded->symbolCount * 18 + 4 > size) return refuse("the object file is not complete");
	loaded->sections = (const IMAGE_SECTION_HEADER*)(data + sizeof(IMAGE_FILE_HEADER) + loaded->header->SizeOfOptionalHeader);
	loaded->symbols = data + loaded->header->PointerToSymbolTable;
	loaded->strings = (const char*)loaded->symbols + (size_t)loaded->symbolCount * 18;
	loaded->stringsSize = size - (size_t)((const uint8_t*)loaded->strings - data);
	if (data[size - 1] != 0) return refuse("the object file is damaged: its names do not end");

	loaded->address = (uint8_t**)HeapAlloc(heap, HEAP_ZERO_MEMORY, ((size_t)sectionCount + 1) * sizeof(uint8_t*));
	loaded->kind = (uint8_t*)HeapAlloc(heap, HEAP_ZERO_MEMORY, (size_t)sectionCount + 1);
	loaded->outside = (uint8_t**)HeapAlloc(heap, HEAP_ZERO_MEMORY, ((size_t)loaded->symbolCount + 1) * sizeof(uint8_t*));
	if (loaded->address == 0 || loaded->kind == 0 || loaded->outside == 0) { refuse("out of memory"); goto failed; }

	/* ---- what each section is, and how much room each kind takes ---- */
	for (s = 0; s < sectionCount; s++)
	{
		const IMAGE_SECTION_HEADER* section = &loaded->sections[s];
		const char* name = section_name(loaded, section, buffer);
		DWORD flags = section->Characteristics;
		int hasData = !(flags & IMAGE_SCN_CNT_UNINITIALIZED_DATA) && section->PointerToRawData != 0;
		size_t* total;
		int kind;
		if (flags & (IMAGE_SCN_LNK_REMOVE | IMAGE_SCN_LNK_INFO | IMAGE_SCN_MEM_DISCARDABLE)) continue;
		if (section->SizeOfRawData == 0) continue;
		if (hasData && (size_t)section->PointerToRawData + section->SizeOfRawData > size) { refuse("the object file is not complete (section %s)", name); goto failed; }
		if (strncmp(name, ".CRT", 4) == 0) { refuse("section %s: initializers of the C library are not run", name); goto failed; }
		if (strncmp(name, ".tls", 4) == 0) { kind = KIND_TLS; total = &tlsSize; }
		else if (strncmp(name, ".pdata", 6) == 0) { kind = KIND_UNWIND; total = &unwindSize; }
		else if (flags & IMAGE_SCN_MEM_EXECUTE) { kind = KIND_CODE; total = &codeSize; }
		else if (flags & IMAGE_SCN_MEM_WRITE) { kind = KIND_WRITE; total = &writeSize; }
		else { kind = KIND_READ; total = &readSize; }
		if (kind == KIND_TLS)
		{
			/* the block starts as zero in every thread and is aligned as the heap is */
			uint32_t b;
			if (section_alignment(section) > 16) { refuse("a thread-local variable is aligned to %u bytes", (unsigned)section_alignment(section)); goto failed; }
			for (b = 0; hasData && b < section->SizeOfRawData; b++)
				if (data[section->PointerToRawData + b] != 0) { refuse("a thread-local variable starts with a value other than zero"); goto failed; }
		}
		loaded->kind[s] = (uint8_t)kind;
		*total = align_up(*total, section_alignment(section));
		loaded->address[s] = (uint8_t*)*total;    /* its place among the sections of its kind, for now */
		*total += section->SizeOfRawData;
	}
	for (i = 0; i < loaded->symbolCount; i++)
	{
		const IMAGE_SYMBOL* symbol = symbol_at(loaded, i);
		if (symbol->SectionNumber == 0) undefined++;
		if (symbol->StorageClass == IMAGE_SYM_CLASS_WEAK_EXTERNAL) { refuse("the object file has a weak symbol"); goto failed; }
		i += symbol->NumberOfAuxSymbols;
	}
	if (tlsSize > TLS_SIZE) { refuse("%u bytes of thread-local variables, the executable has room for %u", (unsigned)tlsSize, (unsigned)TLS_SIZE); goto failed; }
	if (unwindSize % sizeof(RUNTIME_FUNCTION) != 0) { refuse("the object file is damaged: its unwind table"); goto failed; }

	/* ---- the image: code and jumps | constants, slots and the unwind table | variables ---- */
	loaded->capacity = undefined + 4;
	loaded->codeSize = align_up(align_up(codeSize, 16) + loaded->capacity * 16, page);
	loaded->readSize = align_up(align_up(readSize, 8) + loaded->capacity * 8 + unwindSize, page);
	loaded->writeSize = align_up(writeSize + 1, page);
	loaded->imageSize = loaded->codeSize + loaded->readSize + loaded->writeSize;
	if (loaded->imageSize > 0x7FF00000u) { refuse("the code is too large for one image"); goto failed; }
	loaded->base = image_allocate(loaded->imageSize);
	if (loaded->base == 0) { refuse("no memory for the code (%u bytes)", (unsigned)loaded->imageSize); goto failed; }
	loaded->code = loaded->base;
	loaded->stubs = loaded->code + align_up(codeSize, 16);
	loaded->read = loaded->base + loaded->codeSize;
	loaded->slots = loaded->read + align_up(readSize, 8);
	loaded->unwind = loaded->slots + loaded->capacity * 8;      /* a multiple of 4: its entries are 12 bytes */
	loaded->unwindSize = unwindSize;
	loaded->write = loaded->read + loaded->readSize;
	loaded->tlsSize = tlsSize;
	tlsBlock[0] = 0;
	loaded->tlsOffset = (uint32_t)((char*)tlsBlock - ((char**)__readgsqword(0x58))[_tls_index]);

	for (s = 0; s < sectionCount; s++)
	{
		const IMAGE_SECTION_HEADER* section = &loaded->sections[s];
		size_t at = (size_t)loaded->address[s];
		uint8_t* start;
		switch (loaded->kind[s])
		{
			case KIND_CODE: start = loaded->code + at; break;
			case KIND_READ: start = loaded->read + at; break;
			case KIND_UNWIND: start = loaded->unwind + at; break;
			case KIND_WRITE: start = loaded->write + at; break;
			default: continue;      /* thread-local: the address stays the place in the block */
		}
		loaded->address[s] = start;
		if (!(section->Characteristics & IMAGE_SCN_CNT_UNINITIALIZED_DATA) && section->PointerToRawData != 0)
			memcpy(start, data + section->PointerToRawData, section->SizeOfRawData);
	}

	/* ---- relocations ---- */
	for (s = 0; s < sectionCount; s++)
	{
		const IMAGE_SECTION_HEADER* section = &loaded->sections[s];
		const uint8_t* table = data + section->PointerToRelocations;
		uint32_t count = section->NumberOfRelocations, first = 0;
		if (loaded->kind[s] == KIND_SKIP || loaded->kind[s] == KIND_TLS || count == 0) continue;
		if ((size_t)section->PointerToRelocations + 10 > size) { refuse("the object file is not complete (relocations)"); goto failed; }
		if ((section->Characteristics & IMAGE_SCN_LNK_NRELOC_OVFL) && count == 0xFFFF)
		{
			count = ((const IMAGE_RELOCATION*)table)->VirtualAddress;
			first = 1;
		}
		if ((size_t)section->PointerToRelocations + (size_t)count * 10 > size) { refuse("the object file is not complete (relocations)"); goto failed; }
		for (i = first; i < count; i++)
		{
			const IMAGE_RELOCATION* relocation = (const IMAGE_RELOCATION*)(table + (size_t)i * 10);
			uint8_t* place = loaded->address[s] + relocation->VirtualAddress;
			uint8_t* target;
			int isTls;
			int64_t value;
			int32_t field32;
			uint64_t field64;
			if ((size_t)relocation->VirtualAddress + (relocation->Type == IMAGE_REL_AMD64_ADDR64 ? 8u : 4u) > section->SizeOfRawData) { refuse("the object file is damaged: the place of a relocation"); goto failed; }
			if (!symbol_address(loaded, relocation->SymbolTableIndex, &target, &isTls)) goto failed;
			loaded->relocations++;

			if (isTls)
			{
				/* the distance from the start of the thread-local data of the executable: that of the block,
				   plus the place of the variable in the block */
				if (relocation->Type != IMAGE_REL_AMD64_SECREL) { refuse("a relocation of type %u to a thread-local variable", relocation->Type); goto failed; }
				memcpy(&field32, place, 4);
				field32 += (int32_t)(loaded->tlsOffset + (uint32_t)(uintptr_t)target);
				memcpy(place, &field32, 4);
				continue;
			}
			switch (relocation->Type)
			{
				case IMAGE_REL_AMD64_ADDR64:
					memcpy(&field64, place, 8);
					field64 += (uint64_t)(uintptr_t)target;
					memcpy(place, &field64, 8);
					break;
				case IMAGE_REL_AMD64_ADDR32NB:
					memcpy(&field32, place, 4);
					value = (int64_t)(target - loaded->base) + field32;
					if (target < loaded->base || value < 0 || value >= (int64_t)loaded->imageSize) { refuse("a place outside the image is named by its distance from the image"); goto failed; }
					field32 = (int32_t)value;
					memcpy(place, &field32, 4);
					break;
				case IMAGE_REL_AMD64_REL32:
				case IMAGE_REL_AMD64_REL32_1:
				case IMAGE_REL_AMD64_REL32_2:
				case IMAGE_REL_AMD64_REL32_3:
				case IMAGE_REL_AMD64_REL32_4:
				case IMAGE_REL_AMD64_REL32_5:
					memcpy(&field32, place, 4);
					value = (int64_t)(target - (place + 4 + (relocation->Type - IMAGE_REL_AMD64_REL32))) + field32;
					if (value < -0x7FFFFFFFLL - 1 || value > 0x7FFFFFFFLL) { refuse("data of the executable is out of reach of the code"); goto failed; }
					field32 = (int32_t)value;
					memcpy(place, &field32, 4);
					break;
				default:
					refuse("a relocation of type %u, which the loader does not know", relocation->Type);
					goto failed;
			}
		}
	}

	/* ---- the entry point ---- */
	for (i = 0; i < loaded->symbolCount; i++)
	{
		const IMAGE_SYMBOL* symbol = symbol_at(loaded, i);
		if (symbol->StorageClass == IMAGE_SYM_CLASS_EXTERNAL && symbol->SectionNumber > 0 && symbol->SectionNumber <= sectionCount
			&& loaded->kind[symbol->SectionNumber - 1] == KIND_CODE)
		{
			const char* name = symbol_name(loaded, symbol, buffer);
			if (name != 0 && strcmp(name, "wmain") == 0) wmainAddress = loaded->address[symbol->SectionNumber - 1] + symbol->Value;
			/* a function of the program that code of the executable calls by name */
			for (j = 0; name != 0 && j < il2x_jit_inside_count; j++)
			{
				if (strcmp(name, il2x_jit_inside[j].name) == 0) *il2x_jit_inside[j].place = loaded->address[symbol->SectionNumber - 1] + symbol->Value;
			}
		}
		i += symbol->NumberOfAuxSymbols;
	}
	if (wmainAddress == 0) { refuse("the code has no wmain"); goto failed; }
	for (j = 0; j < il2x_jit_inside_count; j++)
	{
		if (*il2x_jit_inside[j].place == 0)
		{
			refuse("the code has no function '%s', which a library of the executable calls", il2x_jit_inside[j].name);
			goto failed;
		}
	}

	/* ---- the unwind table, sorted as Windows wants it; code may be run, constants not written ---- */
	qsort(loaded->unwind, loaded->unwindSize / sizeof(RUNTIME_FUNCTION), sizeof(RUNTIME_FUNCTION), compare_functions);
	if (!VirtualProtect(loaded->code, loaded->codeSize, PAGE_EXECUTE_READ, &old) || !VirtualProtect(loaded->read, loaded->readSize, PAGE_READONLY, &old))
	{
		refuse("the memory of the code cannot be protected (Windows error %lu)", GetLastError());
		goto failed;
	}
	FlushInstructionCache(GetCurrentProcess(), loaded->code, loaded->codeSize);
	if (loaded->unwindSize != 0 && !RtlAddFunctionTable((RUNTIME_FUNCTION*)loaded->unwind, (DWORD)(loaded->unwindSize / sizeof(RUNTIME_FUNCTION)), (DWORD64)(uintptr_t)loaded->base))
	{
		refuse("Windows did not take the unwind table");
		goto failed;
	}

	HeapFree(heap, 0, loaded->address);
	HeapFree(heap, 0, loaded->kind);
	HeapFree(heap, 0, loaded->outside);
	*entry = (program_entry)(void*)wmainAddress;
	return 1;

failed:
	if (loaded->base != 0) VirtualFree(loaded->base, 0, MEM_RELEASE);
	if (loaded->address != 0) HeapFree(heap, 0, loaded->address);
	if (loaded->kind != 0) HeapFree(heap, 0, loaded->kind);
	if (loaded->outside != 0) HeapFree(heap, 0, loaded->outside);
	return 0;
}

/* ---- the entry of the cache ------------------------------------------------------------------------------- */

static uint32_t read32(const uint8_t* at) { uint32_t value; memcpy(&value, at, 4); return value; }
static uint64_t read64(const uint8_t* at) { uint64_t value; memcpy(&value, at, 8); return value; }

/* A whole file in memory; 0 when it is not there or cannot be read. */
static uint8_t* file_read(const wchar_t* path, size_t* size, DWORD* error)
{
	HANDLE file = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_DELETE, 0, OPEN_EXISTING, FILE_FLAG_SEQUENTIAL_SCAN, 0);
	LARGE_INTEGER length;
	uint8_t* data;
	size_t done = 0;
	*error = 0;
	if (file == INVALID_HANDLE_VALUE) { *error = GetLastError(); return 0; }
	if (!GetFileSizeEx(file, &length) || length.QuadPart > 0x7FFFFFFF) { *error = ERROR_FILE_TOO_LARGE; CloseHandle(file); return 0; }
	data = (uint8_t*)VirtualAlloc(0, (size_t)length.QuadPart + 1, MEM_RESERVE | MEM_COMMIT, PAGE_READWRITE);
	while (data != 0 && done < (size_t)length.QuadPart)
	{
		DWORD part = 0;
		if (!ReadFile(file, data + done, (DWORD)((size_t)length.QuadPart - done), &part, 0) || part == 0)
		{
			*error = GetLastError() ? GetLastError() : ERROR_HANDLE_EOF;
			VirtualFree(data, 0, MEM_RELEASE);
			data = 0;
		}
		done += part;
	}
	if (data == 0 && *error == 0) *error = ERROR_OUTOFMEMORY;
	CloseHandle(file);
	*size = done;
	return data;
}

/* Is this file a whole output of il2x-jit.exe, made of this program by this LLVM? 1 and where the object
   file lies, or 0 with the reason. */
static int entry_check(uint8_t* file, size_t size, const uint8_t** object, size_t* objectSize)
{
	uint8_t stored[32], actual[32];
	uint64_t namesAt, namesLength, objectAt, objectLength;
	uint32_t count, index;
	const uint8_t* name;
	if (size < ENTRY_HEADER_SIZE || memcmp(file, "IL2X-JIT", 8) != 0) return refuse("it is not an output of il2x-jit.exe");
	if (read32(file + 8) != ENTRY_FORMAT || read32(file + 12) != ENTRY_HEADER_SIZE) return refuse("it has format %u, this loader reads format %u", read32(file + 8), ENTRY_FORMAT);
	if (read64(file + 16) != size) return refuse("it is %u bytes long and says %u", (unsigned)size, (unsigned)read64(file + 16));
	memcpy(stored, file + 24, 32);
	memset(file + 24, 0, 32);
	if (!sha256(file, size, 0, 0, 0, 0, actual)) return refuse("Windows gave no SHA-256");
	if (memcmp(stored, actual, 32) != 0) return refuse("its content does not have the hash it names");
	if (memcmp(file + 56, il2x_jit_program_hash, 32) != 0) return refuse("it was made of another program");
	if (read32(file + 88) != il2x_jit_llvm_version[0] || read32(file + 92) != il2x_jit_llvm_version[1] || read32(file + 96) != il2x_jit_llvm_version[2])
		return refuse("it was made by LLVM %u.%u.%u", read32(file + 88), read32(file + 92), read32(file + 96));
	namesAt = read64(file + 104); namesLength = read64(file + 112);
	objectAt = read64(file + 120); objectLength = read64(file + 128);
	if (namesAt > size || namesLength > size - namesAt || objectAt > size || objectLength > size - objectAt || (objectAt & 15) != 0 || objectLength < 20)
		return refuse("its parts lie outside the file");

	/* every name the code needs from outside, before anything is placed */
	count = read32(file + 100);
	name = file + namesAt;
	for (index = 0; index < count; index++)
	{
		const uint8_t* end = file + namesAt + namesLength;
		uint32_t length;
		const il2x_jit_name* known;
		const char* text;
		if (end - name < 5) return refuse("its table of names is damaged");
		length = name[2] | (uint32_t)name[3] << 8;
		if ((size_t)(end - name) < 4 + (size_t)length + 1 || name[4 + length] != 0) return refuse("its table of names is damaged");
		text = (const char*)name + 4;
		if (strcmp(text, "_tls_index") != 0 && strcmp(text, "_fltused") != 0)
		{
			known = name_find(text);
			if (known == 0) return refuse("the code needs '%s', which this executable has no address for", text);
			/* 1 a function, 2 data, 3 a pointer to a function of a DLL */
			if ((name[0] == 2) != (known->kind == 2)) return refuse("'%s' is data to one side and a function to the other", text);
		}
		name += 4 + length + 1;
	}
	*object = file + objectAt;
	*objectSize = (size_t)objectLength;
	return 1;
}

/* ---- no entry: il2x-jit.exe makes it, and the start waits ------------------------------------------------- */

#define PATH_SIZE 1024

static int path_join(wchar_t* target, const wchar_t* first, const wchar_t* second)
{
	size_t a = wcslen(first), b = wcslen(second);
	if (a + b + 1 > PATH_SIZE) return 0;
	memmove(target, first, a * sizeof(wchar_t));      /* the target may be the first part */
	memcpy(target + a, second, (b + 1) * sizeof(wchar_t));
	return 1;
}

static int file_exists(const wchar_t* path)
{
	DWORD attributes = GetFileAttributesW(path);
	return attributes != INVALID_FILE_ATTRIBUTES && !(attributes & FILE_ATTRIBUTE_DIRECTORY);
}

/* Entries of this program for another key (an earlier build, another LLVM, another processor): one program
   keeps one entry. */
static void remove_old_entries(const wchar_t* cache, const wchar_t* prefix /* "<program>.<path>." */, const wchar_t* entryName)
{
	wchar_t pattern[PATH_SIZE], path[PATH_SIZE];
	WIN32_FIND_DATAW found;
	HANDLE search;
	size_t entryLength = wcslen(entryName);
	if (!path_join(pattern, cache, L"\\") || !path_join(pattern, pattern, prefix) || !path_join(pattern, pattern, L"*")) return;
	search = FindFirstFileW(pattern, &found);
	if (search == INVALID_HANDLE_VALUE) return;
	do
	{
		if (wcsncmp(found.cFileName, entryName, entryLength) == 0) continue;     /* the entry of this key and what belongs to it */
		if (path_join(path, cache, L"\\") && path_join(path, path, found.cFileName) && DeleteFileW(path)) note("removed the old entry %ls", path);
	}
	while (FindNextFileW(search, &found));
	FindClose(search);
}

/* What the compile step wrote to one of its streams, read while it runs. */
typedef struct { HANDLE stream; uint8_t* data; size_t size, capacity; int failed; } stream_reader;

static DWORD WINAPI stream_read(void* argument)
{
	stream_reader* reader = (stream_reader*)argument;
	HANDLE heap = GetProcessHeap();
	for (;;)
	{
		DWORD part = 0;
		if (reader->size + 0x10000 + 1 > reader->capacity)
		{
			size_t capacity = reader->capacity == 0 ? 0x20000 : reader->capacity * 2;
			uint8_t* data = reader->data == 0 ? (uint8_t*)HeapAlloc(heap, 0, capacity) : (uint8_t*)HeapReAlloc(heap, 0, reader->data, capacity);
			if (data == 0) { reader->failed = 1; break; }
			reader->data = data;
			reader->capacity = capacity;
		}
		if (!ReadFile(reader->stream, reader->data + reader->size, 0x10000, &part, 0) || part == 0) break;    /* the other end is closed */
		reader->size += part;
	}
	if (reader->data != 0) reader->data[reader->size] = 0;
	return 0;
}

/* Runs il2x-jit.exe and waits for it. With an output path it writes the entry there; without one its output
   comes back in memory (toMemory), and nothing is written anywhere. Any failure ends the program. */
static void compile(const wchar_t* directory, const wchar_t* output, uint8_t** toMemory, size_t* memorySize)
{
	wchar_t tool[PATH_SIZE], library[PATH_SIZE], program[PATH_SIZE], command[PATH_SIZE * 3 + 64];
	uint8_t header[80];
	HANDLE file, nothing, outRead = 0, outWrite = 0, errRead = 0, errWrite = 0, threads[2];
	DWORD read = 0, exitCode = 0;
	SECURITY_ATTRIBUTES inherited;
	STARTUPINFOW startup;
	PROCESS_INFORMATION process;
	stream_reader said, made;
	char* message;
	char* line;
	size_t length;
	double start = clock_ms();

	if (!path_join(tool, directory, L"il2x-jit.exe") || !path_join(library, directory, L"LLVM-C.dll")
		|| !path_join(program, directory, il2x_jit_program_name) || !path_join(program, program, L".il2x-ir")) die("the path of the executable is too long: %ls", directory);
	if (!file_exists(tool)) die("the program has to be compiled for this processor, and %ls is missing", tool);
	if (!file_exists(library)) die("the program has to be compiled for this processor, and %ls is missing", library);
	if (!file_exists(program)) die("the program has to be compiled for this processor, and %ls is missing", program);
	/* the program file of another build would give code this executable does not take */
	file = CreateFileW(program, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_DELETE, 0, OPEN_EXISTING, 0, 0);
	if (file == INVALID_HANDLE_VALUE) die("%ls cannot be read (Windows error %lu)", program, GetLastError());
	if (!ReadFile(file, header, sizeof(header), &read, 0)) read = 0;
	CloseHandle(file);
	if (read != sizeof(header) || memcmp(header, "IL2X-IR\0", 8) != 0 || memcmp(header + 24, il2x_jit_program_hash, 32) != 0
		|| read32(header + 68) != il2x_jit_optimization_level)
		die("%ls is not the program this executable was built with (it is of another build, or damaged)", program);

	/* The compile step gets three streams and no other handle that matters: nothing to read, a pipe for what
	   it says, and for its output a pipe or nothing. The program's own streams stay untouched. */
	memset(&inherited, 0, sizeof(inherited));
	inherited.nLength = sizeof(inherited);
	inherited.bInheritHandle = TRUE;
	nothing = CreateFileW(L"NUL", GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE, &inherited, OPEN_EXISTING, 0, 0);
	if (nothing == INVALID_HANDLE_VALUE || !CreatePipe(&errRead, &errWrite, &inherited, 0x10000) || (toMemory != 0 && !CreatePipe(&outRead, &outWrite, &inherited, 0x100000)))
		die("%ls could not be started: no pipe (Windows error %lu)", tool, GetLastError());
	SetHandleInformation(errRead, HANDLE_FLAG_INHERIT, 0);
	if (outRead != 0) SetHandleInformation(outRead, HANDLE_FLAG_INHERIT, 0);

	/* "tool" "program" "output"; put together by hand: the wide printf family would be in the executable for this line alone */
	command[0] = 0;
	wcscat(command, L"\""); wcscat(command, tool); wcscat(command, L"\" \""); wcscat(command, program); wcscat(command, L"\" \"");
	wcscat(command, output != 0 ? output : L"-"); wcscat(command, L"\"");
	memset(&startup, 0, sizeof(startup));
	startup.cb = sizeof(startup);
	startup.dwFlags = STARTF_USESTDHANDLES;
	startup.hStdInput = nothing;
	startup.hStdOutput = toMemory != 0 ? outWrite : nothing;
	startup.hStdError = errWrite;
	if (!CreateProcessW(tool, command, 0, 0, TRUE, CREATE_NO_WINDOW, 0, directory, &startup, &process))
		die("%ls could not be started (Windows error %lu)", tool, GetLastError());
	CloseHandle(process.hThread);
	CloseHandle(nothing);
	CloseHandle(errWrite);
	if (outWrite != 0) CloseHandle(outWrite);

	memset(&said, 0, sizeof(said));
	memset(&made, 0, sizeof(made));
	said.stream = errRead;
	made.stream = outRead;
	threads[0] = CreateThread(0, 0, stream_read, &said, 0, 0);
	if (threads[0] == 0) die("%ls could not be waited for (Windows error %lu)", tool, GetLastError());
	if (toMemory != 0) stream_read(&made);
	WaitForSingleObject(threads[0], INFINITE);
	WaitForSingleObject(process.hProcess, INFINITE);
	GetExitCodeProcess(process.hProcess, &exitCode);
	CloseHandle(threads[0]);
	CloseHandle(process.hProcess);
	CloseHandle(errRead);
	if (outRead != 0) CloseHandle(outRead);

	if (exitCode != 0)
	{
		/* its last line says what happened */
		message = said.data != 0 ? (char*)said.data : "";
		length = strlen(message);
		while (length > 0 && (message[length - 1] == '\n' || message[length - 1] == '\r')) message[--length] = 0;
		line = strrchr(message, '\n');
		line = line != 0 ? line + 1 : message;
		if (strncmp(line, "il2x-jit: ", 10) == 0) line += 10;
		die("the program could not be compiled for this processor: %ls ended with exit code %lu%s%s", tool, exitCode, line[0] != 0 ? ": " : "", line);
	}
	if (toMemory != 0)
	{
		if (made.failed || made.data == 0) die("the program could not be compiled for this processor: no memory for what %ls made", tool);
		*toMemory = made.data;
		*memorySize = made.size;
	}
	if (said.data != 0) HeapFree(GetProcessHeap(), 0, said.data);
	note("%ls compiled the program in %u ms", tool, (unsigned)(clock_ms() - start));
}

/* ---- the start -------------------------------------------------------------------------------------------- */

static void hex(const uint8_t* bytes, int count, wchar_t* text)
{
	static const wchar_t digits[] = L"0123456789abcdef";
	int index;
	for (index = 0; index < count; index++)
	{
		text[index * 2] = digits[bytes[index] >> 4];
		text[index * 2 + 1] = digits[bytes[index] & 15];
	}
	text[count * 2] = 0;
}

/* The entry of the cache, read and checked: its bytes, or 0 with the reason (and whether it is only missing). */
static uint8_t* entry_read(const wchar_t* path, size_t* size, const uint8_t** object, size_t* objectSize, int* missing)
{
	DWORD error;
	uint8_t* file = file_read(path, size, &error);
	*missing = 0;
	if (file == 0)
	{
		*missing = error == ERROR_FILE_NOT_FOUND || error == ERROR_PATH_NOT_FOUND;
		if (!*missing) die("the entry of the cache cannot be read: %ls (Windows error %lu)", path, error);
		refuse("it is not there");
		return 0;
	}
	if (!entry_check(file, *size, object, objectSize))
	{
		VirtualFree(file, 0, MEM_RELEASE);
		return 0;
	}
	return file;
}

/* The wmain of the program, compiled for this processor. Does not return when there is none. */
static program_entry compiled_program(void)
{
	wchar_t value[8], executable[PATH_SIZE], directory[PATH_SIZE], cache[PATH_SIZE], prefix[PATH_SIZE], entryName[PATH_SIZE], entryPath[PATH_SIZE], lockPath[PATH_SIZE];
	wchar_t pathText[17], keyText[33];
	uint32_t identity[24], versions[3];
	uint8_t hash[32];
	DWORD length;
	size_t at, size = 0, objectSize = 0;
	uint8_t* file = 0;
	const uint8_t* object = 0;
	const wchar_t* source = L"what il2x-jit.exe made for this start";
	image loaded;
	program_entry entry = 0;
	int missing = 0, fromHeap = 0;
	char processor[24];
	double start = clock_ms(), ready;

	length = GetEnvironmentVariableW(L"IL2X_JIT_LOG", value, 8);
	logging = length == 1 && value[0] == L'1';

	length = GetModuleFileNameW(0, executable, PATH_SIZE);
	if (length == 0 || length >= PATH_SIZE - 1) die("the path of the executable is too long");
	memcpy(directory, executable, ((size_t)length + 1) * sizeof(wchar_t));
	at = length;
	while (at > 0 && directory[at - 1] != L'\\' && directory[at - 1] != L'/') at--;
	directory[at] = 0;
	if (!hash_available()) die("Windows gave no SHA-256 (bcrypt.dll)");

	if (is_privileged())
	{
		/* Elevated, or a service: nothing is read that a process with fewer rights can write, so the cache
		   is not used. The program is compiled at every start, and the code comes through a pipe. */
		note("the process runs elevated or as a service: the cache is not used, the program is compiled for this start");
		compile(directory, 0, &file, &size);
		if (!entry_check(file, size, &object, &objectSize)) die("what %lsil2x-jit.exe made cannot be used: %s", directory, reason);
		fromHeap = 1;
	}
	else
	{
		/* ---- the folder of the cache ---- */
		length = GetEnvironmentVariableW(L"IL2X_JIT_CACHE", cache, PATH_SIZE - 16);
		if (length >= PATH_SIZE - 16) die("the folder of the cache has too long a path (IL2X_JIT_CACHE)");
		if (length == 0)
		{
			length = GetEnvironmentVariableW(L"LOCALAPPDATA", cache, PATH_SIZE - 16);
			if (length == 0 || length >= PATH_SIZE - 16) die("no folder for the cache: neither IL2X_JIT_CACHE nor LOCALAPPDATA is set");
			wcscat(cache, L"\\IL2X\\cache");
		}
		length = (DWORD)wcslen(cache);
		while (length > 3 && (cache[length - 1] == L'\\' || cache[length - 1] == L'/')) cache[--length] = 0;

		/* ---- the name of the entry: the program, where it is installed, and the key ----
		   The key is the hash of all that the code depends on: the bitcode, the LLVM that compiles it, the
		   processor, the two formats, and the level the compile step optimizes at. */
		for (at = 0; executable[at] != 0; at++) if (executable[at] >= L'A' && executable[at] <= L'Z') executable[at] += L'a' - L'A';
		if (!sha256(executable, at * sizeof(wchar_t), 0, 0, 0, 0, hash)) die("Windows gave no SHA-256");
		hex(hash, 8, pathText);
		processor_identity(identity);
		versions[0] = ENTRY_FORMAT;
		versions[1] = LOADER_VERSION;
		versions[2] = il2x_jit_optimization_level;
		if (!sha256(il2x_jit_program_hash, 32, il2x_jit_llvm_version, 3 * sizeof(unsigned), identity, sizeof(identity), hash)
			|| !sha256(hash, 32, versions, sizeof(versions), 0, 0, hash)) die("Windows gave no SHA-256");
		hex(hash, 16, keyText);
		if (!path_join(prefix, il2x_jit_program_name, L".") || !path_join(prefix, prefix, pathText) || !path_join(prefix, prefix, L".")
			|| !path_join(entryName, prefix, keyText) || !path_join(entryName, entryName, L".il2x-jit")
			|| !path_join(entryPath, cache, L"\\") || !path_join(entryPath, entryPath, entryName)
			|| !path_join(lockPath, entryPath, L".lock")) die("the folder of the cache has too long a path: %ls", cache);
		source = entryPath;

		file = entry_read(entryPath, &size, &object, &objectSize, &missing);
		if (file == 0)
		{
			/* No entry, or one that is damaged or of another build: it is made now. One start makes it at a
			   time: the others wait for the file that start holds open, and then find the entry. */
			HANDLE lock;
			int waited = 0, denied = 0;
			note("the entry %ls is not used: %s", entryPath, reason);
			if (GetFileAttributesW(cache) == INVALID_FILE_ATTRIBUTES)
			{
				/* the last two levels are made when they are missing (IL2X\cache) */
				wchar_t parent[PATH_SIZE];
				size_t parentLength = wcslen(cache);
				memcpy(parent, cache, (parentLength + 1) * sizeof(wchar_t));
				while (parentLength > 0 && parent[parentLength - 1] != L'\\' && parent[parentLength - 1] != L'/') parentLength--;
				if (parentLength > 1) { parent[parentLength - 1] = 0; CreateDirectoryW(parent, 0); }
				if (!CreateDirectoryW(cache, 0) && GetLastError() != ERROR_ALREADY_EXISTS)
					die("the folder of the cache cannot be made: %ls (Windows error %lu)", cache, GetLastError());
			}
			for (;;)
			{
				lock = CreateFileW(lockPath, GENERIC_WRITE, 0, 0, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL | FILE_FLAG_DELETE_ON_CLOSE, 0);
				if (lock != INVALID_HANDLE_VALUE) break;
				length = GetLastError();
				if (length == ERROR_SHARING_VIOLATION)
				{
					/* held by another start */
					if (waited == 0) note("another start of the program is compiling it; waiting");
					waited++;
					Sleep(20);
				}
				else if ((length == ERROR_ACCESS_DENIED || length == ERROR_DELETE_PENDING) && denied < 20)
				{
					/* just being removed by the start that held it; a folder that takes no file says the same */
					denied++;
					Sleep(10);
				}
				else die("the folder of the cache cannot be written: %ls (Windows error %lu)", cache, length);
			}
			file = waited != 0 || denied != 0 ? entry_read(entryPath, &size, &object, &objectSize, &missing) : 0;
			if (file == 0)
			{
				remove_old_entries(cache, prefix, entryName);
				compile(directory, entryPath, 0, 0);
				file = entry_read(entryPath, &size, &object, &objectSize, &missing);
				if (file == 0) { CloseHandle(lock); die("what %lsil2x-jit.exe made cannot be used: %ls: %s", directory, entryPath, reason); }
			}
			CloseHandle(lock);
		}
	}

	ready = clock_ms();
	if (!image_load(&loaded, object, objectSize, &entry)) die("the compiled program cannot be loaded: %ls: %s", source, reason);
	memcpy(processor, file + 136, 23);
	processor[23] = 0;
	note("running the code of %ls (%u bytes, for '%s'): image of %u bytes at %p, %u relocations, %u unwind entries, %u jumps and %u slots to the outside, %u bytes of thread-local variables",
		source, (unsigned)size, processor, (unsigned)loaded.imageSize, (void*)loaded.base, (unsigned)loaded.relocations,
		(unsigned)(loaded.unwindSize / sizeof(RUNTIME_FUNCTION)), (unsigned)loaded.stubCount, (unsigned)loaded.slotCount, (unsigned)loaded.tlsSize);
	if (fromHeap) HeapFree(GetProcessHeap(), 0, file); else VirtualFree(file, 0, MEM_RELEASE);
	note("time: %u microseconds in all: until the entry was read and checked %u, placing it %u",
		(unsigned)((clock_ms() - start) * 1000.0), (unsigned)((ready - start) * 1000.0), (unsigned)((clock_ms() - ready) * 1000.0));
	return entry;
}

int wmain(int argc, wchar_t** argv, wchar_t** environment)
{
	program_entry entry = compiled_program();
	return entry(argc, argv, environment);
}
