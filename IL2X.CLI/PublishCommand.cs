using IL2X.Core;
using IL2X.Emitter.C;
using IL2X.Emitter.C.Toolchains;
using IL2X.Emitter.Java;
using IL2X.Emitter.LLVM;

namespace IL2X.CLI;

/// <summary>The publish command: compiles one .NET program with one compiler, which says what is generated (C, LLVM IR or class files of a JVM).</summary>
internal static class PublishCommand
{
	public const string Help = """
		il2x publish <program> [options]

		Compiles a .NET program ahead of time. The program is given as the assembly with the entry point
		(App.dll), as its executable (App.exe on Windows, App elsewhere), which starts the assembly next
		to it, or as a single-file app, which has its assemblies inside. The .NET runtime a self-contained
		program carries with it is not compiled: the core library of IL2X takes its place.
		The program can also be given as its C# project (App.csproj): the project is then built with
		dotnet first, in the configuration --configuration names, and the assembly msbuild names for it is
		compiled as if it had been given. That build defines the symbol IL2X (#if IL2X in a C# file) and
		the msbuild property IL2X with the value true (a condition in a project file).
		A run has one compiler (--compiler), which says what is generated: C, LLVM IR or the class files of a
		JVM. Another compiler is another run.

		General options:
		  -o, --output <dir>           Output directory (default: 'il2x' next to the program, for a project next
		                               to the assembly it builds).
		  --configuration <name>       With a project: the configuration dotnet builds it in (default: release).
		                               debug and release in any case are Debug and Release; any other name is
		                               passed on as it is, for a configuration the project defines. It is the
		                               configuration of the C# build and of nothing else: what IL2X generates
		                               and compiles is the same whatever it says (--optimization-level and
		                               --debug say how that is built). An error with a program that is given
		                               as its assembly, which is built already.
		  --corelib <path>             The core library to use in place of the one of what is generated (IL2X.CoreLib.C.dll,
		                               IL2X.CoreLib.LLVM.dll, IL2X.CoreLib.Java.dll; default: next to the program, then
		                               next to the compiler).
		  --reference-path <dir>       Additional directory to search for referenced assemblies. Repeatable.
		  --3rdparty <dir>             The 3rdParty directory with native libraries (default: found automatically).
		  --reflect <names>            Assemblies and types that stay reflectable, separated by ',' or ';'. Repeatable.
		                               An assembly is named like its file without the extension, a type with its
		                               namespace (nested types as Outer+Inner), an instantiation of a generic type
		                               with its type arguments (System.Collections.Generic.List<System.Int32>, in
		                               quotes where the shell reads '<'). What code that finds things at run
		                               time needs is kept for them; everything else is compiled as without the option.
		                               An assembly whose name is written where Assembly.Load is called needs no naming.
		  --direct-pinvoke <entry>     P/Invoke methods the linker binds, as DirectPInvoke of .NET Native AOT does:
		                               'library' for every function a [DllImport] method imports from it, or
		                               'library!function' for one. Repeatable; several entries are separated by ';'.
		                               What defines the functions has to be linked (--native-library, --lib, --source).
		                               The case of a library name and the extension .dll, .so or .dylib do not matter.
		                               Methods that are not named look their function up when they are called first.
		  --direct-pinvoke-list <file> A file with one such entry per line (DirectPInvokeList of .NET). Lines that
		                               start with '#' are comments. Repeatable.
		  --remove-bounds-checks       Do not check array indices.
		  --remove-null-checks         Do not check references for null.
		  --no-stack-nulling           Never zero locals, whatever the assemblies ask for.
		  --no-inline                  Do not copy small and AggressiveInlining methods into their callers.
		  --no-optimize                Skip the IL optimizer (for debugging the compiler).
		  --strict                     Code IL2X cannot compile is an error. By default such a place throws
		                               NotSupportedException when it is reached and is listed as a warning.
		  -v, --verbose                Print warnings, including those of the C compilers. Printed without
		                               it: the libraries of the program that are not marked AOT compatible
		                               (IsAotCompatible in their project), which are compiled anyway.

		Tool locations of the C target (each is the only place tried when given; otherwise the environment variable,
		then PATH):
		  --gcc <file>                 The gcc executable (IL2X_GCC, then gcc on PATH). Not on Windows.
		  --clang <file>               A clang executable to use in place of the Clang of Visual Studio
		                               (IL2X_CLANG). On Windows no other Clang is looked for, not on PATH either.
		  --emsdk <dir>                Emscripten SDK of the wasm compiler (EMSDK / IL2X_EMSDK, then emcc on PATH).
		  --emsdk-node <file>          Node that runs wasm output (EMSDK_NODE, then node on PATH).
		  --asmjs-emsdk <dir>          Fastcomp Emscripten SDK of the asmjs compiler (IL2X_ASMJS_EMSDK). The build
		                               uses the node inside it.
		  --nacl-sdk <dir>             Pepper SDK (pepper_*) of the nacl and pnacl compilers (NACL_SDK_ROOT / IL2X_NACL_SDK).
		  --nacl-sel-ldr <file>        sel_ldr that runs nacl and pnacl output (IL2X_NACL_SEL_LDR).
		  --python27 <file>            Python 2.7 of the pnacl drivers (IL2X_PYTHON27, then python on PATH, then C:\Python27).
		  --firefox <file>             The Firefox that runs the asm.js programs in 'test' (IL2X_FIREFOX). No other
		                               Firefox is looked for.
		  --chrome <file>              A Chrome with Native Client for 'test --host chrome' (IL2X_CHROME).

		What is generated, and what for:
		  -c, --compiler <name>[-<version>]
		                               The compiler of the run, which also says what is generated:
		                                 msvc, clang, gcc     C, built by that C compiler
		                                 llvm                 LLVM IR, built by the Clang of an LLVM
		                                 javac                the class files of a JVM, in one jar
		                               Without it the run generates C and builds it with the first C compiler
		                               that is installed: msvc then clang on Windows, clang then gcc on macOS,
		                               gcc then clang on Linux. Only one per run: a list is an error.
		                               A version behind msvc, clang, gcc or llvm names the compiler of this
		                               machine that builds: one to three numbers, and the newest compiler
		                               whose own version begins with them is taken.
		                                 msvc-14              the newest Visual C++ 14
		                                 msvc-14.29           the newest Visual C++ 14.29
		                                 clang-22, gcc-16, llvm-22, gcc-16.2.1
		                               Without a version it is the newest one that builds for the platform.
		                               The versions are those the compilers report (Visual C++ as its folder
		                               in VC\Tools\MSVC is named, Clang on macOS as Apple counts it), and a
		                               machine without one of the version is an error that lists what it has.
		                               See 'Options of the C target' for the C compilers and the hosted
		                               platforms, and the two sections behind it for llvm and javac.
		  --target <name>              The runtime the program is for, where the compiler has one apart from
		                               itself: jvm-17 with --compiler javac (the default, and the only one so
		                               far). An error with every other compiler: what a C compiler or llvm
		                               builds is machine code, which needs none.
		  --target-output <dir>        Directory of what is generated, relative to --output (default: c, llvm
		                               or java, by the compiler).
		  --output-type <exe|library|exe-source|library-source>
		                               What is written of the program (default: exe).
		                                 exe                  a program that starts itself
		                                 library              a library a host application loads, which
		                                                      runs the program by calling IL2X_Main
		                                 exe-source           the source code of the program and nothing
		                                                      built: C files, or LLVM IR with --compiler
		                                                      llvm, with the runtime, to build with tools
		                                                      of your own. With --compiler it is the code
		                                                      for that compiler, whose tools need not be
		                                                      installed.
		                                 library-source       the same for a library: the source with
		                                                      IL2X_Main, IL2X_Shutdown, the exported
		                                                      methods and il2x_library.h
		                               The two source values are the way to get the code of a program for
		                               another system than the one of this machine. They are errors with
		                               --compiler javac, which has no step between its code and the jar.
		                               A library of msvc, clang, gcc and llvm is written next to its header
		                               il2x_library.h, and the run says what the host application is linked
		                               with. With --compiler javac the library is the jar without a class
		                               to start: a host has it on its class path and calls
		                               IL2X.Main.IL2X_Main(String[]). An error for the hosted platforms
		                               (wasm, asmjs, nacl, pnacl), which build executables only.
		  --output-library <dynamic|static>
		                               The kind of a library (default: dynamic), also the kind its source is
		                               written for (library-source). An error without --output-type library
		                               or library-source, and with --compiler javac, whose library is a jar.
		  --platform <name>            The system the program is for, with its version: the program uses only
		                               what that version has, and nothing newer is looked for when it runs.
		                                 auto                 the system of this machine in its version
		                                                      (the default)
		                                 win-xp, win-vista, win-7, win-8, win-10, win-11
		                                 linux-standard-6, linux-standard-7   Linux by the major version of
		                                                      its kernel
		                                 mac-11, mac-12, mac-13, mac-14, mac-15, mac-26, mac-27
		                                 wasm-2.0, asmjs, nacl, pnacl         the hosted platforms (C only);
		                                                      wasm is the newest wasm
		                               A program runs on its version and every later one. An older Windows
		                               refuses to start it, and on an older Linux kernel or macOS it ends at
		                               its start with a message. auto needs a system IL2X builds for; on any
		                               other machine --platform has to be named. A program for a system is
		                               built on that system: for another one only the code is written
		                               (--output-type exe-source, library-source). The same whatever is
		                               generated.

		Options of the C target:
		  -c, --compiler <name>[-<version>]
		                               C compiler to build with: msvc, clang or gcc (default: the first one
		                               installed), with or without its version (msvc-14.29, clang-22, gcc-16).
		                               gcc is not supported on Windows and is an error there: use msvc or clang.
		                               A hosted platform has its own compiler and needs no name; the names are
		                               emcc (wasm-2.0), emcc-fastcomp (asmjs), nacl-clang (nacl) and pnacl-clang
		                               (pnacl), without a version, and any other compiler is an error with
		                               such a platform.
		                               On Windows msvc without a version is the newest Visual C++ of the
		                               machine that builds for the platform: up to 14.1x (Visual Studio 2017)
		                               for win-xp and win-vista, up to 14.2x (2019) for win-7 and win-8, any
		                               for win-10 and win-11. A named version that is newer than the platform
		                               takes is an error. clang builds with the headers and libraries of that
		                               Visual C++. Where a machine has none that is old enough, the build is
		                               an error: no newer Visual C++ stands in.
		                               clang and gcc with a version are looked for where they are without
		                               one: clang on Windows among the Visual Studio installations, both
		                               elsewhere on the PATH, as clang and gcc and as clang-<n> and gcc-<n>.
		  --simd-level <level>         The SIMD level of the build: the instruction sets the program is compiled
		                               for. One value; a list is an error, because a run makes one build.
		                                 none       no intrinsics: portable code that runs on any CPU (default)
		                                 x86-64-v1  SSE, SSE2
		                                 x86-64-v2  + SSE3, SSSE3, SSE4.1, SSE4.2, POPCNT
		                                 x86-64-v3  + AVX, AVX2, FMA, BMI1, BMI2, LZCNT
		                                 x86-64-v4  + AVX-512 F, BW, CD, DQ, VL
		                                 armv8-a    NEON (--arch arm64)
		                                 armv9-a    + CRC32, RDM, dot product, FCMA, JSCVT, FRINTTS (--arch arm64);
		                                            built without SVE and SVE2: name sve or sve2 as an extension
		                                 armv7-a    no NEON, which is the extension neon there (--arch arm)
		                                 rv64gcv    RV64GC with the vector extension (--arch riscv64)
		                               The x86-64 levels are those of x64 and x86. As in .NET Native AOT,
		                               A level has only what its specification requires of every CPU: anything
		                               optional is off until --simd-extension names it.
		                               IsSupported checks are constants of the build. Nothing is checked at run time
		                               or at launch: a program built for a level needs a CPU that has it and ends
		                               with an illegal instruction on one that does not.
		                               For CPUs of several kinds, publish once for each with its own --output.
		  --simd-vector <type>=<set>[,<type>=<set>...]
		                               Puts single vector types on other instructions than the level gives them.
		                                 types: vector64, vector128, vector256, vector512, vector (Vector<T>)
		                                 sets:  software   portable code (every type)
		                                        sse2       128 bit instructions of x86-64-v1 (vector128,
		                                                   vector256, vector512, vector); needs x86-64-v1
		                                        sse4.2     128 bit instructions up to x86-64-v2 (the same
		                                                   types); needs x86-64-v2
		                                        avx2       256 bit instructions (vector256, vector512, vector);
		                                                   needs x86-64-v3
		                                        avx512     512 bit instructions (vector512); needs x86-64-v4
		                                        neon       128 bit instructions of ARM (vector128, vector256,
		                                                   vector512, vector); needs armv8-a, or armv7-a
		                                                   with --simd-extension neon
		                                        rvv        the vector extension of RISC-V, on 128 bits (vector128,
		                                                   vector256, vector512, vector); needs rv64gcv
		                               The types not named keep what the level gives them. A set above the level
		                               raises the whole build to the lowest level that has it (the build level,
		                               which is printed): the CPU has to have that level. A type below its own
		                               width runs on the next narrower type and has to be on what that one is on;
		                               the error names the choice that is missing. See DOCS.md.
		  --simd-extension <name>[,<name>...]
		                               Instruction sets on top of the level, which are in no level because the
		                               CPUs of a level have them or not, one by one. Repeatable.
		                                 aes         x64: AES-NI (X86.Aes); needs x86-64-v1
		                                 pclmulqdq   products of polynomials (Pclmulqdq); needs x86-64-v1
		                                 gfni        GFNI (Gfni, and V256 and V512 where the level has
		                                             the registers); needs x86-64-v2
		                                 avxvnni     AVX-VNNI (AvxVnni); needs x86-64-v3
		                                 vpclmulqdq  VPCLMULQDQ (Pclmulqdq.V256, and V512 with
		                                             x86-64-v4; brings pclmulqdq); needs x86-64-v3
		                                 avx512vbmi  AVX-512 VBMI (Avx512Vbmi); needs x86-64-v4
		                                 avx512vbmi2 AVX-512 VBMI2 (Avx512Vbmi2; brings avx512vbmi);
		                                             needs x86-64-v4
		                                 avx512vnni  AVX-512 VNNI (AvxVnni.V512); needs x86-64-v4
		                                 neon        arm: NEON (AdvSimd, and Vector128 on it); needs armv7-a
		                                 aes         arm64: AES and PMULL of ARMv8 (Arm.Aes); needs armv8-a
		                                 crc32       CRC32 of ARMv8 (Arm.Crc32); needs armv8-a
		                                 dp          dot products of ARMv8.2 (Arm.Dp); needs armv8-a
		                                 sha         SHA-1 and SHA-256 of ARMv8 (Arm.Sha1, Arm.Sha256);
		                                             needs armv8-a
		                                 sve         SVE with registers of 128 bits (Arm.Sve), Linux only;
		                                             needs armv8-a
		                               The level an extension needs has to be the level of the build: an
		                               extension never raises it. The CPU has to have every extension named.
		  --no-simd                    Build without intrinsics, whatever else the command line says: --simd-level,
		                               --simd-vector and --simd-extension are dropped unread, wherever they
		                               stand, and a note names what was dropped.
		                               The hosted platforms (wasm, asmjs, pnacl, nacl) have no intrinsics and
		                               always build this way.
		  --arch <x64|x86|arm64|arm|riscv64|none>
		                               The processor the program is built for (default: the one of this machine).
		                               none is the value of a platform without a processor (wasm-2.0, asmjs, pnacl),
		                               where it is also the default; a processor is an error there, and none is
		                               an error everywhere else. A platform has its processors: win-11 has x64
		                               and arm64, win-10 also x86 and arm, the Windows versions before it x64
		                               and x86, mac-27 arm64 only, nacl x64 only.
		                               A compiler builds for another processor where it has the tools for it: msvc
		                               and clang on Windows with the tools of Visual Studio for it, clang on macOS
		                               (x64, arm64), gcc on Linux as <triple>-gcc (riscv64-linux-gnu-gcc, ...),
		                               clang on Linux with the libraries of the target. Without --compiler the
		                               first one that does is taken; when none does the code is generated and not
		                               built. The program runs only on that processor, never under emulation.
		  --gc <portable|boehm|none>   Garbage collector (default: portable).
		                               Boehm is only allowed on Windows, macOS, and Linux.
		  --gc-stress                  PortableGC: collect on every managed allocation (compile-time).
		  --gc-unsafe-per-thread       PortableGC: per-thread heaps without a global STW (unsafe).
		  --optimization-level <0|1|2|3>
		                               How far the C compiler optimizes (default: 2): -O0 to -O3 of clang, gcc
		                               and the compilers of the hosted platforms, /Od, /O1 and /O2 of msvc. 3 is
		                               an error with msvc, whose highest level is /O2. Level 0 is also the
		                               build without NDEBUG. For asmjs level 0 is compiled with -O1: its
		                               compiler writes asm.js only from there up.
		  --debug                      Write debug information for the generated code and the runtime: -g, and
		                               with msvc /Zi and a .pdb beside the program. Nothing else of the build
		                               changes, and it goes with every optimization level: the build that is
		                               not optimized and has debug information is --debug --optimization-level 0.
		  --single-file                Emit one .c file instead of headers and a .c file per type.
		  --ide <vs>                   Also generate IDE projects: vs (Visual Studio solution and project).
		  --strip-type-names           Leave type names out of the binary.
		  --max-identifier-length <n>  Limit the length of generated identifiers.
		  --embed-resources <limit>    Manifest resources up to this many bytes become part of the executable; larger
		                               ones are written to the directory <name>.resources next to it, which has to be
		                               shipped with the executable (default: 1048576). 'all' embeds every resource,
		                               'none' no resource. Only programs that read manifest resources carry them.
		  --define <NAME[=VALUE]>      Preprocessor definition. Repeatable.
		  --include-dir <dir>          Include directory for native headers. Repeatable.
		  --source <file.c>            Additional C source to compile and link. Repeatable.
		  --lib <library>              Additional library to link. Repeatable. With msvc and with clang on Windows
		                               as the linker names it (user32.lib); otherwise a file or an option of the
		                               compiler (-lz). With clang on Windows, what begins with '-' is an option too.
		  --native-library <file>      Static library that becomes part of the executable, as NativeLibrary of .NET
		                               Native AOT does: with --direct-pinvoke the program needs no separate file
		                               for its native code. The file is one built for the compiler of the run.
		                               Repeatable.

		Options of the LLVM target (--compiler llvm). It generates LLVM IR and builds it with a Clang it finds on
		its own: on Windows the one of the LLVM toolset of Visual Studio (its component 'C++ Clang tools for
		Windows'), on Linux and macOS the one on the PATH (LLVM 15 or newer). The tool locations are errors
		with it. Windows, Linux and macOS on
		x64 and ARM64, Linux on RISC-V. The target is under
		construction: a program that uses what it cannot generate yet is not built, and the errors name what
		is missing.
		  --compiler llvm[-<version>]  llvm is the newest Clang found there. With a version (llvm-22, llvm-22.1)
		                               it is the newest Clang of that version: on Windows among the Visual
		                               Studio installations, elsewhere among clang and clang-<n> on the PATH.
		                               The version is the one the Clang reports.
		  --arch <x64|arm64|riscv64>   CPU family of the output (default: this machine). riscv64 for Linux only.
		                               Windows builds for the processor of the machine, a Mac for both of its
		                               processors, Linux for another one with the GCC for it installed.
		                               A program for a Windows before win-10 is built with the headers and
		                               libraries of a Visual C++ of that platform (see --compiler of the C
		                               target).
		  --gc <portable|none>         Garbage collector (default: portable).
		  --gc-stress                  PortableGC: collect on every managed allocation (compile-time).
		  --gc-roots <conservative|precise>
		                               PortableGC: how a collection finds the references of running methods.
		                               conservative (the default) reads their stacks word by word. precise
		                               reads a list each method keeps of its references, so an object can be
		                               freed as soon as no method uses it any more. Programs that start
		                               threads or are called by native code are an error with precise so far.
		  --optimization-level <0|1|2|3>
		                               How far the build is optimized (default: 2): the level of the C files,
		                               of the IR and, from 1 up, of the link, which then optimizes the program
		                               as a whole. Level 0 has no such link and no NDEBUG. With --jit it is
		                               also the level the compile step optimizes at on the machine the
		                               program runs on, which is 2 or 3.
		  --debug                      Write debug information for the C files of the runtime and the program
		                               file (-g; a .pdb beside the program on Windows). Nothing else of the
		                               build changes, and it goes with every optimization level.
		  --strip-type-names           Leave type names out of the binary.
		  --embed-resources <limit>    Manifest resources up to this many bytes become part of the executable; larger
		                               ones are files next to it, as on the C target. 'all', 'none' (default: 1048576).
		  --define <NAME[=VALUE]>      Preprocessor definition for the C files of the runtime. Repeatable.
		  --include-dir <dir>          Additional include directory for those files. Repeatable.
		  --source <file.c>            Additional C source to compile and link. Repeatable.
		  --lib <library>              Additional library to link, as the linker names it (user32.lib), or an
		                               option of Clang when it begins with '-' (-luser32). Repeatable.
		  --native-library <file>      Static library that becomes part of the executable, as on the C target:
		                               one the linker of LLVM reads. Repeatable.
		  --simd-level <level>         The SIMD level of the build, as on the C target: none (the default),
		                               x86-64-v1 to x86-64-v4, armv8-a or rv64gcv. The CPU has to have the level.
		  --simd-vector <type>=<set>[,<type>=<set>...]
		                               Puts single vector types on other instructions, as on the C target.
		  --simd-extension <name>[,<name>...]
		                               Instruction sets on top of the level, as on the C target.
		  --no-simd                    Build without intrinsics, whatever else the command line says.
		  --jit                        Also write, next to the executable, the program as LLVM
		                               bitcode (<name>.il2x-ir), the LLVM of the toolset (LLVM-C.dll) and the
		                               program that compiles it again for the processor of the PC it runs on
		                               (il2x-jit.exe). The executable holds no code of the program: the first
		                               start has it compiled and waits, and every start runs the result from
		                               a cache. When that is not possible the program ends with a message
		                               and exit code 125. IL2X_JIT_CACHE names the folder of the cache,
		                               IL2X_JIT_LOG=1 says what was done.
		                               An error with --optimization-level 0 and 1, with --debug and with
		                               --output-type exe-source. An error with --output-type library and
		                               library-source too: the package is an executable that loads the
		                               program.
		                               Every other option of the C target is an error with this target.

		Options of the Java target (--compiler javac). It writes the program as class files of the JVM, packed
		into one jar that 'java -jar' runs on any system and processor. The compiler writes the class files
		itself: publishing needs no Java and no Java compiler. Unsafe code is not compiled for this target.
		The target is under construction: what it does not compile yet becomes code that throws when it is
		reached, with a warning for each such method (an error with --strict). The jar is written to
		<output>/java/bin/<Program>.jar.
		  --compiler javac             What makes the run write class files. It has no version: no Java
		                               compiler runs.
		  --target <name>              The Java the class files are for: jvm-17 (the default and the only one
		                               so far). Every newer Java runs the program too.
		  --platform <name>            The system the program is for (default: auto), as for the other targets.
		  --arch <name>                The processor the program is for (default: the one of this machine).
		                               A jar runs on every system and processor with a Java: the two say what
		                               the program may rely on, and nothing does so far.
		                               Besides them the options of a run are --output, --configuration, --corelib,
		                               --reference-path, --reflect, --target-output, --output-type, --no-inline, --no-optimize,
		                               --strict and --verbose: every other one is an error with this target.
		""";

	/// <summary>
	/// The options that can be used with the LLVM target: the general ones and the ones it has itself. Every
	/// other option is an error with it, so that none is given and then silently has no effect.
	/// </summary>
	private static readonly HashSet<string> llvmOptions =
	[
		"-o", "--output", "--corelib", "--reference-path", "--3rdparty", "--reflect", "--direct-pinvoke", "--direct-pinvoke-list",
		"--remove-bounds-checks", "--remove-null-checks", "--no-stack-nulling", "--no-inline", "--no-optimize", "--strict", "-v", "--verbose",
		"--target-output", "--output-type", "--output-library", "--platform", "-c", "--compiler",
		"--arch", "--gc", "--gc-stress", "--gc-roots", "--configuration", "--optimization-level", "--debug", "--strip-type-names", "--embed-resources", "--define", "--include-dir", "--source", "--lib",
		"--native-library", "--simd-level", "--simd-vector", "--simd-extension", "--no-simd", "--jit"
	];

	/// <summary>
	/// The options that can be used with the Java target. It has none of the C target: no compiler runs, and
	/// the collector, the checks and the code for the processor are those of the JVM that runs the program.
	/// </summary>
	private static readonly HashSet<string> javaOptions =
	[
		"-o", "--output", "--corelib", "--reference-path", "--reflect", "--no-inline", "--no-optimize", "--strict", "-v", "--verbose",
		"--target", "--target-output", "--output-type", "--platform", "-c", "--compiler", "--arch", "--configuration"
	];

	/// <summary>
	/// The description of the Java target from the options of the run, of which it has only the output
	/// directory and what the program is for: the platform, the processor and the release of Java.
	/// </summary>
	private static JavaTargetDescription CreateJavaTarget(CTargetDescription parsed, IReadOnlyList<string> given, SystemChoice system)
	{
		CommandLine.RequireJavaOptions(given, javaOptions);
		return new JavaTargetDescription
		{
			OutputDirectory = parsed.OutputDirectory,
			Output = parsed.Output,
			Platform = system.Platform,
			Architecture = system.Architecture,
			Version = system.Java
		};
	}

	/// <summary>
	/// The description of the LLVM target from the options of the run. They were read as those of the C target,
	/// which has every option the LLVM target has: <paramref name="parsed"/> holds their values and
	/// <paramref name="given"/> names the options that were on the command line.
	/// </summary>
	private static LlvmTargetDescription CreateLlvmTarget(CTargetDescription parsed, IReadOnlyList<string> given, SimdOptions simd, bool preciseRoots)
	{
		CommandLine.RequireLlvmOptions(given, llvmOptions);
		if (preciseRoots && parsed.GarbageCollector != CGarbageCollector.Portable) throw new UsageException(CommandLine.GcRootsNeedsPortable);

		var target = new LlvmTargetDescription
		{
			Architecture = parsed.Architecture,
			GarbageCollector = CommandLine.ToLlvmGarbageCollector(parsed.GarbageCollector),
			GcStress = parsed.GcStress,
			PreciseRoots = preciseRoots,
			OptimizationLevel = parsed.OptimizationLevel,
			DebugInformation = parsed.DebugInformation,
			SourceOnly = parsed.SourceOnly,
			StripTypeNames = parsed.StripTypeNames,
			MaxEmbeddedResourceSize = parsed.MaxEmbeddedResourceSize,
			OutputDirectory = parsed.OutputDirectory,
			Output = parsed.Output,
			Platform = parsed.Platform,
			// read last, as for the C target: --no-simd counts wherever it stands, and the levels depend on the architecture
			Simd = simd.Resolve(parsed.Architecture, null)
		};
		target.Defines.AddRange(parsed.Defines);
		target.IncludeDirectories.AddRange(parsed.IncludeDirectories);
		target.AdditionalSourceFiles.AddRange(parsed.AdditionalSourceFiles);
		target.Libraries.AddRange(parsed.Libraries);
		target.NativeLibraries.AddRange(parsed.NativeLibraries);
		return target;
	}

	public static int Run(string[] arguments)
	{
		var reader = new ArgumentReader(arguments, 1);
		string? input = null;
		string? output = null;
		string? coreLib = null;
		string? thirdParty = null;
		bool verbose = false;
		bool strict = false;
		var referencePaths = new List<string>();
		var reflectable = new List<string>();
		var directPInvokes = new List<string>();
		var directPInvokeLists = new List<string>();
		var optimization = new OptimizationDescription();
		var tools = new CToolLocations();
		var target = new CTargetDescription();
		bool jit = false;
		bool? preciseRoots = null;
		var simd = new SimdOptions();
		var systemOptions = new SystemOptions();
		var outputOptions = new OutputOptions();
		var buildOptions = new BuildOptions();
		var given = new List<string>();

		while (reader.HasMore)
		{
			string option = reader.Next();
			if (option.StartsWith('-')) given.Add(option);
			if (CommandLine.TryParseOptimizationOption(option, optimization)) continue;
			if (CommandLine.TryParseToolLocation(option, reader, tools)) continue;
			if (simd.TryRead(option, reader)) continue;
			if (systemOptions.TryRead(option, reader)) continue;
			if (outputOptions.TryRead(option, reader)) continue;
			if (buildOptions.TryRead(option, reader)) continue;

			switch (option)
			{
				case "-o" or "--output": output = reader.Value(option); break;
				case "--corelib": coreLib = reader.Value(option); break;
				case "--reference-path": referencePaths.Add(reader.Value(option)); break;
				case "--3rdparty": thirdParty = reader.Value(option); break;
				case "--reflect": reflectable.AddRange(CommandLine.SplitNames(reader.Value(option))); break;
				case "--direct-pinvoke": directPInvokes.AddRange(CommandLine.SplitEntries(reader.Value(option))); break;
				case "--direct-pinvoke-list": directPInvokeLists.Add(Path.GetFullPath(reader.Value(option))); break;
				case "-v" or "--verbose": verbose = true; break;
				case "--strict": strict = true; break;

				case "--target-output": target.OutputDirectory = reader.Value(option); break;

				// the option this was before --output-type had the two source values (a decision of the owner: the error names them)
				case "--no-build": throw new UsageException("--no-build is no option any more: use --output-type exe-source for the source code of a program, or --output-type library-source for the source code of a library");
				case "--jit": jit = true; break;
				case "--gc": target.GarbageCollector = CommandLine.ParseGarbageCollector(reader.Value(option)); break;
				case "--gc-stress": target.GcStress = true; break;
				case "--gc-roots": preciseRoots = CommandLine.ParseGcRoots(reader.Value(option)); break;
				case "--gc-unsafe-per-thread": target.UnsafePerThreadGc = true; break;
				/* Undocumented suite/debug overrides — root mode is the internal platform table. */
				case "--portable-gc-rooting":
					target.PortableGcRooting = CommandLine.ParsePortableGcRooting(reader.Value(option));
					target.PortableGcRootingOverride = true;
					break;
				case "--verify-gc-rooting": target.VerifyGcRooting = true; break;
				case "--no-verify-gc-rooting": target.VerifyGcRooting = false; break;
				case "--single-file": target.SingleFile = true; break;
				case "--strip-type-names": target.StripTypeNames = true; break;
				case "--embed-resources":
				{
					string value = reader.Value(option);
					if (value.Equals("all", StringComparison.OrdinalIgnoreCase)) target.MaxEmbeddedResourceSize = -1;
					else if (value.Equals("none", StringComparison.OrdinalIgnoreCase)) target.MaxEmbeddedResourceSize = 0;
					else if (long.TryParse(value, out long limit) && limit >= 0) target.MaxEmbeddedResourceSize = limit;
					else throw new UsageException($"'{value}' is not a valid resource size limit (expected a number of bytes, all or none)");
					break;
				}
				case "--define": target.Defines.Add(reader.Value(option)); break;
				case "--include-dir": target.IncludeDirectories.Add(reader.Value(option)); break;
				case "--source": target.AdditionalSourceFiles.Add(reader.Value(option)); break;
				case "--lib": target.Libraries.Add(reader.Value(option)); break;
				case "--native-library": target.NativeLibraries.Add(Path.GetFullPath(reader.Value(option))); break;

				case "--max-identifier-length":
				{
					string value = reader.Value(option);
					if (!int.TryParse(value, out int length) || length < 0) throw new UsageException($"'{value}' is not a valid identifier length");
					target.MaxIdentifierLength = length;
					break;
				}
				case "--ide":
					foreach (string ide in CommandLine.Split(reader.Value(option)))
					{
						if (ide.ToLowerInvariant() is not ("vs" or "visualstudio")) throw new UsageException($"Unknown IDE '{ide}' (expected vs)");
						target.IdeProjects.Add(CIdeProject.VisualStudio);
					}
					break;

				default:
					if (option.StartsWith('-')) throw new UsageException($"Unknown option '{option}'");
					if (input != null) throw new UsageException($"Only one program can be given (found '{input}' and '{option}')");
					input = option;
					break;
			}
		}

		if (input == null) throw new UsageException("No program was given");
		if (!File.Exists(input))
		{
			Console.Error.WriteLine($"error: File not found: {Path.GetFullPath(input)}");
			return 1;
		}
		if (DotNetProject.IsOtherBuildFile(input))
		{
			throw new UsageException($"{Path.GetFileName(input)} is not a program and not a C# project: publish builds a C# project (.csproj) with dotnet, "
				+ "and no solution and no other kind of project. Build it with dotnet and give publish the assembly with the entry point");
		}
		// the configuration is one of the C# build, which a program that is given as its assembly has behind it
		bool project = DotNetProject.IsProject(input);
		if (!project && buildOptions.Configuration != null)
		{
			throw new UsageException($"--configuration is the configuration of the C# build, and {Path.GetFileName(input)} is built already: "
				+ "the configuration is chosen where the program is built, or by giving publish the project (il2x publish App.csproj --configuration debug). "
				+ "What IL2X generates and compiles does not depend on it: --optimization-level and --debug say how that is built");
		}

		// what is generated and what the program is for: read together, since each of the options depends on the others
		var system = systemOptions.Resolve();
		var emit = system.Target;
		target.Platform = system.Platform;
		target.Architecture = system.Architecture;
		target.Compiler = system.Compiler;
		target.CompilerVersion = emit == EmitTarget.C ? system.CompilerVersion : null;
		LlvmTargetDescription.ClangVersion = emit == EmitTarget.Llvm ? system.CompilerVersion : null;
		// an executable or a library, and which kind of library: the platform says what exists
		target.Output = outputOptions.Resolve(system);
		target.SourceOnly = outputOptions.SourceOnly;
		(target.OptimizationLevel, target.DebugInformation) = buildOptions.Resolve();

		TargetDescription emitTarget = target;
		if (emit == EmitTarget.Llvm)
		{
			var llvmTarget = CreateLlvmTarget(target, given, simd, preciseRoots == true);
			llvmTarget.Jit = jit;
			emitTarget = llvmTarget;
		}
		else if (emit == EmitTarget.Java)
		{
			emitTarget = CreateJavaTarget(target, given, system);
		}
		else
		{
			if (jit) throw new UsageException("--jit is an option of the LLVM target and needs --compiler llvm");
			if (preciseRoots != null) throw new UsageException(CommandLine.GcRootsNeedsLlvm);
			if (!PrepareCTarget(target, tools, simd)) return 1;
		}

		// every option is read and checked: now the C# is built, and what msbuild names as its assembly is the program
		if (project)
		{
			if (DotNetProject.Build(input, DotNetProject.ConfigurationOf(buildOptions.Configuration), verbose) is not { } built) return 1;
			input = built;
		}

		var description = new CompilerDescription
		{
			InputAssemblyPath = input,
			OutputDirectory = output ?? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(input))!, "il2x"),
			CoreLibPath = coreLib,
			ThirdPartyDirectory = thirdParty
		};
		description.ReferenceSearchPaths.AddRange(referencePaths);
		description.Reflectable.AddRange(reflectable);
		description.DirectPInvokes.AddRange(directPInvokes);
		description.DirectPInvokeLists.AddRange(directPInvokeLists);
		description.TreatUnsupportedCodeAsError = strict;
		description.Optimization.OptimizeIL = optimization.OptimizeIL;
		description.Optimization.InlineMethods = optimization.InlineMethods;
		description.Optimization.RemoveBoundsChecks = optimization.RemoveBoundsChecks;
		description.Optimization.RemoveNullChecks = optimization.RemoveNullChecks;
		description.Optimization.DisableStackNulling = optimization.DisableStackNulling;
		description.Target = emitTarget;

		var result = new Compiler().Compile(description);
		CommandLine.PrintDiagnostics(result.Diagnostics, verbose);

		if (result.Output is { } emitted)
		{
			// the level a CPU has to have is not the one that was asked for when a vector type was put on more
			string buildLevel = emitted.Simd.BuildLevel == emitted.Simd.Name ? "" : ", build level " + emitted.Simd.BuildLevel;
			Console.WriteLine($"{emitted.TargetName} [simd {emitted.Simd.FullName}{buildLevel}]: {emitted.GeneratedFiles.Count} files written to {emitted.OutputDirectory}");
			if (emitted.Executable is { } executable) Console.WriteLine($"  {executable.Toolchain}: {executable.Path}");
			if (emitted.Library is { Usage: { } usage } used)
			{
				// a library nothing is linked with (a jar)
				Console.WriteLine($"  {used.Toolchain}: {used.Path}");
				Console.WriteLine("  " + usage);
			}
			else if (emitted.Library is { } library)
			{
				// a static library cannot carry what it needs at link time: the host is told
				Console.WriteLine($"  {library.Toolchain}: {library.Path}");
				if (library.ImportLibrary != null) Console.WriteLine($"  its import library: {library.ImportLibrary}");
				Console.WriteLine($"  its header: {library.Header}");
				Console.WriteLine(library.Dynamic
					// a dynamic library is linked with all it needs; the host has to find it when it runs
					? library.ImportLibrary != null
						? "  a host application links the import library and nothing more for it, and has the library next to itself when it runs"
						: "  a host application links the library and nothing more for it, and finds it when it runs by a run path (-Wl,-rpath) or where the system looks for libraries"
					: library.HostLibraries.Count == 0
						? "  a host application links the library and nothing more for it"
						: "  a host application links the library and, behind it: " + string.Join(' ', library.HostLibraries.Select(entry => entry.Contains(' ') ? "\"" + entry + "\"" : entry)));
			}
			foreach (string file in emitted.PackageFiles) Console.WriteLine($"  with it: {file} ({new FileInfo(file).Length} bytes)");
		}

		if (!result.Success)
		{
			Console.Error.WriteLine("Publish failed.");
			return 1;
		}
		return 0;
	}

	/// <summary>
	/// Completes the description of the C target with what depends on the options as a whole: where the tools
	/// are, the SIMD level, and the compiler of the run when none was named. Returns false when the run
	/// cannot go on, after it said why.
	/// </summary>
	private static bool PrepareCTarget(CTargetDescription target, CToolLocations tools, SimdOptions simd)
	{
		// where tools are is a fact of this machine, not of the target
		target.Tools = tools;

		// read last: --no-simd counts wherever it stands, and the levels depend on the architecture, which may be given after them
		target.Simd = simd.Resolve(target.Architecture, target.Compiler);

		if (target.SourceOnly)
		{
			// The code is still the one for the compiler that was named: what it is like depends on the compiler.
			// Without a name it is the code for no compiler in particular, and none is looked for.
		}
		else if (target.Compiler == null && !target.Platform.IsOfThisMachine)
		{
			// the compilers of this machine build for its own system
			Console.Error.WriteLine("error: " + CTargetDescription.BuiltOnItsSystem(target.Platform, target.SourceOutputType));
			return false;
		}
		else if (target.Compiler == null)
		{
			// the first compiler of this machine that builds for the architecture
			target.Compiler = CommandLine.FindDefaultCompiler(target);
			if (target.Compiler == null && target.Architecture != SimdDescription.HostArchitecture && !CommandLine.HasCompilerForProcessor(target))
			{
				// none of them builds for that processor here
				Console.WriteLine($"note: C code for {target.Architecture} is generated but not built here: no compiler of this machine builds for it "
					+ $"({CommandLine.DesktopCompilerProblems(target)}). Build it on the target or from an IDE project (--ide vs).");
			}
			else if (target.Compiler == null)
			{
				Console.Error.WriteLine($"error: No C compiler that builds this program was found ({CommandLine.DesktopCompilerProblems(target)}). Install one, or use --output-type {target.SourceOutputType} to only write the C code.");
				return false;
			}
		}
		target.ApplyPortableGcRootingForCompiler();
		return true;
	}
}
