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
* IL2X.Emitter.LLVM: The LLVM emitter (`--target llvm`, under construction) and its toolchain
* IL2X.Emitter.Java: The Java emitter (`--target java`, under construction): class files of the JVM in a jar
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
* All dependencies must be avaliable
* Build the compiler: `dotnet build IL2X.CLI -c Release` writes `il2x` (`il2x.exe` on Windows) to `IL2X.CLI/bin/Release/net10.0`
* Look at DOCS.md for more commands
```sh
il2x publish App.dll|App.exe          # default: C, PortableGC, first compiler installed, for this system (--platform auto)
il2x publish App.dll                                          # default, no SIMD
il2x publish App.dll --simd-level x86-64-v3                   # AVX2
il2x publish App.dll --simd-level x86-64-v4                   # AVX-512
il2x publish App.dll --simd-vector vector128=sse2             # same build as --simd-level x86-64-v1
il2x publish App.dll --simd-level x86-64-v3 --simd-extension aes,pclmulqdq
il2x publish App.dll --arch arm64 --simd-level armv8-a        # NEON
il2x publish App.dll --target llvm --simd-level x86-64-v3
il2x publish App.dll --no-simd                                # no intrinsics, even if other SIMD flags are set
il2x publish App.dll --compiler clang # use Clang (msvc or clang on Windows; gcc is an error there)
il2x publish App.dll --gc boehm|portable|none  # Boehm is desktop only; portable is the default; none frees nothing
il2x publish App.dll --target llvm    # LLVM IR, built with Clang
il2x publish App.dll --platform wasm  # WebAssembly; needs the Emscripten SDK
il2x publish App.dll --platform win-7 # a program for Windows 7 and later, with the calls of Windows 7
il2x help publish                     # show the publish options
il2x publish App.dll --output out     # write to out instead of il2x next to the program
```