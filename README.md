# <a href="https://discord.gg/QmJEGER9An"><image src="https://theme.zdassets.com/theme_assets/678183/cc59daa07820943e943c2fc283b9079d7003ff76.svg"/></a>

# IL2X
Translates .NET IL to supported and unsuported .NET platforms and architectures. (Powered by Cecil)<br>
NOTE: <a href="https://github.com/reignstudios/CS2X">CS2X</a> is a language subset for further performance and extended portability for embedded or shader/compute targets<br>
See [Docs](DOCS.md) for usage, and the [Spec](SPEC.md) for how the IL2X runtime differs from the other .NET runtimes!

## Support

If IL2X is useful to you, consider sponsoring the project.  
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
* IL2X.CLI: CLI interface for IL2X.Core and the emitters
* IL2X.CoreLib.Common: The CoreLib & runtime files the targets share (a folder of files, not a library)
* IL2X.CoreLib.C: The IL2X CoreLib & runtime base of the C target (builds `IL2X.CoreLib.C.dll` from the shared files and its own)
* IL2X.CoreLib.LLVM: The IL2X CoreLib & runtime base of the LLVM target (builds `IL2X.CoreLib.LLVM.dll` from the shared files and its own)

## What IL2X aims to provide CoreCLR / .NET-Native / Mono / Mono-AOT doesn't
* Higher portability. IL2X output will compile to C89+ along with a PortableGC, BoehmGC or maybe low-ram EmbeddedGC (unless CS2X takes over that role fully).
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

### Pull-Requests
* I will only accept pull-requests that have been gone over with Claude Fable 5.2+ (this may change later)
* If you have a pull-request that seems good but no Claude Fable access, I can help review it if it seems like a good feature