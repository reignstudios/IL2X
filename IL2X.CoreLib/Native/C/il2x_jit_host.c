/*
 * IL2X LLVM JIT host: the native side of programs that are shipped as LLVM bitcode (Clang option of the C target).
 *
 * This file is not part of a compiled program. The Clang toolchain builds two small tools from it:
 *
 *  - The launcher (default): the executable of the package. It loads the LLVM library that is shipped next to
 *    it, hands the bitcode of the program (IL2X_JIT_PROGRAM) to the LLVM JIT (ORC LLJIT) and calls its main.
 *    The machine code the JIT produced is kept in a cache file, so only the first start compiles.
 *
 *  - The bitcode linker (IL2X_JIT_LINKER): merges the bitcode files of all translation units into the one file
 *    that is shipped, and adds the table of static data the garbage collector has to scan (see il2x_jit.h).
 *
 * LLVM is used through its C API only, and loaded at run time: no LLVM headers or import libraries are needed
 * to build this file, and one launcher works with every LLVM version that has the functions used here
 * (LLVM 13 or later; tested with 22). The declarations below are copies of the ones in the llvm-c headers.
 *
 * Environment variables of the launcher:
 *   IL2X_JIT_LLVM     path of the LLVM library to use in place of the shipped one
 *   IL2X_JIT_CACHE    0 switches the cache off; any other value is the directory to keep it in
 *   IL2X_JIT_VERBOSE  1 prints what the launcher does and how long it takes
 */
#if !defined(_WIN32)
#if !defined(_GNU_SOURCE)
#define _GNU_SOURCE 1 /* RTLD_DEFAULT */
#endif
#if !defined(_DEFAULT_SOURCE)
#define _DEFAULT_SOURCE 1
#endif
#if !defined(_POSIX_C_SOURCE)
#define _POSIX_C_SOURCE 200809L
#endif
#if defined(__APPLE__) && !defined(_DARWIN_C_SOURCE)
#define _DARWIN_C_SOURCE 1
#endif
#endif

#if defined(_WIN32) && !defined(_CRT_SECURE_NO_WARNINGS)
#define _CRT_SECURE_NO_WARNINGS 1
#endif

#include <stddef.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>

#if defined(_WIN32)
#if !defined(WIN32_LEAN_AND_MEAN)
#define WIN32_LEAN_AND_MEAN 1
#endif
#include <windows.h>
#else
#include <dlfcn.h>
#include <unistd.h>
#include <sys/stat.h>
#include <sys/types.h>
#if defined(__APPLE__)
#include <mach-o/dyld.h>
#endif
#endif

/* ---- types of the LLVM C API ---- */

typedef void* il2x_llvm; /* every handle of the C API is a pointer to an opaque struct */
typedef void (*il2x_host_function)(void);

#if defined(_MSC_VER)
typedef unsigned __int64 il2x_host_u64;
#else
__extension__ typedef unsigned long long il2x_host_u64;
#endif

typedef struct il2x_llvm_symbol_flags
{
	unsigned char generic_flags;
	unsigned char target_flags;
} il2x_llvm_symbol_flags;

typedef struct il2x_llvm_evaluated_symbol
{
	il2x_host_u64 address;
	il2x_llvm_symbol_flags flags;
} il2x_llvm_evaluated_symbol;

typedef struct il2x_llvm_symbol_map_pair
{
	il2x_llvm name;
	il2x_llvm_evaluated_symbol symbol;
} il2x_llvm_symbol_map_pair;

typedef struct il2x_llvm_lookup_set_element
{
	il2x_llvm name;
	int lookup_flags;
} il2x_llvm_lookup_set_element;

#define IL2X_LLVM_SYMBOL_EXPORTED 1

typedef il2x_llvm (*il2x_llvm_generate_function)(il2x_llvm generator, void* context, il2x_llvm* lookup_state, int kind,
	il2x_llvm dylib, int dylib_lookup_flags, il2x_llvm_lookup_set_element* lookup_set, size_t lookup_set_size);
typedef void (*il2x_llvm_dispose_generator_function)(void* context);
typedef il2x_llvm (*il2x_llvm_transform_function)(void* context, il2x_llvm* object_in_out);
typedef void (*il2x_llvm_diagnostic_handler)(il2x_llvm diagnostic, void* context);

/* The functions of the LLVM library, by their name without the LLVM prefix. */
static struct il2x_llvm_api
{
	/* core */
	il2x_llvm (*ContextCreate)(void);
	void (*ContextSetDiagnosticHandler)(il2x_llvm context, il2x_llvm_diagnostic_handler handler, void* handler_context);
	char* (*GetDiagInfoDescription)(il2x_llvm diagnostic);
	int (*GetDiagInfoSeverity)(il2x_llvm diagnostic);
	void (*DisposeMessage)(char* message);
	il2x_llvm (*CreateMemoryBufferWithMemoryRangeCopy)(const char* data, size_t length, const char* name);
	const char* (*GetBufferStart)(il2x_llvm buffer);
	size_t (*GetBufferSize)(il2x_llvm buffer);
	void (*DisposeMemoryBuffer)(il2x_llvm buffer);
	int (*ParseIRInContext)(il2x_llvm context, il2x_llvm buffer, il2x_llvm* module, char** message);
	int (*ParseBitcodeInContext2)(il2x_llvm context, il2x_llvm buffer, il2x_llvm* module);
	char* (*GetErrorMessage)(il2x_llvm error);
	void (*DisposeErrorMessage)(char* message);
	char* (*GetHostCPUName)(void);
	void (*GetVersion)(unsigned* major, unsigned* minor, unsigned* patch);

#if defined(IL2X_JIT_LINKER)
	int (*LinkModules2)(il2x_llvm destination, il2x_llvm source);
	il2x_llvm (*WriteBitcodeToMemoryBuffer)(il2x_llvm module);
	il2x_llvm (*GetFirstGlobal)(il2x_llvm module);
	il2x_llvm (*GetNextGlobal)(il2x_llvm global);
	il2x_llvm (*GetNamedGlobal)(il2x_llvm module, const char* name);
	int (*IsDeclaration)(il2x_llvm global);
	int (*IsGlobalConstant)(il2x_llvm global);
	int (*IsThreadLocal)(il2x_llvm global);
	int (*GetLinkage)(il2x_llvm global);
	const char* (*GetValueName2)(il2x_llvm value, size_t* length);
	void (*SetValueName2)(il2x_llvm value, const char* name, size_t length);
	il2x_llvm (*GlobalGetValueType)(il2x_llvm global);
	il2x_llvm (*GetModuleDataLayout)(il2x_llvm module);
	il2x_host_u64 (*ABISizeOfType)(il2x_llvm data_layout, il2x_llvm type);
	unsigned (*PointerSize)(il2x_llvm data_layout);
	il2x_llvm (*IntPtrTypeInContext)(il2x_llvm context, il2x_llvm data_layout);
	il2x_llvm (*StructTypeInContext)(il2x_llvm context, il2x_llvm* element_types, unsigned count, int packed);
	il2x_llvm (*ArrayType)(il2x_llvm element_type, unsigned count);
	il2x_llvm (*ConstStructInContext)(il2x_llvm context, il2x_llvm* values, unsigned count, int packed);
	il2x_llvm (*ConstInt)(il2x_llvm type, il2x_host_u64 value, int sign_extend);
	il2x_llvm (*ConstArray)(il2x_llvm element_type, il2x_llvm* values, unsigned count);
	il2x_llvm (*TypeOf)(il2x_llvm value);
	il2x_llvm (*AddGlobal)(il2x_llvm module, il2x_llvm type, const char* name);
	void (*SetInitializer)(il2x_llvm global, il2x_llvm value);
	void (*SetGlobalConstant)(il2x_llvm global, int is_constant);
	void (*ReplaceAllUsesWith)(il2x_llvm old_value, il2x_llvm new_value);
	void (*DeleteGlobal)(il2x_llvm global);
#else
	/* the JIT (ORC) */
	il2x_llvm (*OrcCreateLLJITBuilder)(void);
	il2x_llvm (*OrcCreateLLJIT)(il2x_llvm* jit, il2x_llvm builder);
	il2x_llvm (*OrcLLJITGetMainJITDylib)(il2x_llvm jit);
	char (*OrcLLJITGetGlobalPrefix)(il2x_llvm jit);
	il2x_llvm (*OrcCreateCustomCAPIDefinitionGenerator)(il2x_llvm_generate_function generate, void* context, il2x_llvm_dispose_generator_function dispose);
	void (*OrcJITDylibAddGenerator)(il2x_llvm dylib, il2x_llvm generator);
	const char* (*OrcSymbolStringPoolEntryStr)(il2x_llvm name);
	void (*OrcRetainSymbolStringPoolEntry)(il2x_llvm name);
	il2x_llvm (*OrcAbsoluteSymbols)(il2x_llvm_symbol_map_pair* symbols, size_t count);
	il2x_llvm (*OrcJITDylibDefine)(il2x_llvm dylib, il2x_llvm materialization_unit);
	il2x_llvm (*OrcCreateNewThreadSafeContext)(void);
	il2x_llvm (*OrcThreadSafeContextGetContext)(il2x_llvm thread_safe_context);                 /* up to LLVM 20 */
	il2x_llvm (*OrcCreateNewThreadSafeContextFromLLVMContext)(il2x_llvm context);               /* since LLVM 21 */
	il2x_llvm (*OrcCreateNewThreadSafeModule)(il2x_llvm module, il2x_llvm thread_safe_context);
	void (*OrcDisposeThreadSafeContext)(il2x_llvm thread_safe_context);
	il2x_llvm (*OrcLLJITAddLLVMIRModule)(il2x_llvm jit, il2x_llvm dylib, il2x_llvm thread_safe_module);
	il2x_llvm (*OrcLLJITAddObjectFile)(il2x_llvm jit, il2x_llvm dylib, il2x_llvm object_buffer);
	il2x_llvm (*OrcLLJITLookup)(il2x_llvm jit, il2x_host_u64* address, const char* name);
	il2x_llvm (*OrcLLJITGetObjTransformLayer)(il2x_llvm jit);
	void (*OrcObjectTransformLayerSetTransform)(il2x_llvm layer, il2x_llvm_transform_function transform, void* context);
#endif
} llvm;

/* ---- loading the LLVM library ---- */

static const char* il2x_host_name = "il2x";
static int il2x_host_missing = 0;

#if defined(_WIN32)
static HMODULE il2x_host_llvm_library = 0;
#else
static void* il2x_host_llvm_library = 0;
#endif

static void il2x_host_fail(const char* what, const char* detail)
{
	fprintf(stderr, "%s: %s%s%s\n", il2x_host_name, what, detail != 0 ? ": " : "", detail != 0 ? detail : "");
	exit(125);
}

/* The address of a function of a loaded library, or 0. */
#if defined(_WIN32)
static il2x_host_function il2x_host_library_function(HMODULE library, const char* name)
{
	return (il2x_host_function)GetProcAddress(library, name);
}
#else
static il2x_host_function il2x_host_library_function(void* library, const char* name)
{
	/* ISO C has no conversion of object pointers to function pointers; POSIX guarantees it works for dlsym */
	il2x_host_function function = 0;
	void* address = dlsym(library, name);
	memcpy(&function, &address, sizeof(function));
	return function;
}
#endif

static void il2x_host_load_function(const char* name, il2x_host_function* target, int required)
{
	*target = il2x_host_library_function(il2x_host_llvm_library, name);
	if (*target == 0 && required)
	{
		fprintf(stderr, "%s: the LLVM library has no function '%s'\n", il2x_host_name, name);
		il2x_host_missing = 1;
	}
}

#define IL2X_LLVM_LOAD(name) il2x_host_load_function("LLVM" #name, (il2x_host_function*)&llvm.name, 1)
#define IL2X_LLVM_LOAD_OPTIONAL(name) il2x_host_load_function("LLVM" #name, (il2x_host_function*)&llvm.name, 0)

static int il2x_host_open_llvm(const char* path)
{
#if defined(_WIN32)
	/* the altered search path makes Windows look for the libraries the LLVM library needs next to it */
	il2x_host_llvm_library = LoadLibraryExA(path, 0, strpbrk(path, "\\/") != 0 ? LOAD_WITH_ALTERED_SEARCH_PATH : 0);
#else
	il2x_host_llvm_library = dlopen(path, RTLD_NOW | RTLD_LOCAL);
#endif
	return il2x_host_llvm_library != 0;
}

static void il2x_host_load_llvm_functions(void)
{
	IL2X_LLVM_LOAD(ContextCreate);
	IL2X_LLVM_LOAD(ContextSetDiagnosticHandler);
	IL2X_LLVM_LOAD(GetDiagInfoDescription);
	IL2X_LLVM_LOAD(GetDiagInfoSeverity);
	IL2X_LLVM_LOAD(DisposeMessage);
	IL2X_LLVM_LOAD(CreateMemoryBufferWithMemoryRangeCopy);
	IL2X_LLVM_LOAD(GetBufferStart);
	IL2X_LLVM_LOAD(GetBufferSize);
	IL2X_LLVM_LOAD(DisposeMemoryBuffer);
	IL2X_LLVM_LOAD_OPTIONAL(ParseIRInContext);
	IL2X_LLVM_LOAD(ParseBitcodeInContext2);
	IL2X_LLVM_LOAD(GetErrorMessage);
	IL2X_LLVM_LOAD(DisposeErrorMessage);
	IL2X_LLVM_LOAD(GetHostCPUName);
	IL2X_LLVM_LOAD_OPTIONAL(GetVersion);

#if defined(IL2X_JIT_LINKER)
	IL2X_LLVM_LOAD(LinkModules2);
	IL2X_LLVM_LOAD(WriteBitcodeToMemoryBuffer);
	IL2X_LLVM_LOAD(GetFirstGlobal);
	IL2X_LLVM_LOAD(GetNextGlobal);
	IL2X_LLVM_LOAD(GetNamedGlobal);
	IL2X_LLVM_LOAD(IsDeclaration);
	IL2X_LLVM_LOAD(IsGlobalConstant);
	IL2X_LLVM_LOAD(IsThreadLocal);
	IL2X_LLVM_LOAD(GetLinkage);
	IL2X_LLVM_LOAD(GetValueName2);
	IL2X_LLVM_LOAD(SetValueName2);
	IL2X_LLVM_LOAD(GlobalGetValueType);
	IL2X_LLVM_LOAD(GetModuleDataLayout);
	IL2X_LLVM_LOAD(ABISizeOfType);
	IL2X_LLVM_LOAD(PointerSize);
	IL2X_LLVM_LOAD(IntPtrTypeInContext);
	IL2X_LLVM_LOAD(StructTypeInContext);
	IL2X_LLVM_LOAD(ArrayType);
	IL2X_LLVM_LOAD(ConstStructInContext);
	IL2X_LLVM_LOAD(ConstInt);
	IL2X_LLVM_LOAD(ConstArray);
	IL2X_LLVM_LOAD(TypeOf);
	IL2X_LLVM_LOAD(AddGlobal);
	IL2X_LLVM_LOAD(SetInitializer);
	IL2X_LLVM_LOAD(SetGlobalConstant);
	IL2X_LLVM_LOAD(ReplaceAllUsesWith);
	IL2X_LLVM_LOAD(DeleteGlobal);
#else
	IL2X_LLVM_LOAD(OrcCreateLLJITBuilder);
	IL2X_LLVM_LOAD(OrcCreateLLJIT);
	IL2X_LLVM_LOAD(OrcLLJITGetMainJITDylib);
	IL2X_LLVM_LOAD(OrcLLJITGetGlobalPrefix);
	IL2X_LLVM_LOAD(OrcCreateCustomCAPIDefinitionGenerator);
	IL2X_LLVM_LOAD(OrcJITDylibAddGenerator);
	IL2X_LLVM_LOAD(OrcSymbolStringPoolEntryStr);
	IL2X_LLVM_LOAD(OrcRetainSymbolStringPoolEntry);
	IL2X_LLVM_LOAD(OrcAbsoluteSymbols);
	IL2X_LLVM_LOAD(OrcJITDylibDefine);
	IL2X_LLVM_LOAD(OrcCreateNewThreadSafeContext);
	IL2X_LLVM_LOAD_OPTIONAL(OrcThreadSafeContextGetContext);
	IL2X_LLVM_LOAD_OPTIONAL(OrcCreateNewThreadSafeContextFromLLVMContext);
	IL2X_LLVM_LOAD(OrcCreateNewThreadSafeModule);
	IL2X_LLVM_LOAD(OrcDisposeThreadSafeContext);
	IL2X_LLVM_LOAD(OrcLLJITAddLLVMIRModule);
	IL2X_LLVM_LOAD(OrcLLJITAddObjectFile);
	IL2X_LLVM_LOAD(OrcLLJITLookup);
	IL2X_LLVM_LOAD(OrcLLJITGetObjTransformLayer);
	IL2X_LLVM_LOAD(OrcObjectTransformLayerSetTransform);
	if (llvm.OrcThreadSafeContextGetContext == 0 && llvm.OrcCreateNewThreadSafeContextFromLLVMContext == 0)
	{
		fprintf(stderr, "%s: the LLVM library has no function to share a context with the JIT\n", il2x_host_name);
		il2x_host_missing = 1;
	}
#endif

	if (il2x_host_missing) il2x_host_fail("this version of the LLVM library cannot be used", 0);
}

/* ---- files ---- */

/* Reads a whole file into memory that ends with a zero byte (which is not counted). Returns 0 when it cannot be read. */
static char* il2x_host_read_file(const char* path, size_t* size)
{
	FILE* file = fopen(path, "rb");
	char* data = 0;
	long length;

	if (file == 0) return 0;
	if (fseek(file, 0, SEEK_END) == 0 && (length = ftell(file)) >= 0 && fseek(file, 0, SEEK_SET) == 0)
	{
		data = (char*)malloc((size_t)length + 1);
		if (data != 0 && fread(data, 1, (size_t)length, file) != (size_t)length)
		{
			free(data);
			data = 0;
		}
		if (data != 0)
		{
			data[length] = 0;
			*size = (size_t)length;
		}
	}
	fclose(file);
	return data;
}

/* Parses bitcode (or textual IR) that was read from a file. The module belongs to the context. */
static il2x_llvm il2x_host_parse(il2x_llvm context, const char* data, size_t size, const char* name)
{
	il2x_llvm module = 0;
	il2x_llvm buffer = llvm.CreateMemoryBufferWithMemoryRangeCopy(data, size, name);

	if (llvm.ParseIRInContext != 0)
	{
		/* takes the buffer */
		char* message = 0;
		if (llvm.ParseIRInContext(context, buffer, &module, &message) != 0)
		{
			fprintf(stderr, "%s: '%s' is not LLVM bitcode this LLVM version can read: %s\n", il2x_host_name, name, message != 0 ? message : "?");
			exit(125);
		}
	}
	else
	{
		if (llvm.ParseBitcodeInContext2(context, buffer, &module) != 0) il2x_host_fail("not LLVM bitcode this LLVM version can read", name);
		llvm.DisposeMemoryBuffer(buffer);
	}
	return module;
}

/* Errors LLVM reports while it reads or links modules. */
static void il2x_host_diagnostic(il2x_llvm diagnostic, void* context)
{
	/* severities: 0 error, 1 warning, 2 remark, 3 note */
	int severity = llvm.GetDiagInfoSeverity(diagnostic);
	(void)context;
	if (severity <= 1)
	{
		char* description = llvm.GetDiagInfoDescription(diagnostic);
		fprintf(stderr, "%s: LLVM %s: %s\n", il2x_host_name, severity == 0 ? "error" : "warning", description);
		llvm.DisposeMessage(description);
	}
}

#if defined(IL2X_JIT_LINKER)

/*
 * ==== bitcode linker ====
 *
 * il2x_jit_link LLVM-LIBRARY OUTPUT LIST
 *
 * LIST is a text file with the path of one bitcode file per line. The modules are merged in that order into
 * OUTPUT. What is added to the result:
 *
 *   il2x_jit_roots       an array of { address, size } with every variable of the program a reference to a
 *                        managed object could be stored in: all static data that is writable, has room for a
 *                        pointer and is not thread local (see il2x_jit.h for why the collector needs it)
 *   il2x_jit_root_count  the number of entries, as a size_t
 */

static int il2x_linker_is_root(il2x_llvm global, il2x_llvm data_layout, il2x_host_u64* size)
{
	size_t name_length = 0;
	const char* name;

	/* linkage 1 is available_externally: a copy for the optimizer of a variable that lives elsewhere */
	if (llvm.IsDeclaration(global) || llvm.IsGlobalConstant(global) || llvm.IsThreadLocal(global) || llvm.GetLinkage(global) == 1) return 0;

	/* llvm.used, llvm.global_ctors, ...: instructions for the code generator, not data of the program */
	name = llvm.GetValueName2(global, &name_length);
	if (name_length >= 5 && memcmp(name, "llvm.", 5) == 0) return 0;

	*size = llvm.ABISizeOfType(data_layout, llvm.GlobalGetValueType(global));
	return *size >= llvm.PointerSize(data_layout);
}

/* Defines a variable of the program, in place of its declaration when the program declares it. */
static void il2x_linker_define(il2x_llvm module, const char* name, il2x_llvm value)
{
	static const char temporary[] = "il2x_jit_linker_value";
	il2x_llvm declaration = llvm.GetNamedGlobal(module, name);
	il2x_llvm global = llvm.AddGlobal(module, llvm.TypeOf(value), declaration != 0 ? temporary : name);

	llvm.SetInitializer(global, value);
	llvm.SetGlobalConstant(global, 1);
	if (declaration != 0)
	{
		if (!llvm.IsDeclaration(declaration)) il2x_host_fail("the program defines a variable the linker generates", name);
		llvm.ReplaceAllUsesWith(declaration, global);
		llvm.DeleteGlobal(declaration);
		llvm.SetValueName2(global, name, strlen(name));
	}
}

static void il2x_linker_add_roots(il2x_llvm context, il2x_llvm module)
{
	il2x_llvm data_layout = llvm.GetModuleDataLayout(module);
	il2x_llvm size_type = llvm.IntPtrTypeInContext(context, data_layout);
	il2x_llvm element_types[2];
	il2x_llvm root_type;
	il2x_llvm* roots;
	il2x_llvm global;
	il2x_host_u64 size = 0;
	unsigned count = 0;
	unsigned index = 0;

	for (global = llvm.GetFirstGlobal(module); global != 0; global = llvm.GetNextGlobal(global))
	{
		if (il2x_linker_is_root(global, data_layout, &size)) ++count;
	}

	roots = (il2x_llvm*)malloc((count + 1) * sizeof(il2x_llvm));
	if (roots == 0) il2x_host_fail("out of memory", 0);

	/* the type of a pointer is the type of every global variable */
	global = llvm.GetFirstGlobal(module);
	element_types[0] = global != 0 ? llvm.TypeOf(global) : size_type;
	element_types[1] = size_type;
	root_type = llvm.StructTypeInContext(context, element_types, 2, 0);

	for (; global != 0 && index != count; global = llvm.GetNextGlobal(global))
	{
		il2x_llvm values[2];
		if (!il2x_linker_is_root(global, data_layout, &size)) continue;
		values[0] = global;
		values[1] = llvm.ConstInt(size_type, size, 0);
		roots[index++] = llvm.ConstStructInContext(context, values, 2, 0);
	}

	il2x_linker_define(module, "il2x_jit_roots", llvm.ConstArray(root_type, roots, count));
	il2x_linker_define(module, "il2x_jit_root_count", llvm.ConstInt(size_type, count, 0));
	free(roots);
}

int main(int argc, char** argv)
{
	il2x_llvm context;
	il2x_llvm program = 0;
	il2x_llvm buffer;
	char* list;
	char* line;
	size_t list_size = 0;
	size_t written;
	FILE* output;

	il2x_host_name = "il2x_jit_link";
	if (argc != 4)
	{
		fprintf(stderr, "usage: il2x_jit_link LLVM-LIBRARY OUTPUT LIST\n");
		return 2;
	}
	if (!il2x_host_open_llvm(argv[1])) il2x_host_fail("cannot load the LLVM library", argv[1]);
	il2x_host_load_llvm_functions();

	list = il2x_host_read_file(argv[3], &list_size);
	if (list == 0) il2x_host_fail("cannot read", argv[3]);

	context = llvm.ContextCreate();
	llvm.ContextSetDiagnosticHandler(context, il2x_host_diagnostic, 0);

	for (line = list; *line != 0; )
	{
		char* end = line + strcspn(line, "\r\n");
		char* next = end + strspn(end, "\r\n");
		*end = 0;
		if (*line != 0)
		{
			size_t size = 0;
			char* data = il2x_host_read_file(line, &size);
			il2x_llvm module;
			if (data == 0) il2x_host_fail("cannot read", line);
			module = il2x_host_parse(context, data, size, line);
			free(data);

			if (program == 0) program = module;
			else if (llvm.LinkModules2(program, module) != 0) il2x_host_fail("cannot link", line); /* destroys the module that was added */
		}
		line = next;
	}
	if (program == 0) il2x_host_fail("no bitcode files are listed in", argv[3]);

	il2x_linker_add_roots(context, program);

	buffer = llvm.WriteBitcodeToMemoryBuffer(program);
	output = fopen(argv[2], "wb");
	if (output == 0) il2x_host_fail("cannot write", argv[2]);
	written = fwrite(llvm.GetBufferStart(buffer), 1, llvm.GetBufferSize(buffer), output);
	if (fclose(output) != 0 || written != llvm.GetBufferSize(buffer)) il2x_host_fail("cannot write", argv[2]);
	return 0;
}

#else

/*
 * ==== launcher ====
 */

#if !defined(IL2X_JIT_PROGRAM)
#error "IL2X_JIT_PROGRAM has to name the bitcode file of the program"
#endif

/*
 * File name of the LLVM library that is shipped next to the launcher. Packages that are built without the
 * library name the one of the machine they were built on with IL2X_JIT_LLVM_FALLBACK.
 */
#if !defined(IL2X_JIT_LLVM_LIBRARY)
#if defined(_WIN32)
#define IL2X_JIT_LLVM_LIBRARY "LLVM-C.dll"
#elif defined(__APPLE__)
#define IL2X_JIT_LLVM_LIBRARY "libLLVM.dylib"
#else
#define IL2X_JIT_LLVM_LIBRARY "libLLVM.so"
#endif
#endif

/* The part of the function names that initialize the code generator for the CPU the launcher is built for. */
#if defined(__x86_64__) || defined(_M_X64) || defined(__i386__) || defined(_M_IX86)
#define IL2X_JIT_TARGET "X86"
#elif defined(__aarch64__) || defined(_M_ARM64)
#define IL2X_JIT_TARGET "AArch64"
#elif defined(__arm__) || defined(_M_ARM)
#define IL2X_JIT_TARGET "ARM"
#elif defined(__riscv)
#define IL2X_JIT_TARGET "RISCV"
#elif defined(__powerpc__) || defined(__powerpc64__)
#define IL2X_JIT_TARGET "PowerPC"
#elif defined(__loongarch__)
#define IL2X_JIT_TARGET "LoongArch"
#elif defined(__s390x__)
#define IL2X_JIT_TARGET "SystemZ"
#elif defined(__mips__)
#define IL2X_JIT_TARGET "Mips"
#else
#error "IL2X: the LLVM target of this CPU is not known to the JIT launcher"
#endif

#if defined(_WIN32)
#define IL2X_HOST_SEPARATOR '\\'
#else
#define IL2X_HOST_SEPARATOR '/'
#endif

#define IL2X_HOST_PATH_MAX 4096

static int il2x_host_verbose = 0;
static clock_t il2x_host_clock;
static char il2x_host_directory[IL2X_HOST_PATH_MAX]; /* of the launcher, with the separator at its end */

static void il2x_host_log(const char* what, const char* detail)
{
	clock_t now;
	if (!il2x_host_verbose) return;
	now = clock();
	fprintf(stderr, "[il2x jit %6ld ms] %s%s%s\n", (long)((now - il2x_host_clock) * 1000 / CLOCKS_PER_SEC), what, detail != 0 ? " " : "", detail != 0 ? detail : "");
}

static void il2x_host_check(il2x_llvm error, const char* what)
{
	char* message;
	if (error == 0) return;
	message = llvm.GetErrorMessage(error);
	fprintf(stderr, "%s: %s: %s\n", il2x_host_name, what, message);
	llvm.DisposeErrorMessage(message);
	exit(125);
}

/* Fills il2x_host_directory. */
static void il2x_host_find_directory(const char* argv0)
{
	char* path = il2x_host_directory;
	char* separator;
	size_t length = 0;

#if defined(_WIN32)
	length = GetModuleFileNameA(0, path, IL2X_HOST_PATH_MAX - 1);
	if (length >= IL2X_HOST_PATH_MAX - 1) length = 0;
#elif defined(__APPLE__)
	{
		char buffer[IL2X_HOST_PATH_MAX];
		unsigned int size = sizeof(buffer);
		if (_NSGetExecutablePath(buffer, &size) == 0 && realpath(buffer, path) != 0) length = strlen(path);
	}
#else
	{
		long count = (long)readlink("/proc/self/exe", path, IL2X_HOST_PATH_MAX - 1);
		if (count > 0) length = (size_t)count;
	}
#endif
	if (length == 0 && argv0 != 0 && strlen(argv0) < IL2X_HOST_PATH_MAX - 1)
	{
		strcpy(path, argv0);
		length = strlen(path);
	}
	path[length] = 0;

	separator = strrchr(path, IL2X_HOST_SEPARATOR);
#if defined(_WIN32)
	if (strrchr(path, '/') > separator) separator = strrchr(path, '/');
#endif
	if (separator != 0) separator[1] = 0;
	else path[0] = 0; /* started through PATH on a system without a way to ask: the current directory */
}

/* ---- symbols of the system the program uses ---- */

/*
 * A program that is linked the usual way gets some functions from the static part of the C library. That part
 * is not in any shared library the JIT could find them in, so the launcher provides them.
 */
typedef struct il2x_host_symbol
{
	const char* name;
	il2x_host_function function;
} il2x_host_symbol;

#if defined(_WIN32)

/*
 * On Windows the program uses the C library of the system (ucrtbase.dll), like a program that is linked
 * against the DLL version of the C library, while the launcher has its own copy linked in: this way the
 * package needs no Visual C++ redistributable. The two do not share state (buffers of stdout, errno, ...),
 * so the launcher never uses a file of the C library once the program runs.
 */
static HMODULE il2x_host_ucrt = 0;
static int il2x_host_fltused = 0x9875; /* _fltused: only its existence matters ("floating point is used") */

static il2x_host_function il2x_host_ucrt_function(const char* name)
{
	return il2x_host_ucrt != 0 ? il2x_host_library_function(il2x_host_ucrt, name) : 0;
}

static il2x_host_function il2x_host_resolve(const char* name)
{
	typedef BOOL (WINAPI *enumerate_modules)(HANDLE process, HMODULE* modules, DWORD size, DWORD* needed);
	static HMODULE kernel = 0;
	static enumerate_modules enumerate = 0;
	il2x_host_function function;
	HMODULE modules[1024];
	DWORD needed = 0;
	DWORD count;
	DWORD i;

	/* The static part of the C library: atexit forwards to this function in programs that use the DLL. */
	if (strcmp(name, "atexit") == 0) return il2x_host_ucrt_function("_crt_atexit");

	/*
	 * The setjmp of the system under the name the runtime calls it by: see il2x_runtime.h for why a program
	 * that runs in the JIT cannot use the name the compiler would pick.
	 */
	if (strcmp(name, "il2x_jit_setjmp") == 0) return il2x_host_ucrt_function("__intrinsic_setjmp");
	if (strcmp(name, "_fltused") == 0)
	{
		/* a variable: its address goes through a function pointer only because that is the type of this function */
		int* address = &il2x_host_fltused;
		memcpy(&function, &address, sizeof(function));
		return function;
	}

	/* The C library first: ntdll.dll has functions of the same names that do not share its state (errno). */
	function = il2x_host_ucrt_function(name);
	if (function != 0) return function;

	if (kernel == 0)
	{
		kernel = GetModuleHandleA("kernel32.dll");
		enumerate = (enumerate_modules)il2x_host_library_function(kernel, "K32EnumProcessModules");
	}
	function = il2x_host_library_function(kernel, name);
	if (function != 0) return function;

	/* every library that is loaded, in the order they were loaded */
	if (enumerate == 0 || !enumerate(GetCurrentProcess(), modules, sizeof(modules), &needed)) return 0;
	count = needed / sizeof(HMODULE);
	if (count > sizeof(modules) / sizeof(modules[0])) count = sizeof(modules) / sizeof(modules[0]);
	for (i = 0; i != count; ++i)
	{
		if (modules[i] == il2x_host_llvm_library) continue;
		function = il2x_host_library_function(modules[i], name);
		if (function != 0) return function;
	}
	return 0;
}

static void il2x_host_prepare_system(void)
{
	il2x_host_function initialize;

	il2x_host_ucrt = LoadLibraryA("ucrtbase.dll");
	if (il2x_host_ucrt == 0) il2x_host_fail("cannot load the C library of Windows", "ucrtbase.dll");

	/*
	 * The start code of a program does this for the C library; without it getenv finds nothing. The command
	 * line needs no such call: the program gets it as the arguments of main.
	 */
	initialize = il2x_host_ucrt_function("_initialize_narrow_environment");
	if (initialize != 0) ((int (*)(void))initialize)();
}

#else

static const il2x_host_symbol il2x_host_symbols[] =
{
	{ "atexit", (il2x_host_function)atexit },
	{ "stat", (il2x_host_function)stat },
	{ "fstat", (il2x_host_function)fstat },
	{ "lstat", (il2x_host_function)lstat },
	{ 0, 0 }
};

static il2x_host_function il2x_host_resolve(const char* name)
{
	const il2x_host_symbol* symbol;
	il2x_host_function function = il2x_host_library_function(RTLD_DEFAULT, name);
	if (function != 0) return function;

	for (symbol = il2x_host_symbols; symbol->name != 0; ++symbol)
	{
		if (strcmp(symbol->name, name) == 0) return symbol->function;
	}
	return 0;
}

static void il2x_host_prepare_system(void)
{
#if !defined(__APPLE__)
	/* Libraries a C program is linked against that the launcher itself may not have pulled in. */
	static const char* const libraries[] = { "libm.so.6", "libm.so", "libpthread.so.0", "libdl.so.2", 0 };
	int i;
	for (i = 0; libraries[i] != 0; ++i)
	{
		if (dlopen(libraries[i], RTLD_NOW | RTLD_GLOBAL) != 0 && i == 0) ++i; /* libm.so is the fallback of libm.so.6 */
	}
#endif
}

#endif

/*
 * Called by the JIT for the symbols a module refers to that no module defines.
 * Symbols that are not found here are reported by the JIT as missing when the program is looked up.
 */
static il2x_llvm il2x_host_generate(il2x_llvm generator, void* context, il2x_llvm* lookup_state, int kind,
	il2x_llvm dylib, int dylib_lookup_flags, il2x_llvm_lookup_set_element* lookup_set, size_t lookup_set_size)
{
	char prefix = *(const char*)context;
	il2x_llvm_symbol_map_pair* pairs;
	size_t count = 0;
	size_t i;
	il2x_llvm error = 0;

	(void)generator;
	(void)lookup_state;
	(void)kind;
	(void)dylib_lookup_flags;

	if (lookup_set_size == 0) return 0;
	pairs = (il2x_llvm_symbol_map_pair*)malloc(lookup_set_size * sizeof(il2x_llvm_symbol_map_pair));
	if (pairs == 0) il2x_host_fail("out of memory", 0);

	for (i = 0; i != lookup_set_size; ++i)
	{
		const char* name = llvm.OrcSymbolStringPoolEntryStr(lookup_set[i].name);
		il2x_host_function function;

		/* names of C carry a prefix on some systems (the underscore of macOS and 32 bit Windows) */
		if (prefix != 0 && name[0] == prefix) ++name;
		function = il2x_host_resolve(name);
		if (function == 0)
		{
			/* the JIT also asks for optional parts of itself this way */
			if (il2x_host_verbose && strncmp(name, "__lljit", 7) != 0) il2x_host_log("not found:", name);
			continue;
		}

		memset(&pairs[count], 0, sizeof(pairs[count]));
		llvm.OrcRetainSymbolStringPoolEntry(lookup_set[i].name); /* the definition keeps its own reference */
		pairs[count].name = lookup_set[i].name;
		memcpy(&pairs[count].symbol.address, &function, sizeof(function) < sizeof(il2x_host_u64) ? sizeof(function) : sizeof(il2x_host_u64));
		pairs[count].symbol.flags.generic_flags = IL2X_LLVM_SYMBOL_EXPORTED;
		++count;
	}

	if (count != 0) error = llvm.OrcJITDylibDefine(dylib, llvm.OrcAbsoluteSymbols(pairs, count));
	free(pairs);
	return error;
}

/* ---- the cache of compiled code ---- */

/*
 * The JIT compiles the whole program when it starts, which takes from a fraction of a second to minutes for
 * very large programs. The object file that comes out is therefore kept: next to the launcher when that
 * directory can be written to, in a directory of the user otherwise (the one for temporary files on
 * Windows, the cache directory of the home directory elsewhere). A cache is used when it was made from
 * the same bitcode by the same LLVM version for the same CPU, and replaced when not.
 *
 * A cache is machine code that gets run, so it must not come from someone else: it is never kept in a
 * directory other users can write to (/tmp), and on POSIX systems a file of another user is not used.
 *
 * Layout of the file: 8 bytes "IL2XJIT1", 8 bytes key, 8 bytes size of the object file, 8 bytes checksum of
 * the object file (numbers in the byte order of the machine), the object file.
 */
#define IL2X_HOST_CACHE_HEADER 32

static const char il2x_host_cache_magic[8] = { 'I', 'L', '2', 'X', 'J', 'I', 'T', '1' };
static il2x_host_u64 il2x_host_cache_key = 0;
static char il2x_host_cache_path[IL2X_HOST_PATH_MAX];       /* next to the launcher; empty when the cache is off */
static char il2x_host_cache_fallback[IL2X_HOST_PATH_MAX];   /* where to keep it when that cannot be written */

/* FNV-1a */
static il2x_host_u64 il2x_host_hash(il2x_host_u64 hash, const char* data, size_t size)
{
	const unsigned char* bytes = (const unsigned char*)data;
	size_t i;
	for (i = 0; i != size; ++i)
	{
		hash ^= bytes[i];
		hash *= (((il2x_host_u64)0x100) << 32) | 0x1B3;
	}
	return hash;
}

static il2x_host_u64 il2x_host_hash_start(void)
{
	return (((il2x_host_u64)0xCBF29CE4) << 32) | 0x84222325;
}

static void il2x_host_prepare_cache(const char* program, size_t program_size)
{
	static const char digits[] = "0123456789abcdef";
#if !defined(_WIN32)
	static char user_directory[IL2X_HOST_PATH_MAX];
#endif
	const char* setting = getenv("IL2X_JIT_CACHE");
	const char* temporary = 0;
	char* cpu = llvm.GetHostCPUName();
	unsigned version[3];
	char key[17];
	int i;

	il2x_host_cache_path[0] = 0;
	il2x_host_cache_fallback[0] = 0;
	if (setting != 0 && strcmp(setting, "0") == 0) return;

	version[0] = version[1] = version[2] = 0;
	if (llvm.GetVersion != 0) llvm.GetVersion(&version[0], &version[1], &version[2]);

	il2x_host_cache_key = il2x_host_hash(il2x_host_hash_start(), program, program_size);
	il2x_host_cache_key = il2x_host_hash(il2x_host_cache_key, (const char*)version, sizeof(version));
	if (cpu != 0)
	{
		il2x_host_cache_key = il2x_host_hash(il2x_host_cache_key, cpu, strlen(cpu));
		llvm.DisposeMessage(cpu);
	}

	if (setting != 0 && setting[0] != 0)
	{
		/* a directory was given: the name carries the key, so programs can share it */
		temporary = setting;
	}
	else
	{
		if (strlen(il2x_host_directory) + strlen(IL2X_JIT_PROGRAM) + 16 < IL2X_HOST_PATH_MAX)
		{
			sprintf(il2x_host_cache_path, "%s%s.jitcache", il2x_host_directory, IL2X_JIT_PROGRAM);
		}
#if defined(_WIN32)
		/* belongs to the user */
		temporary = getenv("TEMP");
		if (temporary == 0) temporary = getenv("TMP");
#else
		{
			/* $XDG_CACHE_HOME/il2x or ~/.cache/il2x, created for the user alone */
			const char* cache = getenv("XDG_CACHE_HOME");
			const char* home = getenv("HOME");
			user_directory[0] = 0;
			if (cache != 0 && cache[0] == '/' && strlen(cache) + 16 < IL2X_HOST_PATH_MAX)
			{
				sprintf(user_directory, "%s", cache);
			}
			else if (home != 0 && home[0] == '/' && strlen(home) + 24 < IL2X_HOST_PATH_MAX)
			{
				sprintf(user_directory, "%s/.cache", home);
			}
			if (user_directory[0] != 0)
			{
				mkdir(user_directory, 0700);
				strcat(user_directory, "/il2x");
				mkdir(user_directory, 0700);
				temporary = user_directory;
			}
		}
#endif
	}

	for (i = 0; i != 16; ++i) key[i] = digits[(int)((il2x_host_cache_key >> (60 - 4 * i)) & 15)];
	key[16] = 0;
	if (temporary != 0 && strlen(temporary) + strlen(IL2X_JIT_PROGRAM) + 48 < IL2X_HOST_PATH_MAX)
	{
		sprintf(il2x_host_cache_fallback, "%s%c%s.%s.jitcache", temporary, IL2X_HOST_SEPARATOR, IL2X_JIT_PROGRAM, key);
	}
	if (il2x_host_cache_path[0] == 0)
	{
		strcpy(il2x_host_cache_path, il2x_host_cache_fallback);
		il2x_host_cache_fallback[0] = 0;
	}
}

/* The object file of a cache, as a buffer of LLVM, or 0 when the file is not a cache of this program. */
static il2x_llvm il2x_host_read_cache(const char* path)
{
	size_t size = 0;
	char* data;
	il2x_host_u64 header[3];
	il2x_llvm buffer = 0;

	if (path[0] == 0) return 0;
#if !defined(_WIN32)
	{
		struct stat information;
		if (stat(path, &information) != 0 || information.st_uid != geteuid()) return 0;
	}
#endif
	data = il2x_host_read_file(path, &size);
	if (data == 0) return 0;

	if (size > IL2X_HOST_CACHE_HEADER && memcmp(data, il2x_host_cache_magic, 8) == 0)
	{
		memcpy(header, data + 8, sizeof(header));
		if (header[0] == il2x_host_cache_key && header[1] == (il2x_host_u64)(size - IL2X_HOST_CACHE_HEADER)
			&& header[2] == il2x_host_hash(il2x_host_hash_start(), data + IL2X_HOST_CACHE_HEADER, size - IL2X_HOST_CACHE_HEADER))
		{
			buffer = llvm.CreateMemoryBufferWithMemoryRangeCopy(data + IL2X_HOST_CACHE_HEADER, size - IL2X_HOST_CACHE_HEADER, "il2x-jit-cache");
			il2x_host_log("cache:", path);
		}
	}
	free(data);
	return buffer;
}

/* Writes a cache under a temporary name first, so another start of the program never reads half a file. */
static int il2x_host_write_cache(const char* path, const char* object, size_t size)
{
	char temporary[IL2X_HOST_PATH_MAX + 32];
	il2x_host_u64 header[3];
	FILE* file;
	int written;

	if (path[0] == 0) return 0;
#if defined(_WIN32)
	sprintf(temporary, "%s.%lu", path, (unsigned long)GetCurrentProcessId());
#else
	sprintf(temporary, "%s.%lu", path, (unsigned long)getpid());
#endif
	file = fopen(temporary, "wb");
	if (file == 0) return 0;

	header[0] = il2x_host_cache_key;
	header[1] = (il2x_host_u64)size;
	header[2] = il2x_host_hash(il2x_host_hash_start(), object, size);
	written = fwrite(il2x_host_cache_magic, 1, 8, file) == 8
		&& fwrite(header, 1, sizeof(header), file) == sizeof(header)
		&& fwrite(object, 1, size, file) == size;
	if (fclose(file) != 0) written = 0;

#if defined(_WIN32)
	if (written && !MoveFileExA(temporary, path, MOVEFILE_REPLACE_EXISTING)) written = 0;
#else
	if (written && rename(temporary, path) != 0) written = 0;
#endif
	if (!written) remove(temporary);
	return written;
}

/* Whether an object file has a symbol with this name: the name is somewhere in it, as a whole string. */
static int il2x_host_object_names(const char* object, size_t size, const char* name)
{
	size_t length = strlen(name) + 1; /* with the zero at its end */
	const char* position = object;
	const char* end = object + size;

	while ((size_t)(end - position) >= length)
	{
		position = (const char*)memchr(position, name[0], (size_t)(end - position) - length + 1);
		if (position == 0) return 0;
		if (memcmp(position, name, length) == 0) return 1;
		++position;
	}
	return 0;
}

/*
 * Called by the JIT with every object file it compiled. The program is one of them; the JIT also compiles
 * small helpers of its own (what runs the functions registered with atexit, for example), which are not kept.
 * The program is the object file with the table of the bitcode linker in it.
 */
static il2x_llvm il2x_host_compiled(void* context, il2x_llvm* object_in_out)
{
	const char* object = llvm.GetBufferStart(*object_in_out);
	size_t size = llvm.GetBufferSize(*object_in_out);
	(void)context;

	if (!il2x_host_object_names(object, size, "il2x_jit_root_count")) return 0;
	il2x_host_log("compiled", 0);
	if (il2x_host_write_cache(il2x_host_cache_path, object, size)) il2x_host_log("cache written:", il2x_host_cache_path);
	else if (il2x_host_write_cache(il2x_host_cache_fallback, object, size)) il2x_host_log("cache written:", il2x_host_cache_fallback);
	else il2x_host_log("no cache written", 0);
	return 0;
}

/* ---- main ---- */

static void il2x_host_initialize_target(void)
{
	static const char* const parts[] = { "TargetInfo", "Target", "TargetMC", "AsmPrinter", "AsmParser", 0 };
	char name[96];
	int i;

	for (i = 0; parts[i] != 0; ++i)
	{
		il2x_host_function initialize;
		sprintf(name, "LLVMInitialize%s%s", IL2X_JIT_TARGET, parts[i]);
		initialize = il2x_host_library_function(il2x_host_llvm_library, name);
		if (initialize != 0) initialize();
		else if (i != 4) il2x_host_fail("the LLVM library cannot generate code for this CPU: it has no function", name); /* the assembler is only needed by inline assembly */
	}
}

int main(int argc, char** argv)
{
	typedef int (*program_main)(int argc, char** argv);
	typedef void (*program_exit)(int code);

	char path[IL2X_HOST_PATH_MAX + 64];
	const char* setting;
	char* program;
	size_t program_size = 0;
	il2x_llvm builder;
	il2x_llvm jit = 0;
	il2x_llvm dylib;
	il2x_llvm object;
	il2x_host_u64 address = 0;
	il2x_host_function function = 0;
	program_exit exit_program;
	static char prefix;
	int result;

	il2x_host_clock = clock();
	il2x_host_name = argc > 0 && argv[0] != 0 ? argv[0] : IL2X_JIT_PROGRAM;
	setting = getenv("IL2X_JIT_VERBOSE");
	il2x_host_verbose = setting != 0 && setting[0] != 0 && strcmp(setting, "0") != 0;

	il2x_host_find_directory(argc > 0 ? argv[0] : 0);
	if (strlen(il2x_host_directory) + strlen(IL2X_JIT_PROGRAM) + strlen(IL2X_JIT_LLVM_LIBRARY) >= IL2X_HOST_PATH_MAX) il2x_host_fail("the path of the program is too long", 0);

	/* ---- the program ---- */
	sprintf(path, "%s%s", il2x_host_directory, IL2X_JIT_PROGRAM);
	program = il2x_host_read_file(path, &program_size);
	if (program == 0) il2x_host_fail("cannot read the program", path);

	/* ---- LLVM ---- */
	setting = getenv("IL2X_JIT_LLVM");
	if (setting != 0 && setting[0] != 0)
	{
		if (!il2x_host_open_llvm(setting)) il2x_host_fail("cannot load the LLVM library named by IL2X_JIT_LLVM", setting);
		il2x_host_log("LLVM library:", setting);
	}
	else
	{
		/* the shipped one, the one of the machine the package was built on, or one the system finds by its name */
		sprintf(path, "%s%s", il2x_host_directory, IL2X_JIT_LLVM_LIBRARY);
		if (il2x_host_open_llvm(path)) il2x_host_log("LLVM library:", path);
#if defined(IL2X_JIT_LLVM_FALLBACK)
		else if (il2x_host_open_llvm(IL2X_JIT_LLVM_FALLBACK)) il2x_host_log("LLVM library:", IL2X_JIT_LLVM_FALLBACK);
#endif
		else if (il2x_host_open_llvm(IL2X_JIT_LLVM_LIBRARY)) il2x_host_log("LLVM library:", IL2X_JIT_LLVM_LIBRARY);
		else il2x_host_fail("cannot load the LLVM library the program needs to run", path);
	}
	il2x_host_load_llvm_functions();
	il2x_host_initialize_target();
	il2x_host_prepare_system();

	/* ---- the JIT ---- */
	builder = llvm.OrcCreateLLJITBuilder();
	il2x_host_check(llvm.OrcCreateLLJIT(&jit, builder), "cannot create the JIT"); /* takes the builder */
	dylib = llvm.OrcLLJITGetMainJITDylib(jit);
	prefix = llvm.OrcLLJITGetGlobalPrefix(jit);
	llvm.OrcJITDylibAddGenerator(dylib, llvm.OrcCreateCustomCAPIDefinitionGenerator(il2x_host_generate, &prefix, 0));

	il2x_host_prepare_cache(program, program_size);
	object = il2x_host_read_cache(il2x_host_cache_path);
	if (object == 0) object = il2x_host_read_cache(il2x_host_cache_fallback);

	if (object != 0)
	{
		il2x_host_check(llvm.OrcLLJITAddObjectFile(jit, dylib, object), "cannot load the compiled program"); /* takes the buffer */
	}
	else
	{
		il2x_llvm context;
		il2x_llvm thread_safe_context;
		il2x_llvm module;

		if (llvm.OrcCreateNewThreadSafeContextFromLLVMContext != 0)
		{
			context = llvm.ContextCreate();
			thread_safe_context = llvm.OrcCreateNewThreadSafeContextFromLLVMContext(context);
		}
		else
		{
			thread_safe_context = llvm.OrcCreateNewThreadSafeContext();
			context = llvm.OrcThreadSafeContextGetContext(thread_safe_context);
		}
		llvm.ContextSetDiagnosticHandler(context, il2x_host_diagnostic, 0);

		module = il2x_host_parse(context, program, program_size, IL2X_JIT_PROGRAM);
		il2x_host_log("program read", 0);

		if (il2x_host_cache_path[0] != 0) llvm.OrcObjectTransformLayerSetTransform(llvm.OrcLLJITGetObjTransformLayer(jit), il2x_host_compiled, 0);
		il2x_host_check(llvm.OrcLLJITAddLLVMIRModule(jit, dylib, llvm.OrcCreateNewThreadSafeModule(module, thread_safe_context)), "cannot load the program");
		llvm.OrcDisposeThreadSafeContext(thread_safe_context); /* the module keeps the context alive */
	}
	free(program);

	/* compiles (when there is no cache) and links the program */
	il2x_host_check(llvm.OrcLLJITLookup(jit, &address, "main"), "cannot start the program");
	memcpy(&function, &address, sizeof(function) < sizeof(address) ? sizeof(function) : sizeof(address));
	il2x_host_log("program ready", 0);

	/* ---- run ---- */
	exit_program = (program_exit)il2x_host_resolve("exit");
	fflush(stderr);
	result = ((program_main)function)(argc, argv);

	/*
	 * The exit of the C library the program uses: it runs what the program registered with atexit and
	 * writes what is left in the buffers of its files. The JIT is not torn down, like the code of a
	 * program is not unloaded before it exits.
	 */
	if (exit_program != 0) exit_program(result);
	return result;
}

#endif
