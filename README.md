# <a href="https://disboard.org/s/bgESoIRL"><image src="https://theme.zdassets.com/theme_assets/678183/cc59daa07820943e943c2fc283b9079d7003ff76.svg"/></a>
<a href="https://reign-studios.com/">reign-studios.com</a>

# IL2X
Translates .NET IL to supported and unsuported .NET platforms and architectures. (Powered by Cecil)<br>
NOTE: <a href="https://github.com/reignstudios/CS2X">CS2X</a> is a language subset for further performance and extended portability for embedded or shader/compute targets<br>
See [Docs](DOCS.md) for usage, and the [Spec](SPEC.md) for how the IL2X runtime differs from the other .NET runtimes!

## Support

If IL2X is useful to you, consider sponsoring the project. This project along with CS2X costs a lot to make and maintain.<br>
Sponsorships help cover development time, infrastructure, and ongoing maintenance.

[Sponsor Reign-Studios on GitHub](https://github.com/sponsors/reignstudios)

## Goals
This projects focus is on translating .NET IL for non-supported .NET targets & performance. Portibility is a big focus.
* Native performance, faster or as close as we can get
* C89+: modern, legacy and embedded platforms (x86, x64, MIPS, SPARK, RISC-V, PPC, 68k, AVR, etc)
* LLVM emitter target
* Retarget: Custom assembly targets (FPGA CPU, 16bit bytes, etc)
* Custom Standard lib(s) for various targets.
* Other lang targets: Java, JS, ActionScript, etc (portability or framework targeting)
* PortableGC 1st party GC
* Documentation

## Project libraries
* IL2X.Core: .NET IL compiler lib shared by every emitter
* IL2X.Emitter.C: The C emitter and its C toolchains
* IL2X.Emitter.LLVM: The LLVM emitter (`--compiler llvm`, under construction) and its toolchain
* IL2X.Emitter.Java: The Java emitter (`--compiler javac`, under construction): class files of the JVM in a jar
* IL2X.CLI: CLI interface for IL2X.Core and the emitters (builds `il2x.exe` on Windows, `il2x` on Linux and macOS)
* IL2X.CoreLib.Common: The CoreLib & runtime files the targets share (a folder of files, not a library)
* IL2X.CoreLib.C: The IL2X CoreLib & runtime base of the C target (builds `IL2X.CoreLib.C.dll` from the shared files and its own)
* IL2X.CoreLib.LLVM: The IL2X CoreLib & runtime base of the LLVM target (builds `IL2X.CoreLib.LLVM.dll` from the shared files and its own)
* IL2X.CoreLib.Java: The IL2X CoreLib of the Java target (builds `IL2X.CoreLib.Java.dll` from files of its own: a subset without unsafe code, on top of the class library of Java)

## What IL2X aims to provide CoreCLR / .NET-Native / Mono / Mono-AOT doesn't
* Higher portability. IL2X output will compile to C89+ along with a PortableGC and BoehmGC.
* Statically compile the entire program & dependencies in a single AOT binary from any supported C compiler.
* IL2X is fast. Currently benchmarking in Ray Trace Benchmarks as fast as .NET 11 JIT.
* Allows you to directly invoke C methods statically for better optimizations vs using DllImport etc.
* Supports many C compilers allowing you to choose what's best.
* More optimized LLVM backend

## Building
NOTE: To clone repo you will need the <a href=https://git-lfs.github.com>Git Large File Storage</a></a>

* Prerequisites
	* VS 2026, Rider, Passenger, vscode, etc
	* .NET 10

### How to use
* All dependencies must be available
* Build the compiler: `dotnet build IL2X.CLI -c Release` writes `il2x` (`il2x.exe` on Windows) to `IL2X.CLI/bin/Release/net10.0`
* Look at DOCS.md for every command and option
```sh
# The basics
il2x publish App.dll                          # C, built with the first C compiler installed, for this system
il2x publish App.dll --output out             # write to out instead of il2x next to the program
il2x publish App.dll --debug --optimization-level 0   # not optimized, with debug information
il2x publish App.csproj                       # build the C# project with dotnet (Release), then compile it
il2x publish App.csproj --configuration debug # the same with the Debug configuration of the C# build
il2x help publish                             # every option of publish (il2x help test for the tests)

# Compilers: the compiler says what is generated
il2x publish App.dll --compiler clang         # C built with Clang (msvc or clang on Windows, gcc or clang elsewhere); -c clang for short
il2x publish App.dll --compiler msvc-14.29    # C built with that Visual C++ (clang-22 and gcc-16 work the same way)
il2x publish App.dll --compiler llvm          # LLVM IR, built with the Clang of an LLVM
il2x publish App.dll --compiler llvm --optimization-level 3  # -O3 (2 is the default; also for C, but not with msvc)
il2x publish App.dll --compiler javac         # a jar for the JVM (java -jar), a subset without unsafe code
il2x publish App.dll --compiler javac --target jvm-17        # the Java the jar is for (17 is the default)
il2x publish App.dll --output-type exe-source # only write the source code and compile it yourself
il2x publish App.dll --ide vs                 # also write Visual Studio projects for the generated C

# Platforms and processors
il2x publish App.dll --platform win-7         # a program for Windows 7 and later, with the calls of Windows 7
il2x publish App.dll --platform wasm-2.0 --arch none         # WebAssembly; needs the Emscripten SDK
il2x publish App.dll --platform mac-26 --output-type exe-source  # the code of a program for another system
il2x publish App.dll --arch arm64             # another processor, where the compiler builds for it

# A library a host application loads (the program keeps its Main; the host calls IL2X_Main)
il2x publish App.dll --output-type library    # App.dll / libApp.so / libApp.dylib and il2x_library.h
il2x publish App.dll --output-type library --output-library static   # App.lib / libApp.a
il2x publish App.dll --compiler javac --output-type library  # a jar whose class IL2X.Main a Java host calls

# SIMD (without an option a program has no intrinsics)
il2x publish App.dll --simd-level x86-64-v3   # AVX2; x86-64-v4 is AVX-512
il2x publish App.dll --simd-level x86-64-v3 --simd-extension aes,pclmulqdq
il2x publish App.dll --arch arm64 --simd-level armv8-a       # NEON

# Garbage collector
il2x publish App.dll --gc boehm               # Boehm in place of PortableGC (Windows, Linux, macOS)
il2x publish App.dll --gc none                # no collector: nothing is freed

# The tests of the compiler
il2x test                                     # compile and run every test with the first compiler installed
il2x test --compiler clang --filter Arithmetic   # one compiler, the tests with that text in their name
il2x test --compiler llvm                     # the tests as LLVM IR (--compiler javac: as jars, run by a Java)
```

The host of a library, in C (DOCS.md, "Executable or library"):
```c
#include "il2x_library.h"

int main(int argc, char** argv)
{
	return IL2X_Main(argc, argv);   /* runs Main of the program and returns what it returned */
}
```
