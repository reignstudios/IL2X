# IL2X user documentation

How to invoke the compiler and what each option means. Values and defaults are taken from the CLI and emitter code as it exists today. How a compiled program behaves when it runs, and where that differs from .NET, is in [SPEC.md](SPEC.md); a difference that matters for choosing an option or a target has a short note here that points there.

## Commands

```text
il2x publish <program> [options]
il2x test [options]
il2x help [command]
```

- **publish** — Compile a .NET program ahead of time. The program is an assembly with an entry point (`.dll`), its launcher executable (`.exe` / native name), a single-file app, or its C# project (`.csproj`), which is built with `dotnet` first ([A C# project](#a-c-project)). The core library of IL2X (`IL2X.CoreLib.C`, or `IL2X.CoreLib.LLVM` on the LLVM target) replaces the .NET runtime a self-contained app may carry.
- **test** — Build the console projects under `Tests/`, compile each with IL2X, run it, and check exit code and stdout against the test’s expectations.
- **help** — Show the top-level help, or `help publish` / `help test` for that command.

`il2x` is what the project `IL2X.CLI` builds: `dotnet build IL2X.CLI -c Release` writes `IL2X.CLI/bin/Release/net10.0/il2x.exe` on Windows and `IL2X.CLI/bin/Release/net10.0/il2x` on Linux and macOS. Start that file, or put its directory on the `PATH` and write `il2x`. `dotnet IL2X.CLI/bin/Release/net10.0/il2x.dll …` runs the same compiler.

---

## `publish`

```text
il2x publish <program> [options]
```

A run compiles the program with **one compiler, for one platform**. The compiler says what is generated (C, LLVM IR or class files of a JVM). Building with another one or for another platform is another run with its own `--output`; `--compiler msvc,clang`, a second `--compiler` and a second `--platform` are errors. `--compiler`, `--platform` and `--arch` mean the same whatever is generated ([Compiler, target, platform and processor](#compiler-target-platform-and-processor)).

### General options

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `-o`, `--output` | directory | `il2x` next to the program; for a project, next to the assembly it builds | Output directory. |
| `--configuration` | `debug`, `release`, or a configuration the project defines | `release` | With a C# project: the configuration `dotnet` builds it in ([A C# project](#a-c-project)). It is the configuration of the C# build and of nothing else: what IL2X generates and compiles is the same whatever it says, for every compiler. An error with a program that is given as its assembly, which is built already. How the generated code is built is said by `--optimization-level` and `--debug`: the build that is not optimized and has debug information is `--debug --optimization-level 0`. |
| `--corelib` | path | next to the program, then next to the compiler | The core library to use in place of the one of what is generated (`IL2X.CoreLib.C.dll` for C, `IL2X.CoreLib.LLVM.dll` for LLVM IR, `IL2X.CoreLib.Java.dll` for the JVM). |
| `--reference-path` | directory (repeatable) | — | Extra directory to search for referenced assemblies. |
| `--3rdparty` | directory | found automatically | Directory with native third-party libraries. |
| `--reflect` | names separated by `,` or `;` (repeatable) | — | Assemblies, types, instantiations of generic types and of generic methods, and array types that stay reflectable. An assembly whose name is written where `Assembly.Load` is called needs no naming. See [Reflectable assemblies and types](#reflectable-assemblies-and-types). |
| `--direct-pinvoke` | `library` or `library!function`, separated by `;` (repeatable) | — | P/Invoke methods the linker binds instead of looking their library up when the program runs (`DirectPInvoke` of .NET Native AOT). See [Direct P/Invoke](#direct-pinvoke). |
| `--direct-pinvoke-list` | file (repeatable) | — | A file with one such entry per line (`DirectPInvokeList` of .NET Native AOT). |
| `--gcc`, `--clang`, `--emsdk`, `--emsdk-node`, `--asmjs-emsdk`, `--nacl-sdk`, `--nacl-sel-ldr`, `--python27`, `--firefox`, `--chrome` | path | environment variable of the tool, then PATH | Where a compiler of the C target, its SDK or the tool that runs its output is. See [Tool locations](#tool-locations). Errors with `--compiler llvm` and `--compiler javac`. |
| `--remove-bounds-checks` | flag | off | Do not check array indices. |
| `--remove-null-checks` | flag | off | Do not check references for null. |
| `--no-stack-nulling` | flag | off | Never zero locals, regardless of assembly settings. |
| `--no-inline` | flag | off (inlining on) | Do not copy small / `AggressiveInlining` methods into callers. A method marked `[MethodImpl(MethodImplOptions.NoInlining)]` is never copied, with or without the option: not by IL2X, and not by the compiler that builds the program (in generated C its function carries `IL2X_NOINLINE`, in LLVM IR `noinline`). |
| `--no-optimize` | flag | off (IL optimizer on) | Skip the IL optimizer. |
| `--strict` | flag | off | Places IL2X cannot compile are errors (otherwise `NotSupportedException` at run time + warning). |
| `-v`, `--verbose` | flag | off | Print warnings, including from C compilers. The warning about [libraries that are not marked AOT compatible](#libraries-that-are-marked-aot-compatible) is printed without it. |

### A C# project

```text
il2x publish App.csproj
il2x publish App.csproj --configuration debug -c clang
```

A program can be given as its C# project. `publish` then builds the project with `dotnet` (`dotnet build App.csproj -c Release`; the `dotnet` on the `PATH`, a .NET SDK from version 8 on) and compiles the assembly that build writes exactly as if that file had been given: `il2x publish App.csproj` gives the same output as `dotnet build App.csproj -c Release` followed by `il2x publish` of the built `App.dll` (but for the symbol `IL2X`, see below). Which file that is comes from msbuild (the `TargetPath` of the project), not from the names of folders, so a project with its own output folders works as it is. Without `--output` the output is the folder `il2x` next to that assembly (`bin/Release/net10.0/il2x`).

- **`--configuration` is the configuration of that C# build.** `debug` and `release`, in upper or lower case, are passed to `dotnet` as `Debug` and `Release`; any other name is passed on as it is written, for a configuration the project defines. Without the option it is `Release`. A name the project does nothing with is not an error to `dotnet`: it builds with the settings no configuration changes, into a folder of that name.
- **It changes nothing of what IL2X generates and compiles**, with any compiler. What it changes is the C# the program is made of: code under `#if DEBUG`, the optimizations of the C# compiler, and whatever else the project does by configuration. An unoptimized program with debug information is asked for with `--debug --optimization-level 0`, with a project and with an assembly alike.
- **The build defines the symbol `IL2X`**, so a C# file can have code for IL2X beside code for .NET:

  ```csharp
  #if IL2X
      // only in the program IL2X compiles
  #else
      // only in a build for .NET
  #endif
  ```

  It also has the msbuild property `IL2X` with the value `true`, for a condition in a project file (`<PackageReference Include="..." Condition="'$(IL2X)' != 'true'" />`). Both reach the projects the project references. `publish` gives `dotnet` two properties for that: `-p:IL2X=true` and `-p:CustomAfterMicrosoftCommonTargets=<the folder of il2x>/IL2X.targets`, a file that adds `IL2X` behind the symbols each project defines itself (`DefineConstants`). A build by hand with those two properties writes the same assembly. A build without them writes the program for .NET: for code that never asks for the symbol that is the same program, and IL2X generates the same code from it. A program that is given as its assembly was compiled before IL2X saw it, so it has the symbol only if its own build defined it.
- **With a program that is given as its assembly, `--configuration` is an error**: the C# is built already, and the configuration is chosen where it is built, or by giving `publish` the project.
- **When the build fails, the run ends there** with what `dotnet` wrote (the errors of the C# compiler, a package that was not found) and exit code 1; nothing is compiled.
- **A project with several target frameworks** (`TargetFrameworks` with more than one entry) builds an assembly for each, and `publish` does not pick one: that is an error which lists them. Build such a project for one framework (`dotnet build -c Release -f net10.0`) and give `publish` the assembly. (A list with one entry is that framework.)
- Only C# projects (`.csproj`) are built. A solution file (`.sln`, `.slnx`) or another kind of project file is an error that says so: build it and give `publish` the assembly.
- The references of the project (other projects, packages) are built and restored by `dotnet` as in any build, and their assemblies are found next to the program as they are for a built assembly.

### Compiler, target, platform and processor

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `-c`, `--compiler` | `msvc`, `clang`, `gcc`, `llvm`, each with or without a version (`msvc-14.29`, `clang-22`); `javac`; the compilers of the hosted platforms | C, built with the first C compiler that is installed | The compiler of the run, **which also says what is generated**. One per run. `msvc`, `clang` and `gcc` generate C and build it with that C compiler ([C target options](#c-target-options)); `llvm` generates LLVM IR and builds it with the Clang of an LLVM ([LLVM target options](#llvm-target-options)); `javac` writes class files of the JVM in a jar that `java -jar` runs ([Java target options](#java-target-options), under construction). A version names the compiler of this machine that builds ([Compiler versions](#compiler-versions)). `-c` is the short form (`il2x publish App.dll -c clang`); it is not the configuration, as it is in the commands of `dotnet`: that is `--configuration`, the configuration of the C# build of [a project](#a-c-project). |
| `--target` | `jvm-17` | with `javac`: `jvm-17`, the newest IL2X has | The runtime the program is for, where the compiler has one apart from itself: the Java of `--compiler javac`. An error with every other compiler: what a C compiler or `llvm` builds is machine code, which needs none. |
| `--target-output` | directory | `c`, `llvm` or `java`, by the compiler | Output subdirectory under `--output` for what is generated. |
| `--output-type` | `exe`, `library`, `exe-source`, `library-source` | `exe` | What is written of the program: `exe` is a program that starts itself, `library` a library a host application loads. With `msvc`, `clang`, `gcc` and `llvm` it is a library of the system with the header `il2x_library.h`, with `javac` the jar without a class to start. An error for a hosted platform (`wasm-2.0`, `asmjs`, `nacl`, `pnacl`): those build executables only, and `library-source` is how a library is made for them. `exe-source` and `library-source` write the source code of either and build nothing: C files, or LLVM IR with `--compiler llvm`, to build with tools of your own. See [Executable or library](#executable-or-library). |
| `--output-library` | `dynamic`, `static` | `dynamic` | The kind of a library, also the kind its source is written for. An error without `--output-type library` or `library-source` and with `--compiler javac`. See [Executable or library](#executable-or-library). |
| `--platform` | `auto`, a system with its version, or a hosted platform: see [Platforms](#platforms) | `auto` | The system the program is for, with its version. The same whatever is generated. |
| `--arch` | `x64`, `x86`, `arm64`, `arm`, `riscv64`, `none` | the processor of this machine; the processor of a platform that has only one (`nacl`: `x64`, `mac-27`: `arm64`); `none` for a platform without a processor | The processor the program is for. Each platform has its processors ([Platforms](#platforms)); `none` is the value of a platform that has none (`wasm-2.0`, `asmjs`, `pnacl`) and an error with every other one. |

The options mean the same whatever is generated: `--compiler` is what generates and builds, `--platform` the system, `--arch` the processor. A combination that does not exist is an error before anything is compiled, and the message names what does not fit:

```text
error: There is no win-11 for x86: the processors of the platform are x64, arm64 (--arch)
error: The compiler msvc builds for Windows, not for linux-standard-7
error: The platform wasm-2.0 is built with its own compiler (emcc), not with clang
error: The platform wasm-2.0 has no processor: --arch is none with it, or left out
error: --target names the runtime of a program whose compiler has one apart from itself: the JVM of --compiler javac (jvm-17). It cannot be used with --compiler llvm: what a C compiler or llvm builds runs without one
```

#### Compiler versions

A version behind the name of the compiler names the compiler of this machine that builds: one to three numbers, and **the newest installed compiler whose own version begins with them is taken**. Without a version it is the newest one that builds for the platform.

| `--compiler` | Builds with |
|--------------|-------------|
| `msvc` | the newest Visual C++ of the machine that builds for the platform |
| `msvc-14` | the newest Visual C++ 14 that builds for the platform |
| `msvc-14.29` | the newest Visual C++ 14.29 |
| `msvc-14.29.30133` | that one |
| `clang`, `clang-22`, `clang-22.1.3` | the newest Clang, the newest Clang 22, Clang 22.1.3 |
| `gcc`, `gcc-16`, `gcc-16.2` | the newest GCC, the newest GCC 16, the newest GCC 16.2 |
| `llvm`, `llvm-22` | LLVM IR, built by the newest Clang, by the newest Clang 22 |

- **The versions are read from what is installed, not from a list**, so a compiler that an update brings is found under its new version. The version of a compiler is the one it reports itself: Visual C++ the name of its folder in `VC\Tools\MSVC` of a Visual Studio (14.16 is of Visual Studio 2017, 14.29 of 2019, 14.44 of 2022, 14.5x of 2026), Clang what `clang --version` says, GCC what `gcc -dumpfullversion` says. The Clang of Xcode reports the number Apple gives it (17 for Xcode 26), and that is the number to write there, for `clang-17` and for `llvm-17`.
- **Where the compilers are looked for.** Visual C++, and Clang on Windows: in every Visual Studio installation (any edition, the Build Tools too); `clang` without a version is the Clang of the newest Visual Studio. Clang and GCC on Linux and macOS: every `clang`, `clang-<version>`, `gcc` and `gcc-<version>` in the directories of the `PATH`, of which a name without a version takes the newest (a `PATH` with one such compiler has that one), and for another processor `<triple>-gcc` and `<triple>-gcc-<version>` ([Building for another processor](#building-for-another-processor)). A compiler that is named by its file (`--gcc`, `--clang` or their environment variables, [Tool locations](#tool-locations)) is the only one tried, and with a version it has to be of that version.
- **A machine without a compiler of the version is an error that lists what it has:**

  ```text
  error: Cannot build with msvc: Visual C++ 14.30 (--compiler msvc-14.30) was not found: this machine has Visual C++ 14.52.37025, 14.44.35207, 14.29.30133, 14.16.27023 for x64
  error: Cannot build with clang: Clang 15 (--compiler clang-15) was not found: the Visual Studio installations of this machine have Clang 22.1.3
  ```
- **A version that is too new for the platform is an error** ([Platforms](#platforms) has which Visual C++ builds for which Windows):

  ```text
  error: Visual C++ 14.44 is too new for win-7: the platform is built with Visual C++ up to 14.29 (Visual Studio 2019)
  ```
- `javac` takes no version: no Java compiler runs, and the Java a program is for is named by `--target`. The compilers of the hosted platforms take none either: each is the one of its SDK.

#### Platforms

A platform is a system in one of its versions. **A program uses only what that version of the system has**: which calls of the system the runtime makes is decided when the program is compiled, by the platform, and a program never looks for a newer call when it runs. It runs on the version it was built for and on every later one.

| Platform | System | Processors (`--arch`) |
|----------|--------|-----------------------|
| `win-xp` | Windows XP (for x64 that is Windows XP x64 Edition and Windows Server 2003, version 5.2; for x86 version 5.1) | `x64`, `x86` |
| `win-vista` | Windows Vista | `x64`, `x86` |
| `win-7` | Windows 7 | `x64`, `x86` |
| `win-8` | Windows 8 | `x64`, `x86` |
| `win-10` | Windows 10 | `x64`, `x86`, `arm64`, `arm` |
| `win-11` | Windows 11 | `x64`, `arm64` |
| `linux-standard-6` | Linux with a kernel 6.x | `x64`, `x86`, `arm64`, `arm`, `riscv64` |
| `linux-standard-7` | Linux with a kernel 7.x | the same |
| `mac-11`, `mac-12`, `mac-13`, `mac-14`, `mac-15`, `mac-26` | macOS of that version | `x64`, `arm64` |
| `mac-27` | macOS 27, which has no Intel Macs any more | `arm64` |
| `wasm-2.0` (`wasm`) | WebAssembly 2.0 (C only; built with Emscripten) | none: `--arch none` |
| `asmjs` | asm.js (C only; built with the fastcomp Emscripten) | none |
| `pnacl` | Portable Native Client (C only) | none |
| `nacl` | Native Client (C only) | `x64` |

- **`auto`, the default, is the system of this machine in its version**: the newest platform of the list that is not newer than the system and has the processor of the build. On Windows 11 that is `win-11`, on Windows 10 `win-10`, on a Linux with kernel 6.6 `linux-standard-6`, on macOS 26 `mac-26`. `--platform auto` and no `--platform` are the same. A program built that way is one for this machine and for newer systems; name an older platform for a program that has to run on older ones.
- **Where the system cannot be told, `--platform` has to be named**: on a machine whose system IL2X has no platform for, on one that is older than every platform of its system (a Linux with kernel 5), and for a processor no platform of the machine has (`--arch x86` on Windows 11). The error says which it is and lists the platforms.
- **A program for a system is built on that system.** For another one the code can still be written (`--output-type exe-source`, `library-source`): `publish App.dll --platform linux-standard-7 --output-type exe-source` on Windows writes the C code of the Linux program. The hosted platforms are built wherever their SDK is.
- **Linux is counted by the major version of its kernel.** A platform is added when a test machine has that kernel, which is why the list begins at 6.
- **Of the hosted platforms `wasm` has a version**: `wasm-2.0` is WebAssembly as version 2.0 of its specification has it, and `--platform wasm-2.0` is the newest wasm, which is that one today. `asmjs`, `nacl` and `pnacl` have none.

**What a platform decides.** Every choice that depends on the system hangs off this option; none of them is a separate option.

| Platform | `IL2X_PLATFORM_*` | Version given to the C files | Oldest system that starts the program |
|----------|-------------------|-------------------------------|----------------------------------------|
| `win-xp` | `IL2X_PLATFORM_WIN_XP` | `_WIN32_WINNT=0x0502` (`0x0501` for x86) | Windows XP: subsystem version 5.02 (5.01 for x86) |
| `win-vista` | `IL2X_PLATFORM_WIN_VISTA` | `_WIN32_WINNT=0x0600` | Windows Vista: 6.00 |
| `win-7` | `IL2X_PLATFORM_WIN_7` | `_WIN32_WINNT=0x0601` | Windows 7: 6.01 |
| `win-8` | `IL2X_PLATFORM_WIN_8` | `_WIN32_WINNT=0x0602` | Windows 8: 6.02 |
| `win-10` | `IL2X_PLATFORM_WIN_10` | `_WIN32_WINNT=0x0A00`, `NTDDI_VERSION=0x0A000000` | Windows 10: 10.00 |
| `win-11` | `IL2X_PLATFORM_WIN_11` | `_WIN32_WINNT=0x0A00`, `NTDDI_VERSION=0x0A00000B` | Windows 10: 10.00 (Windows has no number of its own for 11) |
| `linux-standard-N` | `IL2X_PLATFORM_LINUX_STANDARD_N` | `IL2X_LINUX_KERNEL=N` | a kernel N.x: the program checks at its start |
| `mac-N` | `IL2X_PLATFORM_MAC_N` | `IL2X_MACOS_VERSION=N`, and `-mmacosx-version-min=N.0` | macOS N: the system refuses the program on an older one, and the program checks at its start |

- **Windows: the calls of the system.** The runtime is compiled with the version of the platform (`_WIN32_WINNT`, `WINVER`, `NTDDI_VERSION`) and takes the calls that version has. What differs between the versions today: the locks of the runtime are the critical sections of Windows on `win-xp` and `win-vista` and slim reader/writer locks from `win-7` on; its condition variables are those of Windows from `win-vista` on and events on `win-xp`; random numbers for `System.Security.Cryptography` come from `BCryptGenRandom` from `win-7` on and from `RtlGenRandom` before; the processor of the machine is asked with `IsWow64Process2` on `win-11` and with `GetNativeSystemInfo` and the registry before ([Native architecture](#native-architecture)). Nothing is looked up by name when the program runs to find out whether a newer call exists. (A function of a library the program may never use, such as a socket function of `ws2_32.dll`, is still loaded by its name at its first use; every such function is one the platform has.)
- **Windows: the version in the program file.** The linker writes the version of the platform into the program as the oldest Windows that starts it (`/SUBSYSTEM:CONSOLE,6.01`). An older Windows refuses the program with its own message ("is not a valid Win32 application").
- **Windows: the Visual C++ that builds.** A platform is built with a compiler and a C library of its time, because the newer ones no longer build for it:

  | Platforms | Visual C++ | What has to be installed |
  |-----------|------------|--------------------------|
  | `win-xp`, `win-vista` | up to 14.1x (Visual Studio 2017) | Its C++ tools. For `win-xp` also its Windows XP setup: the component "C++ Windows XP Support for VS 2017 (v141) tools" (the Windows SDK 7.1A) and a Universal CRT up to 10.0.19041 (the Windows 10 SDK 10.0.19041 or older), since a newer one imports functions Windows XP does not have. The program is then compiled with `_USING_V110_SDK71_`. |
  | `win-7`, `win-8` | up to 14.2x (Visual Studio 2019) | Its C++ tools. |
  | `win-10`, `win-11` | any | The C++ tools of a Visual Studio. |

  `--compiler msvc` is the newest Visual C++ of the machine that the platform takes, and a version names one of them (`msvc-14.16`, [Compiler versions](#compiler-versions)); a version that is newer than the platform takes is an error. With `--compiler clang` and with `--compiler llvm` the Clang is the newest one of the machine, or the one that was named, and the headers and libraries are those of the newest Visual C++ the platform takes. Any edition of Visual Studio counts, the Build Tools too, and the installations are found through the Visual Studio Installer (`vswhere`). **Where the machine has no Visual C++ that is old enough for the platform, the build is an error, with any of the three compilers**: no newer Visual C++ stands in, because its C library may need a newer Windows than the platform. `--output-type exe-source` still writes the code.

  ```text
  error: Cannot build with msvc: win-7 is built with Visual C++ up to 14.29 (Visual Studio 2019), which was not found: this machine has Visual C++ 14.52.37025 for x64
  ```
- **Linux and macOS: the check at the start.** A program started on an older kernel or macOS than its platform ends before anything of it runs, with a message and exit code 1; on macOS the linker also writes the version into the program (`-mmacosx-version-min`), so the system itself refuses it first. The messages and what else a program may notice of its platform are in [SPEC.md](SPEC.md#the-system-a-program-was-built-for). Nothing else differs between the Linux platforms and between the macOS platforms today: the runtime makes the same calls for all of them.
- The defines reach the generated code, the runtime and generated IDE projects (third-party Boehm sources keep their own defines).
- The C standard is C89 on every platform today (clang/gcc `-std=c89 -pedantic`, MSVC `/TC`). A platform that needs C99 gets it there, not through an option.

**A build with a compiler that has a known bug prints a warning and goes on.** The warning names the compiler, its version and the bug, and is printed without `--verbose`; a test run prints it once before its tests. Every known issue of a compiler in this document has such a warning (the compilers of Visual Studio 2017 and 2019, GCC 15 and 16 on x64, GCC 14 to 16 for RISC-V with the vector extension, GCC 12 and LLVM 22 with `sve`, LLVM 22 and 23 for Windows on ARM64 with `sve`). The two below are the ones a Windows platform before `win-10` meets with `--compiler msvc` in an optimized build. **Each warning is for the optimization levels that have the bug**, which were tried when the levels `0` and `1` were added, and the text of each issue says which they are:

```text
warning: The C compiler of Visual Studio 2019 (Visual C++ 14.29), which builds this program, has a known bug in optimized builds (--optimization-level 1 and 2): a comparison with a NaN that it can see when it compiles (!(x >= 1.0)) can come out wrong. --compiler clang, --compiler llvm and --optimization-level 0 do not have it (DOCS.md, Platforms).
```

**Known issue: the C compilers of Visual Studio 2017 and 2019 fold a comparison with NaN wrongly.** In an optimized build (`--optimization-level 1` or `2`, so the default) with `--compiler msvc` for `win-xp`, `win-vista`, `win-7` or `win-8`, a comparison `!(x >= 1.0)` whose `x` the compiler can see is NaN when it compiles (a constant divided by itself) is computed as false. A NaN that is only known when the program runs compares correctly, and so does a build with `--optimization-level 0`; `--optimization-level 1` has the bug like the default (`Arithmetic` was run at `0`, `1` and `2` with 14.16 and 14.29). The test `Arithmetic` fails with it at the line `!(nan >= 1) = True`. It is a bug of those compilers (14.16 and 14.29; `/fp:strict` does not change it) and not of the C that IL2X writes: one C file of six lines shows it. What avoids it: `--compiler clang` or `--compiler llvm` for the same platform, which use the headers and libraries of that Visual Studio and not its compiler, or `--optimization-level 0`. IL2X does not work around it.

**Known issue: the C compiler of Visual Studio 2019 loses a value a function wrote through an address.** In a build at `--optimization-level 2` (the default) with `--compiler msvc` for `win-7` or `win-8`, a struct that is set to zero, then given to a function by its address, and then copied, can be copied as zero: the compiler takes the zero it stored for what the struct still holds and ignores that the function wrote to it. Generated code has that shape where a method with an `out` parameter of a struct type was inlined next to the call that fills it (`(BigInteger Quotient, BigInteger Remainder) DivRem(a, b)` returns a remainder of 0; the test `BigIntegers` fails with it at that line). It is a bug of that compiler (cl 19.29.30159 of Visual C++ 14.29, at `/O2`; `/O1`, `/Od` and `/O2 /Oi-` are right, and so are the compilers of Visual Studio 2017, 2022 and 2026) and not of the C that IL2X writes: one C file of thirty lines shows it. What avoids it: `--compiler clang` or `--compiler llvm` for the same platform, or `--optimization-level 0` or `1` (`BigIntegers` passes at both with 14.29, so the warning is one of level `2` only). IL2X does not work around it.

#### Executable or library

`--output-type` says what a run writes of the program, whatever is generated. `exe`, the default, is what `publish` writes without the option: a program that starts itself. `library` is the same program as a library that a host application loads: the project is still a program with a `Main`, and the host runs it by calling the function `IL2X_Main`, which takes the place of the entry point of the executable.

| `--output-type` | What a run writes | `wasm-2.0`, `asmjs`, `nacl`, `pnacl` | `--compiler javac` |
|---|---|---|---|
| `exe` (the default) | a built program | yes | yes, a jar that starts |
| `library` | a built library | no: an error | yes, a jar without a class to start |
| `exe-source` | the source code of the program, and nothing built | yes | no: an error |
| `library-source` | the source code of the library, with `IL2X_Main`, `IL2X_Shutdown`, the exported methods and `il2x_library.h`, and nothing built | yes, in the static form | no: an error |

`exe-source` and `library-source` write the code and `il2x_build_settings.txt`, a text file that says how that code is built: [The source code and its build settings](#the-source-code-and-its-build-settings).

**What a host has of a library is the same whatever is generated:**

- `IL2X_Main` runs the program: the module initializers, `Main`, and the wait for its foreground threads. It returns what `Main` returned.
- `IL2X_Shutdown` asks the program to end. It only makes `Environment.HasShutdownStarted` true; the program looks at that and returns from `Main`.
- The methods the program exports with `[UnmanagedCallersOnly(EntryPoint = "name")]`, which the host calls under those names while `Main` runs, from any of its threads.

In a library of the C and LLVM targets these are functions of C: the header `il2x_library.h` declares the first two (and `IL2X_MainW` on Windows), and the host declares the exported methods itself. In a library of the Java target they are public static methods of the class `IL2X.Main`. Nothing of the runtime is different because a host runs the program, and what ends the program ends the host, since it ends the process: [SPEC.md](SPEC.md#programs-built-as-a-library).

A library is for Windows, Linux and macOS and for the Java target: the C target writes one with `msvc`, `clang` and `gcc`, dynamic and static ([A library of the C target](#a-library-of-the-c-target)); the LLVM target, for Windows, Linux and macOS, dynamic and static ([A library of the LLVM target](#a-library-of-the-llvm-target)); and the Java target, as a jar ([A library of the Java target](#a-library-of-the-java-target)). **The hosted platforms (`wasm-2.0`, `asmjs`, `nacl`, `pnacl`) build executables only**: `--output-type library` is an error there. The source code of a library is written for them all the same (`--output-type library-source`), in the static form, which a host application of the platform is compiled and linked with; `--output-library dynamic` is an error there, and without `--output-library` the code is the static form.

`--output-library` names the kind of the library: `dynamic`, which the host loads when it runs, or `static`, which the host is linked with. Without the option a library is dynamic. What each kind is:

| What the program is for | `dynamic` | `static` |
|---|---|---|
| Windows (`msvc`, `clang`, `llvm`) | `.dll` with its import library | `.lib` |
| Linux (`gcc`, `clang`, `llvm`) | `.so` | `.a` |
| macOS (`clang`, `gcc`, `llvm`) | `.dylib` | `.a` |
| `wasm-2.0`, `asmjs`, `nacl`, `pnacl` | no library: `--output-type library` is an error | |
| a JVM (`javac`) | a jar without a class to start; `--output-library` is an error, since a jar is one kind | |

What does not go together is an error of the command line, before anything is compiled:

```text
error: Unknown output type 'dll' (expected exe, a program that starts itself, library, which a host application loads, or exe-source or library-source, the source code of either to build with tools of your own)
error: Unknown kind of library 'shared' (expected dynamic or static)
error: --output-type was given more than once. A run writes one output; run once for each.
error: --output-library names the kind of a library and needs --output-type library or library-source
error: --output-type library is not for the platform wasm-2.0: the hosted platforms (wasm, asmjs, nacl, pnacl) build executables only. A library is for Windows, Linux and macOS (the C compilers and --compiler llvm) and for the Java target (--compiler javac). For a hosted platform the source code of a library can be written: --output-type library-source
error: --output-library dynamic is not for the platform asmjs: the source code of a library for a hosted platform (wasm, asmjs, nacl, pnacl) is the static form, which a host application is compiled and linked with, also without --output-library
error: --output-library cannot be used with --compiler javac: a library of the Java target is a jar, which is one kind
error: --jit cannot be used with --output-type library: its package is an executable that loads the program
error: --output-type exe-source cannot be used with --compiler javac: the Java target has no separate build step, the compiler writes the jar itself (use --output-type exe)
error: --jit cannot be used with --output-type exe-source: the package is made from what the build compiles
```

`test` has neither option: a test says in its project what it is built as ([`test`](#test)).

##### The source code and its build settings

```text
il2x publish App.dll --output-type exe-source -o out
il2x publish App.dll --output-type library-source --platform wasm-2.0 --arch none -o out
il2x publish App.dll --output-type library-source --output-library static --platform linux-standard-7 --compiler clang -o out
```

`exe-source` and `library-source` write the source code of the program, or of the library, and build nothing: the C files with the files of the runtime the program needs, or the modules of LLVM IR with `--compiler llvm`, in `out/c/src` or `out/llvm/src`, to build with tools of your own. The code is the one for the platform and the compiler of the run (a hosted platform gets different code than a system of a machine, and each compiler its own where it matters), and the tools of neither need to be installed: these two values are the way to get the code of a program for another system than the one of this machine. Without `--compiler` the C code is the one for no compiler in particular. `library-source` writes the source with `IL2X_Main`, `IL2X_Shutdown`, the exported methods and the header `il2x_library.h`, for the kind `--output-library` names (dynamic without it). Both are errors with `--compiler javac`, which writes the jar itself and has no step in between.

**With the code a run writes `il2x_build_settings.txt` into the same folder** (C, and LLVM IR with `--compiler llvm`): a text file that says how a build of IL2X compiles and links that code. It names what the code was generated for (platform, processor, compiler, optimization level, collector, whether the program can start threads, the kind of output), the files to compile and the include directories, the definitions, and for each compiler the command lines of a build: the compile of the C files, the link or the archive, what a host application links behind a static library, the third party code of `--gc boehm` with its own definitions, and what a build takes from the machine it runs on (the Visual C++ of the platform, the SDK of a hosted platform), which the file can only name. For a library it lists the names the library shows its host. File names in it are relative to the folder of the code, and `<3rdParty>` stands for the folder `3rdParty` of IL2X. The file is for people, to read and to copy from into a build of their own: IL2X never reads it. Its command lines are put together by the same code a build runs its tools with, so they are what a build of that IL2X does. Without `--compiler` the code is for every C compiler of the platform, and the file describes each (`msvc` and `clang` for Windows, `gcc` and `clang` for Linux, `clang` and `gcc` for macOS). For `asmjs` the folder also has `il2x_random_emscripten.js`, the JavaScript library the link of such a program names. With `--compiler llvm` the file has the two compile commands of Clang, one for the C files of the runtime and one for the modules of IR, the link, and the target triple the code is for; for a dynamic library it has the list of names the linker is given (a `.def` file for Windows, a version script for Linux, a list of exported symbols for macOS). Such code is the newest form of the IR, which LLVM 19 and newer read: a build of IL2X writes the form of the Clang of its machine, and a run that only writes code asks no Clang.

This is the file of the test `LibraryLoaded`, written on a Windows PC with `--output-type library-source --platform linux-standard-7 --compiler clang`:

```text
IL2X build settings
===================
How the code in this folder is built: what a build of IL2X compiles and links it with.
This file is for people to read and to copy from. IL2X does not read it.
File names are relative to this folder. A name in <...> stands for what its line says.

Generated for
-------------
Program:        LibraryLoaded
Output:         a dynamic library, which a host application loads (--output-type library-source --output-library dynamic)
Platform:       linux-standard-7
Processor:      x64
Compiler:       clang
Optimization:   level 2
C standard:     C89
SIMD level:     none
Collector:      PortableGC, roots by a scan of the stacks
Threads:        yes: the program can start threads, or is a library whose exported methods a host may call from several
Layout:         a C file and its headers for each type, and the files of the runtime

Files
-----
Compile every .c file of this folder (57 files).
The include directories (in the command lines below):
  .
il2x_library.h is the header a host application includes.

Definitions
-----------
Every C file is compiled with these (they are part of the command lines below):
  IL2X_PLATFORM_LINUX_STANDARD_7
  IL2X_LINUX_KERNEL=7
  IL2X_TARGET_ARCH_X64
  IL2X_THREADS
  IL2X_THREAD_STATICS
  IL2X_PORTABLE_GC
  IL2X_GC_CONSERVATIVE

What the library shows a host application
-----------------------------------------
  IL2X_Main
  IL2X_Shutdown
  loaded_add
  loaded_count
  loaded_mine
  loaded_build
  il2x_thread_detach
il2x_library.h declares IL2X_Main and IL2X_Shutdown. A host application declares an exported method itself, from the signature of the method.
The code marks these names itself (__declspec(dllexport) on Windows, visibility("default") elsewhere) and is compiled with every other name hidden, so no list is given to a linker.

Build with clang
----------------
Compile each C file (several in one command work too; the object files are <file>.o):
  clang -c -std=c89 -pedantic -Wall -O2 -DNDEBUG -fno-strict-aliasing -ffp-contract=off -fvisibility=hidden -fPIC -pthread -I"." -DIL2X_PLATFORM_LINUX_STANDARD_7 -DIL2X_LINUX_KERNEL=7 -DIL2X_TARGET_ARCH_X64 -DIL2X_THREADS -DIL2X_THREAD_STATICS -DIL2X_PORTABLE_GC -DIL2X_GC_CONSERVATIVE <file>.c
Link the object files to the library:
  clang <object files> -o libLibraryLoaded.so -shared "-Wl,-soname,libLibraryLoaded.so" -Wl,-z,defs -Wl,--exclude-libs,ALL -pthread -lm -ldl
A host application links the library and nothing more for it, and finds it when it runs by a run path (-Wl,-rpath) or where the system looks for libraries.
What a build of IL2X takes from the machine it runs on:
  The compiler is the newest clang or clang-<n> on the PATH (macOS: the Clang of Xcode), or the one named with --clang.
  A Clang on a machine with another processor is told the processor, when it compiles and when it links: --target=x86_64-linux-gnu (and where the libraries of that processor are those of its GCC and no system root, the folders that GCC names: -isystem, -L, -B, -Wl,-rpath-link)
```

**The file is written for the optimization level and the debug information of the run** (`--optimization-level`, `--debug`): its line `Optimization` names the level, with `, with debug information` behind it for a run with `--debug`, and the command lines have the options of both. The code itself is the same at every level.

**The code of `exe-source` is a program**: compile every C file of the folder (or every `.ll` file, and the C files beside them) with the compile commands of the file and link the object files with its link command. The result is the program a build of IL2X writes.

**The code of `library-source` is used by a host application in one of two ways.** It builds the library with the commands of the file and links it, as it would link the library a run with `--output-type library` builds. Or it adds the files of the folder to its own build, next to its own files, with the definitions and the options of the compile command of the file, and gives its link what the file says a host links. Either way the host includes `il2x_library.h`, calls `IL2X_Main` where the program is to run and `IL2X_Shutdown` when it is to end, and declares each exported method itself from the signature of the method; everything under [A library of the C target](#a-library-of-the-c-target) about `IL2X_Main`, `IL2X_Shutdown`, exported methods and threads holds for it.

**On a hosted platform the second way is the usual one**, since IL2X builds no library there: the host application is a program of the platform (a page with its script, a `.nexe`), its build compiles the C files of the folder with its own, and its link gets the options the file names for a host (the sizes of memory and stack, `-pthread` for wasm where the code is built with threads, the JavaScript library `il2x_random_emscripten.js` for asm.js, the libraries of Native Client). The file says for each platform what the code asks of its host. Two things to know before picking that way: a host with one thread (asm.js, wasm without threads) runs the program only while `IL2X_Main` runs, so a `Main` that loops holds the page; and on asm.js a library has the thread emulation only when the code of the program itself starts threads or tasks. Both are in [SPEC.md](SPEC.md#programs-built-as-a-library).

What was built from such a file, with nothing but its commands, and run: a program and a library with a host in C for Windows with `msvc`, `clang` and `--compiler llvm`, for Linux x64 with `gcc`, `clang` and `--compiler llvm`, for macOS x64 with `clang` and `--compiler llvm`, and for `wasm-2.0` (Node), `asmjs` (Firefox), `nacl` and `pnacl` (`sel_ldr`), each with a program that starts threads and one that does not. Not built that way: code for ARM64 and RISC-V, for the Windows platforms before `win-11`, and macOS with `gcc`.

`--ide vs` goes with both values and does what it does with `exe` and `library`: it writes the Visual Studio project beside the folder of the code (`out/c/App.sln`), a program project or a library project of the kind of the run, which Visual Studio or `msbuild` builds without the settings file.

##### A library of the C target

```text
il2x publish App.dll --compiler clang --output-type library -o out
il2x publish App.dll --compiler clang --output-type library --output-library static -o out
```

Either run writes its library into `out/c/bin/<compiler>`, with the header `il2x_library.h`, which is the same for both kinds: what a host application calls of the library. The header is also in `out/c/src`, where `--output-type library-source` leaves it with the C files.

| | Windows | Linux | macOS |
|---|---|---|---|
| `dynamic` | `App.dll`, with its import library `App.lib` (and `App.pdb` in a build with `--debug`) | `libApp.so` | `libApp.dylib` |
| `static` | `App.lib` | `libApp.a` | `libApp.a` |
| `static` with `--gc boehm`, besides | `bdwgc.lib` | `libbdwgc.a` | `libbdwgc.a` |

A run writes one kind, and both kinds are written to the same directory. On Windows the import library of the dynamic kind has the name of the static library (`App.lib`): a run of one kind after a run of the other writes over it and leaves the other files of the earlier run where they are (the `.dll`, or `bdwgc.lib`).

**A dynamic library** is linked like an executable, with all it needs: the libraries of the system, the Boehm collector with `--gc boehm`, and every `--lib` and `--native-library` of the run. A host links the library and nothing more for it.

- **Only `IL2X_Main` and `IL2X_Shutdown` are visible** (and `IL2X_MainW` on Windows), and in a library with exported methods those methods and `il2x_thread_detach` (below): every other name of the program and of the runtime stays inside the library. So do the names of the static libraries that are linked in (`--native-library`), on Windows and Linux; on macOS a name such a library marks as visible is visible in the library too. With `--gc boehm` a few names more are visible, which the collector needs to be: on Linux one or two names of the linker for where the data of the library lies (`_end`, `end`, `__data_start`, by the processor), on macOS the three functions `catch_exception_raise...` the system calls.
- **Windows**: the host is linked with the import library and has the DLL next to itself when it runs, or where Windows looks for DLLs. The DLL has the static C runtime library in it, as an executable of IL2X does, so the host may use any C runtime library (`/MT` or `/MD`).
- **Linux**: the name the library is looked for by (its soname) is its file name, `libApp.so`. The host is linked with the file and finds it when it runs in a directory of its run path (`-Wl,-rpath,'$ORIGIN'` for its own directory) or where the system looks for libraries.
- **macOS**: the name of the library (its install name) is `@rpath/libApp.dylib`, so the host says with a run path where it is (`-Wl,-rpath,@loader_path` for its own directory).
- **A host may also load the library when it runs**, without being linked with it: `LoadLibrary` and `GetProcAddress` on Windows (not for `win-xp`, below), `dlopen` and `dlsym` on Linux and macOS, with the names `IL2X_Main`, `IL2X_Shutdown`, `il2x_thread_detach` and those of the exported methods. Everything else is as for a host that is linked with it: `IL2X_Main` once, usually on a thread of the host's own, the exported methods while `Main` runs and from any thread, and no unloading. This was run with a library with exported methods, from five threads of the host, with `msvc`, `clang` and `llvm` on Windows (x64 and ARM64), with `gcc`, `clang` and `llvm` on Linux (x64 and ARM64) and with `clang` and `llvm` on macOS (ARM64), with PortableGC and with the Boehm collector (the test `LibraryLoaded`).
- **A host does not unload the library** (`FreeLibrary`, `dlclose`): nothing of the runtime is written for that. Its threads, its memory and the data it keeps for each thread stay where they are.
- **`win-xp`: the host is linked with the DLL when it is built, and does not load it with `LoadLibrary`.** A program that starts threads keeps what each thread has of its own in thread-local variables of the C compiler, and Windows before Vista sets those up only for a DLL that is loaded with the process. From `win-vista` on a DLL may be loaded either way.

```text
cl host.c /I out\c\bin\msvc out\c\bin\msvc\App.lib
cc host.c -I out/c/bin/gcc out/c/bin/gcc/libApp.so -Wl,-rpath,'$ORIGIN'
cc host.c -I out/c/bin/clang out/c/bin/clang/libApp.dylib -Wl,-rpath,@loader_path
```

with `App.dll`, `libApp.so` or `libApp.dylib` copied next to the host. The run says the same in short:

```text
  msvc: C:\out\c\bin\msvc\App.dll
  its import library: C:\out\c\bin\msvc\App.lib
  its header: C:\out\c\bin\msvc\il2x_library.h
  a host application links the import library and nothing more for it, and has the library next to itself when it runs
```

**A static library** is the program and the runtime of IL2X in one archive. It cannot carry what it needs at link time, so the run says what the host has to link besides, in the order a linker wants it:

```text
  clang: /home/me/out/c/bin/clang/libApp.a
  its header: /home/me/out/c/bin/clang/il2x_library.h
  a host application links the library and, behind it: -pthread -lm -ldl
```

| The library is for | What the host links behind it |
|---|---|
| Windows (`msvc`, `clang`) | Nothing more: the library names the libraries of Windows it needs itself. The host is built with the static C runtime library, which is what `cl` and `clang` use unless they are told otherwise (`/MT`). |
| Linux (`gcc`, `clang`) | `-lm -ldl`, with `-pthread` in front in a program that starts threads or exports methods. |
| macOS (`clang`) | `-lm`, with `-pthread` in front in a program that starts threads or exports methods. |

The line also has the library of the Boehm collector (`--gc boehm`) and every `--lib` and `--native-library` of the run: a static library is not linked, so the host links them. The files of `--source` are part of the library.

**`IL2X_Main` runs the program.** The host calls it with the arguments `main` of C gets: `argv[0]` is the name of the program, the arguments of `Main` follow, and every text is UTF-8, on every system. On Windows `IL2X_MainW` is the same with texts of UTF-16.

```c
#include "il2x_library.h"

int main(void)
{
	char* arguments[] = { "App", "first", "second", 0 };
	return IL2X_Main(3, arguments);
}
```

```text
cl host.c /I out\c\bin\msvc out\c\bin\msvc\App.lib
cc host.c -I out/c/bin/clang out/c/bin/clang/libApp.a -lm -ldl
```

`IL2X_Main` starts the runtime, runs `Main`, and returns what `Main` returned when `Main` has returned and the foreground threads of the program have ended. It is called once, usually on a thread of the host's own, and nothing of the library may be called after it has returned, but for `IL2X_Shutdown`. While `Main` runs, the host may call the methods the program exports (below). What a program built this way does differently from an executable is in [SPEC.md](SPEC.md#programs-built-as-a-library).

**`IL2X_Shutdown` asks the program to end.** It takes nothing and returns nothing: from the call on `Environment.HasShutdownStarted` is true in the program, and that is all it does. The program decides how it ends: it looks at the property where it waits or loops, finishes its work and returns from `Main`, and `IL2X_Main` then returns to the host. A program that never looks is not ended. The call returns at once and waits for nothing; any thread of the host may make it, any number of times, also before `IL2X_Main` is called (`Main` then sees the request at its first look) and after it has returned. In an executable the property is always false.

```csharp
static int Main()
{
	var worker = new Thread(Work);   // a foreground thread: IL2X_Main waits for it
	worker.Start();
	while (!Environment.HasShutdownStarted) Thread.Sleep(50);
	worker.Join();                   // Work looks at the property too and returns
	return 0;
}
```

```c
#include "il2x_library.h"

/* on a thread of the host's own */
result = IL2X_Main(1, arguments);

/* on another thread, when the host wants the program to end; then it waits for the thread above */
IL2X_Shutdown();
```

**Exported methods.** In a library, a static method of the program's own assembly (the one with `Main`) that is marked `[UnmanagedCallersOnly(EntryPoint = "name")]` is a C function of exactly that name: the compiler keeps it although no code of the program calls it, and a dynamic library shows it next to `IL2X_Main` and `IL2X_Shutdown`. A method with the attribute and no `EntryPoint` is not exported, and neither is a method of another assembly. In an executable `EntryPoint` means nothing, as before, and a program with such methods is built as it always was.

**No file declares an exported method for the host.** `il2x_library.h` is for the functions every library has: `IL2X_Main`, `IL2X_MainW` on Windows, `IL2X_Shutdown`, and `il2x_thread_detach` in a library with exported methods. The host declares each exported method itself, from the signature the method has in C#:

```csharp
[UnmanagedCallersOnly(EntryPoint = "app_add")]
public static int Add(int left, int right) => left + right;

[UnmanagedCallersOnly(EntryPoint = "app_describe")]
public static unsafe int Describe(byte* buffer, int size, long number) { ... }
```

```c
/* in the host */
int app_add(int left, int right);
int app_describe(unsigned char* buffer, int size, long long number);
```

- **The type of C for each type of C#:**

  | In the method | In the host |
  |---|---|
  | `sbyte`, `short`, `int`, `long` | `signed char`, `short`, `int`, `long long` |
  | `byte`, `ushort`, `uint`, `ulong` | `unsigned char`, `unsigned short`, `unsigned int`, `unsigned long long` |
  | `bool`, `char` | `unsigned char` (0 or 1), `unsigned short` (one UTF-16 unit) |
  | `nint`, `nuint` | `ptrdiff_t`, `size_t` |
  | `float`, `double` | `float`, `double` |
  | an enum | the type of its numbers (`int` unless the enum names another) |
  | a pointer | a pointer to the type of C of what it points to; `void*` is `void*` |
  | `delegate* unmanaged[...]<...>` | a function pointer of C with those types and that calling convention |
  | a struct | a struct of the host with the same fields in the same order (next point) |

  A host written in C++ declares the functions inside `extern "C"`.
- **A struct is passed and returned by value as the platform passes a struct of C**, whatever its size. The compiler writes no declaration of the struct for the host: the host declares a struct of its own with the same fields in the same order, each with the type of the table, and the function with it. A struct that holds a reference to an object (a `string`, an array, a class) cannot be exported, which the C# compiler says before IL2X does.

  ```csharp
  public struct Size { public int Count; public double Scale; }

  [UnmanagedCallersOnly(EntryPoint = "app_grow")]
  public static Size Grow(Size size, float factor) => new Size { Count = size.Count + 1, Scale = size.Scale * factor };
  ```

  ```c
  /* in the host */
  typedef struct size { int count; double scale; } size;
  size app_grow(size value, float factor);
  ```

  A struct of the program with `[StructLayout]` (a pack size, explicit offsets) needs the same layout in the host.
- **The calling convention** is the one of `CallConvs`, and the convention of the platform without it. Only Windows on x86 has more than one: there a method without `CallConvs` is `__stdcall` and one with `CallConvCdecl` is `__cdecl`, the host writes that into its declaration (`int __stdcall app_add(int left, int right);`), and the linker decorates the name of a `__stdcall` function in a DLL (`_app_add@8`, which is the name `GetProcAddress` is asked for). Everywhere else there is one convention and nothing to write. No x86 build of a library was run.
- **A library with an exported method is built as a program with threads**, whatever its own code starts: `lock` and everything else that guards against other threads works, and the host may call the exported methods from any of its threads, also from several at once. On Linux and macOS a host of the static kind therefore links `-pthread`, as the run says.
- **A host calls an exported method only while `Main` of the program is running**: not before `IL2X_Main` has started the program and `Main` has begun, and not after `Main` has returned. Both are undefined, and nothing checks for them.
- **A thread of the host that has called the program may simply end.** What the program keeps for it (its thread static fields, its `Thread` object) then stays until the program ends. A host with many short threads calls `il2x_thread_detach()` on a thread that is done calling, when no function of the program runs on it, and the program lets go of that. It is the function of the runtime that native code inside a program has for the same ([SPEC.md](SPEC.md#threads-that-native-code-starts)); the header declares it in a library with exported methods, and a dynamic library of that kind shows it too.
- **An exception that leaves an exported method ends the program**, and with it the host: the report of an unhandled exception and exit code 255, as for every method native code calls.

**How a host knows that `Main` is running.** The runtime has no call for that, and needs none: the host passes the address of a function of its own as an argument of the program, and `Main` calls that function when the program is ready to be called. The address travels as a number in text, since the arguments of a program are texts.

```csharp
static unsafe int Main(string[] arguments)
{
	// ... set up what the exported methods use ...
	var ready = (delegate* unmanaged[Cdecl]<void>)(nint)ulong.Parse(arguments[0], CultureInfo.InvariantCulture);
	ready();
	while (!Environment.HasShutdownStarted) Thread.Sleep(50);
	return 0;
}
```

```c
#include <stdio.h>
#include "il2x_library.h"

static void IL2X_LIBRARY_CALL host_ready(void)
{
	/* called by Main, on the thread IL2X_Main was called on: wake the thread that waits (an event, a condition variable) */
}

/* the thread the host runs the program on */
static void run_program(void)
{
	char address[32];
	char* arguments[3] = { "App", address, 0 };
	sprintf(address, "%llu", (unsigned long long)(size_t)host_ready);
	IL2X_Main(2, arguments);
}

/* any other thread, once host_ready was called */
int app_add(int left, int right);   /* declared by the host, from the method */
sum = app_add(40, 2);
il2x_thread_detach();   /* when this thread is done calling and ends */
IL2X_Shutdown();        /* when the host wants the program to end; then it waits for run_program to return */
```

**The names that cannot be exported** are refused before anything is written, with errors of this form:

```text
error: [UnmanagedCallersOnly] method 'Program::Add(System.Int32,System.Int32)' cannot be exported as 'my-function': that is not a name a C function can have (letters of ASCII, digits and '_', and no digit first)
error: [UnmanagedCallersOnly] methods 'Program::First(System.Int32)' and 'Program::Second(System.Int64)' cannot both be exported as 'twice'
error: [UnmanagedCallersOnly] method 'Program::Entry(System.Int32)' cannot be exported as 'IL2X_Main': every library of IL2X has a function of that name
error: [UnmanagedCallersOnly] method 'Program::Runtime(System.Int32)' cannot be exported as 'il2x_new_object': the names that begin with 'il2x' or 'IL2X' are those of the IL2X runtime
error: [UnmanagedCallersOnly] method 'Program::Each(method*)' cannot be exported as 'app_each': its parameter 'callback' is a function pointer with the calling convention of managed code (delegate*<...>), which native code can neither make nor call
```

Refused as a name: what is no name of C, a word of the C or C++ language, `IL2X_Main`, `IL2X_MainW` and `IL2X_Shutdown`, every name that begins with `il2x` in either case (the runtime) or with `GC_` (the Boehm collector), the names C keeps for the compiler (`__...`, `_` and a capital letter), and the entry points of C (`main`, `wmain`, `WinMain`, `wWinMain`, `DllMain`). The names of the program's own code make way for an exported name. A name of the C library, or of a file given with `--source` or `--native-library`, is not known to IL2X: for such a clash the C compiler or the linker gives the error.

**What ends the program ends the host**, since it ends the process: an exception no handler takes, in `Main`, on a thread of the program or in an exported method (the report on standard error, exit code 255), and the checks at the start of every program (a processor or a version of the system it was not built for: one line on standard error, exit code 1). A host that must outlive its program runs it in a process of its own.

**What the program has to do before `Main` returns.** In an executable the end of the process ends whatever still runs. In a library the process is the host's and goes on after `IL2X_Main` has returned, so the program ends its own background work first: threads with `IsBackground`, loops started with `Task.Run`, timers. `IL2X_Main` waits for foreground threads and for nothing else, and nothing stops the others. What of the program still runs after `IL2X_Main` has returned is undefined, as a call into the library is then. And the library is not unloaded while the host runs (`FreeLibrary`, `dlclose`): nothing of the runtime is written for that.

- `--single-file` and every other option of the C target mean what they mean for an executable.
- `--ide vs` writes a project of the kind of the run: a DLL project or a static library project. Either is built with the C runtime library the project names, which is the DLL one unless that is changed: the DLL of the project then needs that runtime library on the machine it runs on, and a host that is linked with the static library of the project is built with `/MD`. The static library Visual Studio builds has the Boehm collector in it, because the project compiles those files itself.
- The data files of a program (manifest resources above the limit of `--embed-resources`) are written next to the library. The program looks for them next to the executable it runs in, which is the host.

##### A library of the LLVM target

```text
il2x publish App.dll --compiler llvm --output-type library -o out
il2x publish App.dll --compiler llvm --output-type library --output-library static -o out
```

A library of the LLVM target is to a host what a library of the C target is: the same files under the same names, the same header `il2x_library.h`, the same functions with the same meaning. Everything [A library of the C target](#a-library-of-the-c-target) says holds for it: `IL2X_Main`, `IL2X_MainW` and `IL2X_Shutdown`, exported methods and the names that are refused for them, the names a dynamic library shows, how a host is linked with either kind on each system and what it links behind a static library, `win-xp`, unloading, the data files, and what the program has to do before `Main` returns. The run writes into `out/llvm/bin`, with the header also in `out/llvm/src`, and prints the same lines. What differs:

- **A dynamic library is optimized as one program** from `--optimization-level 1` up, as an executable of the target is: the code of the program, the runtime and the bridge reach the link as LLVM IR.
- **A static library holds machine code, not LLVM IR**, so that every linker links it, whatever compiler builds the host (the linker of Visual Studio, of GCC, of Xcode). Its files are compiled one by one, at every optimization level, so what the link of an executable or of a dynamic library optimizes across files stays as it is written there: a call from a method into the runtime, into the bridge or into a method of another type is a call. Where that matters, the dynamic kind is the one to take.
- **Exceptions need the unwinder of the system on Linux and macOS**, as an executable of the target does (`libgcc_s`, the `libunwind` of macOS). A dynamic library is linked with it. A host of a static library gets it from `cc`, `gcc` or `clang`, which link it for every program, so the line of the run does not name it.
- **Only the names the header declares and the exported methods are visible in a dynamic library, on every system**: the linker is given their list. On macOS that holds for the names of a `--native-library` too, which the C target leaves visible there.
- The target has no Boehm collector, so no library of it lies next to a static library and no name of it is visible in a dynamic one.
- `--jit` is an error with a library: its package is an executable that loads the program. `--gc-roots precise` builds a library like an executable.
- The options the target does not have for an executable it does not have for a library (`--single-file`, `--ide`).

##### A library of the Java target

```text
il2x publish App.dll --compiler javac --output-type library -o out
```

A library of the Java target is the jar of the program without a class to start: `out/java/bin/App.jar`, whose manifest names no `Main-Class`. There is no header file and nothing to link. A host application is a program of Java (or of any language of the JVM) that has the jar on its class path and calls public static methods of the class `IL2X.Main` (the class `Main` of the package `IL2X`), which in a program that starts itself is the class with `main`:

```java
public static int  IL2X_Main(String[] arguments)   // runs the program; returns what Main returned
public static void IL2X_Shutdown()                 // asks the program to end
```

and one more for each exported method of the program. The run says where the jar is:

```text
java [simd none]: 1 files written to out/java
  java: out/java/bin/App.jar
  a host application has the jar on its class path and calls the public static methods of the class IL2X.Main
```

- **`IL2X_Main` does what the `main` of the jar of a program does**: it runs the module initializers and `Main` with the arguments it was given (the arguments of the program, without its name, as `java -jar` passes them; `null` is an empty array) and waits for the threads of the program that are no background threads. Then it returns what `Main` returned, or `Environment.ExitCode` for a `Main` that returns nothing, where `main` ends the JVM with that number. It is called once, and a host normally calls it on a thread of its own.
- **`IL2X_Shutdown` only sets the request `Environment.HasShutdownStarted` reads.** It runs no code of the program, and any thread may call it, any number of times, before `IL2X_Main` is called and after it has returned. The program decides how it ends, as in a library of the other targets.
- **An exported method is a static method of the program's own assembly marked `[UnmanagedCallersOnly(EntryPoint = "name")]`**, as for the other targets, and it is a public static method `name` of `IL2X.Main`, kept although no code of the program calls it. Its types are those the method has to the JVM:

| C# | Java | |
|---|---|---|
| `bool` | `boolean` | |
| `sbyte` | `byte` | |
| `byte` | `int` | 0 to 255. Of a number outside that range the low eight bits count. |
| `short` | `short` | |
| `ushort`, `char` | `char` | |
| `int`, `uint` | `int` | A `uint` is its 32 bits: 4294967295 is -1 to the host, and the program computes with it as unsigned. |
| `long`, `ulong` | `long` | A `ulong` is its 64 bits. |
| `nint`, `nuint` | `long` | A native integer has 64 bits on this target. |
| `float`, `double` | `float`, `double` | |
| an enum | the type of its numbers | |
| a struct | its class | By value, see below. |
| a pointer, a function pointer | | An error: a host of Java has none to pass. |

- **A struct is an object of the class the jar has for it**: `Shapes.Vec2` for a struct `Vec2` of the namespace `Shapes`, `Program$Pair` for a struct `Pair` nested in a class `Program`. The class is public and has a public constructor without parameters and the fields of the struct as public fields under their names, in the types of the table (but a `byte` field, which is a `byte` of Java there: `packed.C & 0xFF` is its value). The host makes one with `new`, sets its fields and passes it; the method does not keep the object and does not change it. What a method returns is an object of the host's own. A struct of structs has an object for each of them from the start (`segment.To.X = 3`). As for the other targets, a struct with a reference to an object cannot be passed.
- **The names that are refused**: one that is no name of letters of ASCII, digits and `_` (the names every target takes, so that one program is a library with each), a word of the Java language, `IL2X_Main`, `IL2X_Shutdown` and `main`, a name that begins with `il2x` in either case, and a name every class of Java has a method of (`toString`, `hashCode`, `equals`, `getClass`, `clone`, `notify`, `notifyAll`, `wait`, `finalize`). Each is an error before anything is compiled:

```text
error: [UnmanagedCallersOnly] method 'Program::Describe(System.Byte*,System.Int32)' cannot be exported as 'describe': its parameter 'buffer' is a pointer, which a program of the Java target does not have: a host of Java has no pointer to pass
error: [UnmanagedCallersOnly] method 'Program::Next()' cannot be exported as 'class': that is a word of the Java language
error: [UnmanagedCallersOnly] method 'Program::Run()' cannot be exported as 'main': the class IL2X.Main of every library has a method of that name
error: [UnmanagedCallersOnly] method 'Program::Text()' cannot be exported as 'toString': every class of Java has a method of that name
error: [UnmanagedCallersOnly] method 'Program::Init()' cannot be exported as 'il2x_init': the names that begin with 'il2x' or 'IL2X' are those of IL2X
error: [UnmanagedCallersOnly] method 'Program::Get()' cannot be exported as 'get-value': that is not a name an exported method can have (letters of ASCII, digits and '_', and no digit first)
```

- **A host calls exported methods only while `Main` runs**, as for the other targets: not before `Main` has begun and not after `IL2X_Main` has returned (`IL2X_Shutdown` is the one exception). `Main` tells the host that it runs by calling a static method of the host, which the program declares as a method of Java, the way the core library of the target declares what it calls of Java: `[NativeExtern(NativeTarget.Java, "<class>.<method>")]` on a static `extern` method, with `/` between the parts of a package (`"com/example/Host.ready"`). The class has to be on the class path when the program runs.

```csharp
using IL2X;

[NativeExtern(NativeTarget.Java, "Host.ready")]     // public static void ready() of the class Host
private static extern void Ready();

private static int Main(string[] arguments)
{
    Ready();
    while (!Environment.HasShutdownStarted) Thread.Sleep(50);
    return 0;
}

[UnmanagedCallersOnly(EntryPoint = "app_add")]
public static int Add(int left, int right) => left + right;
```

```java
public final class Host {
    private static final java.util.concurrent.CountDownLatch running = new java.util.concurrent.CountDownLatch(1);
    private static volatile int result;

    public static void ready() { running.countDown(); }             // called by Main

    public static void main(String[] arguments) throws Exception {
        Thread program = new Thread(() -> result = IL2X.Main.IL2X_Main(new String[] { "first", "second" }));
        program.start();
        running.await();                                            // Main runs: the exported methods may be called
        System.out.println(IL2X.Main.app_add(40, 2));
        IL2X.Main.IL2X_Shutdown();
        program.join();
        System.exit(result);
    }
}
```

```text
javac -cp out/java/bin/App.jar -d host Host.java
java -cp out/java/bin/App.jar:host Host          (on Windows: App.jar;host)
```

- **Every thread of the host may call an exported method, and several at once**: a program of this target is always one with threads, since the JVM has them, and `lock` is the monitor of the JVM. What the methods do to each other's data without a lock is the program's own matter.
- **What ends the program ends the JVM, and the host with it**: an exception no handler takes, in `Main`, on a thread of the program or in an exported method (the report on standard error, exit code 255), and `Environment.Exit`. [SPEC.md](SPEC.md#programs-built-as-a-library) has what a program of this target does differently as a library.
- `--output-library` is an error with `javac`: a jar is one kind. The options of a run are those of a program of the target.

### C target options

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `-c`, `--compiler` | `msvc` (`vc`, `vc++`, `cl`), `clang` or `gcc`, each with or without a version (`msvc-14.29`, `clang-22`, `gcc-16`: [Compiler versions](#compiler-versions)); for a hosted platform the name of its own compiler: `emcc` (`wasm-2.0`), `emcc-fastcomp` (`asmjs`), `nacl-clang` (`nacl`), `pnacl-clang` (`pnacl`) | first installed compiler (on Windows `msvc`, then `clang`; on macOS `clang`, then `gcc`; elsewhere `gcc`, then `clang`); for a hosted platform its own compiler | The C compiler to build with. One per run: a list, or the option given twice, is an error. A hosted platform is built with its own compiler and no other, so `--platform wasm-2.0` needs no `--compiler`; naming another compiler with it, or its compiler without it, is an error. `gcc` is not supported on Windows and is an error there (see below the table). On Windows the platform decides which Visual C++ builds ([Platforms](#platforms)). |
| `--simd-level` | one level, see below | `none` | The SIMD level of the build: the instruction sets the program is compiled for. One per run: a list, or the option given twice, is an error. |
| `--simd-vector` | `<type>=<set>[,<type>=<set>...]` | what the level gives each type | Puts single vector types on other instructions than the level gives them, below or above the level. See [`--simd-vector`](#--simd-vector). |
| `--simd-extension` | `<name>[,<name>...]` (repeatable) | none | Instruction sets on top of the level, which are in no level. See [`--simd-extension`](#--simd-extension). |
| `--no-simd` | flag | off; always on for `wasm`, `asmjs`, `nacl`, `pnacl` | Builds without intrinsics, whatever else the command line says. See [`--no-simd`](#--no-simd). |
| `--arch` | `x64` (`amd64`, `x86-64`, `x86_64`), `x86` (`i386`, `i686`, `win32`), `arm64` (`aarch64`), `arm` (`arm32`), `riscv64` (`rv64`), `none` | this machine; `none` for `wasm`, `asmjs` and `pnacl` | The processor the program is built for, one the platform has ([Platforms](#platforms)); `none` for a platform without a processor. A compiler builds for another processor than the one of this machine where it has the tools for it, see **Building for another processor** below; a compiler that does not is an error that says what is missing. Without `--compiler` the first compiler that builds for the processor is taken, and when none does, the C code is generated and not built, with a note. The program runs only on that processor, see **Native architecture** below. |
| `--gc` | `portable` (`portablegc`), `boehm`, `none` | `portable` | Garbage collector. **Boehm** is allow-listed only for PC platforms **Windows, macOS, and Linux**; `--gc boehm` on wasm, asm.js, NaCl, PNaCl, or any other C target fails at compile time naming that list. Hosted targets use PortableGC (or `none`). |
| `--gc-stress` | flag | off | PortableGC: collect on every managed allocation (`IL2X_GC_STRESS`). |
| `--gc-unsafe-per-thread` | flag | off | PortableGC: per-thread heaps without a global STW (unsafe). |
| `--optimization-level` | `0`, `1`, `2`, `3` | `2` | How far the C compiler optimizes: `-O0` to `-O3` of `clang`, `gcc` and the compilers of the hosted platforms (for `asmjs` it is also the level of the link, where the asm.js is written), and `/Od`, `/O1` and `/O2` of `msvc`. `3` is an error with `msvc`, whose highest level is the `/O2` of the default. Level `0` is also the build without `NDEBUG`, which the levels from `1` up define (the runtime of IL2X does not read it; third party code may). With `msvc` the levels from `1` up also have the linker remove what nothing uses (`/OPT:REF /OPT:ICF`). **For `asmjs` level `0` is compiled and linked with `-O1`**: its compiler writes asm.js only from that level up, so there level `0` differs from `1` only by `NDEBUG`. Levels `0` and `1` are options and are not part of the test runs. The tests are run at `2`. The whole suite passed at `3` when the option was added (GCC 16 and Clang on Linux x64, GCC 12 on Linux ARM64, Clang on macOS ARM64 and on Windows x64, and the LLVM target on Linux x64, macOS ARM64 and Windows x64; `wasm`, `nacl` and `pnacl` gave the results of level `2` when they got the level). **The C target is not tested at `3` any further**: the level is there to use, and the test runs at `3` are those of the LLVM target, where a problem of the level can be corrected in what is generated. A bug of a compiler that shows only at `3` is documented here with a warning of the build, and `3` stays allowed. |
| `--debug` | flag | off | The build writes debug information for the generated code and the runtime: `-g` with `clang`, `gcc` and the compilers of the hosted platforms, and with `msvc` `/Zi` and a `.pdb` beside the program (`/DEBUG` for the linker). Nothing else of the build changes, and it goes with every optimization level: `--debug` alone is the optimized program with debug information, and `--debug --optimization-level 0` the one a debugger steps through line by line. An error with `--compiler javac`. |
| `--single-file` | flag | off (per-type files) | Emit one `.c` file instead of headers + a `.c` per type. |
| `--ide` | `vs` (`visualstudio`) | none | Also generate IDE projects (Visual Studio). With `--output-type exe-source` or `library-source` the project is written and nothing is built. The project has a Debug and a Release configuration of its own (not optimized with debug information, and `/O2` with debug information), whatever `--optimization-level` and `--debug` of the run are. They are the configurations Visual Studio builds the C code in, and have nothing to do with `--configuration`, which is the one of the C# build. |
| `--strip-type-names` | flag | off | Leave type names out of the binary. Types then have empty names, and none is found by a name at run time (`Type.GetType`, `Assembly.GetType`). |
| `--max-identifier-length` | non-negative integer | unlimited (`0`) | Cap generated identifier length (raised to at least 24 when set below 24). |
| `--embed-resources` | bytes, `all`, `none` | `1048576` | Manifest resources up to this size are embedded; larger ones go beside the executable. |
| `--define` | `NAME[=VALUE]` (repeatable) | — | C preprocessor definition. |
| `--include-dir` | directory (repeatable) | — | Extra include directory. |
| `--source` | `.c` file (repeatable) | — | Extra C source to compile and link. |
| `--lib` | library (repeatable) | — | Extra library to link. With `msvc` and with `clang` on Windows it is named as the linker reads it: a name it looks up (`user32.lib`) or a path. With `clang` on Windows a value that begins with `-` is given to Clang as an option instead (`-luser32`). With `gcc`, with `clang` on other systems and with the hosted compilers the value goes to the compiler as it is: a file, or an option such as `-lz`. |
| `--native-library` | file (repeatable) | — | Static library that becomes part of the executable (`NativeLibrary` of .NET Native AOT). See [A native library inside the executable](#a-native-library-inside-the-executable). |

**What the collectors do when the program runs** (`GC.Collect()`, weak references, finalizers, thread static fields, and where each differs from .NET) is in [SPEC.md](SPEC.md#garbage-collection). What matters for choosing the options:

- **`--gc none` frees nothing.** No finalizer runs, every weak reference keeps its target, and `GC.Collect()` does nothing.
- **`--gc boehm` is for Windows, macOS and Linux.** The hosted platforms use PortableGC (or `none`).
- **How PortableGC finds the references on a stack is not an option.** `wasm` and `asmjs` use a shadow stack. Every other compiler scans the stack conservatively, and there, and with BoehmGC always, a stale value on a stack can keep an object alive for longer than in .NET: its finalizer runs later and a weak reference keeps its target for longer. There is no `--portable-gc-rooting` / `--verify-gc-rooting` on publish.
- **A program only carries what it can use.** Weak references, finalizers, thread static fields and threads are compiled into a program that can reach them, and cost nothing in one that cannot.

**What a program for a hosted platform cannot do.** A program for `wasm`, `asmjs`, `nacl` or `pnacl` cannot load native libraries when it runs ([direct P/Invoke](#the-hosted-targets) only), has no sockets and no HTTP, cannot start processes or open named pipes and serial ports, uses no SIMD instructions, and is collected by PortableGC. The table of what each target has is in [SPEC.md](SPEC.md#targets).

**`gcc` is not supported on Windows.** Naming it there is an error before anything is compiled:

```text
error: gcc is not supported on Windows. Use --compiler msvc or --compiler clang.
```

Microsoft's Windows toolchains do not include GCC, and a program built by a GCC for Windows (MinGW-w64) does not behave like an MSVC or Clang build of the same code. The case that showed it: BoehmGC built by GCC for Windows can stop a program that starts threads for ever during a collection, because it has no `__try` there and calls the C runtime's `signal()` while every other thread is suspended. The hosted compilers (`wasm`, `asmjs`, `nacl`, `pnacl`) are not affected, whatever their own compiler is based on.

**Known issue: GCC 15 and 16 on x64 compile one kind of vector loop wrongly.** A build with `--compiler gcc` for x64 at the default SIMD level (`none`, which is SSE2 for the C compiler) can count wrongly in a loop over `Vector<int>` or `Vector512<int>` values: the test `Vectors` prints `negative 526` where 521 is right. It is a bug of GCC's code generator for x86 and not of the C that IL2X writes: the loop fails the same way as one C file without anything of IL2X, and it is right with `-O0`, `-O1` and `-O3`, so the warning is one of the default level only: `Vectors` passes with `--optimization-level 0`, `1` and `3` (GCC 16.2.1). Seen with GCC 16.2.1 (Fedora, openSUSE, Arch) and GCC 15.2.0 (Ubuntu); GCC 14.2.0 (Debian 13) compiles the same C correctly. What avoids it: `--compiler clang`, or a build for SSE4.1 or later (`--simd-level x86-64-v2` and up), which does not start on a processor below that level. IL2X passes GCC no option to work around it, and a build that can meet it prints a warning. A test run with such a GCC reports `Vectors` as a known compiler bug and not as a failure (`KNOWN` in place of `FAIL`, and a count of its own in the summary), as long as that one line is all that differs; when GCC is fixed, the test simply passes. With `--optimization-level 3` the test passes (GCC 16.2.1), which is no promise that a level 3 build cannot meet the bug elsewhere. Other processors (ARM64, RISC-V) are not affected.

#### Native architecture

An app runs only on the exact CPU architecture it was built for. Desktop binaries emit `IL2X_TARGET_ARCH_*`, and `il2x_runtime_init` compares it, before GC init, with the OS **native** architecture. A mismatch prints to stderr and exits `1`; there is no emulation path, so a 32-bit build on a 64-bit OS and an x64 build on ARM64 (even under emulation) both fail:

```text
IL2X: app is x86 but OS native architecture is x64; native architecture required
```

| OS | Native architecture from | Verified |
|----|--------------------------|----------|
| Windows | `win-11`: the native machine of `IsWow64Process2`. Every older platform: `GetNativeSystemInfo`, which sees an x86 program on x64 Windows, and the processor the system names in its registry (`PROCESSOR_ARCHITECTURE` under `HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Environment`), which says `ARM64` where the system tells an emulated x64 program that the machine is x64. Which of the two a program uses is decided by its platform when it is compiled, never when it runs | x64 and ARM64 run; an x86 build on x64 Windows and an x64 build on Windows ARM64 exit 1 with the message above |
| Linux | `uname` machine (kernel architecture, so 32-bit on a 64-bit kernel fails) | x64, ARM64 and RISC-V run; a RISC-V build started with `qemu-riscv64-static` on x64 exits 1 with the message below |
| macOS | `uname` machine, corrected to `arm64` when `sysctl.proc_translated` is 1 (Rosetta) | x64 and ARM64 run; the refusal under Rosetta not yet seen (on a Mac without Rosetta the system itself does not start an x64 build: `Bad CPU type in executable`) |
| other / hosted | no check: hosted guests (wasm, asm.js, NaCl, PNaCl) are native to their VM or sandbox | — |

Unknown native machines count as a mismatch. A desktop program always has the check and nothing turns it off: it goes by the processor the C compiler builds for, and a build that defines `IL2X_SKIP_NATIVE_ARCH_CHECK` (a name older versions gave the hosted compilers) does not compile. On Linux a program that was started by QEMU's user mode emulator (`qemu-riscv64`, `qemu-aarch64-static`, ...) ends the same way, with `IL2X: app is riscv64 but runs in the emulator qemu-riscv64-static; native architecture required`: there `uname` gives the architecture of the program, so the check reads the name of the process, which is the emulator's. Emulation that a program cannot see from inside (a whole machine in QEMU, a hypervisor that translates) is not found.

The C compiler is held to `--arch` as well: the runtime compares the processor the compiler builds for (its own macros, `_M_ARM64`, `__x86_64__`, `__riscv`, ...) with the one the program was generated for, and a build with a compiler for another processor does not compile (`IL2X: the C compiler builds for another processor architecture than the program was generated for (--arch)`). That is what keeps a program from being built for x64 by an x64 compiler on an ARM64 machine and passing the check under emulation. ARM64EC is refused the same way.

#### Building for another processor

Compiling for another processor is never blocked where this machine has a compiler for it. The program is then copied to a machine of that processor: it does not start anywhere else. What each desktop compiler builds for:

| Compiler | On | Builds for | Needs |
|----------|----|------------|-------|
| `msvc` | Windows x64, Windows ARM64 | `x64`, `x86`, `arm64`, `arm` | The C++ tools of that processor in Visual Studio (`vcvarsall.bat` with the host and the target). On Windows ARM64 the default is `arm64`, built with the ARM64 tools. |
| `clang` | Windows | `x64`, `x86`, `arm64`, `arm` | The LLVM toolset of Visual Studio (its ARM64 build on an ARM64 machine) and the MSVC libraries of that processor. Clang is given `--target=<processor>-pc-windows-msvc`. |
| `clang` | macOS | `x64`, `arm64` | Nothing more: Apple's Clang is given `-arch`. |
| `clang` | Linux | `x64`, `x86`, `arm64`, `arm`, `riscv64` | The C library and the GCC runtime of that processor: where Clang finds them itself (a system root), or the ones of the cross compiler `<triple>-gcc` on the `PATH`, whose folders Clang is then given (`/usr/<triple>/include` and `lib`, as Fedora installs them). Clang is given `--target=<triple>`. |
| `gcc` | Linux | `x64`, `x86`, `arm64`, `arm`, `riscv64` | The cross compiler `<triple>-gcc` on the `PATH` (`riscv64-linux-gnu-gcc`, `aarch64-linux-gnu-gcc`, ...), and `<triple>-ar` for static libraries. `--gcc` names another one. |

The triples are `x86_64-linux-gnu`, `i686-linux-gnu`, `aarch64-linux-gnu`, `arm-linux-gnueabihf` and `riscv64-linux-gnu`. The executable of such a build is in `c/bin/<compiler>-<processor>` (`c/bin/gcc-riscv64`), next to the one of a build for this machine. The LLVM target builds for x64 only.

The tests of another processor are built here and run there: see [`test --arch` and `--package`](#tests-for-another-machine).

#### `--simd-level` levels

One value. A level stands for the instruction sets the program is compiled for, and has those of the levels of its architecture before it. The names are those the C compilers have for the same thing: the levels of the x86-64 psABI (`-march=x86-64-v3`), and for ARM and RISC-V the architecture as `-march` takes it (`armv8-a`, `armv9-a`, `armv7-a`, `rv64gcv`). **A level has only what its specification requires of every CPU.** Anything a CPU of the level may lack is off until `--simd-extension` names it, also where a C compiler would switch it on with the name of the level.

| Level | Architecture (`--arch`) | Instruction sets (the classes whose `IsSupported` is true) | Vector types |
|---|---|---|---|
| `none` (the default) | any | none: every `IsSupported` and `IsHardwareAccelerated` is false | all run their portable code |
| `x86-64-v1` | `x64`, `x86` | `X86Base`, `Sse`, `Sse2` | `Vector128` on SSE2; `Vector<T>` has 128 bits |
| `x86-64-v2` | `x64`, `x86` | + `Sse3`, `Ssse3`, `Sse41`, `Sse42`, `Popcnt` | the same, with the SSE4 forms |
| `x86-64-v3` | `x64`, `x86` | + `Avx`, `Avx2`, `Fma`, `Bmi1`, `Bmi2`, `Lzcnt` and, of `System.Runtime.Intrinsics.Extensions.X86`, `F16c` (the psABI has F16C in this level) | `Vector256` on AVX2; `Vector<T>` has 256 bits |
| `x86-64-v4` | `x64`, `x86` | + `Avx512F`, `Avx512BW`, `Avx512CD`, `Avx512DQ` and their `VL` classes | `Vector512` on AVX-512; `Vector<T>` stays at 256 bits, as in .NET |
| `armv8-a` | `arm64` | `ArmBase`, `AdvSimd` (NEON; ARMv8.0-A, which every ARM64 CPU has) and, of `System.Runtime.Intrinsics.Extensions.Arm`, `HalfConvert` (half precision numbers as floats and back, which are instructions of ARMv8.0-A) | `Vector128` on NEON; `Vector<T>` has 128 bits; `Vector256` and `Vector512` are halves on NEON, as in .NET |
| `armv9-a` | `arm64` | + `Arm.Crc32`, `Arm.Rdm`, `Arm.Dp` and, of `System.Runtime.Intrinsics.Extensions.Arm`, `Fcma`, `Jscvt`, `Frintts` (ARMv9.0-A, which is ARMv8.5-A: what every such CPU has). **Without SVE and SVE2**, which are options of ARMv9.0-A | as `armv8-a` |
| `armv7-a` | `arm` | `ArmBase` (ARMv7-A; NEON is an option of it and the extension `neon`) | all run their portable code; with `--simd-extension neon` as `armv8-a`, with portable code where NEON of 32 bit ARM has no instruction (everything with `double`, comparisons of 64 bit integers, division, square roots, rounding) |
| `rv64gcv` | `riscv64` | none: .NET has no intrinsics classes for RISC-V, and those of IL2X are extensions | `Vector128` on the vector extension (V 1.0); `Vector<T>` has 128 bits; `Vector256` and `Vector512` are halves on it |

- The x86-64 levels are those of the x86-64 psABI, limited to what IL2X has classes for. An instruction set that is in no level, such as `Avx512Vbmi`, is an extension: its `IsSupported` is false unless `--simd-extension` names it (see below).
- `Vector64<T>` runs its portable code at every level, and `Vector64.IsHardwareAccelerated` is always false. That is what .NET does on x86 and x64 too; on ARM, where .NET uses the 64 bit forms of NEON, the results are the same.
- On ARM `Vector256.IsHardwareAccelerated` and `Vector512.IsHardwareAccelerated` are false, as in .NET: ARM has no instructions of those widths in these levels, and the two types run as halves on `Vector128`.
- **ARM64 has two levels.** `armv8-a` runs on every ARM64 CPU. `armv9-a` is for the CPUs of ARMv9.0-A and later (the ARMv9 cores of Arm such as the Cortex-A510, A710, A720 and X925, the Nvidia N1X, the Apple M4 and later): it does not run on older ones, such as the Apple M1 to M3 or the Snapdragon 8cx. Its six instruction sets are those ARMv8.5-A requires, which ARMv9.0-A is built on; naming one of them as an extension as well is allowed and changes nothing. What a CPU has on top of a level is an extension (`--simd-extension`), also in a build for `armv9-a`: the cryptography sets, `i8mm`, `bf16`, SVE and SVE2.
- **`armv9-a` is built without SVE and SVE2**, on every system and with every compiler. They are options of ARMv9.0-A, and a program with SVE instructions ends with an illegal instruction on a CPU without them: no CPU of Apple has SVE (the M4 and later have its streaming form only, which is something else). Clang and GCC switch both on for `-march=armv9-a` and then make SVE code of ordinary loops on their own, so IL2X compiles with `-march=armv9-a+nosve` (behind what the extensions add, because the assembler of GCC wants that order). Half precision numbers are the third thing the compilers switch on with the name, and that stays: GCC has the functions of `Frintts` only with them, no compiler makes such an instruction of code without half precision types, and IL2X has no class for them yet. `--simd-level armv9-a --simd-extension sve2` is ARMv9.0-A with SVE2, for Linux and Windows as with `armv8-a`. MSVC gets `/arch:armv9.0` and has no SVE code of its own. The functions of the LLVM target name the same features, with SVE and SVE2 taken away by name.
- **`armv7-a` has no NEON.** NEON is an option of ARMv7-A, and there are CPUs without it (NVIDIA Tegra 2): `--simd-level armv7-a` alone gives `ArmBase` and vector types on portable code, and `--simd-level armv7-a --simd-extension neon` gives `AdvSimd` and puts `Vector128` and the types that run on it on NEON. `--simd-vector vector128=neon` without the extension is an error that names it. NEON stays part of `armv8-a`: ARMv8.0-A allows a CPU without it on paper, but no system IL2X builds for runs on one.
- **Where the levels were run.** `armv8-a`: Linux (Clang, GCC), Windows (MSVC, Clang) and macOS (Clang). `armv9-a`: Linux on a Cortex-A720 (GCC 12, Clang 15 and 22, the LLVM target), Windows on the Nvidia N1X (MSVC, Clang, the LLVM target) and macOS on the Apple M6 (Apple Clang 21, the LLVM target). **`armv7-a` (32 bit ARM) is untested**, with and without `neon`: no test machine has a 32 bit ARM processor.
- **`zvl256b` is the extension for RISC-V CPUs whose vector registers have at least 256 bits** (`--simd-level rv64gcv --simd-extension zvl256b`; the name RISC-V has for it). The width of the registers is an option of the vector extension, so it is an extension and no level. With it `Vector256` runs on one register (`Vector256.IsHardwareAccelerated` is true), `Vector<T>` has 256 bits and runs on it, and `Vector512` is two `Vector256` halves: what `x86-64-v3` does on x64. `Vector128` stays as it is. `--simd-vector` takes them back one by one (`vector=rvv` for a `Vector<T>` of 128 bits, `vector256=rvv,vector=rvv` for the build without the extension). **A CPU with narrower registers does not fail on its own with such code, it computes with half of each vector**, so the program asks the CPU for the width at its start and ends with a message and exit code 1 where it is below 256 bits. The SpacemiT X60 has 256 bits (Linux does not say so in `/proc/cpuinfo`; the register `vlenb` does). Measured there with `Tests/VectorBench`: a sum of ints over `Vector<T>` takes 952 ps for each element with the extension and 1895 without it; a loop written with `Vector128` is the same in both.
- **`rv64gcv` is RV64GC with the vector extension** (V 1.0), which is what a CPU has to have for vector code at all. The profiles of RISC-V are not levels: the vector extension is an option in RVA22 and required from RVA23 on, so a CPU of either profile that has it runs such a build. The vectors have 128 bits whatever the width of the registers of the CPU (the code is right for any width from 128 bits up, and does not use more). What a program can ask is `Vector128.IsHardwareAccelerated` and `Vector.IsHardwareAccelerated`; no `IsSupported` changes. These operations of the vector types are vector code: creating a vector from one value, reading and writing memory, arithmetic, `Abs`, `Sqrt`, `Min` and `Max`, the bitwise operations, shifts, comparisons, `ExtractMostSignificantBits` and the conversions between floating point numbers and integers. Rounding (`Floor`, `Ceiling`, `Round`, `Truncate`) and `Shuffle` run their portable code. Besides that the C compiler may use the vector extension for ordinary loops of the whole program. Tested on a SpacemiT X60 (registers of 256 bits) with Clang 23 as the C compiler and with the LLVM target, built on Linux x64. Measured there with `Tests/VectorBench`, for each element against the same build without the level: the smallest and largest of floats 32 ns to 4.8, counting bytes 3.0 to 0.8, finding a byte 3.7 to 1.7, a sum of floats 6.6 to 1.9, floats to ints 17.6 to 5.3.
- **With `rv64gcv` on the C target, pointers have to be aligned**: a number read through a pointer at an address that is no multiple of its size can end the program with a bus error, and a method that is passed a field of a packed struct by reference gets a copy. See [SPEC.md](SPEC.md#pointers-and-packed-fields-on-asmjs). The LLVM target has no such limit.
- **Known issue: GCC on RISC-V reads vectors at odd addresses with instructions that need aligned ones.** A build with `--compiler gcc --simd-level rv64gcv` can end with a bus error (`SIGBUS`) where the program reads or writes a vector at an address that is no multiple of 8, for example `Vector128.LoadUnsafe(ref bytes[3])` or `vector.CopyTo(span.Slice(1))`. The vector extension lets a CPU refuse a read of numbers of 32 or 64 bits at an address that is no multiple of their size, and the SpacemiT X60 does. Clang reads the vector as bytes there, which is always allowed. GCC writes the read for 32 or 64 bit numbers, also for the C that says the address can be anything (`memcpy` into a vector type), and also with its own option that says vectors have to be aligned (`-mvector-strict-align`, on by default). It is the same for one C file without anything of IL2X. Seen with GCC 16.2.1 (the cross compiler of Fedora), GCC 15.2.0 (the one of Ubuntu) and GCC 14.2.0 (the one of Bianbu, on the CPU itself). IL2X does not work around it: the tests `Vectors` and `Unaligned` fail with GCC at this level. What avoids it: `--compiler clang` or `--compiler llvm`. GCC 13 makes no vector instructions of the vector types of C at all, so a build with it runs and is as slow as without the level. `--optimization-level 0` is right (GCC 16.2.1), and so is `--optimization-level 1`: the three tests pass at `0` and `1` on the SpacemiT X60 and fail at `2`. A build at `--optimization-level 2` or `3` with GCC 14, 15 or 16 at this level prints a warning.
- **Known issue: GCC on RISC-V joins a multiplication and an addition of `float` or `double` vectors into one instruction** (`vfmadd`), also with `-ffp-contract=off`, which IL2X passes to forbid exactly that. The joined instruction rounds once where .NET rounds twice, so a result can differ in its last bit: with `--compiler gcc --simd-level rv64gcv` the test `Numerics` prints `3F59999A` where `3F599999` is right for an element of a product of two `Matrix3x2`. It happens where GCC makes vector instructions of ordinary `float` code on its own, and it is the same for one C file without anything of IL2X. Seen with GCC 16.2.1, 15.2.0 and 14.2.0 (which differs in one more line of that test); Clang keeps the two operations apart. IL2X does not work around it. **For `rv64gcv` use Clang or the LLVM target**: with them the whole test suite passes on the SpacemiT X60, with GCC 207 of 210 tests do. `--optimization-level 0` is right here too, as is `--optimization-level 1`, and a build at level `2` or `3` prints a warning for this as well.
- Anything else is an error that lists the levels: a name that is no level, a level of another architecture (`armv8-a` with `--arch x64`), a list (`baseline`, `native`, single instruction sets such as `sse2` or `avx2`, extras with `+`).
- `IsSupported` and `IsHardwareAccelerated` are compile-time constants of the build, and the code behind a check that is false is not compiled.
- **A build with a level needs a CPU that has the level.** Nothing checks this, not at launch either: on a CPU that lacks it the program ends with an illegal instruction. (The check of the CPU architecture at launch, see above, is a different one and stays.)
- One publish makes one build, for one level. To cover CPUs of several kinds, publish once for each level, each with its own `--output`.

Without `--simd-level` the program uses no intrinsics and runs on any CPU of the architecture. A level other than `none` is only used when it is named.

#### `--simd-vector`

`--simd-vector <type>=<set>[,<type>=<set>...]` puts single vector types on other instructions than the level gives them. The types are `vector64`, `vector128`, `vector256`, `vector512` and `vector` (`Vector<T>`). The option may be given more than once; a type named twice is an error.

| Set | What the type runs on | Types that take it | Level it needs |
|---|---|---|---|
| `software` | portable code, element by element | all | none |
| `sse2` | 128 bit instructions of `x86-64-v1` (SSE and SSE2), and none above them | `vector128`, `vector256`, `vector512`, `vector` (128 bits) | `x86-64-v1` |
| `sse4.2` | 128 bit instructions up to `x86-64-v2` (SSE2 with the forms SSE3, SSSE3, SSE4.1 and SSE4.2 add) | `vector128`, `vector256`, `vector512`, `vector` (128 bits) | `x86-64-v2` |
| `avx2` | 256 bit instructions | `vector256`, `vector512`, `vector` (256 bits) | `x86-64-v3` |
| `avx512` | 512 bit instructions | `vector512` | `x86-64-v4` |
| `neon` | 128 bit instructions of ARM | `vector128`, `vector256`, `vector512`, `vector` (128 bits) | `armv8-a`; `armv7-a` with `--simd-extension neon` |
| `rvv` | the vector extension of RISC-V, on 128 bits | `vector128`, `vector256`, `vector512`, `vector` (128 bits) | `rv64gcv` |
| `rvv256` | the vector extension of RISC-V, on 256 bits | `vector256`, `vector512`, `vector` (256 bits) | `rv64gcv` with `--simd-extension zvl256b` |

- **A type that is not named keeps what the level gives it:** the instructions of its own width when the level has them, and otherwise it runs on the next narrower type (`Vector512` as two `Vector256` halves, `Vector256` as two `Vector128` halves, `Vector<T>` with 128 bits as `Vector128`). A choice changes the type it names and the types that run on it, nothing else.
- **A set above the level raises the whole build.** The program is then built for the lowest level that has every set named, the *build level*, and `publish` prints it. The C compiler gets the flags of the build level for the whole program, and the intrinsics classes report it (`Avx2.IsSupported` is true). **The CPU has to have the build level**: nothing checks that, and on a CPU without it the program ends with an illegal instruction.
- **A set below the level takes instructions away from that type only.** Its `IsHardwareAccelerated` turns false and its operations take their other path, while the intrinsics classes still report the level for code that calls them directly.
- **The 128 bit instructions of x86 have two sets.** A level gives `Vector128` the wider one its build level has: `sse2` in a build for `x86-64-v1`, `sse4.2` from `x86-64-v2` on. Naming `sse2` in a build for more keeps `Vector128`, and the types that run on it, to the instructions of `x86-64-v1`.
- `none` is a level like the others, the one with nothing on, and it is the default: choices given without `--simd-level` add to it. With only `software` choices the build is the default one.

```text
il2x publish App.dll --simd-vector vector128=sse2                                              the same build as --simd-level x86-64-v1
il2x publish App.dll --simd-vector vector256=avx2                                              build level x86-64-v3; Vector256 on AVX2, Vector128 and Vector<T> portable code
il2x publish App.dll --simd-level x86-64-v1 --simd-vector vector256=avx2                       build level x86-64-v3; Vector128 on SSE, Vector<T> 128 bits, Vector256 on AVX2
il2x publish App.dll --simd-level x86-64-v3 --simd-vector vector256=sse4.2,vector=sse4.2       Vector256 as two SSE halves, Vector<T> 128 bits, Avx2.IsSupported still true
il2x publish App.dll --simd-level x86-64-v3 --simd-vector vector128=sse2                       Vector128 on the instructions of SSE2 alone, Vector256 and Vector<T> on AVX2
il2x publish App.dll --simd-level x86-64-v4 --simd-vector vector512=avx2                       Vector512 as two AVX2 halves
il2x publish App.dll --simd-level x86-64-v3 --simd-vector vector128=software                   Vector128 portable code, Vector256 and Vector<T> on AVX2
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-vector vector128=software        every vector type portable code, AdvSimd.IsSupported still true
```

`publish` names the build in its last line, with the build level where it is not the level asked for:

```text
c [simd x86-64-v1+vector256=avx2, build level x86-64-v3]: 219 files written to ...
```

An error, before anything is written, is what cannot be built:

- A type or a set that does not exist, or a type named twice.
- A set of another architecture: `avx2` with `--arch arm64`, `neon` with `--arch x64`, `rvv` and `rvv256` with anything but `--arch riscv64`.
- A set there is no code for: one wider than the type (`vector128=avx2`), `vector=avx512` (`Vector<T>` has at most 256 bits), and anything but `software` for `vector64`.
- A choice the next narrower type contradicts. A type below its own width runs on the next narrower type, so it can only be on what that type is on. The message names the choice that is missing:

| Given | Error | Why |
|---|---|---|
| `--simd-level x86-64-v3 --simd-vector vector512=sse4.2` | needs `vector256=sse4.2` | `Vector512` without AVX-512 is two `Vector256` halves |
| `--simd-level x86-64-v1 --simd-vector vector256=software` | needs `vector128=software` | `Vector256` without AVX2 is two `Vector128` halves |
| `--simd-level x86-64-v1 --simd-vector vector=avx2` | needs `vector256=avx2` | `Vector<T>` with 256 bits is `Vector256` |
| `--simd-level x86-64-v3 --simd-vector vector256=sse4.2` | needs `vector=sse4.2` | the level gives `Vector<T>` 256 bits, which needs `Vector256` on AVX2 |
| `--simd-level x86-64-v1 --simd-vector vector=software` | needs `vector128=software` | `Vector<T>` with 128 bits is `Vector128` |

#### `--simd-extension`

`--simd-extension <name>[,<name>...]` adds instruction sets to the build that are in no level, because the CPUs of a level have them or not, one by one. The option may be given more than once; a name given twice is an error.

| Extension | Architecture (`--arch`) | Class whose `IsSupported` turns true | Level it needs |
|---|---|---|---|
| `aes` | `x64`, `x86` | `X86.Aes` (AES-NI: the rounds of AES and the step of its key expansion) | `x86-64-v1` |
| `pclmulqdq` | `x64`, `x86` | `Pclmulqdq` (products of polynomials of 64 bits; not its classes `V256` and `V512`, which are `vpclmulqdq`) | `x86-64-v1` |
| `gfni` | `x64`, `x86` | `Gfni` (arithmetic in the field of AES, and products of bytes with matrices of bits); `Gfni.V256` in a build for `x86-64-v3`, `Gfni.V512` in one for `x86-64-v4` | `x86-64-v2` |
| `avxvnni` | `x64`, `x86` | `AvxVnni` (products of bytes or of 16 bit numbers added up into 32 bit numbers; not its class `V512`, which is `avx512vnni`) | `x86-64-v3` |
| `vpclmulqdq` | `x64`, `x86` | `Pclmulqdq.V256` (one product of polynomials for each 128 bits), and `Pclmulqdq` itself; `Pclmulqdq.V512` in a build for `x86-64-v4` | `x86-64-v3` |
| `avx512vbmi` | `x64`, `x86` | `Avx512Vbmi` (AVX-512 VBMI: permutations of bytes) | `x86-64-v4` |
| `avx512vbmi2` | `x64`, `x86` | `Avx512Vbmi2` (AVX-512 VBMI2: compress and expand of bytes and of 16 bit numbers), and `Avx512Vbmi` itself | `x86-64-v4` |
| `avx512vnni` | `x64`, `x86` | `AvxVnni.V512` (AVX-512 VNNI: the sums of products of `AvxVnni` on 512 bit vectors) | `x86-64-v4` |
| `avxvnniint8` | `x64`, `x86` | `AvxVnniInt8` (AVX-VNNI-INT8: the sums of products of bytes for the signs `AvxVnni` does not have; not its class `V512`, which no build has) | `x86-64-v3` |
| `avxvnniint16` | `x64`, `x86` | `AvxVnniInt16` (AVX-VNNI-INT16: the same for 16 bit numbers with an unsigned side; not its class `V512`) | `x86-64-v3` |
| `serialize` | `x64`, `x86` | `X86Serialize` (SERIALIZE: one instruction that lets everything before it finish) | `x86-64-v1` |
| `sha` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Sha` (the SHA instructions: the rounds and the message words of SHA-1 and SHA-256) | `x86-64-v1` |
| `vaes` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Vaes` (a round of AES on every 128 bits of a 256 bit vector), and `Aes`; `Vaes.V512` in a build for `x86-64-v4` | `x86-64-v3` |
| `avxifma` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.AvxIfma` (AVX-IFMA: products of numbers of 52 bits added to numbers of 64 bits, on 128 and 256 bit vectors) | `x86-64-v3` |
| `avxneconvert` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.AvxNeConvert` (AVX-NE-CONVERT: half precision and BFloat16 numbers in memory as floats, and floats as BFloat16) | `x86-64-v3` |
| `sha512` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Sha512` (the SHA-512 instructions: two rounds and the message words) | `x86-64-v3` |
| `sm3` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Sm3` (the SM3 instructions: two rounds and the message words) | `x86-64-v3` |
| `sm4` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Sm4` (the SM4 instructions: four rounds and four round keys, on every 128 bits) | `x86-64-v3` |
| `avx512ifma` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Avx512Ifma` and its class `VL` (AVX-512 IFMA: products of numbers of 52 bits added to numbers of 64 bits) | `x86-64-v4` |
| `avx512bitalg` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Avx512Bitalg` and its class `VL` (AVX-512 BITALG: the bits set in bytes and in 16 bit numbers, and bits picked out of 64 bit numbers) | `x86-64-v4` |
| `avx512vpopcntdq` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Avx512Vpopcntdq` and its class `VL` (the bits set in 32 and in 64 bit numbers) | `x86-64-v4` |
| `avx512vp2intersect` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Avx512Vp2intersect` and its class `VL` (which elements of two vectors the other one has too) | `x86-64-v4` |
| `avx512bf16` | `x64`, `x86` | `System.Runtime.Intrinsics.Extensions.X86.Avx512Bf16` and its class `VL` (AVX-512 BF16: floats as BFloat16 numbers, and sums of products of BFloat16 numbers) | `x86-64-v4` |
| `neon` | `arm` | `AdvSimd` (NEON, an option of ARMv7-A), and `Vector128` and the types that run on it on NEON | `armv7-a` |
| `aes` | `arm64` | `Arm.Aes` (AES rounds, and PMULL: products of polynomials of 64 bits) | `armv8-a` |
| `crc32` | `arm64` | `Arm.Crc32` (CRC-32 and CRC-32C) | `armv8-a` |
| `dp` | `arm64` | `Arm.Dp` (dot products of bytes: SDOT and UDOT) | `armv8-a` |
| `sha` | `arm64` | `Arm.Sha1` and `Arm.Sha256` (a CPU has both or none) | `armv8-a` |
| `rdm` | `arm64` | `Arm.Rdm` (ARMv8.1: twice a product, rounded, its high half added to or subtracted from a number, saturating: SQRDMLAH and SQRDMLSH) | `armv8-a` |
| `sha3` | `arm64` | `Arm.Sha3` (ARMv8.2: EOR3, BCAX, RAX1 and XAR, the steps of SHA-3 on 128 bit vectors) | `armv8-a` |
| `sm4` | `arm64`, not macOS | `Arm.Sm4` (ARMv8.2: rounds and round keys of the SM4 cipher) | `armv8-a` |
| `sve` | `arm64`, Linux and Windows (not `--compiler msvc`) | `Arm.Sve` (the Scalable Vector Extension with registers of 128 bits; every method of the class; [SPEC.md](SPEC.md#the-class-armsve) says what differs from .NET) | `armv8-a` |
| `sve2` | `arm64`, Linux and Windows (not `--compiler msvc`) | `Arm.Sve2` (SVE2 with registers of 128 bits; every method of the class; [SPEC.md](SPEC.md#the-classes-armsve2-armsvesha3-and-armsvesm4) says what differs from .NET), and `Arm.Sve` itself | `armv8-a` |
| `svesha3` | `arm64`, Linux and Windows (not `--compiler msvc`) | `Arm.SveSha3` (the SHA-3 instruction of SVE2: RAX1), and `Arm.Sve2` and `Arm.Sve` | `armv8-a` |
| `svesm4` | `arm64`, Linux and Windows (not `--compiler msvc`) | `Arm.SveSm4` (the SM4 instructions of SVE2: rounds and round keys), and `Arm.Sve2` and `Arm.Sve` | `armv8-a` |
| `i8mm` | `arm64` | `System.Runtime.Intrinsics.Extensions.Arm.I8mm` (ARMv8.6, an option from ARMv8.2 on: sums of products of unsigned with signed bytes, USDOT and SUDOT, and the products of two matrices of bytes, SMMLA, UMMLA and USMMLA) | `armv8-a` |
| `bf16` | `arm64`, not `--compiler msvc` | `System.Runtime.Intrinsics.Extensions.Arm.Bf16` (ARMv8.6, an option from ARMv8.2 on: numbers in the BFloat16 format, the upper half of a `float`: sums of products, a product of matrices, conversions) | `armv8-a` |
| `fcma` | `arm64` | `System.Runtime.Intrinsics.Extensions.Arm.Fcma` (ARMv8.3: complex numbers as pairs of floating point numbers, FCADD and FCMLA) | `armv8-a` |
| `jscvt` | `arm64` | `System.Runtime.Intrinsics.Extensions.Arm.Jscvt` (ARMv8.3: a `double` to an `int` as JavaScript does it, FJCVTZS) | `armv8-a` |
| `frintts` | `arm64` | `System.Runtime.Intrinsics.Extensions.Arm.Frintts` (ARMv8.5: rounding to a whole number that fits an integer of 32 or 64 bits, FRINT32X, FRINT32Z, FRINT64X and FRINT64Z) | `armv8-a` |
| `lut` | `arm64` | `System.Runtime.Intrinsics.Extensions.Arm.Lut` (ARMv9.5, an option from ARMv9.2 on: table lookups with indices of 2 and 4 bits, LUTI2 and LUTI4) | `armv8-a` |
| `faminmax` | `arm64` | `System.Runtime.Intrinsics.Extensions.Arm.Faminmax` (ARMv9.5, an option from ARMv9.2 on: the smaller and the larger of two numbers without their signs, FAMIN and FAMAX) | `armv8-a` |
| `sveaes` | `arm64`, Linux and Windows (not `--compiler msvc`) | `System.Runtime.Intrinsics.Extensions.Arm.SveAes` (the AES instructions of SVE2: a round of encryption or decryption and the mixing of columns), and `Arm.Sve2` and `Arm.Sve` | `armv8-a` |
| `svepmull128` | `arm64`, Linux and Windows (not `--compiler msvc`) | `System.Runtime.Intrinsics.Extensions.Arm.SvePmull128` (the product of two polynomials of 64 bits on SVE registers, PMULLB and PMULLT with a result of 128 bits), and `SveAes`, `Arm.Sve2` and `Arm.Sve` | `armv8-a` |
| `svebitperm` | `arm64`, Linux and Windows (not `--compiler msvc`) | `System.Runtime.Intrinsics.Extensions.Arm.SveBitperm` (the bit permutations of SVE2: the bits of a number moved by a mask, BDEP, BEXT and BGRP), and `Arm.Sve2` and `Arm.Sve` | `armv8-a` |
| `sme2` | `arm64`, macOS and Linux (not together with an SVE extension) | `System.Runtime.Intrinsics.Extensions.Arm.Sme` (SME2, the matrix extension of ARMv9.2 in its second version: whole operations over spans that run in the streaming mode of the CPU, see below) | `armv8-a` |
| `smef64f64` | `arm64`, macOS and Linux (not together with an SVE extension) | `System.Runtime.Intrinsics.Extensions.Arm.SmeF64f64` (the outer products of double precision numbers of SME: the matrix methods of `Sme` on spans of `double`), and `Sme` | `armv8-a` |
| `fp16` | `arm64` | `System.Runtime.Intrinsics.Extensions.Arm.Fp16` (FEAT_FP16, an option from ARMv8.2 on: arithmetic, comparisons, rounding and conversions to whole numbers on half precision numbers, 8 or 4 in a vector) | `armv8-a` |
| `fp16fml` | `arm64` | `System.Runtime.Intrinsics.Extensions.Arm.Fp16Fml` (FEAT_FHM, an option from ARMv8.2 on: the product of two half precision numbers added to or subtracted from a float, FMLAL and FMLSL), and `Fp16` | `armv8-a` |
| `zba` | `riscv64` | `System.Runtime.Intrinsics.Extensions.RiscV.Zba` (a number shifted by 1 to 3 bits and added: `sh1add` to `sh3add`, `add.uw`, `slli.uw`) | `rv64gcv` |
| `zbb` | `riscv64` | `System.Runtime.Intrinsics.Extensions.RiscV.Zbb` (the basic bit manipulation: `andn`, `orn`, `xnor`, counts of bits, minimum and maximum, sign and zero extension, rotations, `orc.b`, `rev8`) | `rv64gcv` |
| `zbc` | `riscv64` | `System.Runtime.Intrinsics.Extensions.RiscV.Zbc` (the product of two polynomials of 64 bits: `clmul`, `clmulh`, `clmulr`) | `rv64gcv` |
| `zbs` | `riscv64` | `System.Runtime.Intrinsics.Extensions.RiscV.Zbs` (one bit of a number cleared, read, inverted or set: `bclr`, `bext`, `binv`, `bset`) | `rv64gcv` |
| `zvl256b` | `riscv64` | none: it says that the vector registers of the CPU have at least 256 bits, and `Vector256` and `Vector<T>` run on them (`Vector256.IsHardwareAccelerated` turns true, `Vector<T>` has 256 bits) | `rv64gcv` |

- **IL2X has classes of its own for instructions .NET has no class for**, in the namespace `System.Runtime.Intrinsics.Extensions.Arm` (the core library has them, so a program needs no reference for them). They are used like the classes of .NET: `IsSupported` is a constant of the build, and a method that is called in a build without the extension throws PlatformNotSupportedException. The seven extensions from `i8mm` on turn one each on. Two more have no name of their own, because a CPU has their instructions together with those of a class of .NET and the compilers switch each pair on with one option: `System.Runtime.Intrinsics.Extensions.Arm.Sha512` (the four instructions of SHA-512) goes by `sha3`, and `System.Runtime.Intrinsics.Extensions.Arm.Sm3` (the rounds and the message expansion of the SM3 hash) goes by `sm4`. A program that uses one of these classes still builds and runs on .NET with [the library `System.Runtime.Intrinsics.Extensions`](#the-library-systemruntimeintrinsicsextensions).
- **The same for x64**, in the namespace `System.Runtime.Intrinsics.Extensions.X86`: the twelve extensions from `sha` (x64) to `avx512bf16` turn one class each on, and `F16c` (half precision numbers as floats and back, with the rounding as an argument) is there in every build for `x86-64-v3` or more, because the psABI puts F16C into that level. The classes `Sha512`, `Sm3` and `Sm4` of this namespace are the instructions of x64 (two rounds in one instruction, round keys of SM4), not those of ARM, which have other operands: a file names one of the two namespaces, or the class with its namespace. A mask a method returns (`Avx512Bitalg.ShuffleBits`, `Avx512Vp2intersect.Intersect`, which returns two) is a vector with all bits of the true elements. A half precision or BFloat16 number is its 16 bits in a `ushort`. **The C compiler of Microsoft (14.52) compiles the two message instructions of SM3 wrongly** (it leaves the first operand of the instruction unset and drops the third vector), so with `--compiler msvc` the two methods `Sm3.MessageSchedule1` and `MessageSchedule2` are instructions of SSE2 that compute the same; the rounds are the instruction.
- **The same on SVE registers.** `sveaes`, `svepmull128` and `svebitperm` are options of a CPU with SVE2 and bring `sve2` with them, as `svesha3` and `svesm4` do. The C compilers have one option for the first two (`+sve2-aes`), and a CPU can have the AES instructions without the product of 64 bits (the Nvidia N1X has), never the other way round: so `svepmull128` turns `SveAes` on too, and `sveaes` alone is for a CPU without the product. Two classes have no name of their own: `System.Runtime.Intrinsics.Extensions.Arm.SveI8mm` and `System.Runtime.Intrinsics.Extensions.Arm.SveBf16`, the instructions of `I8mm` and `Bf16` on SVE registers, are on in a build with `sve` (or anything that brings it) and with `i8mm` or `bf16`, because a CPU with both has them and the compilers have them with the two options. The methods of these five classes take `Vector<T>`, as those of `Arm.Sve` do. **Which CPUs have them:** the Cortex-A720 has all, the N1X all but `svepmull128`; no CPU of Apple or Qualcomm has SVE. On Linux `/proc/cpuinfo` names them `sveaes`, `svepmull`, `svebitperm`, `svei8mm` and `svebf16`.
- **SME2 is the one extension whose class is not instructions.** `sme2` turns on `System.Runtime.Intrinsics.Extensions.Arm.Sme`, and `smef64f64` also `SmeF64f64`. The instructions of SME run in the streaming mode of the CPU, which has vector registers of its own width (512 bits on the CPUs of Apple; `Sme.StreamingVectorBits` asks the CPU) and an array of its own, ZA, and in which a CPU of Apple has none of the NEON instructions the rest of a program is made of. No code of a program can run between two such instructions, so a method of the class is a whole operation over spans that enters the mode, works and leaves it: `MatrixMultiply` and `MatrixMultiplyAdd` (the product of two matrices, each row by row in its span), `AddOuterProduct` and `SubtractOuterProduct`, and `DotProduct` for `float`, `double`, `sbyte`, `byte`, `short` and `ushort` (the integer ones as a 64 bit number). The matrix methods on `double` are an option of the CPU of their own (FEAT_SME_F64F64), which is why they are in `SmeF64f64`. [`SPEC.md`](SPEC.md#the-classes-of-systemruntimeintrinsicsextensions) says what each computes, bit for bit. **What it needs:** Clang 18 or GCC 14 (`+sme2`, `+sme-f64f64`; on macOS added to the CPU Clang compiles for, `-mcpu=apple-m1+sme2+sme-f64f64`), and a CPU with SME2: the Apple M4 and later have both extensions (`sysctl hw.optional.arm.FEAT_SME2`), and so do some ARMv9.2 cores of Arm from the Cortex-X925 on, where the system keeps the ZA array (Linux 6.3 or later; `/proc/cpuinfo` names them `sme2` and `smef64f64`). A program built with one of them ends with an illegal instruction where the CPU has no SME, when the first method of the class is called. It is not for Windows, not for `--compiler msvc`, and not for a build with an SVE extension, whose registers have a width fixed at 128 bits. **Run on an Apple M6 only** (Apple Clang 21 and the LLVM target); no test machine with Linux has SME, so the Linux build was not run.
- **Half precision numbers on ARM64 are three classes** of `System.Runtime.Intrinsics.Extensions.Arm`. `HalfConvert` (four or eight half precision numbers as floats and back) is in every build for `armv8-a` or more, because its instructions are part of ARMv8.0-A: it is to ARM64 what `F16c` is to x64. `fp16` turns on `Fp16`, the arithmetic on such numbers themselves (92 methods, each on eight numbers in a `Vector128<ushort>` and on four in a `Vector64<ushort>`), and `fp16fml` turns on `Fp16Fml`, the widening products, and `Fp16` with it, since the instructions need it. Both are options of every architecture from ARMv8.2 on, ARMv9 included, so `armv9-a` has neither. The compilers have a name for each (`+fp16`, `+fp16fml`; GCC only for ARMv8.2, so a GCC build with one is a build for ARMv8.2), and the C compiler of Microsoft has their functions too. On macOS nothing is named: the first CPU of Apple has both. **Which CPUs have them:** every Apple CPU, the Cortex-A55 and A75 and everything after them, the Nvidia N1X, the Snapdragon X. On Linux `/proc/cpuinfo` names them `fphp` with `asimdhp`, and `asimdfhm`.
- **RISC-V has classes too, in `System.Runtime.Intrinsics.Extensions.RiscV`**: `Zba`, `Zbb`, `Zbc` and `Zbs`, the four bit manipulation extensions, one extension each under the name RISC-V has for it. They are instructions on the integer registers and not on vectors, but an extension needs a level, and RISC-V has the one, `rv64gcv`. A method is one instruction on a number of 64 bits (`ulong`), or the form on its lower 32 bits (`uint`: the instructions that end in `w` or `.uw`); a count or an index is taken modulo the width, as the instructions take it. Naming one of them also lets the C compiler use its instructions in the rest of the program (`-march=rv64gcv_zba_zbb`), which is what makes ordinary code faster on such a CPU: `BitOperations.PopCount`, a rotation or `Math.Max` is one instruction there. RVA22 requires `zba`, `zbb` and `zbs` and leaves `zbc` open; on Linux `/proc/cpuinfo` names all four in its `isa` line.
- **What the seven need from the compiler and the CPU.** `fcma` and `jscvt` are parts of ARMv8.3 and `frintts` is a part of ARMv8.5, and the compilers have their functions only when they compile for that architecture: such a build is one for ARMv8.3 or ARMv8.5 (`-march=armv8.5-a`), and the C compiler may use everything else of that architecture, as with `rdm`. `i8mm` and `bf16` are options a compiler has a name for (`+i8mm`, `+bf16`; GCC 12 only for ARMv8.2). `lut` and `faminmax` need Clang 20 or GCC 15: an older compiler refuses the option, and the build fails with what it says. The C compiler of Microsoft has no functions for `bf16`, `jscvt` and `frintts`: `bf16` is an error with it, and the methods of `Jscvt` and `Frintts` are C code with it that computes what the instructions compute (same results, a few instructions more). On macOS the first CPU of Apple, which Clang compiles for, has `fcma`, `jscvt` and `frintts`, so nothing is named for them; `i8mm`, `bf16`, `lut` and `faminmax` are added to that CPU by name (`-mcpu=apple-m1+i8mm+bf16`), and such a program needs a Mac that has them: an M2 or later for `i8mm` and `bf16`, an M6 for the other two.
- **Which CPUs have them:** `fcma`, `jscvt` and `frintts`: every Apple CPU, the ARMv9 cores of Arm (Cortex-A510, A710, A720, X925 and later), the Nvidia N1X. `i8mm` and `bf16`: the Apple M2 and later, the same ARMv9 cores, the N1X. `lut` and `faminmax`: the Apple M6 (no test machine with Linux or Windows has them). The instructions of `Sha512` and `Sm3`: the ARMv9 cores and the N1X have both, the Apple CPUs have those of `Sha512` only. The Snapdragon 8cx (an ARMv8.2 CPU) has none of all these. On Linux `/proc/cpuinfo` names them `i8mm`, `bf16`, `fcma`, `jscvt`, `frint`, `sha512` and `sm3`.
- **An extension changes what the intrinsics classes report and nothing else.** No vector type runs on other instructions because of it, and the size of `Vector<T>` stays. The exceptions are the extensions that are the vector instructions of their architecture, because the level does not require them: `neon` on 32 bit ARM, which puts `Vector128` on NEON (`--simd-vector` can still put it back on `software`), and `zvl256b` on RISC-V, which puts `Vector256` and `Vector<T>` on registers of 256 bits.
- **An extension of ARM64 that needs `armv8-a` is taken by a build for `armv9-a` too**, and one that `armv9-a` has already (`crc32`, `rdm`, `dp`, `fcma`, `jscvt`, `frintts`) may be named with it.
- **The same instruction on wider registers has no name of its own.** `Gfni.V256` and `Gfni.V512`, `Pclmulqdq.V512` and `Vaes.V512` are there when the extension is named and the build level has registers of that width: `--simd-level x86-64-v2 --simd-extension gfni` has `Gfni`, the same with `x86-64-v3` also `Gfni.V256`, with `x86-64-v4` all three.
- **Some extensions bring an older one with them**, because every CPU that has the newer one has the older one, and the classes of .NET say so (`Avx512Vbmi2` derives from `Avx512Vbmi`, `Pclmulqdq.V256` lies in `Pclmulqdq`, `Sve2` derives from `Sve`): `avx512vbmi2` turns `Avx512Vbmi` on, `vpclmulqdq` turns `Pclmulqdq` on, and `sve2` turns `Sve` on. `svesha3` and `svesm4` turn `Sve2` and `Sve` on: they are options of a CPU with SVE2, and the C compilers switch SVE2 on with either. Naming both is allowed.
- **`avx512vnni` and `avxvnni` are two instruction sets** with the same operations: AVX-512 VNNI came first, with the 512 bit vectors, AVX-VNNI later for CPUs without AVX-512. A CPU can have either without the other (Intel Cascade Lake and AMD Zen 4 have only `avx512vnni`, the Intel CPUs from the 12th generation on only `avxvnni`, AMD Zen 5 both), so `AvxVnni.V512.IsSupported` and `AvxVnni.IsSupported` are each true on their own here.
- **`AvxVnniInt8.V512` and `AvxVnniInt16.V512` are in no build.** The instructions of the two sets on 512 bit vectors are part of AVX10.2 and exist in no other form, and IL2X has no build with AVX10.2 (no test machine has such a CPU). `IsSupported` of the two classes is false whatever is named, and their methods throw `PlatformNotSupportedException`. The classes `Avx10v1`, `Avx10v2` and `Avx512Bmm` of .NET are not there at all.
- **`avxvnniint8` and `avxvnniint16` need a newer compiler than the rest**: Clang 16 and GCC 13 for the first, Clang 17 and GCC 14 for the second (MSVC 14.52 of Visual Studio 2026 has both; older ones were not tried). An older Clang or GCC refuses the option it is given, and the LLVM target says which LLVM the set needs before it builds anything. The same holds for `avxifma` and `avxneconvert` (Clang 16, GCC 13) and for `sha512`, `sm3` and `sm4` (Clang 17, GCC 14).
- **An extension never raises the level.** The build level (the level, or what `--simd-vector` raised it to) has to be the level the extension needs or one above it; otherwise the error names the level to ask for with `--simd-level`.
- **The CPU has to have every extension named**, besides the level. Nothing checks this, as for the level: on a CPU without it the program ends with an illegal instruction where it uses the extension. 
- **Which x64 CPUs have what:** `aes` and `pclmulqdq` are in nearly every CPU since 2010 (Intel from Westmere on, AMD from Bulldozer on), but in no level; some low-cost CPUs came without them for years. `avxvnni` is in Intel CPUs from the 12th generation on (Alder Lake) and in AMD CPUs from Zen 5 on; a CPU with AVX-512 VNNI alone (Cascade Lake, Zen 4) does not have it. `avx512vbmi` is in Intel CPUs from Ice Lake on and AMD CPUs from Zen 4 on; the first Intel CPUs with AVX-512 (Skylake-X, Cascade Lake) do not have it. `avx512vbmi2` and `gfni` came with the same CPUs (Ice Lake, Zen 4), and `gfni` is also in the Intel CPUs without AVX-512 from the 12th generation on. `vpclmulqdq` is in Intel CPUs from Ice Lake on and AMD CPUs from Zen 3 on. `avx512vnni` is in Intel CPUs from Cascade Lake on and AMD CPUs from Zen 4 on. `avxvnniint8` and `avxvnniint16` are in the Intel CPUs from Arrow Lake and Lunar Lake on (Core Ultra 200), `avxvnniint8` also in the Xeons with E-cores from Sierra Forest on, and in no AMD CPU so far. `serialize` is in the Intel CPUs from the 12th generation on (Alder Lake) and in no AMD CPU so far. `sha` is in the Intel CPUs from Ice Lake on (and in the small cores from Goldmont on) and in every AMD Ryzen. `vaes` came with Ice Lake and with Zen 3 and is also in the Intel CPUs without AVX-512 from the 12th generation on. `avx512ifma`, `avx512bitalg` and `avx512vpopcntdq` are in the Intel CPUs from Ice Lake on (`avx512ifma` from Cannon Lake) and in AMD CPUs from Zen 4 on; `avx512bf16` is in Cooper Lake, Sapphire Rapids and later Xeons and in AMD CPUs from Zen 4 on; `avx512vp2intersect` was in Tiger Lake only and is in AMD CPUs from Zen 5 on. `avxifma` and `avxneconvert` are in the Intel CPUs from Arrow Lake and Lunar Lake on (Core Ultra 200) and in the Xeons with E-cores from Sierra Forest on; `sha512`, `sm3` and `sm4` are in the Core Ultra 200 only so far; no AMD CPU has one of the five. On Linux `/proc/cpuinfo` names them `aes`, `pclmulqdq`, `gfni`, `avx_vnni`, `vpclmulqdq`, `avx512vbmi`, `avx512_vbmi2`, `avx512_vnni`, `avx_vnni_int8`, `avx_vnni_int16`, `serialize`, `sha_ni`, `vaes`, `avx512ifma`, `avx512_bitalg`, `avx512_vpopcntdq`, `avx512_vp2intersect`, `avx512_bf16`, `avx_ifma`, `avx_ne_convert`, `sha512`, `sm3` and `sm4`, and F16C `f16c`.
- **One name can be two extensions:** `aes` is AES-NI in a build for `x64` and the AES instructions of ARMv8 in a build for `arm64`. The classes differ as the instructions do (`System.Runtime.Intrinsics.X86.Aes` has a whole round in one instruction, `Arm.Aes` has its parts).
- An error, before anything is written: a name that is no extension, an extension of another architecture, and an extension whose level the build does not have.
- **Which ARM64 CPUs have what:** `aes` and `sha` are the cryptography extension of ARMv8, which nearly every CPU has but not all (the Raspberry Pi 4 does not); `crc32` is in nearly every ARMv8.0 CPU and in all from ARMv8.1 on; `dp` came with ARMv8.2 (Cortex-A55, A75 and later) and is in every CPU from ARMv8.4 on. Every Apple CPU has all four, and with `rdm` and `sha3` (next point) they are every ARM class .NET 11 itself reports as supported on a Mac (asked of .NET 11 on an M6; `Sm4`, `Sve`, `Sve2`, `SveSha3` and `SveSm4` are false there). What a newer Apple CPU has on top of that (an M6: half precision and BF16 numbers, I8MM, SHA-512, SME2 and more) has no class in .NET, so no build has it. On Linux `/proc/cpuinfo` names them `aes` and `pmull`, `sha1` and `sha2`, `crc32`, `asimddp`.
- **`rdm`, `sha3` and `sm4` came after ARMv8.0.** `rdm` is a part of ARMv8.1, so every CPU from then on has it: the Cortex-A55, A75 and everything later, every Apple CPU, the Snapdragon PCs. `sha3` and `sm4` are options of ARMv8.2: the Apple CPUs have `sha3` and not `sm4` (`--simd-extension sm4` is an error for macOS), the ARMv9 cores of Arm (Cortex-A720, X925) have both, the Snapdragon 8cx has neither. On Linux `/proc/cpuinfo` names them `asimdrdm`, `sha3` and `sm4`; Windows says of `sha3` whether it is there (`IsProcessorFeaturePresent(PF_ARM_SHA3_INSTRUCTIONS_AVAILABLE)`) and has no such answer for the other two.
- **A build with `rdm` is a build for ARMv8.1 with Clang and with the LLVM target.** Clang has these intrinsics only when it compiles for that architecture (`-march=armv8.1-a`), and it may then use the other instructions of ARMv8.1 in the C files too: CRC32 and the atomic instructions. Every CPU with `rdm` has them. `Arm.Crc32.IsSupported` still says what `--simd-extension` named. In the same way `sha3` lets Clang use the SHA-2 instructions.
- The C compiler is told about each extension, and on the LLVM target the functions of the program name it as a feature. x64: an option for each, for Clang and GCC (`-maes`, `-mpclmul`, `-mgfni`, `-mavxvnni`, `-mvpclmulqdq`, `-mavx512vbmi`, `-mavx512vbmi2`, `-mavx512vnni`, `-mavxvnniint8`, `-mavxvnniint16`, `-mserialize`, `-msha`, `-mvaes`, `-mavx512ifma`, `-mavx512bitalg`, `-mavx512vpopcntdq`, `-mavx512vp2intersect`, `-mavx512bf16`, `-mavxifma`, `-mavxneconvert`, `-msha512`, `-msm3`, `-msm4`; F16C is part of `-march=x86-64-v3`). ARM64: the extensions are parts of `-march` (`-march=armv8-a+aes+sha2+crc+dotprod` for Clang). MSVC compiles every intrinsic at any setting, and on macOS nothing is named, because the CPU Clang compiles for there has all of them: that is the M1 (`apple-m1`), whatever Mac the build runs on and also with the Clang of Xcode 27 on an M6, so a program runs on every Mac with an Apple CPU. A build for the newer CPU brings nothing so far: compiled for the M6 (`-mcpu=apple-m6`) and run on one, `Tests/VectorBench` and `Tests/GcMutatorBench` take the same time.
- **GCC on ARM64 takes two of them more broadly.** It has the AES and SHA intrinsics only together (`+crypto`), so a GCC build with `aes` or `sha` may use the other one in the C compiler too; the classes still report what was named. And GCC 12 has the intrinsics of the dot product, of SHA-3 and of SM4 only for ARMv8.2, so a GCC build with `dp`, `sha3` or `sm4` is compiled for ARMv8.2 (`-march=armv8.2-a+dotprod`): it needs such a CPU, which every CPU with these instructions is. A GCC build with `svesha3` is one for ARMv8.2 too: with that extension GCC 12 uses the EOR3 instruction of SHA-3 for ordinary vector code, which its assembler takes only for ARMv8.2. GCC's name for `rdm` is `+rdma`, and it needs no other architecture for it.
- The ARM extensions are for `arm64` only so far, not for `--arch arm`.
- **`sve` is built for registers of 128 bits, and it is for Linux and Windows.** The instructions of SVE work on registers whose width the CPU decides (128 to 2048 bits). .NET's class `Sve` works on `Vector<T>`, which is 128 bits in a build for ARM64, so the C compiler is told that width (`-march=armv8-a+sve -msve-vector-bits=128`), and the program asks Linux at its start to give it registers of that width (`prctl(PR_SVE_SET_VL)`), which a CPU with wider registers can do. So this extension is checked at the start, unlike the others: on a CPU or a system without SVE, or one that does not set the width, the program prints one line on standard error and ends with exit code 1. Windows has no call that sets the width, so a Windows program asks the CPU how wide its registers are and ends the same way where they are wider than 128 bits (and where Windows keeps no SVE registers for a program: that needs Windows 11 24H2 or later). On Windows the extension is for `--compiler clang` and `--compiler llvm`: the C compiler of Microsoft has no SVE vectors of a fixed width, and `--compiler msvc` with it is an error at publish. macOS is an error at publish too (`SVE (the SIMD extensions 'sve', 'sve2', 'svesha3' and 'svesm4') is for Linux and Windows`): no CPU of Apple has SVE outside the streaming mode of SME (tried on an M6: an SVE instruction outside that mode is an illegal instruction, and inside it the registers have 512 bits, where a build with `sve` is one for 128). The vector types stay on NEON, and the size of `Vector<T>` stays. All of this holds for `sve2`, `svesha3` and `svesm4` as well, which are builds with SVE.
- **`sve2`, `svesha3` and `svesm4`** are told to the C compiler as `+sve2`, `+sve2-sha3` and `+sve2-sm4` (`-march=armv8-a+sve+sve2 -msve-vector-bits=128`). GCC 12 and Clang 22 then also switch on the SHA-3 or SM4 instructions on NEON registers in the C compiler, which they take a CPU with the SVE2 form to have (Clang 15 does not); `Arm.Sha3.IsSupported` and `Arm.Sm4.IsSupported` still say what `--simd-extension` named. Nothing checks at the start that the CPU has SVE2 or the two options, as for the other extensions: only the width of the SVE registers is checked.
- **Which ARM64 CPUs have `sve`:** the ARMv9 cores of Arm (Cortex-A510, A710, A715, A720, X2 and later, Neoverse N2, V1 and V2) the Nvidia N1X, and the Fujitsu A64FX. No Apple CPU has it, and the Snapdragon X does not. On Linux `/proc/cpuinfo` names it `sve`.
- **Which have `sve2`, `svesha3` and `svesm4`:** SVE2 is part of ARMv9, so the ARMv9 cores of Arm and the Nvidia N1X have `sve2`; the first CPUs with SVE do not (the Fujitsu A64FX, the Neoverse V1). `svesha3` and `svesm4` are options of such a CPU: the Cortex-A720 and the N1X have both. On Linux `/proc/cpuinfo` has the three under these names; Windows answers `IsProcessorFeaturePresent` for each (`PF_ARM_SVE2_INSTRUCTIONS_AVAILABLE`, `PF_ARM_SVE_SHA3_INSTRUCTIONS_AVAILABLE`, `PF_ARM_SVE_SM4_INSTRUCTIONS_AVAILABLE`).
- **Three compiler bugs show with `sve`**, and IL2X works around none of them. LLVM 22.1.3 computes the XOR of all elements of a vector as 0 in an optimized build (`sveorv` with a mask of all elements; three lines of C show it): `Sve.XorAcross` is wrong in an optimized build (`--optimization-level 1` and up) with Clang 22 and with the LLVM target on LLVM 22, and `Tests/Sve` fails there with those lines, on Linux and on Windows (the Clang of Visual Studio 2026 is 22.1.3). LLVM 15 and 23 are right, and so is a build that is not optimized: `--optimization-level 0` is right, and `--optimization-level 1` is wrong like the default (Clang 22.1.3 and the LLVM target on the Cortex-A720). And GCC 12 computes `svwhilele` of two constants itself and gets it wrong when the counter passes the largest number of its type: `Sve.CreateWhileLessThanOrEqualMask*(int.MaxValue - 1, int.MaxValue)` written with constants gives 2 elements with GCC where the instruction gives all. With numbers the compiler does not know, GCC is right. And **LLVM 22 and 23 write a wrong exception handler for Windows on ARM64**, in a function that has all three of these: a handler that runs as a function of its own (on the LLVM target every `try` block has one), stack memory whose size is only known when the program runs (`stackalloc`), and an SVE register that is kept in memory across a call. The handler takes room on the stack for that register and returns without giving it back (`addvl sp, sp, #-1` and no `addvl sp, sp, #1`), so it reads its return address from the wrong place and the program ends when an exception passes through the function, with exit code `0xC00000AA` or an access violation. One C file with `__try`, `__finally`, `alloca` and an `svfloat32_t` that is used after a call shows it without anything of IL2X, with Clang 22.1.3 and with Clang 23.1.8 (`clang --target=aarch64-pc-windows-msvc -O2 -march=armv8-a+sve -S`). So an optimized build of the LLVM target for Windows with `sve`, or with an extension on top of it, can end that way where an exception is thrown: `Tests/Cryptography` does, where `Base64Url.DecodeFromChars` throws for text that is no Base64, and it is the one test of the suite that does. The method does not have to contain all three itself: an optimized build is linked as one program, and LLVM copies methods into each other. Not affected: the C target (`--compiler clang` passes that test with `sve`; its exceptions do not use the handlers of Windows), builds of the LLVM target at `--optimization-level 0` (where no code with SVE values is copied into a method), Linux, and every build without `sve`. At `--optimization-level 1` that test passes on the Nvidia N1X, which does not make the level safe: it is linked as one program too, and Clang writes the wrong handler for the C file at `-O0`, `-O1` and `-O2` alike, so the warning is one of the levels from `1` up. **For a program with `sve` on Windows that throws exceptions, use `--compiler clang`** until LLVM is fixed. A build that can meet one of the three prints a warning: a build from `--optimization-level 1` up with Clang 22 or the LLVM target on LLVM 22 for the first, every build with GCC 12 for the second (GCC 12.2.0 computes it wrongly at `-O0` too), and a build of the LLVM target from level `1` up for Windows on ARM64 with LLVM 22 or 23 for the third.
- **On the LLVM target the shifts and rotations of 64 bit elements by a count stay calls** (`Sve2.XorRotateRight`, `Sve2.ShiftRightLogicalAdd` and the like on `long` and `ulong`, `Sve.ShiftRightArithmeticForDivide` on `long`), also where the count is a constant: the function with the 64 counts is larger than what the link copies from one module into another. Every other method of the two classes becomes its instruction in the caller. On Linux `--lib -Wl,-mllvm,-import-instr-limit=3000` raises that limit for the whole program, and those methods are copied too (the test program grew by 8 %).
- **LLVM 15 is slower with `sve`**: it moves a vector through memory between its NEON form and its SVE form, where LLVM 22 and GCC 12 need no instruction for that. The results are the same.
- **Where each was run on a CPU that has it**, with every compiler of its system (Linux: Clang, GCC, the LLVM target; Windows: MSVC, Clang, the LLVM target; macOS: Clang, the LLVM target): `aes` and `pclmulqdq` of x64 on Linux, Windows and macOS; `avxvnni` on Windows (Intel and AMD CPUs); `avx512vbmi` on Windows; `gfni`, `vpclmulqdq`, `avx512vbmi2` and `avx512vnni` on Windows (an AMD Zen 5 CPU; `gfni` and `vpclmulqdq` also on an Intel Core Ultra 200), `vpclmulqdq` on Linux too, and `avx512vnni` on macOS (a Cascade Lake Xeon); the four ARM64 extensions on Linux (the LLVM target with LLVM 22 and 15), Windows and macOS; `rdm` and `sha3`, with those four, on macOS (an Apple M6, built there with Apple Clang 21); `sve` on Linux, on a CPU with registers of 128 bits (Cortex-A720 and A520), with GCC 12, Clang 22 and 15 and the LLVM target on LLVM 22 and 15, and on Windows (an Nvidia N1X, registers of 128 bits) with Clang 22 and the LLVM target; `sve2`, `svesha3` and `svesm4` on the same two machines with the same compilers; `i8mm`, `bf16`, `fcma`, `jscvt` and `frintts`, with the classes `Sha512` and `Sm3`, on Linux (a Cortex-A720, with GCC 12, Clang 22 and 15 and the LLVM target on LLVM 22 and 15) and on Windows (an Nvidia N1X, with Clang 22 and the LLVM target, and with MSVC but for the three it has no functions for), and those five with `lut` and `faminmax` and the class `Sha512` on macOS (an Apple M6, with Apple Clang 21 and the LLVM target); `sme2` and `smef64f64` on macOS (an Apple M6, with Apple Clang 21 and the LLVM target; never on Linux); `sveaes`, `svebitperm` and the classes `SveI8mm` and `SveBf16` on Linux (a Cortex-A720, with GCC 12, Clang 22 and 15 and the LLVM target on LLVM 22 and 15) and on Windows (an Nvidia N1X, with Clang 22 and the LLVM target), and `svepmull128` on that Linux machine only; `avxvnniint8`, `avxvnniint16` and `serialize` on Windows (an Intel Core Ultra 200) with MSVC, Clang 22 and the LLVM target; `sha` and `vaes` of x64, and the class `F16c`, on Windows (an Intel Core i7-12700K, a Core Ultra 200 and an AMD Zen 5 CPU, with MSVC, Clang 22 and the LLVM target) and on Linux (an AMD Zen 3+ CPU, with GCC 16, Clang 23 and the LLVM target on LLVM 23), and `F16c` on macOS too (a Cascade Lake Xeon, with Apple Clang 17 and the LLVM target); `avxifma`, `avxneconvert`, `sha512`, `sm3` and `sm4` of x64 on Windows (an Intel Core Ultra 200) with MSVC, Clang 22 and the LLVM target; `avx512ifma`, `avx512bitalg`, `avx512vpopcntdq`, `avx512vp2intersect` and `avx512bf16`, with `Vaes.V512`, on Windows (an AMD Zen 5 CPU) with MSVC, Clang 22 and the LLVM target.; `fp16` and `fp16fml` on Linux (the Cortex-A720 box) with GCC 12, Clang 22 and 15 and the LLVM target on both, on macOS (an Apple M6) with Apple Clang 21 and the LLVM target, and on Windows (an Nvidia N1X) with MSVC, Clang 22 and the LLVM target, and the class `HalfConvert` of the level with all of those; `zba`, `zbb`, `zbc` and `zbs` on Linux (the SpacemiT X60 of the RISC-V laptop, programs built on the Linux x64 PC) with GCC 16, Clang 23 and the LLVM target; `zvl256b` on that CPU, whose registers have 256 bits, with Clang 23 and the LLVM target (GCC 16 fails there what it fails at the plain level: the two bugs under RISC-V below). Not yet: those ten on Linux and macOS, where no test machine has them (on Linux the programs with them were built with GCC 16, Clang 23 and the LLVM target on LLVM 23, and not run), `avxvnni`, `avx512vbmi`, `gfni`, `avx512vbmi2` and `avx512vnni` on Linux, and all of those but `avx512vnni` on macOS, where no test machine has them (on Linux the programs with all of them were built with GCC 16, Clang 23 and the LLVM target on LLVM 23 and 15, and not run; the same for `avxvnniint8`, `avxvnniint16` and `serialize`, which no Linux or macOS test machine has, built on Linux with GCC 16, Clang 23 and the LLVM target on LLVM 23), and `sve` on a CPU with wider registers, where a Linux program has to ask the system for the width of 128 bits and a Windows program has to end.

```text
il2x publish App.dll --simd-level x86-64-v4 --simd-extension avx512vbmi           Avx512Vbmi.IsSupported is true
il2x publish App.dll --simd-level x86-64-v3 --simd-extension avx512vbmi           error: needs the level x86-64-v4
il2x publish App.dll --simd-level x86-64-v3 --simd-extension aes,pclmulqdq        AES-NI and PCLMULQDQ on top of AVX2
il2x publish App.dll --simd-level x86-64-v3 --simd-extension gfni,vpclmulqdq      Gfni, Gfni.V256, Pclmulqdq and Pclmulqdq.V256
il2x publish App.dll --simd-level x86-64-v4 --simd-extension avx512vbmi2,avx512vnni   Avx512Vbmi2, Avx512Vbmi and AvxVnni.V512
il2x publish App.dll --simd-level x86-64-v3 --simd-extension avxvnni,avxvnniint8,avxvnniint16   every sum of products of an Intel Core Ultra 200
il2x publish App.dll --simd-level x86-64-v3 --simd-extension sha,vaes                           the classes Sha and Vaes of System.Runtime.Intrinsics.Extensions.X86 (F16c is in the level)
il2x publish App.dll --simd-level x86-64-v3 --simd-extension sha,vaes,avxifma,avxneconvert,sha512,sm3,sm4   every class of that namespace an Intel Core Ultra 200 has
il2x publish App.dll --simd-level x86-64-v4 --simd-extension sha,vaes,avx512ifma,avx512bitalg,avx512vpopcntdq,avx512vp2intersect,avx512bf16   those an AMD Zen 5 CPU has (Vaes.V512 with them)
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension aes,crc32,dp,sha   the four ARM64 extensions of ARMv8.0 to 8.2 that nearly every CPU has
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension rdm,sha3 Arm.Rdm and Arm.Sha3, for an ARMv8.2 CPU with SHA-3 (Apple, Cortex-A720)
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension aes,crc32,dp,sha,rdm,sha3   every ARM class .NET itself reports on a Mac with an Apple CPU
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension sha3,sm4,i8mm,bf16,fcma,jscvt,frintts   the classes of System.Runtime.Intrinsics.Extensions.Arm a Cortex-A720 or an Nvidia N1X has
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension sha3,i8mm,bf16,fcma,jscvt,frintts,lut,faminmax   those an Apple M6 has
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension sme2,smef64f64   the classes Sme and SmeF64f64: matrix and dot products in streaming mode (an Apple M4 or later)
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension fp16,fp16fml     the classes Fp16 and Fp16Fml: arithmetic on half precision numbers (HalfConvert is in the level)
il2x publish App.dll --arch riscv64 --simd-level rv64gcv --simd-extension zba,zbb,zbs    the classes Zba, Zbb and Zbs, and their instructions in all of the program (an RVA22 CPU with vectors)
il2x publish App.dll --arch riscv64 --simd-level rv64gcv --simd-extension zba,zbb,zbc,zbs   those and Zbc (a SpacemiT X60)
il2x publish App.dll --arch riscv64 --simd-level rv64gcv --simd-extension zvl256b           Vector256 and Vector<T> on registers of 256 bits (a SpacemiT X60)
il2x publish App.dll --arch riscv64 --simd-level rv64gcv --simd-extension zvl256b --simd-vector vector=rvv   the same with a Vector<T> of 128 bits
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension sve2,sveaes,svebitperm,i8mm,bf16   the classes of IL2X on SVE registers an Nvidia N1X has (SveI8mm and SveBf16 with them)
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension sve      Arm.Sve.IsSupported is true (Linux, Windows)
il2x publish App.dll --arch arm64 --simd-level armv8-a --simd-extension sve2,svesha3   Arm.Sve, Arm.Sve2 and Arm.SveSha3 (Linux, Windows)
```

#### The library `System.Runtime.Intrinsics.Extensions`

The classes of `System.Runtime.Intrinsics.Extensions.Arm`, `.X86` and `.RiscV` are part of the core library of IL2X, and .NET does not have them. For a program that is also built for .NET there is a library with the same classes, `System.Runtime.Intrinsics.Extensions.dll`: every `IsSupported` is false there, in the classes inside too, and every method throws `PlatformNotSupportedException`, which is what the classes of .NET do on a CPU without their instructions. So code that asks `IsSupported` first, as code with intrinsics does, takes its other path on .NET and the instructions with IL2X, from one source file.

- The library is the project `IL2X.Libraries/System.Runtime.Intrinsics.Extensions` (for `net10.0`), and the build of the compiler puts its assembly into the directory `dotnet` next to `il2x`. A program for .NET references the project or the assembly:

```xml
<ItemGroup>
  <Reference Include="path/to/il2x/dotnet/System.Runtime.Intrinsics.Extensions.dll" />
</ItemGroup>
```

- **`il2x publish` needs nothing for it.** A reference to the assembly `System.Runtime.Intrinsics.Extensions` means the core library of the run, also when the file of the library lies next to the program, where the build for .NET puts it. The file is never read and nothing of it is in the compiled program.
- A class of the library derives from no class of .NET (the constructors of those are not public), so a member of a base class is called on that class (`Avx2.Add`, not `Vaes.Add`).
- The library has no code for any instruction: it is there so that a program builds and runs, not to compute what the instructions compute.

`publish` names the extensions in its last line, after the level and the vector choices, in the order of the table above whatever order they were given in: `c [simd x86-64-v4+avx512vbmi]: ...`, `c [simd x86-64-v3+aes+pclmulqdq+avxvnni]: ...`, `c [simd armv8-a+aes+crc32+dp+sha]: ...`. A test finds its expected output for such a run under that name (`ExpectedOutput.x86-64-v4+avx512vbmi.txt`).

#### `--no-simd`

The master switch: the build has no intrinsics, as the default build. It wins over `--simd-level`, `--simd-vector` and `--simd-extension` wherever it stands on the command line. The other SIMD options are dropped as the texts they are, right after the command line is read and before anything parses or checks them, so a level or a choice that does not exist is no error next to it. One note says what was dropped:

```text
note: --no-simd: ignoring --simd-level x86-64-v3, --simd-vector vector256=avx2
```

`--simd-level none` is a level, the one with nothing on; `--no-simd` is a switch that ends the discussion. Alone, both make the default build. With choices they differ: `--simd-level none --simd-vector vector128=sse2` builds for `x86-64-v1`, and `--no-simd --simd-vector vector128=sse2` builds without intrinsics.

**The hosted platforms (`wasm`, `asmjs`, `nacl`, `pnacl`) have no SIMD support** and use this same switch: naming one of them turns it on. Their build is the default one, and a level or a choice given for them is dropped with a note of the same kind, on `publish` (with `--output-type exe-source` too) and on `test`:

```text
note: wasm has no SIMD support: ignoring --simd-level x86-64-v3
```

### LLVM target options

`--compiler llvm` generates LLVM IR in place of C and builds it with Clang. On Windows that is the Clang of the LLVM toolset of Visual Studio: its optional component "C++ Clang tools for Windows" (LLVM 22 in Visual Studio 2026), found through the Visual Studio installation. On Linux it is the newest Clang on the `PATH` (`clang`, `clang-<version>`), and on macOS the Clang of Xcode, which is the `clang` on the `PATH` there. The same Clang compiles the runtime, which is the C runtime of the C target. The target has no option that names where a Clang is; a version behind the name picks among those it finds (`--compiler llvm-22`).

**LLVM 15 is the oldest LLVM the target builds with.** The target asks the Clang for its version and writes the IR that version reads. The form it writes is the one of the newest LLVM, and an older one gets another spelling only where it needs it: LLVM 15 names a thread-local variable directly, where LLVM 16 and later ask `llvm.threadlocal.address` for its address, and an LLVM before 19 knows `llvm.eh.typeid.for` only under that name. With a Clang below LLVM 15 publish ends with an error that names the Clang and its version (the Clang 14 of Debian 12 is one: it does not read the pointers of the IR). The Clang of Xcode counts its own versions, and the target knows which LLVM each is made of (Apple Clang 17 of Xcode 26 is LLVM 19, and a later one is written for as that one). `--output-type exe-source` and `library-source` ask no Clang and write the newest form. It is tested with LLVM 22 (Visual Studio 2026), with LLVM 23 (Fedora) and LLVM 15.0.6 (the release of the LLVM project) on Linux, and on macOS with Apple Clang 17 (Xcode 26, on an x64 Mac) and Apple Clang 21 (Xcode 27.3, on an M6 Mac).

**Another Clang** is named with its version: `--compiler llvm-15` builds with the newest Clang 15 the target finds, on Windows among the Visual Studio installations, on Linux and macOS among `clang` and `clang-<version>` in the directories of the `PATH`. A Clang that is installed somewhere else is put on the `PATH` for the run (`PATH=$PATH:/opt/llvm-15/bin il2x publish App.dll --compiler llvm-15`). Without a version the newest of them builds. The tools that come with a Clang (`ld.lld`, `llvm-ar`) are taken from its directory, and where the `PATH` has more than one Clang from nowhere else: the linker of one LLVM does not read the IR of another. A build that is linked as IR (`--optimization-level 1` and up) links with `ld.lld` when it is found, and with the linker of the system and the LLVM plugin of Clang (`LLVMgold.so`) otherwise. On macOS the linker of Xcode reads the IR itself.

**The target is under construction.** It builds for Windows on x64 and ARM64, for Linux on x64, ARM64 and RISC-V (`riscv64`) and for macOS on x64 and ARM64, each on its own system. Windows builds for the processor of the machine only. A Mac builds for both processors (`--arch arm64` on a Mac with an Intel processor, `--arch x64` on the others), since Xcode has the tools and the libraries of both. Linux builds for another processor than the machine's where the GCC for that processor is installed (`riscv64-linux-gnu-gcc` on the `PATH`): Clang generates the code, and the C library, its headers and the unwinder are the ones of that GCC, as with [`--compiler clang --arch`](#building-for-another-processor) of the C target. The program runs only on a machine with the processor it was built for. `--output-type exe-source` writes the code of any of them anywhere, with `--platform` and `--arch`: the IR of the program and the C files of the runtime, for the newest LLVM. For macOS on ARM64 that code names the processor (`apple-m1`) without the list of features a build asks its Clang for, so a program compiled from it by hand runs but is slower: LLVM then copies no function of the C files into the functions of the program. It passes the test suite ([Testing the LLVM target](#testing-the-llvm-target)); what it does not generate yet is in the table below. A program that uses something of that is not built: publish fails, and each error names what is missing (`... not supported by the LLVM target yet`). No program is built that would behave differently from the C target's, with the two exceptions [SPEC.md](SPEC.md) names: a floating point number that is converted to an integer type that cannot hold it, and an exception filter (`catch ... when`), which runs before the `finally` blocks between the throw and its handler, as it does in .NET.

| | |
|---|---|
| Generated today | integer and floating point arithmetic (checked and unchecked), comparisons and conversions, branches, loops and `switch`, calls of static and non-virtual methods, virtual and interface calls (default interface methods, variant interfaces and generic virtual methods among them), calls through function pointers, struct values (with sequential, packed, sized and explicit layouts), objects and their fields, static fields and static constructors, thread static fields (`[ThreadStatic]`, and with them `ThreadLocal<T>`), threads and what waits on them (monitors, wait handles, tasks, `async`), casts and type tests, boxing and unboxing, delegates (combined ones too), generic types and methods, arrays of one and of more dimensions, strings and string literals, pointers and `stackalloc`, `typeof` and what `System.Type` says about a type itself (its name, base type, interfaces, element type, enum members, fields, GUID), reflection over the members of reflectable types (methods, constructors, properties, events, fields and attributes, and calls through them), the methods of delegates, assemblies with their types and manifest resources, types by name, `Activator`, `MakeGenericType` and `MakeGenericMethod`, `IDynamicInterfaceCastable`, native functions (`[NativeExtern]`) that take and return no struct, P/Invoke methods (`[DllImport]`, `[LibraryImport]`), those the linker binds among them ([direct P/Invoke](#direct-pinvoke)), with their marshalling, function pointers and delegates native code calls, methods it calls (`[UnmanagedCallersOnly]`), COM objects through `ComWrappers`, native code that is linked into the program (`--source`, `--lib`, `--native-library`), the SIMD levels of x64 with their hardware intrinsics and vector types (`--simd-level`, `--simd-vector`), exceptions: `throw` and rethrow, `try` with `catch`, `finally` and fault handlers, exception filters (`when`), and what hides one of these (`using`, `foreach`, `lock`) |
| Not yet | `[NativeExtern]` functions that take or return a struct by value, other than the vector types (`Vector128<T>`, `Vector256<T>`, `Vector512<T>`) |

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `-c`, `--compiler` | `llvm`, `llvm-<version>` | | What makes the run generate LLVM IR. `llvm` builds with the newest Clang the target finds; a version (`llvm-22`, `llvm-22.1`, `llvm-15.0.6`) names the Clang that builds, by the version it reports ([Compiler versions](#compiler-versions)). |
| `--arch` | `x64`, `arm64`, `riscv64` | this machine | The processor the program is for. `riscv64` for Linux only. Windows builds for the processor of the machine, a Mac for both of its processors, Linux for another one with the GCC for it installed (see above). Anything else is an error. |
| `--gc` | `portable` (`portablegc`), `none` | `portable` | Garbage collector. PortableGC scans stacks conservatively, as it does for the desktop C compilers. `boehm` is an error. |
| `--gc-stress` | flag | off | PortableGC: collect on every managed allocation (`IL2X_GC_STRESS`), as on the C target. |
| `--gc-roots` | `conservative`, `precise` | `conservative` | How PortableGC finds the references the methods of the program hold. `conservative` reads the stacks, as the desktop C compilers do. `precise` has every method tell the collector which references it still uses. See **Precise roots** below. |
| `--optimization-level` | `0`, `1`, `2`, `3` | `2` | How far the build is optimized: the `-O0` to `-O3` of Clang for the C files of the runtime and for the IR of the program. From `1` up it is also the level of the link, which then optimizes the program as a whole (ThinLTO, see below), and the C files are compiled with `NDEBUG`; at `0` the modules are compiled to code one by one. With `--jit` it is also the level the compile step optimizes at on the PC the program runs on, which is `2` or `3`. Levels `0` and `1` are options and are not part of the test runs. The tests are run at `2`. |
| `--debug` | | off | The build writes debug information for the C files of the runtime and for the program file: `-g`, which is a `.pdb` beside the program on Windows. The modules of IR carry no debug information. Nothing else of the build changes, and it goes with every optimization level. An error with `--jit`. |
| `--strip-type-names` | flag | off | Leave type names out of the binary. |
| `--embed-resources` | bytes, `all`, `none` | `1048576` | Manifest resources up to this size are embedded; larger ones go beside the executable, as on the C target. |
| `--define` | `NAME[=VALUE]` (repeatable) | — | C preprocessor definition for the C files of the runtime. |
| `--include-dir` | directory (repeatable) | — | Extra include directory for the C files: where the headers `[NativeExtern]` methods name are. |
| `--source` | `.c` file (repeatable) | — | Extra C source to compile and link. From `--optimization-level 1` up it is optimized with the program. |
| `--lib` | library (repeatable) | — | Extra library to link, named as the linker reads it: a name it looks up (`user32.lib`) or a path. A value that begins with `-` is given to Clang as an option instead (`-luser32`). |
| `--native-library` | file (repeatable) | — | Static library that becomes part of the executable, as on the C target. See [A native library inside the executable](#a-native-library-inside-the-executable). |
| `--simd-level` | `none`, `x86-64-v1` to `x86-64-v4`, `armv8-a`, `rv64gcv` | `none` | The SIMD level of the build, with the meaning it has on the C target ([`--simd-level` levels](#--simd-level-levels)). See **SIMD levels on this target** below. |
| `--simd-vector` | `<type>=<set>[,...]` (repeatable) | — | Puts single vector types on other instructions than the level gives them, as on the C target ([`--simd-vector`](#--simd-vector)). |
| `--simd-extension` | `<name>[,...]` (repeatable) | — | Instruction sets on top of the level, as on the C target ([`--simd-extension`](#--simd-extension)). |
| `--no-simd` | flag | off | Build without intrinsics, whatever else the command line says: `--simd-level`, `--simd-vector` and `--simd-extension` are dropped unread, and a note names what was dropped. |
| `--jit` | flag | off | The program is compiled again on the PC it runs on, for the processor found there, and every start runs that code. Writes the program as LLVM bitcode, the LLVM of the toolset and the compile step next to the executable, and the executable itself holds a loader in place of the program. Windows 10 and later on x64 only (`win-10`, `win-11`): an error for a program for any other system, version or processor. See **The package of `--jit`** below. |

The [general options](#general-options), `--target-output`, `--output-type`, `--output-library`, `--platform` and `--arch` apply as on the C target. **Every other option is an error with `--compiler llvm`**, so that none is given and then has no effect: `--target` (machine code has no runtime to name), the tool locations (`--clang` among them), `--gc-unsafe-per-thread`, `--single-file`, `--ide` and `--max-identifier-length`. `--jit` and `--gc-roots` are the other way round: options of this target only, and errors without `--compiler llvm`.

```text
error: The compiler of the LLVM target is clang, not 'gcc': the LLVM target builds with a Clang it finds on its own: the one of the Visual Studio LLVM toolset on Windows, the one on the PATH on Linux and macOS
```

**The core library** of the target is `IL2X.CoreLib.LLVM.dll`, which ships next to the compiler like `IL2X.CoreLib.C.dll`. A program needs no rebuild for it: whichever of the two its assemblies were built against, the program is compiled with the core library of the target of the run.

**What is written** to `<output>/llvm`:

- `src/` — one module of IR as text (`.ll`) for each type, `il2x_main.ll` with the entry point, `il2x_strings.ll` with the string literals, `il2x_arrays.ll` with the descriptions of array types and `il2x_generics.ll` with those of the generic type definitions `typeof` names (`typeof(List<>)`); in a program that uses reflection, a module for each table the runtime then reads (`il2x_assemblies.ll`, `il2x_methods.ll`, `il2x_members.ll`, `il2x_typenames.ll`, `il2x_arraytypes.ll`, `il2x_delegatetypes.ll`, `il2x_comdetails.ll`); the C files of the runtime the program uses; and two generated C files that connect the two: `il2x_bridge.c`, through which the IR calls native functions, and `il2x_layout_check.c`, which fails to compile when the runtime does not have the layout and the functions the IR relies on.
- `data/` — the files the program reads at run time: the manifest resources above the limit of `--embed-resources`, in `<Program>.resources/<Assembly>/`. A build copies them next to the executable, and they have to be shipped with it.
- `obj/` — the object files. From `--optimization-level 1` up they hold IR, and `obj/lto` is the cache of the linker: the code it generated, which it uses again for what has not changed when the program is published again.
- `bin/<Program>.exe` — the executable (`bin/<Program>` on Linux). With `--jit`, `bin/<Program>.il2x-ir`, `bin/LLVM-C.dll` and `bin/il2x-jit.exe` next to it.

**Precise roots (`--gc-roots precise`).** Off by default. Without it PortableGC reads the stacks of the program and keeps every object a word there points to. With it, every compiled method tells the collector which references it still uses, and the stacks are not read: an object is collected as soon as its last use is behind, as in .NET. What a program can notice is in [`SPEC.md`](SPEC.md#precise-roots-on-the-llvm-target). The collector and the heap are the same, and a build without the option is not changed by it in any way.

- **Programs with and without threads**, and programs with methods that native code calls (`[UnmanagedCallersOnly]`, a delegate given to native code). A program without threads has no check in its loops, as without the option; in a program with threads every loop asks whether a collection waits, as without the option, and a method with a loop then keeps the references it uses across the loop in its frame.
- **Only with `--gc portable`**: with `--gc none` the option is an error. Every optimization level, and `--gc-stress`.
- **It costs size and some speed**: a method that holds a reference while a collection can start sets up a frame and keeps that reference in it, in memory and not in a register. A method no collection can start in (it calls only methods of that kind, creates no object and calls nothing through a table) has no frame and is compiled as without the option, so loops over arrays, lists, spans and strings, arithmetic and calls of small methods are as fast. Creating objects is about a tenth slower, an object nobody uses is no longer removed, and the executables of the larger tests are 40 to 65 % larger (up to twice the size where most methods have loops or handlers, as in a program with threads and `async` methods). In a program with threads every loop already asks whether a collection waits, and a method with a loop keeps the references it uses there in its frame: most loops are up to a fifth slower than without the option, and loops over a list, a string or a chain of fields up to twice as slow (0.4 against 0.8 ns per element). It is there to be measured against the conservative scan, not as the better default.
- `--jit` works with it: the package is made of the same object files.

**The package of `--jit`.** A program that carries its own LLVM IR, so that LLVM compiles it again on the PC it runs on, for the processor found there, and keeps the result for later starts. The executable holds no code of the program: the first start has the program compiled and waits for it, and every start runs the compiled code from a cache. **Nothing stands in for that code.** When it cannot be made or run, the program ends with a message and exit code 125 (see **Starting a program built with `--jit`** below); a program that has to run without all this is published without `--jit`. What a program does at its start, and what it can notice, is in [SPEC.md](SPEC.md#programs-built-with---jit). Every test of the suite passes when it is built this way ([`test --compiler llvm --jit`](#testing-the-llvm-target)); a start of an elevated process or a service has not been tested on such a process.

**When to use `--jit`, and when not.** Measured on a 12th generation Core i7 (an AVX2-class processor, which LLVM compiles for as `alderlake`) against builds without the option:

- **What it gains:** loops over arrays and spans that LLVM can vectorize ran 1.4 to 2.8 times faster than in a build at the default level. Nothing else did: checked arithmetic, division, walking linked objects, creating arrays and virtual or interface calls ran at the same speed, and so did the whole programs that were measured (a web server, the vector tests). A loop was never slower than in the default build.
- **Much of that gain is also in a build with `--simd-level x86-64-v3`**, which costs nothing at the start and nothing in size, but does not start on a processor below that level. About half of the loops that gained were faster still with `--jit`, most of the others the same, and two were slower. `--jit` is for a program that has to run on old and on new processors from one package and spends its time in such loops.
- **What it costs:** the package is about 26 MB larger as a zip file (71 MB on the disk), nearly all of it `LLVM-C.dll`; the first start on a PC waits for the compile, 0.2 seconds for a small program and about 9 for a web server; a start of an elevated process or a service compiles every time; and a package or a cache that is broken means the program does not start (exit code 125), where a build without the option has nothing that can break.
- **Not measured:** a processor with AVX-512, where the distance to a build that has to start everywhere is larger.
- `--jit` together with a `--simd-level` level gives other code than `--jit` alone, loop by loop and in both directions: the level is what the program is built for before it is compiled again.

**Limits of `--jit`:**

- Windows on x64 only.
- For the optimization levels `2` and `3` and without debug information: an error with `--optimization-level 0` and `1`, with `--debug` and with `--output-type exe-source`. Not with `--single-file`, which the target does not have.
- Not with `--output-type library`: the package is an executable that loads the program.
- The program can have 1,024 bytes of thread-local variables of native code (the runtime uses 64 in a program with threads); with more it does not start.
- A static library (`--native-library`, `--lib` with a file) can call functions of the program by name, but cannot use a variable of the program by name: an error at publish.
- A process that runs elevated or as a service compiles the program at every start.
- A program whose `Main` returns 125 cannot be told by its exit code from one that could not start; only the line on standard error differs.

| File in `bin/` | What | Size |
|---|---|---|
| `<Program>.exe` | The executable: a loader (`obj/jit`), the C library, and what the program uses of Windows and of the libraries of `--lib` and `--native-library`, with a table of their addresses. The generated code and the object files are those of a build without the option, but they are not linked into it. | 180 KB for a program that prints a line (161 KB without the option), 210 KB for a web server (2.1 MB without) |
| `<Program>.il2x-ir` | The program as one module of LLVM bitcode: the modules of the program, the C files of the runtime, the bridge and the files of `--source`, as the linker is given them, before the link optimizes anything. Libraries (`--lib`, `--native-library`) are not in it. | 64 KB for a program that prints a line, 5.4 MB for a web server with a 2.1 MB executable |
| `LLVM-C.dll` | The LLVM of the toolset that built the program, copied from the Visual Studio installation. | 71 MB (LLVM 22) |
| `il2x-jit.exe` | The compile step: a program of its own that reads `<Program>.il2x-ir` and writes the code of the program for the processor of the PC it is run on. Built by the Clang of the toolset from a C file the compiler carries (`obj/jit`). The same for every program. | 170 KB |

- `<Program>.il2x-ir` begins with a header of 80 bytes, all numbers little-endian: the text `IL2X-IR` and a zero byte; the number of the format (2) as 4 bytes; the size of the header as 4 bytes; the length of the bitcode as 8 bytes; the SHA-256 of the bitcode as 32 bytes; the version of the LLVM that wrote it as three numbers of 4 bytes (major, minor, patch); the level the compile step optimizes at (2 or 3, `--optimization-level`) as 4 bytes; 8 bytes of zero. The bitcode follows. The same program published again into the same directory gives the same file.
- **Only builds at the optimization levels `2` and `3`**: the package is made of object files that hold IR, which a build at level `0` does not have, and the compile step optimizes at `2` or `3`. `--jit` with `--optimization-level 0` or `1` is an error, and so is `--jit` with `--debug` (the code of the program is compiled on the machine it runs on, where no debug information is written for it) and `--jit` with `--output-type exe-source`. `--single-file` is an error with this target as it is. `--jit` without `--compiler llvm` is an error too.
- **Publishing takes longer**: the bitcode files are made one module by LLVM itself, loaded from that DLL. For the web server above that is 5 seconds on top of 13.
- **`LLVM-C.dll` is a file of Visual Studio.** LLVM's own license (Apache 2.0 with the LLVM exception) allows shipping LLVM; whether the terms of Visual Studio allow shipping the copy that came with it is for whoever ships a program to check. The DLL of the LLVM project's own release of the same version is the alternative.
- When the toolset has no `LLVM-C.dll`, publish with `--jit` ends with an error before anything is generated.
- **Ship the four files together.** The executable alone does not run on a PC that has no cache entry for it. The three other files are read when an entry has to be made: at the first start, after the program was built again, on another processor, after the cache was emptied, and at every start of an elevated process.
- **What the executable is made of.** The loader, 19 KB; the table of addresses and the hash of the bitcode; and the parts of the statically linked C library the program names (its streams, heap, text and number formatting, math) with the startup code of the C library, which is most of the file. They stay because the compiled code calls them at their addresses in the executable: the process has one C library, one heap and one set of streams. The functions of Windows are reached through the import table of the executable, and a function of a static library of `--lib` or `--native-library` is linked in when the program names it. The files of `--source` are part of the bitcode, not of the executable.
- **A static library that calls a function of the program by name** (native code that calls `il2x_thread_detach`, or a method the program exports) works: publish asks `llvm-nm` of the toolset what the libraries of `--native-library`, and of `--lib` when it names a file, use and do not define, and for each function of the program among those names the executable gets a jump to it. A library that uses a variable of the program by name is an error at publish. A library the linker finds by name (`--lib ws2_32`) is not looked at; when one calls the program, the link fails and names the function.

**Starting a program built with `--jit`.** Two environment variables are read by the program itself, before anything else:

| Variable | Meaning |
|---|---|
| `IL2X_JIT_CACHE=<folder>` | The folder of the cache, in place of `%LOCALAPPDATA%\IL2X\cache`. The folder and the one above it are made when they are missing. |
| `IL2X_JIT_LOG=1` | The loader says on standard error what it did and why: which entry it ran, how long it took to place, why an entry was made again and how long that took. |

- **The cache** holds one file for each program and each place it is installed in: `<Program>.<hash of the path of the executable>.<key>.il2x-jit`. The key is a hash of the bitcode of the program, the version of LLVM, the processor (who made it, family, model and stepping, its instruction sets and which of them Windows keeps the registers of), the two file formats and the optimization level. A program that was built again, a new processor, or another LLVM give another key; when the new entry is made, the old ones of the same program in the same place are removed. While an entry is made, `<entry>.lock` and `<entry>.<process id>.tmp` lie next to it. The folder can be emptied at any time; the next start of each program then compiles again.
- **A start without an entry** runs `il2x-jit.exe <Program>.il2x-ir <entry>`, without a window, waits for it, and then runs the entry: the program starts later by the times given below (0.1 s for a program that prints a line, 9 s for the web server above), once. The same happens when the entry is damaged or was made of another build, by another LLVM or in another format: it is made again, and that is no error. When several starts of a program find no entry at the same time, one of them compiles and the others wait for it.
- **A start that cannot run the compiled code is an error**: one line on standard error, `<Program>: cannot start: <what happened>`, which names the file or folder concerned, nothing on standard output, and **exit code 125**. The cases: `LLVM-C.dll`, `il2x-jit.exe` or `<Program>.il2x-ir` is missing next to the executable when an entry has to be made; `<Program>.il2x-ir` is of another build than the executable; the compile step failed (the line gives its exit code and its message; a processor below the level of `--simd-level` the program was built for is exit code 5); the folder of the cache cannot be made or written, or neither `IL2X_JIT_CACHE` nor `LOCALAPPDATA` is set; the entry is whole and cannot be placed in memory. For example:

```text
MinimalApi: cannot start: the program has to be compiled for this processor, and C:\Apps\MinimalApi\LLVM-C.dll is missing
HelloWorld: cannot start: the program could not be compiled for this processor: C:\Apps\HelloWorld\il2x-jit.exe ended with exit code 5: this processor (alderlake) does not have 'avx512bw', which the program was built for (its SIMD level)
```

- **A process that runs elevated (as administrator) or in session 0 (a service)** does not use the cache: a file that any process of the user can write would otherwise be run with more rights. It has the program compiled at every start (`il2x-jit.exe <Program>.il2x-ir -`) and takes the code through a pipe, so it reads nothing but the files next to the executable, and writes nothing. Every such start costs the compile time. A service that should start quickly is published without `--jit`.
- **Start time with an entry**: the loader takes 0.9 ms for a program that prints a line and 4.6 ms for the web server above (reading the 3.9 MB entry, checking its hash, placing it). The whole run of the test programs took the same time as a build without the option, within what the measurements differ by.

**The compile step, `il2x-jit.exe`.** `il2x-jit.exe <Program>.il2x-ir <output file>` compiles the program for the processor it finds and writes the result to the output file: by hand, or run by the loader of the program for its cache. It loads the `LLVM-C.dll` next to itself, checks the program file against the hash in its header, sets every function to the processor of the PC, keeps only `wmain` visible from outside, runs LLVM's standard optimization on the whole program, at the level the program was published with (`-O2`, or `-O3` with `--optimization-level 3`), and generates one object file. With `-` as the output file, the output goes to standard output and nothing is written to a disk.

- **The output is whole or not there.** It is written under another name in the same folder (`<output file>.<process id>.tmp`) and takes its name only when it is complete. A run that fails, or is ended from outside, leaves no file with the name of the output, and an output that was there before stays as it was. What an ended run leaves under the other name is removed by the next run onto the same output. Several runs onto the same output at the same time all end well, and the same program on the same PC always gives the same bytes.
- **It takes a second process on purpose**: LLVM ends the process it runs in on some errors, and a compile that takes seconds can be ended without harm. Times on a 12th generation Core i7, one thread: 0.07 s for a program that prints a line, 0.5 s for a test with threads, 9 s for the web server above (output 3.9 MB), about half of it optimization and half code generation.
- **A program runs only on a processor that has what it was built for** (`--simd-level`): the compile step ends with exit code 5 on a processor below that level, as the executable itself does not run there. On a better processor the code uses what that processor has.
- A line on standard output says what was written (not with `-` as the output file); errors go to standard error. Exit codes:

| Exit code | Meaning |
|---|---|
| 0 | The output was written. |
| 2 | Wrong arguments. |
| 3 | The program file cannot be read, is not a program of `--jit`, has another format number, or is damaged (its length or its hash is not what the header says, or LLVM does not read the bitcode). |
| 4 | `LLVM-C.dll` is not next to `il2x-jit.exe`, is another version than the one that wrote the program, or failed. |
| 5 | The processor of this PC lacks something the program was built for. |
| 6 | LLVM generated something the loader does not read (a guard; not seen so far). |
| 7 | The output cannot be written or put in place: the folder is missing or may not be written, the disk is full, another program has the output open. |

- The output begins with a header of 160 bytes, all numbers little-endian: the text `IL2X-JIT`; the number of the format (1) as 4 bytes; the size of the header as 4 bytes; the length of the file as 8 bytes; the SHA-256 of the file, taken with these 32 bytes as zero; the SHA-256 of the bitcode it was made of, as the program file names it; the version of LLVM as three numbers of 4 bytes; the number of names from outside as 4 bytes; offset and length of the table of those names, 8 bytes each; offset and length of the object file, 8 bytes each (the offset is a multiple of 16); the name of the processor as LLVM calls it, 24 bytes filled with zero.
- The table of names lists what the code needs from outside itself, which is the C library, Windows and the libraries of `--lib`, since they are not in the bitcode. The executable has the address of each: the build writes a table of every name the bitcode uses and does not define, and of the functions of the C library LLVM calls on its own (`obj/jit/il2x_jit_program.c`). An entry that needs a name the table does not have cannot be run, and the program does not start. Each entry is the kind as one byte, a zero byte, the length of the name as 2 bytes, the name and a zero byte. The kinds: 1 a function, 2 data, 3 a place that holds the address of the name (what C calls `__imp_<name>`, a function of a DLL). The object file alone does not say whether a name is a function or data.
- The object file is the COFF object LLVM writes for Windows on x64, with its unwind tables.

**A build is optimized as one program** from `--optimization-level 1` up, so by default. Clang compiles every module of IR and every C file of the runtime to IR (`-flto=thin`), and the linker of LLVM (`lld-link`, part of the same toolset; on Linux `ld.lld`, or the linker of the system with the plugin of LLVM) optimizes them together and generates the code. A native function the program calls through `il2x_bridge.c` then costs no call where its body is small: `Interlocked.Add` becomes one `lock xadd` in its caller, `Math.Sqrt` one `sqrtsd`. A method marked `[MethodImpl(MethodImplOptions.NoInlining)]` stays a function of its own. PortableGC (`il2x_gc_portable.c`) is part of that program too. What that gains depends on the program: in one without threads, creating an object needs no call into the runtime until memory has to be fetched or a collection is due, and the collection poll of a loop is reduced to reading one variable; one with threads keeps the test of that variable in its loops, and creating an object is as a rule still a call. Only the functions of the collector that stop a thread stay functions of their own, because the collector reads the stack of a thread from their frames. At `--optimization-level 0` the files are compiled one by one and linked as they are.

**Exceptions go through the unwinder of the system.** The C target enters a `try` block with `setjmp` and throws with `longjmp`; this target writes unwind tables instead and throws with `RaiseException` on Windows and with `_Unwind_RaiseException` on Linux ([SPEC.md](SPEC.md#exceptions-on-the-llvm-target) has what that changes for a program: the order of filters and `finally` blocks is that of .NET). A `try` block then costs nothing until an exception is thrown in it, and a throw costs more, except where it passes `finally` blocks. Measured on one machine, default builds, nanoseconds for each pass of a loop:

| | this target with `setjmp` (before the change) | this target now | C target, Clang |
|---|---|---|---|
| A call in `try` / `finally`, over the call alone | 3.0 | 0.0 | 3.0 |
| A call in `try` / `catch`, over the call alone | 3.2 | 0.1 | 3.5 |
| A call in `try` / `catch` / `finally`, over the call alone | 6.3 | 0.1 | 6.7 |
| Throw and catch in one method | 449 | 645 | 455 |
| Throw, caught 16 calls up | 1,151 | 1,661 | 1,092 |
| Throw, caught 16 calls up, each with a `finally` block | 9,012 | 2,029 | 8,367 |

A program that throws as a matter of course and has few `finally` blocks on the way is slower for it by about 200 ns a throw; one that enters `try` blocks in its loops (`lock`, `using`, `foreach` over a collection) is faster for it on every pass.

**SIMD levels on this target.** A level means what it means on the C target: the same instruction sets, the same `IsSupported` and `IsHardwareAccelerated` constants, the same vector types, and the same need for a CPU that has the build level. What differs is how it is built:

- Clang compiles the C files with the options the C target gives it for the level (`-msse4.2`, `-mavx2`, ...), and every function of the IR names the CPU features Clang gives a C function for those options. Only then LLVM makes the functions of the two part of each other; `il2x_layout_check.c` fails to compile when the C files are compiled for another level than the IR.
- A hardware intrinsic is a function of `il2x_bridge.c` like every other native function. A vector (`Vector128<T>`, `Vector256<T>`, `Vector512<T>`) is passed to it as its bytes (on ARM64 as the address of its bytes), and the bridge converts it to the vector type of the compiler and back with the functions of `il2x_simd.h`, as the generated C of the C target does. In an optimized build nothing of that is left: the bridge function and the conversions become part of the caller, and the intrinsic is its instruction there.
- **An immediate operand has to be a constant**, as on the C target (`Sse2.Shuffle(value, 27)`): a value that is none is an error when the program is published. The bridge has one function for each constant a method is called with. A method with an immediate operand can only be called, not turned into a function pointer.

### Java target options

`--compiler javac` writes the program as class files of the JVM, packed into one jar that `java -jar` runs on any system and any processor. The compiler writes the class files itself: it writes no Java source and runs no Java compiler, so **publishing needs no Java on the machine**. Only running the program does. `javac` names what is generated, as every value of `--compiler` does; the Java the program is for is named by `--target` (`jvm-17`).

**The target is under construction.** It compiles programs of classes, interfaces, structs, enums, arrays of one and of more dimensions, strings and numbers, with generics, delegates and lambdas, boxing, `ref`, `out` and `in`, spans over arrays (`stackalloc` into a span included), ranges and indices, exception handling (`try`, `catch`, `finally`, `when`), checked arithmetic, `typeof` and `GetType`. Its core library has the collections (`List<T>`, `Dictionary<TKey, TValue>`, `HashSet<T>`, `Queue<T>`, `Stack<T>`, the sorted, concurrent and immutable ones), `StringBuilder`, tuples, `Nullable<T>`, LINQ over objects, formatting and parsing of numbers (`ToString("X")`, `{0:D3}`), `Math`, `decimal`, `BigInteger`, `DateTime`, `TimeSpan`, time zones, `Guid`, `Uri`, `Convert`, `Random`, text encodings, regular expressions, XML, files and directories, streams, readers and writers, the console and the environment of the process, threads, `lock`, the thread pool, tasks, `async` and `await`, timers, wait handles, thread static fields, finalizers and weak references. It has reflection on the terms of the other targets (`--reflect`, [Reflection and program size](#reflection-and-program-size)). What it does not compile yet (the asynchronous members of streams, sockets, the vector types and more of the library) does not stop a publish: each method that uses such a thing becomes a method that throws when it is reached, with a warning that names it, and the run ends with their count. With `--strict` each is an error and no jar is written. [SPEC.md](SPEC.md#programs-of-the-java-target) says how a program of this target behaves.

```
il2x publish App.dll --compiler javac -o out
java -jar out/java/bin/App.jar
```

```
warning: Asynchronous calls of delegates (BeginInvoke, EndInvoke): not supported by the Java target yet (throws NotSupportedException when reached) [Program::Main()]
```

The jar is `<output>/java/bin/<Program>.jar`, and it is the whole program: its classes, those of the core library it uses, and a manifest that names the class to start (`IL2X/Main`). The same program gives the same jar, byte for byte.

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `-c`, `--compiler` | `javac` | | What makes the run write class files. It takes no version: **no Java compiler runs**, the compiler of IL2X writes the class files itself. |
| `--target` | `jvm-17` | `jvm-17` | The Java the class files are written for: the oldest release the program runs on, and the runtime of the program. Without it that is the newest one IL2X has, which is `jvm-17` today. The class files have the version of that release (61 for Java 17), which every newer Java loads too. |
| `--platform` | as for the other targets ([Platforms](#platforms)), without the hosted ones | `auto` | The system the program is for. |
| `--arch` | a processor of the platform | this machine | The processor the program is for. |

A jar runs on every system and processor that has a Java of the release, whatever `--platform` and `--arch` say: nothing in a jar depends on them so far. They are there so that the options mean the same whatever is generated, and for the parts of the core library that will call the system the program runs on.

Besides them the options of a run are `--output`, `--configuration` (with a project), `--corelib`, `--reference-path`, `--reflect`, `--target-output`, `--output-type`, `--no-inline`, `--no-optimize`, `--strict` and `--verbose`. `--reflect` means what it means on the C target: the names it takes, what it keeps and which calls keep a table without it are in [Reflection and program size](#reflection-and-program-size); the sizes given there are those of the C target, and in a jar the descriptions are text of the classes `IL2X/Types` and `IL2X/Reflection`. **Every other option is an error with `--compiler javac`**, so that none is given and then has no effect. The target has none of the other options of the C target, because what they choose is not the compiler's to choose here:

- No compiler runs, so the tool locations, `--optimization-level` and `--debug` are errors, and so are `--output-type exe-source` and `library-source`: the target has no step between its code and the jar.
- A library of this target (`--output-type library`) is the jar without a class to start, whose class `IL2X.Main` has what a host of Java calls ([A library of the Java target](#a-library-of-the-java-target)). A jar is one kind, so `--output-library` is an error.
- The JVM compiles for the processor it runs on, so `--simd-level`, `--simd-vector`, `--simd-extension` and `--no-simd` are errors.
- The collector is the one of the JVM, so `--gc`, `--gc-stress` and `--gc-roots` are errors.
- The JVM checks every array index and every reference itself and accepts no variable without a value, so `--remove-bounds-checks`, `--remove-null-checks` and `--no-stack-nulling` are errors.

```
error: --gc cannot be used with --compiler javac: the collector of the program is the one of the JVM
```

- **The target is a subset of IL2X.** Unsafe code (pointers, `stackalloc` outside a span, P/Invoke) is not compiled for it, now or later: a method with such code becomes one that throws, with the warning `Unsafe code is not compiled for the Java target: ...`. Its core library (`IL2X.CoreLib.Java.dll`) is one of its own with fewer types than the one of the C target, and a serial port cannot be opened ([SPEC.md](SPEC.md#programs-of-the-java-target) has the list).
- **Running the program needs a Java of the platform or a newer one** (`java -jar`). The tests were run on Java 17, 21, 25 and 27 (OpenJDK as Eclipse Temurin, Microsoft, Red Hat, Debian and Ubuntu build it, and Oracle JDK), on Windows (x64 and ARM64), Linux (x64, ARM64 and RISC-V) and macOS (x64 and ARM64): [Testing the Java target](#testing-the-java-target).
- **Older JVMs.** The class files use nothing the JVM got after Java 8 (no `invokedynamic`, no method handles, no dynamic constants), so a platform for an older Java is a matter of the class library the core library calls, not of the code. There is none yet.

### Direct P/Invoke

A P/Invoke method (`[DllImport]`) normally finds its function when it is called for the first time: the library is loaded by its name and the function is looked up in it. A library or function that is missing shows as a `DllNotFoundException` or `EntryPointNotFoundException` at that call.

A **direct** P/Invoke method is bound by the linker instead, as with `DirectPInvoke` of .NET Native AOT: the program refers to the function by its name, nothing is loaded or looked up when it runs, and a function that is missing is an error when the program is built. Which methods are direct is said with the names .NET uses:

| .NET Native AOT (project file) | IL2X `publish` | Meaning |
|--------------------------------|----------------|---------|
| `<DirectPInvoke Include="library" />` | `--direct-pinvoke library` | Every P/Invoke method of the library is direct. |
| `<DirectPInvoke Include="library!function" />` | `--direct-pinvoke library!function` | That function of the library is direct, the others are not. |
| `<DirectPInvokeList Include="file" />` | `--direct-pinvoke-list file` | A text file with one `library` or `library!function` per line. Empty lines and lines that begin with `#` are skipped. |
| `<NativeLibrary Include="file" />` | `--native-library file` | A static library that is linked into the executable (an option of the C target and of the LLVM target). |

`publish` takes an assembly, not a project, so it does not read the project file: pass the options. Several entries are written as one value with `;` between them or by repeating the option. The files of `--direct-pinvoke-list` are read first, then the entries of `--direct-pinvoke`; naming a library as a whole wins over naming functions of it, in either order. The tests name them as project items (see [`test`](#test)).

```text
il2x publish App.dll --direct-pinvoke "sqlite3;user32!MessageBoxW" --lib sqlite3.lib --lib user32.lib
```

What applies, as in .NET:

- **Every other P/Invoke method stays as it was** and looks its library up when it is first called.
- **The library `*`** is always direct: `[DllImport("*")]` means "a function that is linked into the program" and needs no naming.
- **The name of the function** is the entry point as it is declared (`EntryPoint`, or the name of the method) when the library is named as a whole. With `library!function`, the method matches as the lookup at run time on Windows would find it: without `ExactSpelling`, a method with `CharSet.Unicode` or `CharSet.Auto` and the entry point `Name` matches `library!NameW` and then `library!Name`, any other method matches `library!Name` and then `library!NameA`. The function that is bound is the one of the entry that matched.
- **Only methods the program uses are bound.** A P/Invoke method nothing calls needs no function.
- **Something has to define the functions** at link time: a static library that becomes part of the executable (`--native-library`), an import library (`--lib`), C source (`--source`), or the C runtime library, which is part of every program. IL2X does not look for the library by the name in `[DllImport]`; that name only selects the methods.

**A function that nothing defines** ends the build. The linker reports it in its own words, naming the function and the generated file (`il2x_pinvoke_direct.obj : error LNK2001: unresolved external symbol sqlite3_open` with `msvc`, `lld-link: error: undefined symbol: sqlite3_open` with `clang`). After the output of the linker IL2X says which P/Invoke method that is, once for every function that is missing:

```text
error: The linker did not find the function 'sqlite3_open' for the P/Invoke method 'Db.Native.sqlite3_open' of the library 'sqlite3', which is bound when the program is linked (direct P/Invoke). Link what defines the function (--native-library, --lib or --source), or do not name the method with --direct-pinvoke, so that the function is looked up when the program runs.
```

.NET Native AOT shows the error of the linker alone.

The generated C declares each function once, in `il2x_pinvoke_direct.c` (functions that take or return a struct by value are in `il2x_pinvoke_direct_structs.c`), with the types the P/Invoke method passes after marshalling and the calling convention of the method. Two P/Invoke methods that name the same function share the declaration of the first.

The [LLVM target](#llvm-target-options) binds the same methods under the same options and gives the same error for a function that nothing defines. Its IR has no such file: the module of the type that declares the P/Invoke method names the function where the method keeps its address, and the linker reports that module (`lld-link: error: undefined symbol: sqlite3_open`).

Deviations from .NET Native AOT:

- **How library names are compared.** .NET compares the name in `[DllImport]` with the entries by the rules of the target: on Windows without regard to case and with `.dll` taken off the `[DllImport]` name; elsewhere with regard to case and with `lib` and `.so` (`.dylib`) taken off. IL2X uses one rule for every target, so that the same options bind the same functions whatever the program is built for: case is ignored, the extensions `.dll`, `.so` and `.dylib` are taken off both the `[DllImport]` name and the entry, and a `[DllImport]` name that begins with `lib` also matches the entry without it. So `--direct-pinvoke sqlite3` covers `[DllImport("sqlite3")]`, `[DllImport("SQLite3.dll")]` and `[DllImport("libsqlite3.so")]`.
- **`NameW` / `NameA` are tried for every target**, not only when the target is Windows.
- **No Windows API is direct by default.** .NET Native AOT binds a list of Windows functions it knows are always there directly; IL2X binds only what is named.
- **The name has to be an identifier of C** (letters, digits and `_`). A direct P/Invoke method with another entry point, for example a decorated name, is not compiled: it gives a warning and throws `NotSupportedException` when called (an error with `--strict`).
- **An entry that matches no P/Invoke method is not reported**, as in .NET.

#### A native library inside the executable

`--native-library file` links a static library into the program, as the `NativeLibrary` item of .NET Native AOT does. Together with `--direct-pinvoke` for the name the P/Invoke methods import from, the native code is part of the executable and no separate file is shipped or loaded:

```c
/* native.c */
int native_add(int left, int right)
{
	return left + right;
}
```

```csharp
[DllImport("native")]
static extern int native_add(int left, int right);   // or [LibraryImport("native")] on a partial method
```

```text
cl /nologo /c /O2 native.c
lib /nologo /OUT:native.lib native.obj
il2x publish App.dll --compiler msvc --direct-pinvoke native --native-library native.lib
```

The same in a project for .NET Native AOT, for comparison:

```xml
<ItemGroup>
  <DirectPInvoke Include="native" />
  <NativeLibrary Include="native.lib" />
</ItemGroup>
```

- **The file has to exist.** A relative path is relative to the current directory, and the linker is given the full path. A file that is missing is an error before anything is built: `error: The native library was not found: <path>`. (`--lib` passes its value on as it is, for a library the linker finds itself, such as `user32.lib`.)
- **The name of the file plays no part in binding.** `--direct-pinvoke` selects the methods by the name in `[DllImport]`; the linker finds their functions in whatever is linked.
- **Without `--direct-pinvoke` the library is linked but not used**: the P/Invoke methods still look for a shared library when they are called, as in .NET.
- **The library is one for the compiler that links it.** `msvc` and `clang` on Windows link the same `.lib`, and so does the LLVM target. Build it with the static C runtime, which is what cl and clang use unless told otherwise (`/MT`) and what IL2X builds programs with; a library built with `/MD` brings the DLL form of the runtime into the same program. A hosted compiler needs a library built by its own tools, so publish for it on its own.

#### The hosted targets

A program for `wasm`, `asmjs`, `nacl` or `pnacl` is one module, and nothing can be loaded into it while it runs, so on these targets direct P/Invoke is the only way to call native code:

- **`--direct-pinvoke`, `--direct-pinvoke-list` and `--native-library` work as on Windows.** The functions come from a static library, from `--source`, or from the C library of the target (`strlen`, `qsort`, ...). A function that nothing defines ends the build with the same error as above.
- **The static library is an archive of the target's own tools**, given with its path:

  | Compiler | Compile | Archive |
  |----------|---------|---------|
  | `wasm`, `asmjs` | `emcc -c native.c` | `emar rcs libnative.a native.o` |
  | `nacl` | `x86_64-nacl-clang -c native.c` | `x86_64-nacl-ar rcs libnative.a native.o` |
  | `pnacl` | `pnacl-clang -c native.c` | `pnacl-ar rcs libnative.a native.o` |

- **A P/Invoke method that is not direct throws `DllNotFoundException`** when it is called, whatever its library is. `NativeLibrary.Load` throws the same and `NativeLibrary.TryLoad` returns `false`.
- **Nothing is direct unless it is named**, as on Windows. A program that keeps a P/Invoke method for another system and does not call it here, or catches the exception, builds and runs without the function.
- **The calling convention of the method plays no part**; these targets have one.
- **Memory that crosses to native code** is `malloc` and `free`, see [SPEC.md](SPEC.md#memory-that-crosses-to-native-code).

### `[LibraryImport]`, COM and other native code

How a compiled program works with native code when it runs is in [SPEC.md](SPEC.md#native-code). What to know when writing or linking the native side:

- **`[LibraryImport]` methods** are looked up or bound like any other P/Invoke method, and direct P/Invoke applies to them by the name of their library. What their marshalling supports: [`[LibraryImport]`](SPEC.md#libraryimport).
- **Memory that one side allocates and the other releases** has to come from the allocator .NET uses: `CoTaskMemAlloc` / `CoTaskMemFree` on Windows, `malloc` / `free` on the hosted targets. A function that returns text it keeps itself must not be declared as returning `string`. See [Memory that crosses to native code](SPEC.md#memory-that-crosses-to-native-code).
- **An exception that leaves a method native code called ends the program.** It does not reach a `catch` of the code that made the native call. See [Native calls and the garbage collector](SPEC.md#native-calls-and-the-garbage-collector).
- **Native code that starts threads of its own** and calls the program on them can tell the runtime when such a thread ends, with `void il2x_thread_detach(void);`. Without the call, what the thread had stays until the program ends. See [Threads that native code starts](SPEC.md#threads-that-native-code-starts).
- **COM:** `ComWrappers`, `[GeneratedComInterface]` and `[GeneratedComClass]` work on every target; built-in COM (`[ComImport]`) does not. See [COM objects](SPEC.md#com-objects).
- **ANSI text is UTF-8 on every system** (`CharSet.Ansi`, `UnmanagedType.LPStr`, `Marshal.PtrToStringAnsi`), where .NET uses the code page of the system on Windows.

### Libraries that are marked AOT compatible

IL2X strongly prefers programs whose libraries are all marked AOT compatible:

```xml
<PropertyGroup>
  <IsAotCompatible>true</IsAotCompatible>
</PropertyGroup>
```

A library project with this setting is checked by the analyzers of .NET for reflection and code generation that a compiled program cannot follow, and the .NET SDK writes `[assembly: AssemblyMetadata("IsAotCompatible", "True")]` into the assembly. Such a library finds nothing by name at run time, so a program made of such libraries carries none of the tables described under [Reflection and program size](#reflection-and-program-size).

Libraries that are not marked are supported for compatibility, and compiled as they are. What they do with reflection is what costs size. Measured on a windowed application with Silk.NET, ImGui.NET, Serilog and Newtonsoft.Json, where 19 of the 22 libraries are not marked (msvc, x64, release): the executable is 6.4 MB, and about 2.1 MB of that is there for the reflection of its libraries. About two thirds of the 2.1 MB are tables (type descriptions, interface lists, generic instantiations, methods and attributes of reflectable types), the rest is code that only reflection reaches. A program that uses no reflection pays none of it.

`publish` names the libraries that are not marked, in one warning that is printed whether or not `--verbose` is given:

```text
warning: 2 of 3 libraries in the program are not marked AOT compatible (IsAotCompatible in the project). They are compiled anyway, but the reflection such libraries use can make the program larger: Newtonsoft.Json, Plugin.Windows
```

- A library is an assembly other than the program's own that has code in the compiled program. An assembly that is referenced but not used is not in the program and not listed.
- The marker is exactly the attribute above. `IsTrimmable` alone does not count: it says the library can be trimmed, not that it was checked for AOT.
- The program's own assembly is never listed. `PublishAot` in an application project leaves no marker in the assembly, so there is nothing to read, and a warning on every program without one would say nothing.
- The core library of IL2X and the IL2X libraries that stand in for .NET (`System.Text.Json`, ...) are not listed.
- It is a warning only: the exit code and the generated program are the same with and without it.
### Reflection and program size

A published program contains only the types and methods it can reach; everything else of its assemblies is left out. Reflection that finds things at run time needs them to be there, so the calls below keep more. A program that makes none of these calls is emitted as before and pays nothing.

| The program calls | What is kept for it | Cost |
|-------------------|---------------------|------|
| `Assembly.GetTypes()` on `Assembly.GetExecutingAssembly()` or `typeof(X).Assembly`, directly or through a local that is set once | A runtime description (name, base type, kind) of every type of **that assembly**, used or not, and a table of them | About 0.3 KB per type that was not already described |
| `Assembly.GetTypes()` on any other assembly object | The same for **every assembly** of the program, the core library included | A console program with two types of its own grew from 168 KB to 413 KB (889 core library types; msvc, x64, release) |
| `Type.GetConstructors(BindingFlags.Static \| BindingFlags.NonPublic)`, `Type.TypeInitializer`, or `RuntimeHelpers.RunClassConstructor` with a handle that is not `typeof(X).TypeHandle` | The static constructors of the listed types and all code they reach | The size of that code; for programs whose types register themselves this is most of the program |
| `Type.GetInterfaces()` | Every interface of every type that has a runtime description, where other programs only keep the interfaces objects are used through | A runtime description per interface that was not already described (about 0.1 KB) and 16 bytes per type and interface it implements (x64) |
| `Type.IsSealed` | One flag in the descriptions of the types | None |
| `Type.IsAssignableFrom()`, `IsSubclassOf()` or `IsInstanceOfType()` | For a type nothing is created of (an interface, a class without objects): the list of the interfaces it implements among those that have a runtime description | 16 bytes per such type and interface (x64); no descriptions are added |
| `Type.GetGenericTypeDefinition()`, `GetGenericArguments()`, `GenericTypeArguments` or `MakeGenericType()` | For every instantiation of a generic type that has a runtime description: the generic type it was made of and its type arguments, each with a runtime description. `MakeGenericType` finds the instantiations the program uses somewhere (a `typeof` is enough to make one part of the program) and the ones it was published with (`--reflect`, see [Instantiations of generic types](#instantiations-of-generic-types)); for any other it throws `NotSupportedException`, because there is no code for it. | About 70 bytes per instantiation, the descriptions of type arguments that had none included: a console program with 1,459 instantiations of 73 generic types grew by 98 KB (msvc, x64, release) |
| `Array.CreateInstance()` or `Type.MakeArrayType()` | A table of the array types that have a runtime description, and for each of them what an array the program creates itself has: its implementations of the interface methods the program calls. They find the array types the program uses somewhere (it creates such an array, or names the type in a `typeof` or a cast) and the ones it was published with (`--reflect`, see [Array types](#array-types)); for any other they throw `NotSupportedException`. | 8 bytes per array type (x64), and the interface methods of the array types the program names but never creates: a windowed program with 283 array types, 26 of them never created, grew by 40 KB (msvc, x64, release) |
| `Array.GetValue()` | For every value type that is the element type of an array the program creates (of a `Nullable<T>`: the `T`): what an object of it has, its implementations of the virtual and interface methods the program calls. The runtime boxes the elements, so no code of the program has to box a value of the type. | Those methods, where nothing else kept them |
| `Enum.ToObject()`, `Enum.Parse()` or `TryParse()` with a `Type`, `Marshal.PtrToStructure()` with a type that is not named at the call (`typeof(X)`), or `MethodBase.Invoke()` | The same for every value type that has a runtime description: these box a value of a type that is only known at run time. | Those methods: a console program with 24 value types its code never boxes grew by 25 KB (msvc, x64, release) |
| `Type.GetType()` or `Assembly.GetType()` with a name that is not a constant where it is called, or with the name of an array or of an instantiation of a generic type | A table of the types that have a runtime description, and a description of the type whose code makes the call (which tells its assembly). They find the types the program uses in a way that needs a description (it creates objects of the type, names it in a `typeof` or a cast, ...) and the ones it was published with (`--reflect`); for any other name they return `null`, or throw `TypeLoadException` when asked to throw. See [Types by name](#types-by-name). | 8 bytes per type that has a runtime description (x64): a windowed program with 5,702 of them carries a table of 46 KB (msvc, x64, release) |
| `MethodInfo.MakeGenericMethod()` | The reflectable types list their generic methods (`Type.GetMethods`, `GetMethod`), and the instantiations of those methods that are part of the program can be called (`MethodBase.Invoke`). `MakeGenericMethod` finds the instantiations the program calls somewhere in its code and the ones it was published with (`--reflect`, see [Instantiations of generic methods](#instantiations-of-generic-methods)); for any other it throws `NotSupportedException`, because there is no code for it. A type that is not reflectable has no methods to find, as before. | About 0.1 KB per generic method of a reflectable type, and about 0.3 KB per instantiation the program calls (msvc, x64, release). Such an instantiation stays a function of its own where it was copied into its callers before. |
| `MethodInfo.CreateDelegate()` or `Delegate.CreateDelegate()` with a `MethodInfo` | A table of the delegate types that have a runtime description, each with the types its `Invoke` method returns and takes; an object of each of them can be made. The methods of the reflectable types keep a function of their own that a delegate can hold, and the instance methods of reflectable value types an entry that takes the boxed value. A delegate can be made of a method of a reflectable type (`--reflect`, see [Reflectable assemblies and types](#reflectable-assemblies-and-types)) or of a method the program makes a delegate of somewhere, for a delegate type the program has: a static method, an instance method with its object, a static method with its first argument, and an instance method that is not virtual with the object as the first argument of the delegate. The method has to fit the delegate type as in .NET (the same value types, reference types that can be used as the ones the delegate type names); `ArgumentException` otherwise. A virtual method bound to an object is the override of the class of that object when that class is reflectable. `NotSupportedException` for generic methods, for a delegate closed over a null reference, and for a virtual method that is to be called on the first argument of the delegate. `Expression.GetDelegateType`, `GetFuncType` and `GetActionType` find the `Func` or `Action` type of a list of types with `MakeGenericType`; expression trees themselves do not exist. | 32 bytes per delegate type and 8 bytes per parameter (x64); the functions of the methods of the reflectable types where nothing else in the program calls them |

#### Reflectable assemblies and types

Code that finds things at run time (plug-ins that are looked up by name, serializers) reaches types nothing in the program names. IL2X does not guess what such code needs: the program is published with the names of what has to stay reflectable. The one thing that is read from the code is the name of an assembly that is loaded by name (see [Assemblies that are loaded by name](#assemblies-that-are-loaded-by-name)).

```text
il2x publish App.dll --reflect Plugin.Windows,Plugin.Linux --reflect App.Settings
```

A name is the simple name of an assembly (its file name without the extension), the full name of a type of the program (`Namespace.Name`, nested types as `Outer+Inner`), an instantiation of a generic type (see [Instantiations of generic types](#instantiations-of-generic-types)), an instantiation of a generic method (see [Instantiations of generic methods](#instantiations-of-generic-methods)), or an array type (see [Array types](#array-types)). A name that is none of these is an error. Everything that is not named is compiled exactly as without the option.

| Named | What is kept for it | Cost |
|-------|---------------------|------|
| An assembly | The assembly is part of the program even when nothing references it (its file has to be where the program's assemblies are, or in a `--reference-path`), so `Assembly.Load("Name")` finds it. Every type it defines has a runtime description and is listed by `Assembly.GetTypes()`. | About 0.3 KB per type that was not already described |
| A type | A runtime description of the type. | About 0.3 KB |
| An instantiation of a generic type | The instantiation is part of the program like one the program uses itself, with a runtime description, so `MakeGenericType` finds it. The rows below apply to it like to a named type. | See [Instantiations of generic types](#instantiations-of-generic-types) |
| An instantiation of a generic method | The type that declares the method is reflectable as if it had been named. In a program that calls `MethodInfo.MakeGenericMethod` the instantiation is part of the program like one the program calls itself, so it is found; in any other program nothing more is kept. | See [Instantiations of generic methods](#instantiations-of-generic-methods) |
| An array type | A runtime description of the array type, so `Array.CreateInstance` and `Type.MakeArrayType` find it. None of the rows below apply to it: an array has no constructors or members to keep. | See [Array types](#array-types) |
| A named type, or a type of a named assembly, in a program that calls `Activator.CreateInstance` with a type it only knows at run time | Every constructor of the type, public or not, and the code that picks the one the arguments match (`Activator.CreateInstance(type)`, `(type, args)`, `(type, nonPublic)`). | The constructors and everything they reach. The type counts as created, so its implementations of the virtual and interface methods the program calls are kept as well. |
| A named type, or a type of a named assembly, in a program that makes an object of a type it only knows at run time without running a constructor (`RuntimeHelpers.GetUninitializedObject`, `FormatterServices.GetUninitializedObject`) | An object of the type can be made with every field zeroed, a value type as a box of its default value. Abstract classes, interfaces, strings, arrays and generic types without type arguments are refused as in .NET. | The type counts as created, so its implementations of the virtual and interface methods the program calls are kept. No constructor is kept for it. |
| A named type, or a type of a named assembly, in a program that reads or writes fields of a type it only knows at run time (`FieldInfo.GetValue`, `SetValue`) | Every field of the type, and two generated functions per type that read and write them. Fields of pointer and `ref struct` types cannot be accessed. | About 0.1 KB per field (msvc, x64, release), and the field types count as boxed |
| A named type, or a type of a named assembly, in a program that asks a type it only knows at run time for its methods or constructors (`Type.GetMethods`, `GetMethod`, `GetConstructors`, `GetConstructor`) | Every method and constructor the type declares, with its name, its parameters, its attributes and a generated function that calls it (`MethodBase.Invoke`, `ConstructorInfo.Invoke`). Classes with a constructor count as created, so their virtual methods are kept too. Methods with by-ref, pointer or `ref struct` parameters are not listed, and generic methods only in a program that calls `MethodInfo.MakeGenericMethod` (see [Instantiations of generic methods](#instantiations-of-generic-methods)). A base class that is not reflectable adds no methods: name `System.Object` to list `ToString` and the like. | The code of the methods, which is no longer left out when nothing else calls it, and about 0.5 KB per method (msvc, x64, release) |
| A named type, or a type of a named assembly, in a program that asks a type it only knows at run time for its properties (`Type.GetProperties`, `GetProperty`, `GetMembers`, `GetMember`) | Every property the type declares (`PropertyInfo.GetValue`, `SetValue`, the accessors), and what the row above keeps: the accessors are methods of the type. A property of a base class is left out when a more derived class declares one with the same name. | The row above, and about 20 bytes per property |
| A named type, or a type of a named assembly, in a program that asks a type it only knows at run time for its events (`Type.GetEvents`, `GetEvent`, `GetMembers`, `GetMember`) | Every event the type declares (`EventInfo.EventHandlerType`, `AddEventHandler`, `RemoveEventHandler`, the methods that add and remove handlers), and what the row for methods keeps: those two are methods of the type. An event of a base class is left out when a more derived class declares one with the same name, as in .NET. No event has a method that raises it (`RaiseMethod` is `null`), which is what .NET answers for events written in C#. | The row for methods, 16 bytes per reflectable type and about 30 bytes per event (x64) |
| A named type, or a type of a named assembly, in a program that asks a type or a member for custom attributes where the compiler cannot answer (the attribute type is only known at run time, or attributes of that type exist in the program) | The custom attributes of the type and of its fields, properties and events, created by generated code with every question, like those of methods and parameters. With `inherit` a type has the attributes of its base classes; an overriding method or property does not have those of what it overrides. In such a program every type that is not reflectable answers that it and its members have no attributes, whatever they have in .NET; a program published without the option still gets the compile-time answer or the error described above. | The code that creates each attribute: about 0.1 KB per attribute (msvc, x64, release), and the attribute classes with their constructors |
| A named assembly, in a program that asks an assembly for attributes the compiler cannot rule out | The attributes of the assembly (`assembly.GetCustomAttribute<T>()`, `GetCustomAttributes`, `IsDefined`), created by generated code with every question. Attributes of the namespaces compilers use for themselves (`System.Runtime.CompilerServices`, `System.Diagnostics`, ...) and of types the program cannot contain are left out. | The attribute types with their constructors, and a runtime description of every type an attribute names with `typeof` |

Asking any other assembly for its attributes throws `NotSupportedException`, unless no attribute of the type that is asked for is applied anywhere in the program: that question is answered with "none" when the program is compiled, as before.

`Activator.CreateInstance` with a type that is neither named at the call (`typeof(X)`) nor reflectable throws `NotSupportedException`, and so does reading or writing a field of a type that is not reflectable. The members of an enum can be read without the option (`field.GetValue(null)`).

`RuntimeHelpers.GetUninitializedObject` and `FormatterServices.GetUninitializedObject` need the option only for a type the program has no objects of. A type that is named at the call (`typeof(X)`, also `typeof(T)` in generic code) always works, and so does a type that is only known at run time when the program creates objects of it somewhere (for a value type: boxes one). Any other type throws `NotSupportedException`: a compiled program does not contain what objects of it need. Two differences from .NET are in [SPEC.md](SPEC.md#objects-made-without-a-constructor).

`TypeDescriptor.GetProperties`, `GetEvents` and `GetAttributes` (`System.ComponentModel`) are built on the rows above: they find the properties, events and attributes of reflectable types, and a program that calls them pays what those rows cost. For any other type they answer with an empty list where .NET lists its members. A class that derives from `PropertyDescriptor` or `EventDescriptor` itself, and the lists of descriptors, need no option. Neither does an object that describes itself (`ICustomTypeDescriptor`, `CustomTypeDescriptor`): the methods of `TypeDescriptor` that take an object ask it, as .NET does, and only fall back to its type when they are told to (`noCustomTypeDesc`). Where they differ from .NET is in [SPEC.md](SPEC.md#typedescriptor).

A generic type without type arguments (`typeof(List<>)`) is only a name in a published program: see [SPEC.md](SPEC.md#generic-types-and-methods).

##### Instantiations of generic types

A published program contains the instantiations of generic types it uses somewhere. Code that puts one together at run time (a serializer that reads a `List<int>` property makes the list with `typeof(List<>).MakeGenericType(typeof(int))`, creates it and calls its members) needs it to be there with its constructors and members, so such an instantiation is named:

```text
il2x publish App.dll --reflect "System.Collections.Generic.List<System.Int32>;System.Collections.Generic.Dictionary<System.String,App.Item[]>"
```

The generic type and every type argument are written with their full names (`System.Int32`, not `int`). A type argument can be an instantiation again or an array (`App.Item[]`); a nested type is written `Outer<A>+Inner<B>`. The spelling `Type.ToString()` prints means the same: ``System.Collections.Generic.List`1[System.Int32]``. Either spelling goes in quotes on a command line. In a project file `<` is written `&lt;` (`<IL2XReflect>System.Collections.Generic.List&lt;System.Int32&gt;</IL2XReflect>`). A `,` between type arguments does not end a name.

`MakeGenericType` throws `NotSupportedException` for an instantiation the program does not contain; the message names it in the spelling the option takes:

```text
'System.Collections.Generic.List`1[System.Int32]' is not part of the compiled program: only the instantiations of a generic type that the program uses exist. Publishing the program with it as reflectable keeps it (--reflect "System.Collections.Generic.List`1[System.Int32]").
```

What a named instantiation costs depends on what the program does with types it only knows at run time, like for every reflectable type (msvc, x64, release, measured with `List<Guid>` in a program that does not use it otherwise):

| The program | Cost of the named `List<T>` |
|-------------|------------------------------|
| creates it (`Activator.CreateInstance`) and uses it through `IList` | About 11 KB: its constructors and what the interfaces it is used through call |
| also asks types for their methods or properties | About 100 KB for the first one: every method `List<T>` declares with the code it reaches (sorting, searching, the read-only wrapper, ...) and a generated function that calls it. Each further `List<T>` was 43 to 55 KB in a program with Newtonsoft.Json, which shares part of that code |

##### Instantiations of generic methods

A published program contains the instantiations of generic methods it calls. Code that makes one at run time (`typeof(Util).GetMethod("Convert").MakeGenericMethod(type).Invoke(...)`) finds an instantiation when two things hold: the type that declares the method is reflectable, and the instantiation is part of the program. It is part of the program when the code of the program calls it somewhere (`Util.Convert<int>(...)`), or when the program is published with it:

```text
il2x publish App.dll --reflect "App.Util::Convert<System.Int32>;App.Util::Pair<System.String,App.Item[]>"
```

The name is the type that declares the method, `::`, the name of the method and its type arguments, all types written as for [instantiations of generic types](#instantiations-of-generic-types): full names, `<...>` or `[...]` around the type arguments, `&lt;` for `<` in a project file. A method of a generic type is named with the type arguments of the type (`App.Box<System.Int32>::Combine<System.String>`). The name stands for every generic method of that type with that name and that many type parameters. Naming a method names its type as well: the type is reflectable without being named on its own. A type or method that does not exist is an error.

`MakeGenericMethod` throws `NotSupportedException` for an instantiation the program does not contain; the message names it in the spelling the option takes:

```text
'App.Util::Convert<System.Int32>' is not part of the compiled program: only the instantiations of a generic method that the program calls exist. Publishing the program with it as reflectable keeps it (--reflect "App.Util::Convert<System.Int32>").
```

A named instantiation costs the code of the method for those type arguments with everything it reaches, and about 0.3 KB for its description and the generated function that calls it (msvc, x64, release). It costs nothing in a program that never calls `MakeGenericMethod`: the name then only makes the type reflectable.

What a generic method that is found this way does not tell, and what is never listed, is in [SPEC.md](SPEC.md#generic-types-and-methods).

##### Array types

`Array.CreateInstance(elementType, length)` and `elementType.MakeArrayType()` make an array type out of an element type at run time. A published program contains the array types it uses somewhere: the ones it creates arrays of, and the ones it names in a `typeof` or a cast. Those are found. An array type the program never mentions (a serializer that fills an `Item[]` property the program only ever reads) is named:

```text
il2x publish App.dll --reflect "App.Item[];App.Item[][];System.Int32[,]"
```

The element type is written with its full name, followed by `[]`, or by `[,]`, `[,,]`, ... for an array of more dimensions. Several of them are read as `Type.ToString()` prints them: `App.Item[][,]` is a two-dimensional array of `App.Item[]`. The element type can be an instantiation of a generic type (`System.Collections.Generic.List<App.Item>[]`); naming the array does not make that instantiation reflectable.

For an array type the program does not contain, both throw `NotSupportedException`; the message names it in the spelling the option takes:

```text
'App.Item[]' is not part of the compiled program: only the array types that the program uses exist. Publishing the program with it as reflectable keeps it (--reflect "App.Item[]").
```

A named array type costs its runtime description, about 0.3 KB, and in a program that calls `Array.CreateInstance` or `Type.MakeArrayType` its implementations of the interface methods the program calls on arrays (about 1.5 KB per array type in a program with Newtonsoft.Json; msvc, x64, release). Nothing is added to a program that calls neither.

Arrays with lower bounds other than 0 do not exist: see [SPEC.md](SPEC.md#arrays).

Listed types are the ones `Assembly.GetTypes()` returns, in metadata order, nested types included. Generic type definitions (`List<>`) are not listed. Methods, properties and instance constructors of a listed type are not kept by the listing; only its static constructor can be found and run.

##### Types by name

`Type.GetType("App.Item")` with a name that is written where the method is called is answered when the program is compiled, and makes the type part of the program. A name that is only known when the program runs (it is read from a file, or put together) is looked up among the types the program has a runtime description of: the ones it uses in a way that needs one, and the ones it was published with. A type the program never mentions is not there to be found, so code that finds types by name (a serializer that reads the name of a type from its input) needs them named:

```text
il2x publish App.dll --reflect App.Item --reflect "App.Item[]"
```

Names are written like .NET writes them: `Namespace.Name`, nested types as `Outer+Inner`, arrays with `[]` or `[,]` behind the element type, instantiations of generic types with their type arguments in brackets (``System.Collections.Generic.List`1[System.Int32]`` or ``System.Collections.Generic.List`1[[System.Int32, System.Private.CoreLib]]``), and the name of the assembly behind a comma (`App.Item, App`, also with `Version=...` behind it). As in .NET, a name without an assembly is looked for in the assembly of the code that calls `Type.GetType` and then in the core library, and `Assembly.GetType` looks in that assembly only.

For a name the program has no type of, both return `null`; with `throwOnError` they throw `TypeLoadException`, and `FileNotFoundException` for an assembly that is not part of the program. The message names the type in the spelling the option takes:

```text
Could not load type 'App.Item'. The program has no runtime description of a type with that name: it only contains the types it uses. Publishing the program with the type as reflectable keeps it (--reflect "App.Item").
```

This holds for the types of the core library too: `Type.GetType(name)` does not find `System.Int32` in a program that never boxes an `int` or names the type.

How names are compared differs from .NET in a few points: see [SPEC.md](SPEC.md#types-by-name).

##### Assemblies that are loaded by name

An assembly whose name is written in the code where it is loaded is reflectable without being named: it is treated exactly like an assembly named with `--reflect`, with the costs of the table above. Before a program is compiled, its IL is scanned once for a string literal that is given to `Assembly.Load`:

- as the argument of the call: `Assembly.Load("Plugin.Windows")`, also as a display name (`"Plugin.Windows, Version=1.0.0.0, ..."`);
- as the argument of a method that passes that parameter on unchanged to `Assembly.Load`, or to another method that does: `TryAdd("Plugin.Windows")` with `static bool TryAdd(string name) { ... Assembly.Load(name) ... }`. Libraries that try their back ends one after the other are written like this.

A literal that names no assembly of the program and no file where its assemblies are looked for changes nothing, as do the names of the core library. `publish` prints one line for each assembly it keeps this way.

The scan is deliberately simple. It does not see a name that reaches the call any other way (a field, a local variable, an array, a string that is put together or read from a file) or that is passed through a delegate or an overriding method: `Assembly.Load` throws `FileNotFoundException` for such an assembly unless it is named with `--reflect`, as .NET does for a name without a file; nothing is loaded at run time. The message names the assembly and says that it was not compiled into the program and can be added with `--reflect <name>`. It does not know which code runs either, so a call in code the program never reaches keeps its assembly too; that can only make the program larger. A program without such a literal is compiled exactly as before, and types are never detected: what a serializer inspects still has to be named.

Only the assemblies that refer to `Assembly.Load`, or to a method that passes a name on to it, are read for this. The scan took about 0.05 s of the 13 s it takes to compile a large windowed application whose libraries load their back ends this way, and takes nothing measurable in a program without such calls.

---

## `test`

```text
il2x test [options]
```

Each test is a console project under the tests directory. The test programs are built with the symbol `IL2X` defined, as a project that `publish` builds is (see [A C# project](#a-c-project)). Project metadata can set expected exit code (`IL2XExpectedExitCode`), arguments (`IL2XArguments`), embed limit (`IL2XEmbedResources`), reflectable assemblies and types (`IL2XReflect`, see `--reflect`), messages the compiler has to give for the program (`IL2XExpectedDiagnostics`, one per line as printed), errors the compiler has to refuse the program with (`IL2XExpectedErrors`, one per line as printed: such a test passes when no executable is built and every one of them was given), input kind (`IL2XInput`: assembly / `launcher` / `single-file`), and preprocessor definitions the program is compiled with as `--define` gives them (`IL2XDefines`, separated by `;`), for a test of something only a special build of the runtime can show. A test that a known bug of a compiler fails names the bug, the line of its expected output the bug changes and what that line then reads, `<KnownCompilerBug Include="gcc-x64-vector-loop" Expected="..." Actual="..." />`: in a run whose compiler reported that bug for its build, exactly that output (the right exit code, and every other line as expected) is printed as `KNOWN` and counted as "with a known compiler bug" in the summary, under the warning of the bug, and the run still ends with exit code 0 when nothing failed. Any other difference is a failure, and so is the same difference with a compiler that did not report the bug. Three tests have such an item so far: `Vectors` (`gcc-x64-vector-loop`), `Arithmetic` (`msvc-nan-comparison`, the C compilers of Visual Studio 2017 and 2019, so `msvc` for `win-xp` to `win-8`) and `BigIntegers` (`msvc-struct-copy`, the C compiler of Visual Studio 2019, so `msvc` for `win-7` and `win-8`). The P/Invoke methods the linker binds are project items under the names of .NET Native AOT, `<DirectPInvoke Include="library" />`, `<DirectPInvoke Include="library!function" />` and `<DirectPInvokeList Include="file" />` (the file relative to the project; see [Direct P/Invoke](#direct-pinvoke)), and so is a static library that becomes part of the program, `<NativeLibrary Include="file" />`. A test cannot carry a library for every compiler, so it names a C source there (`<NativeLibrary Include="SuiteNative.c" />`): the runner builds it into a static library with the compiler of the run (`Tests/out/<test>/native/<compiler>`; with the Clang of the LLVM target in a run of that target, `native/llvm`) and passes that as `--native-library`. A test of library output says what its program is built as, with the values of the options of `publish` (`IL2XOutputType`: `library`; `IL2XOutputLibrary`: `static` or `dynamic`, and without it the kind `publish` writes when none is named, the dynamic one), and names the C file of the application that hosts it, `<LibraryHost Include="Host.c" />`: the runner builds that file with the compiler of the run (with `--compiler llvm`: with Clang as the C target uses it), links it with the library and with what the library names for its host (`bin/<compiler>/host` next to the library), and the host is what is run and compared. A dynamic library is copied next to the host, which looks for it there (on Linux and macOS by a run path that names its own directory). A library test of the Java target names a Java file instead, `<LibraryHost Include="Host.java" />`, with a class `Host` without a package: a run with `--compiler javac` compiles it against the jar with the `javac` that lies beside the Java of the run (`javac --release 17 -cp <jar> -d host Host.java`, so such a test needs a JDK) and starts its `main` with the jar on the class path; `LibraryExportsJava` and `LibraryShutdownJava` are those tests. A test with a host in Java is skipped with every other compiler, and one with a host in C with `javac`. With `<IL2XLibraryHostLoads>true</IL2XLibraryHostLoads>` (and `IL2XOutputLibrary` `dynamic`) the host is built without the library, which is put next to it, and loads it itself when it runs: `LibraryLoaded` is that test, with a host that asks the library for `IL2X_Main`, `IL2X_Shutdown`, `il2x_thread_detach` and four exported methods by name (`LoadLibrary` and `GetProcAddress`, `dlopen` and `dlsym`) and calls them from five threads; one of the methods counts in a thread static field. `LibraryArguments` gives `IL2X_Main` arguments with characters outside ASCII and one outside the basic plane as UTF-8, and its program prints them as code points; `LibraryArgumentsWide` is the same program with a host that calls `IL2X_MainW` with the same texts as UTF-16, and every platform but Windows skips it. `LibraryHost` is the test of the static kind, and `LibraryHostDynamic` is the same program and the same host with the dynamic kind: its project names the two source files of the other. `LibraryShutdown` and `LibraryShutdownDynamic` are a pair of the same form, with a program that runs until its host calls `IL2X_Shutdown`, and `LibraryShutdownThreads` is that host with a program of two threads, with `LibraryShutdownThreadsStatic` for the static kind. `LibraryExports` and `LibraryExportsDynamic` are a pair too: the program exports methods, and its host, which declares each of them itself, calls them with every kind of value (structs by value among them) and from five threads at once. A run for a hosted platform skips every test of library output with one reason: those platforms build executables only. The project file is read as it is written, without evaluating properties or conditions. `ExpectedOutput.txt` / `Input.txt` sit next to the project; A run with a SIMD level uses `ExpectedOutput.<level>.txt` (for example `ExpectedOutput.x86-64-v3.txt`) where the test has it, and `ExpectedOutput.txt` otherwise. A run with `--simd-vector` looks for `ExpectedOutput.<level>+<choices>.txt` instead, the level as it was given (`none` without one) and the choices in the order `vector64`, `vector128`, `vector256`, `vector512`, `vector`: `ExpectedOutput.x86-64-v3+vector256=sse4.2,vector=sse4.2.txt`. No other name is tried. A run of a desktop compiler for Linux or macOS reads `ExpectedOutput.linux.txt` or `ExpectedOutput.macos.txt`, then `ExpectedOutput.unix.txt`, where the test has one: for a test whose output is different there on purpose (`LineEnds`: the line end of the system; `Uris`: a path that begins with `/` is a file). A hosted compiler reads the file of its own name (`ExpectedOutput.wasm.txt`, ...), then `ExpectedOutput.hosted.txt`, then `ExpectedOutput.unix.txt`. A test that is written against Windows itself is skipped on the other desktop systems, with the reason (`LibraryImport`, which calls `msvcrt.dll`).

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `--tests` | directory | `Tests` (found automatically) | Directory of test projects. |
| `--filter` | text (repeatable) | all tests | Only tests whose name contains the text. |
| `-c`, `--compiler` | same names as publish, with or without a version | as publish | The compiler to test, which says what the tests are compiled to: `msvc`, `clang` or `gcc` for C, `llvm` for LLVM IR ([Testing the LLVM target](#testing-the-llvm-target)), `javac` for the class files of a JVM ([Testing the Java target](#testing-the-java-target)). One per run: a list, or the option given twice, is an error; testing another compiler is another run. A hosted platform is tested with `--platform wasm-2.0` (`asmjs`, `nacl`, `pnacl`), which brings its compiler. |
| `--java-home` | directory | `IL2X_JAVA_HOME`, then `java` on the `PATH`, then `JAVA_HOME` | Java target only: the Java that runs the programs, by the directory its `bin` directory is in. See [Testing the Java target](#testing-the-java-target). |
| `--target` | `jvm-17` | with `javac`: `jvm-17` | With `--compiler javac`: the Java the programs are written for. An error with every other compiler, as for publish. |
| `--gc` | `portable`, `boehm`, `none` (list) | `portable` | GCs to test. Boehm only on Windows, macOS, and Linux (same allow-list as publish). |
| `--gc-stress` | flag | off | PortableGC stress collects (compile-time). |
| `--gc-roots` | `conservative`, `precise` | `conservative` | LLVM target only: every test is built with that way of finding roots, see [Testing the LLVM target](#testing-the-llvm-target). |
| `--jit` | flag | off | LLVM target only, at `--optimization-level 2` or `3` and without `--debug`: every test is built with `--jit` and started three times. See [Testing the LLVM target](#testing-the-llvm-target). |
| `--layout` | `types`, `single` (list) | `types` | Output layouts to test. |
| `--simd-level` | same as publish | `none` | The SIMD level every test of the run is built for. One value. The CPU of this machine has to have the level: nothing checks that, and a test built for more ends with an illegal instruction. A run with a level writes to the same `Tests/out/<Test>/<gc>-<layout>` as a run without. |
| `--simd-vector` | same as publish | what the level gives each type | The instructions single vector types run on in every test of the run. The CPU of this machine has to have the build level. |
| `--simd-extension` | same as publish | none | Instruction sets on top of the level in every test of the run. The CPU of this machine has to have each of them. |
| `--no-simd` | flag | off; always on for the hosted compilers | As for publish: `--simd-level`, `--simd-vector` and `--simd-extension` are dropped with a note, and the run is the default one, checked against the plain `ExpectedOutput.txt`. |
| `--configuration` | `debug`, `release` | `release` | The configuration `dotnet` builds the test programs in. Any other one than `release` is written to `Tests/bin/<Configuration>` (`Tests/bin/Debug`), so the programs of a default run stay what they are, and the run then tests the programs of that folder. In the debug configuration the C# compiler does not optimize and `DEBUG` is defined. It is the configuration of the C# build and of nothing else, for every compiler: the tests are compiled and run as without it. A run that is not optimized is `--optimization-level 0`, with `--debug` for debug information. |
| `--optimization-level` | `0`, `1`, `2`, `3` | `2` | As for publish (C and LLVM targets). The host of a library test is built at the level of the run, up to `2`. |
| `--debug` | | off | As for publish (C and LLVM targets). |
| `--ide` | `vs` | none | Also generate IDE projects for every test. |
| `--no-build-tests` | flag | off | Do not rebuild test programs with `dotnet` first. |
| `--timeout` | seconds | `60` | Time limit for one test run. |
| `--host` | `node`, `firefox`, `chrome` | the default of the compiler | Where the programs run. The defaults are `node` for `wasm` and `firefox` for `asmjs`, and **asm.js has no other host**: its programs run in a page of the Firefox named with `--firefox` (see [asm.js](#asmjs)). `chrome`: **NaCl** and **PNaCl** in a page of a Chrome that still has Native Client instead of `sel_ldr` (needs `--platform nacl` or `--platform pnacl`); `--chrome` (or `IL2X_CHROME`) names its `chrome.exe`. See [NaCl and PNaCl in Chrome](#nacl-and-pnacl-in-chrome). |
| `--3rdparty` | directory | found automatically | Native third-party libraries. |
| `--gcc`, `--clang`, `--emsdk`, `--emsdk-node`, `--asmjs-emsdk`, `--nacl-sdk`, `--nacl-sel-ldr`, `--python27`, `--firefox`, `--chrome` | path | environment variable of the tool, then PATH | Same as publish. See [Tool locations](#tool-locations). |
| `--remove-bounds-checks`, `--remove-null-checks`, `--no-stack-nulling`, `--no-inline`, `--no-optimize` | flags | off | Same IL pipeline options as publish. |
| `-v`, `--verbose` | flag | off | Print compiler warnings and full failed-build output. |
| `--platform` | same as publish | `auto` | The system the tests are built for, with its version (see [Platforms](#platforms)). The tests of a system are built on that system, and a run for an older version of it (`--platform win-7` on Windows 11) builds every test for that version and runs it here. A test with an expected output of its own for a system is found by the system, not by the version (`ExpectedOutput.linux.txt`). |
| `--arch` | same as publish | this machine | The processor the tests are built for. The compiler of the run has to build for it here; one that does not is an error before any test. Tests of another processor than the one of this machine are built and not run: they are skipped with that reason, or packaged with `--package`. Desktop compilers of the C target only. |
| `--package` | directory | none | Do not run the tests: make a [test package](#tests-for-another-machine) of the programs that were built. Desktop compilers of the C target and the LLVM target, Linux and macOS only. |
| `--package-results` | directory | none | Build nothing: give the verdict for a test package that was run on another machine. No other option goes with it. |

Root mode follows the same internal platform table as publish (no user rooting flags). Until that table fully owns selection, the test harness may keep an **undocumented internal** override for suite cells only; it is not part of the product CLI.

A run tests one target and one compiler, and only **one run at a time**: runs share `Tests/out/<Test>/<gc>-<layout>`, so two of them at once race.

### Tests for another machine

A program runs only on the processor it was built for, and never under emulation ([Native architecture](#native-architecture)). So the tests for a machine that cannot build them, because it is slow or has no compiler, are built on another one and run there:

```text
il2x test --compiler gcc --arch riscv64 --package out/riscv64      on the machine that builds
sh run-tests.sh                                                        on the machine the programs are for, in the copied directory
il2x test --package-results out/riscv64                            on the machine that built, with the directory copied back
```

`--package <dir>` builds every test as a run does and, in place of running it, copies the directory of its executable into the package, with its arguments, its standard input, the expected output of the run and the expected exit code. A test the compiler has to refuse (`IL2XExpectedErrors`) and the messages a test expects of the compiler are checked while building; such a line reads `PASS` or `FAIL`, a packaged test `BUILT`. The directory is emptied first, and only when it is empty or holds a package. `--arch` is not needed for a package: the tests of this machine's processor can be packaged for another machine of the same kind.

Without `--platform` the programs are for the system of the machine that builds. Where the machine that runs them has an older one (a Linux with an older kernel), name its platform (`--platform linux-standard-6`): a program for a newer system ends at its start there and says so.

`run-tests.sh` needs a POSIX shell and the tools every such system has (`cmp`, `tr`, `sed`, `sleep`, `kill`): no IL2X, no .NET, no compiler. It starts each program in its own directory with its arguments and input, ends one that runs longer than the `--timeout` of the build (`IL2X_TEST_TIMEOUT=<seconds>` sets another limit), and writes what the program printed and its exit code to `results/<test>.<configuration>/` (`output`, `error`, `exit-code`). It prints `PASS` or `FAIL` for each test and exits with 1 when one failed. Arguments are texts: only the tests whose name contains one of them are run.

`--package-results <dir>` reads those results and compares them as a test run does, with the same messages for a difference (the first line that differs, the exit code, what the program wrote to standard error). Its verdict is the one that counts; the script's own is the same except where a program writes a carriage return.

```text
run-tests.sh
tests/<test>.<configuration>/label, command.sh, input, expected-output, expected-exit-code
tests/<test>.<configuration>/bin/           the directory of the executable, as it was built
results/<test>.<configuration>/output, error, exit-code
```

`gcc` is not part of the tests on Windows, where it is [not supported](#c-target-options): it is never the default compiler, and `--compiler gcc` ends the run with the same error as publish before any test is built. Every run of the C target on Windows also checks that the compiler gives that error.

### Testing the LLVM target

`test --compiler llvm` compiles every test for the [LLVM target](#llvm-target-options) and runs it. The target has one toolchain (the Clang of the LLVM toolset of Visual Studio on Windows, the newest Clang of the `PATH` on Linux and macOS, or the one of the version that was named: `--compiler llvm-22`) and one layout, so a run has one configuration for each collector: `--gc portable` (the default) and `none`. The results are listed as `[llvm, portable-types]`, and a test is written to `Tests/out/<Test>/<gc>-types/llvm`, next to the `c` directory of the C target. When that Clang is not installed, the run ends with an error before any test is built.

The options of such a run are `--tests`, `--filter`, `--gc`, `--gc-stress`, `--gc-roots`, `--platform`, `--arch`, `--configuration`, `--optimization-level`, `--debug`, `--no-build-tests`, `--timeout`, `--3rdparty`, `--simd-level`, `--simd-vector`, `--simd-extension`, `--no-simd`, `--jit`, `--package`, the IL pipeline options and `--verbose`. **Every other option is an error**, as for publish: `--layout`, `--ide`, `--host` and the tool locations. A run with `--simd-level` builds every test for that level and compares with the expected output of the level, as on the C target; the CPU of this machine has to have the level.

A test passes on the same terms as on the C target: its exit code and its output are the expected ones, from the same `ExpectedOutput.txt`. Where the target differs from the C target on purpose, the test has `ExpectedOutput.llvm.txt` next to it, and a run of this target reads that file instead (`ExceptionEdges`, for the order of exception filters and `finally` blocks); under `--gc-stress` `ExpectedOutput.stress.txt` comes first, as on the C target. A test that uses something the target cannot generate yet fails with the error of the compiler (`... not supported by the LLVM target yet`); no test of the suite does today. `LiveSlots` is skipped: it checks that a local that is no longer used does not keep its object alive, and the target scans its stacks conservatively. With `--gc-roots precise` every test is built with precise roots: `LiveSlots` runs and passes, and `GcConservativeHazards` is skipped in its place. A test whose program the option could not build would be skipped with the error of the compiler (`... is not supported with --gc-roots precise yet`); none is today. With `--gc-stress` such a run is up to three times slower than without the option (the stress build checks every frame it reads), so tests that measure time need a longer `--timeout`, and `AsyncIO` fails one line that expects 40 requests to finish within 1.6 seconds at `--optimization-level 0`. `GcConservativeHazards` is skipped with the option, as `LiveSlots` is without it: it keeps an array alive through a number alone (an `IntPtr` one past its end), which only the conservative scan honours ([`SPEC.md`](SPEC.md#precise-roots-on-the-llvm-target), "A number that looks like an address keeps nothing alive"). What holds either way, an object that lives only as a parameter across a collection, is `GcParameterRoots`. Every other test passes with PortableGC, at the default level, at `--optimization-level 0` with `--debug`, and with `--gc-stress`. With `--gc none` the tests that wait for a collection fail (finalizers, weak references, what a thread leaves behind), as they do on the C target: that collector frees nothing.

**`test --compiler llvm --jit`** builds every test with [`--jit`](#llvm-target-options) and starts it three times; a test that is built as a library is skipped, since `--jit` is for executables. The first start has to compile the program and run it; the second and the third have to run it from the cache without compiling. Each start has to give the expected exit code and output, within the time limit of `--timeout`, which for the first start includes the compile. The programs get `IL2X_JIT_LOG=1`, and the run reads from what the loader says whether it compiled. The cache of the run is `Tests/out/jit/cache` (`IL2X_JIT_CACHE`), emptied when the run starts; the cache of the user is never used. The packages share one `LLVM-C.dll`: `Tests/out/jit/LLVM-C.dll`, of which the file next to each executable is a hard link, so the 71 MB are on the disk once. With the first test that passes, the run also checks the cache itself, listed as a test of its own (`the cache of --jit, with <test>`): an entry with one bit changed is made again and the program runs, the start after it does not compile, and with the program file of another build next to the executable and no entry the program ends with exit code 125, its message and nothing on standard output. Only at `--optimization-level 2` or `3`: `--jit` with a lower level or with `--debug` is an error, as for publish, and so is `--jit` without `--compiler llvm`. A test is written to the directory of a run without the option, and its executable there is then the one of `--jit`.

### Testing the Java target

`test --compiler javac` compiles every test for the [Java target](#java-target-options) and runs its jar with a Java of this machine (`java -Xverify:all -jar`, so every class is verified, also where a JVM would trust it). The target has no collector or layout to choose, so a run has one configuration, listed as `[java]`, and the output of a test is in `Tests/out/<Test>/java`.

**The run needs a Java, publishing does not.** Without `--java-home` it is the one of the environment variable `IL2X_JAVA_HOME`, then `java` on the `PATH`, then the one of `JAVA_HOME`; the run prints which one it uses and its version. It has to be the release `--target` names (`jvm-17` by default) or a newer one. A run without a Java is an error before any test. One Java per run: testing another one is another run.

```
il2x test --compiler javac
il2x test --compiler javac --java-home C:\Java\jdk-27
```

**A machine that cannot build the compiler and the test programs, or is too slow to, builds nothing.** Both are IL and the same on every system and processor, so they are copied from a machine that built them: the directory of `il2x.dll` with everything in it (the file `il2x` / `il2x.exe` beside it is a program of the machine that built it and is not used), and `Tests/bin` into the checkout (without the `IL2X.CoreLib.C.dll` each of its directories has: the compiler takes the core library beside itself). The two tests that hand the compiler a launcher of .NET (`ProgramLauncher`, `ProgramSingleFile`) are copied from a machine with the same system, whatever its processor: the compiler only reads a launcher, and the name of the file has no `.exe` there. The run is then started through `dotnet`, in a checkout of the same commit, which has the expected outputs. The RISC-V laptop is run that way, with the launchers of the Linux x64 PC: its own build of the compiler stood still after the restore with the parallel build of `dotnet build`, and on one node (`-m:1 --disable-build-servers`) it takes a multiple of the test run itself. `DOTNET_ROLL_FORWARD=Major` lets a machine that has only a newer .NET than the one the compiler was built for run it.

```
DOTNET_ROLL_FORWARD=Major dotnet <copied directory>/il2x.dll test --compiler javac --no-build-tests
```

The options of such a run are `--tests`, `--filter`, `--platform`, `--target` (`jvm-17`), `--arch`, `--configuration`, `--java-home`, `--no-build-tests`, `--timeout`, `--3rdparty`, `--no-inline`, `--no-optimize` and `--verbose`. **Every other option is an error**, as for publish.

A test passes on the same terms as on the C target: its exit code and its output are the expected ones, from the same `ExpectedOutput.txt`. Where the target differs on purpose, the test has `ExpectedOutput.java.txt` next to it. On Linux and macOS a test that has `ExpectedOutput.linux.txt` / `ExpectedOutput.macos.txt` or `ExpectedOutput.unix.txt` for the desktop programs of those systems is held to that file when it has no `ExpectedOutput.java.txt`: a jar is the same everywhere, but line ends and paths are those of the system it runs on. The target is a subset of IL2X, so besides passed and failed a test can be in one of three more groups, each printed with its reason and counted on its own in the last line:

- **not for this target**: the test is about something a program of this target does not have. Native code, the collector of IL2X, the instruction sets of a processor, `Monitor.TryEnter` and `IDynamicInterfaceCastable` are a list of tests by name (`NotForJava` in `TestCommand.Java.cs`); a test with unsafe code is found by what the compiler says of it. On Windows one more test is of that kind (`NotForJavaOnWindows`): the `java` launcher there gives a program its arguments in the code page of the system, so a test of other characters in arguments cannot pass.
- **later**: the test did not pass, and it is a test of a part of .NET the target leaves out for now and a later version can have. These are a list of tests by name too (`LaterOnJava`), each with its part, and the list is empty today: the vector types, sockets and HTTP, and processes and pipes were on it. Such a test is still compiled and run, and counts as passed when it passes.
- **not yet**: the test did not pass, and the compiler said of its program that it uses something the target or its core library does not have so far (a warning that ends in `throws NotSupportedException when reached`, or an error of that kind). The reason is the first such message. No test is of this kind when the target is whole: the group is where a new test shows up that needs something nobody has decided about. A test of that kind that passes all the same counts as passed, unless its program ended as expected by running into code that was left out (the message of such code on its standard error): a test that expects an unhandled exception would pass with any.

A test that fails without such a message is a failure. The run ends with exit code 1 when a test failed, and with 0 otherwise.

```
145 passed, 0 failed, 0 not yet, 0 later, 73 not for this target in 70.4s
```

Its runs write into `Tests/out` like the runs of the other targets, so it is never run at the same time as one of them.

---

## Hosted compilers and SDK environment

The compilers of Windows, Linux and macOS are discovered on their own: `msvc` and `clang` on Windows, `gcc` where it is supported (not on Windows), each in the version that was named or the newest ([Compiler versions](#compiler-versions)). The compiler of a hosted platform (`--platform wasm-2.0`, `asmjs`, `nacl`, `pnacl`) needs its SDK.

**On Windows the desktop compilers are the ones Microsoft provides.** `msvc` is the newest Visual C++ of the machine that builds for the platform ([Platforms](#platforms)), or the one whose version was named (`msvc-14.29`), and `clang` is the Clang of the newest Visual Studio: its optional component "C++ Clang tools for Windows" (`VC\Tools\Llvm\x64\bin\clang.exe`). With a version (`clang-22`) it is the newest Clang of that version among the Visual Studio installations ([Compiler versions](#compiler-versions)). IL2X is tested with these. No other Clang is looked for, not on PATH either, so one that happens to be installed (MSYS2, a stand-alone LLVM) is never picked up by accident. Another Clang is used only when it is named by its file: with `--clang <file>`, `IL2X_CLANG`, or `CC` when it names a clang. When the component is not installed and no Clang is named, `--compiler clang` is an error that says so.

### Tool locations

`publish` and `test` take the location of a tool as an option; they apply to every target of a publish. An option that is given is the only place tried for its tool. Without it the environment variable is used, then PATH where the last column says so. The only fixed directory IL2X knows is the default install location of Python 2.7 (`C:\Python27`), and it is tried last. When a tool is not found, the error names the option to pass.

| Option | Environment variable | Used for | Meaning | Then |
|--------|----------------------|----------|---------|------|
| `--emsdk <dir>` | `EMSDK`, `IL2X_EMSDK` | `wasm` | Upstream Emscripten SDK root (the `emsdk` directory). | `emcc` on PATH |
| `--emsdk-node <file>` | `EMSDK_NODE` | `wasm` | Node binary that runs WASM output. | `node` on PATH |
| `--asmjs-emsdk <dir>` | `IL2X_ASMJS_EMSDK`, then `EMSDK` when it is a fastcomp SDK | `asmjs` | Fastcomp Emscripten SDK root that emits true asm.js (`"use asm"`). The build uses the Node inside this SDK (`node` on PATH when the SDK has none); no Node runs the programs. | — |
| `--nacl-sdk <dir>` | `NACL_SDK_ROOT`, `IL2X_NACL_SDK` | `pnacl`, `nacl` | Pepper SDK root (`…/pepper_63`). | — |
| `--nacl-sel-ldr <file>` | `IL2X_NACL_SEL_LDR` | `pnacl`, `nacl` | `sel_ldr` that runs the output (needed when the SDK’s tool is not a Windows PE). The IRT next to it is used. | `tools/` of the Pepper SDK root and of the `pepper_*` trees under `IL2X_NACL_HOME` |
| `--python27 <file>` | `IL2X_PYTHON27` | `pnacl` | Python 2.7 interpreter for the Pepper `pnacl-*.bat` drivers. | a `python` on PATH that reports 2.7, then `C:\Python27\python.exe` |
| `--firefox <file>` | `IL2X_FIREFOX` | `asmjs` (`test`) | `firefox.exe` of the Firefox that runs the asm.js programs. `test --platform asmjs` needs it. See [asm.js](#asmjs). | None: it is not looked for |
| `--chrome <file>` | `IL2X_CHROME` | `nacl`, `pnacl` (`test --host chrome`) | `chrome.exe` of a Chrome build with Native Client, for NaCl and PNaCl runs in a page. | None: it is not looked for |
| `--gcc <file>` | `IL2X_GCC`, then `CC` when it names gcc | `gcc` (not on Windows) | The gcc executable. | the newest of `gcc` and `gcc-<version>` on PATH |
| `--clang <file>` | `IL2X_CLANG`, then `CC` when it names clang | `clang` | A clang executable to use in place of the default one. | On Windows the Clang of Visual Studio and nothing else; elsewhere the newest of `clang` and `clang-<version>` on PATH |

Environment variables without an option:

| Variable | Used for | Meaning |
|----------|----------|---------|
| `EM_CONFIG` | `wasm`, `asmjs` | If already set (e.g. by `emsdk_env`), the wasm toolchain inherits it and does not rewrite EMSDK env, unless `--emsdk` names the SDK. asm.js always uses the config of its own SDK. |
| `EMCC_TEMP_DIR` | `wasm`, `asmjs` | Where `emcc` writes its temporary files. When it is not set, they go into the folder `tmp` of the object directory of the build. See [The temporary files of `emcc`](#the-temporary-files-of-emcc). |
| `IL2X_NACL_HOME` | `pnacl`, `nacl` | Extra directory searched for `pepper_*` trees that have a `sel_ldr`. |
| `IL2X_WASM_BROWSER` | `wasm` | Truthy: prefer browser/`emrun` paths where applicable. |
| `IL2X_WASM_BROWSER_SMOKE` | `wasm` | Optional browser smoke helper path. |

### The temporary files of `emcc`

The `emcc` of both Emscripten SDKs writes temporary files while it compiles and links. For asm.js these include the script of the program cut into pieces of JavaScript, which its optimizer reads and writes again. IL2X has them written into the folder `tmp` of the object directory of the build (`c/obj/wasm/tmp`, `c/obj/asmjs/tmp`), which `emcc` leaves empty, and not into the temporary folder of the user. To have them somewhere else, set `EMCC_TEMP_DIR`: IL2X leaves a value that is set as it is.

The reason is antivirus software. On the Windows PC the tests are built on, Microsoft Defender took such pieces of an asm.js program in the temporary folder of the user for a threat (`Trojan:Script/ObfusScript.A!ml`, a verdict of its machine learning and not a known file; seen in December 2026 at every build of `Tests/DelegateMethods` and once for `Tests/Cryptography`) and removed them while the optimizer worked on them. The build then ended with

```
emcc: error: '.../fastcomp/bin/optimizer.exe C:\Users\...\Temp\emscripten_temp\tmpf0k3_r7s.jsfunc_11.js asmPreciseF32 asm eliminate ...' failed (3221226505)
```

or with an error of Python about a `.jo.js` file. A copy of the same piece in the temporary folder was removed within seconds, and one in a folder of the project was left alone, as the builds there are now. Where a build of yours ends like that, the protection history of the antivirus says whether it was the cause (for Defender also `Get-MpThreatDetection` in PowerShell, which names each file and the time). IL2X changes no setting of an antivirus and asks for no exclusion: that is a decision for whoever owns the machine.

### asm.js

- Built with the **fastcomp** Emscripten SDK (`1.40.1-fastcomp`), not the upstream WASM backend. A growable heap becomes "almost asm", so the heap is fixed at 256 MiB and there are **no pthreads**.
- **Threads are emulated** on one OS thread when the program can start one: nothing runs in parallel, a thread that computes for long holds up the others, and in a browser the page does not respond until `Main` returns. See [Thread emulation on asm.js](SPEC.md#thread-emulation-on-asmjs).
- **The tests run in Firefox, and nowhere else.** `il2x test --platform asmjs --firefox <firefox.exe>` (or `IL2X_FIREFOX`) runs each program in a page of that Firefox, headless, which fetches it from a local server on `127.0.0.1`. The target is there for the browser engine that compiles asm.js ahead of time, so a run on Node, whose V8 runs the same file as ordinary JavaScript, says nothing about it; the Node inside the fastcomp SDK is only what the build runs on.
  - **The Firefox has to be named.** No installed Firefox is looked for, not in the program files folder and not on PATH: without `--firefox` or `IL2X_FIREFOX`, or when the file is not there, the run ends with an error before any test. The run prints the Firefox and its version, read from the `application.ini` next to it.
  - **Its own profile.** Every program runs in a new Firefox with a temporary profile that is deleted afterwards, so your profiles and a Firefox that is open are not touched. The profile switches off first-run pages, telemetry and update checks.
  - **Firefox connects to this machine only.** A browser contacts its maker's servers on its own: settings it syncs, experiments, updates of media plugins and built-in add-ons, push, its region, lists of unsafe sites. The profile switches these off, and it sends every request that is not for `127.0.0.1` to a proxy that is the local server of the run, which turns it down, so nothing leaves the machine whatever that Firefox would like to fetch. A test page can therefore load nothing from another machine either.
  - **A program that Firefox does not compile as asm.js fails its test**, whatever it prints. The profile makes Firefox write its script messages to its standard error and throw when a module does not validate, so the test fails with what Firefox said, for example `asm.js type error: intish is not a valid return type` with the line of the script, or an `asm.js link error`. A test also fails when Firefox does not say that it compiled the module.
  - A script that cannot be loaded, an uncaught error and a program that does not finish in time are failures too. What Firefox wrote on its standard output and standard error is printed with a failed test: the first 30 lines, all of them with `--verbose`.
- **`try` blocks and the size of a method.** The fastcomp compiler has no `setjmp` of its own. In a function that calls `setjmp` it writes, after every call that can throw, a jump to each `setjmp` call of the function, with a copy of every variable the jump needs; and it keeps a list of the `setjmp` calls the function has made, which it searches from the start.
  - A method therefore calls `setjmp` once each time its C function is called, however many `try` blocks it has and however often it enters them. Entering a `try` block costs the same every time.
  - What it costs: in a method with a `try` block, a variable that is still in use where a `catch`, a `finally` or a filter starts is kept in memory and read from there each time, whether it was written inside the `try` block or before it. (In a program that [emulates threads](SPEC.md#thread-emulation-on-asmjs) the variables of a method are in memory anyway.)
- **In a page**, the program is the `.js` file, loaded with a `script` element after the page has set `Module`: `arguments` for the arguments of `Main`, `thisProgram` for the name of the program (element 0 of `Environment.GetCommandLineArgs()`; the test page gives the file name of the script), `onExit` for the exit code. A program that uses files writes its output through the byte devices `Module.stdout` / `Module.stderr`; one that uses none is linked without Emscripten's file system and writes it line by line through `Module.print` / `Module.printErr` (the browser console when the page sets neither). The test page takes both.
- Link uses `-sALIASING_FUNCTION_POINTERS=0` so `MethodNative.Find` can compare function pointers across asm.js signature tables (`Delegate.Method`). Function pointers are not emulated (no `-sEMULATED_FUNCTION_POINTERS`): a call through a function pointer, a delegate or an interface stays inside the asm.js module. Emulated, each such call left the module and came back (5.4 to 5.8 seconds for 100 million calls instead of 0.24 to 0.27), and Firefox turned down every program in which a C library function that is JavaScript's own (`abs`, `sqrtf`, ...) landed in a function table: a direct P/Invoke of one, or a call of one in a method with a `try` block.
- **The JavaScript optimizer of fastcomp runs** from `--optimization-level 2` up (no `--js-opts 0`). It merges the local variables of each function, which Firefox needs (see the next point), and shortens every name, so the `.js` file is about a quarter of the size (the programs of the test suite: 1,253 MB without it, 288 MB with it) and not readable. A build at `--optimization-level 0` or `1` (`-O1`) does not run it.
- `--embed-file` (not `--preload-file`) ships side files inside the `.js`.
- **A method that is too large for Firefox.** Firefox compiles a program as asm.js or not at all. When it cannot compile one function, it runs the whole program as ordinary JavaScript, which is slower and loses the bits of a NaN, and it does not say so: a test fails then, a page of your own only gets slower. Two things stop it.
  - **Memory.** Its compiler takes more memory the larger a function is, and it compiles several functions of a program at the same time. Measured with Firefox 147.0.4 on a machine with 32 GB and 20 processors, on programs with one large function, by the size of that function in the `.js` file of a default build: 2.5 GB of memory for 0.62 MB, 4.4 GB for 0.97 MB, 6.8 GB for 1.28 MB, 12.8 GB for 1.84 MB. A method with `try` blocks makes a larger function with fewer variables and costs about the same for its size: 5.0 GB for 1.01 MB, 10.5 GB for 1.39 MB, and at 1.87 MB Firefox was past 16 GB and was stopped. A program with ten functions of 0.93 to 0.98 MB was past 17 GB within five seconds. How much is too much depends on the memory and the processors of the machine, so there is no size up to which a function is safe.
  - **50,000 local variables** (parameters included) in one function is a fixed limit of Firefox. These are not the local variables of the method: fastcomp writes one for every value the function computes, and its JavaScript optimizer merges those that are never in use at the same time, which leaves a fifth to a seventh. The large functions above have 6,000 to 26,000; without the optimizer (`--optimization-level 0` or `1`) a long method can be over the limit.
  - **The build warns** when the program has a function of 0.9 MB or more, or one with more than 50,000 local variables, and lists each with its size, its local variables and the method it was generated for. `publish` always prints it, `test` with `--verbose`:
    ```
    warning: 1 function of the program is too large for Firefox as asm.js. Firefox takes several GB of memory to compile a function of 0.9 MB or more, compiles several at the same time, and compiles none with more than 50,000 local variables. When it cannot compile a function, it runs the whole program as ordinary JavaScript, which is slower and loses the bits of a NaN, and does not say so. Split into smaller methods:
      3.20 MB, 23,991 local variables: Program::TestVector512<System.Single>(System.String,System.Single[],System.Single[],System.Single[],System.Single[]) (C function Program_TestVector512_System_Single)
    ```
    The names come from the symbol map `emcc` writes during the link (`--emit-symbol-map`), which the build reads and deletes: no file is added to the output.
  - **What to do: split the method.** What counts is the code of one method with everything the C compiler inlines into it, not its lines: the test `Vectors` had three generic methods of about 115 lines of vector operations, which for ten element types became functions of 0.93 to 3.2 MB each, and Firefox ran out of memory (36 GB). Each is now nine methods, the largest function of the program is 0.41 MB, and Firefox compiles it in 8 seconds with 7.3 GB.
- **What an asm.js program does differently when it runs** is in `SPEC.md`. Before choosing this target:
  - **`float` arithmetic that stays in local variables is about 3.5 to 4 times slower than the same code on `double`**: the link uses `-sPRECISE_F32=1`, so that floats are rounded as in .NET. The bits of a NaN can be lost. See [Floats on asm.js](SPEC.md#floats-on-asmjs).
  - **Pointers have to be aligned**, and a field of a packed structure that is passed by `ref` is written back when the call returns. See [Pointers and packed fields on asm.js](SPEC.md#pointers-and-packed-fields-on-asmjs).

### PNaCl limitations

- **Python 2.7:** the SDK's `pnacl-*.bat` drivers run `python` from PATH and need Python 2.7 (tested with 2.7.18). IL2X puts that interpreter first on the toolchain PATH (`--python27`, `IL2X_PYTHON27`, a 2.7 `python` on PATH, or `C:\Python27\python.exe`); Python 3 does not work.
- **Atomics:** pnacl-clang 3.7 rejects the `__atomic` builtins (`cannot compile this atomic library call yet`), so `il2x_atomic.c` uses its `__sync` block on `__pnacl__`. Threads stay supported.
- **Stress reports:** hosted targets skip `__builtin_return_address` / `llvm.returnaddress` (PNaCl ABI rejects it; asm.js fastcomp leaves it undefined), so `--gc-stress` reports record no caller frame on PNaCl / Emscripten.
- **Translation:** IL2X translates the `.pexe` with `-arch x86-64` and runs it under the x86-64 `sel_ldr`. The x86-32, ARM and MIPS translations of the same `.pexe` are untested.

### NaCl and PNaCl in Chrome

`il2x test --platform nacl --host chrome --chrome <chrome.exe>` (and the same with `--platform pnacl`) runs each test in a page instead of under `sel_ldr`. Chrome fetches the program from a local server on `127.0.0.1`: the x86-64 `.nexe` of NaCl, which it runs as it is, or the `.pexe` of PNaCl, which it translates with its own PNaCl translator first.

- **Which Chrome:** a build that still has Native Client and PNaCl (tested with Chromium 103.0.5048.0, snapshot `Win_x64_1000627`). It is only taken from `--chrome` or `IL2X_CHROME`; IL2X does not look for one, since an installed Chrome has no Native Client any more.
- **Native Client for all pages:** Chrome runs a `.nexe` of an ordinary page only when the entry `enable-nacl` of `chrome://flags` is on ("Support Native Client for all web applications, even those that were not installed from the Chrome Web Store"). A test does not use or change the profile that flag is stored in: it runs on a new profile and passes the switch `--enable-nacl`, which is the same setting.
- **The program is the one `sel_ldr` runs,** with a `main`, and no Pepper plugin. To the page such a module ends before it loads: the `embed` element reports `error` with `lastError` "NaCl module load failed: Nexe crashed during startup", and its `exitStatus` is the exit code of the program. This is the normal end, also for exit code 0.
- **Output:** standard output and error do not reach the page. Chrome writes them to the files the environment variables `NACL_EXE_STDOUT` and `NACL_EXE_STDERR` name, and only without its sandbox, so IL2X starts Chrome with `--no-sandbox` (and `--enable-nacl`) on a profile of its own that it deletes afterwards.
- **No arguments, no standard input:** tests that need either are skipped.
- **A window, off screen:** plugins do not run in headless mode of that Chrome, so it is started with a small window placed outside every screen.

### WASM under Node

- **Large modules and `Fatal process out of memory: Zone`:** plain `node` can abort a large WASM build with `Fatal process out of memory: Zone` (exit code `0x80000003` on Windows) when V8's optimizing compiler tiers up a very large function. `Tests/Vectors` did this on Node 24 while each of its `Vector512<T>` test methods compiled to about 1.5–1.75 MB of wasm. Such a build runs correctly with `node --liftoff-only` (V8's baseline compiler only), and what removes the cause is to split the method.
- **`il2x test` starts Node as you would, without an option.** The tests have no function of that size any more, and with `--liftoff-only` a program that computes for long takes about two and a half times as long (`Tests/GcMutatorBench`: 101 seconds against 39, with 60 for a test).
- **A very large method may never finish compiling.** The Clang of the Emscripten SDK (LLVM 24) did not finish a C file whose largest functions were up to 53,000 lines each: not in 40 minutes at the default level, and not in 10 minutes without any optimization (`-O0`), where `msvc` and the compilers of NaCl and PNaCl built the program in under a minute. The same code in methods of a few hundred lines compiled in well under a minute (`Tests/VectorMethods`, whose nine check methods were split into 358). When the build of a program for `wasm` does not come to an end, look for a method of that size in the generated C and split it.

### Other toolchain environment variables

| Variable | Meaning |
|----------|---------|
| `IL2X_EXTRA_CFLAGS` | Extra flags appended when compiling with the GNU toolchain (GCC/Clang desktop). |
| `IL2X_GCC` / `IL2X_CLANG` | Explicit path to `gcc` / `clang` (`--gcc` comes before `IL2X_GCC`, `--clang` before `IL2X_CLANG`). |
| `CC` | Used when it names the requested tool. |
Scratch logs for hosted targets belong under `Tests_Hosted/`, not the repo root.
