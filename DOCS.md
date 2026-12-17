# IL2X user documentation

How to invoke the compiler and what each option means. Values and defaults are taken from the CLI and emitter code as it exists today.

## Commands

```text
IL2X.CLI publish <program> [options]
IL2X.CLI test [options]
IL2X.CLI help [command]
```

- **publish** — Compile a .NET program ahead of time. The program is an assembly with an entry point (`.dll`), its launcher executable (`.exe` / native name), or a single-file app. IL2X.CoreLib.C replaces the .NET runtime a self-contained app may carry.
- **test** — Build the console projects under `Tests/`, compile each with IL2X, run it, and check exit code and stdout against the test’s expectations.
- **help** — Show the top-level help, or `help publish` / `help test` for that command.

Run the built CLI (for example `dotnet IL2X.CLI/bin/Release/net10.0/IL2X.CLI.dll …`, or the published executable).

---

## `publish`

```text
IL2X.CLI publish <program> [options]
```

A run compiles the program for **one target and one C compiler**. Building it for another compiler (or another target) is another run with its own `--output`; `--compiler msvc,clang`, a second `--compiler` and a second `--target` are errors.

### General options

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `-o`, `--output` | directory | `il2x` next to the program | Output directory. |
| `--corelib` | path | next to the program, then next to the compiler | `IL2X.CoreLib.C.dll` to use. |
| `--reference-path` | directory (repeatable) | — | Extra directory to search for referenced assemblies. |
| `--3rdparty` | directory | found automatically | Directory with native third-party libraries. |
| `--reflect` | names separated by `,` or `;` (repeatable) | — | Assemblies, types, instantiations of generic types and of generic methods, and array types that stay reflectable. An assembly whose name is written where `Assembly.Load` is called needs no naming. See [Reflectable assemblies and types](#reflectable-assemblies-and-types). |
| `--direct-pinvoke` | `library` or `library!function`, separated by `;` (repeatable) | — | P/Invoke methods the linker binds instead of looking their library up when the program runs (`DirectPInvoke` of .NET Native AOT). See [Direct P/Invoke](#direct-pinvoke). |
| `--direct-pinvoke-list` | file (repeatable) | — | A file with one such entry per line (`DirectPInvokeList` of .NET Native AOT). |
| `--gcc`, `--clang`, `--emsdk`, `--emsdk-node`, `--asmjs-emsdk`, `--asmjs-node`, `--nacl-sdk`, `--nacl-sel-ldr`, `--python27`, `--firefox`, `--chrome` | path | environment variable of the tool, then PATH | Where a compiler, its SDK or the tool that runs its output is. See [Tool locations](#tool-locations). |
| `--remove-bounds-checks` | flag | off | Do not check array indices. |
| `--remove-null-checks` | flag | off | Do not check references for null. |
| `--no-stack-nulling` | flag | off | Never zero locals, regardless of assembly settings. |
| `--no-inline` | flag | off (inlining on) | Do not copy small / `AggressiveInlining` methods into callers. |
| `--no-optimize` | flag | off (IL optimizer on) | Skip the IL optimizer. |
| `--strict` | flag | off | Places IL2X cannot compile are errors (otherwise `NotSupportedException` at run time + warning). |
| `-v`, `--verbose` | flag | off | Print warnings, including from C compilers. The warning about [libraries that are not marked AOT compatible](#libraries-that-are-marked-aot-compatible) is printed without it. |

### Targets

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `--target` | `c` | `c` | The emit target (backend). Only one per run. |
| `--target-output` | directory | the target name | Output subdirectory under `--output` for the target. |
| `--platform` | `win-11`, `win-10`, `win-7`, `linux`, `macos` | inferred from the host OS (Windows 11 build ≥22000 → `win-11`, else `win-10` / `win-7`; macOS → `macos`; Linux → `linux`) | OS / API floor for every emitter. Orthogonal to `--target` (emit backend), `--compiler`, and `--arch`. See **What `--platform` decides** below. |

**What `--platform` decides (C target, desktop compilers).** Every platform-dependent choice hangs off this option; none of them is a separate option.

| Platform | `IL2X_PLATFORM_*` | Windows API floor (`_WIN32_WINNT`, `WINVER`) | C standard |
|----------|-------------------|----------------------------------------------|------------|
| `win-11` | `IL2X_PLATFORM_WIN_11` | `0x0A00` (Windows 11 has no value of its own) | C89 |
| `win-10` | `IL2X_PLATFORM_WIN_10` | `0x0A00` | C89 |
| `win-7` | `IL2X_PLATFORM_WIN_7` | `0x0601` | C89 |
| `linux` | `IL2X_PLATFORM_LINUX` | — | C89 |
| `macos` | `IL2X_PLATFORM_MACOS` | — | C89 |

- The defines reach the generated code, the runtime and generated IDE projects (third-party Boehm sources keep their own defines). The Windows API floor makes the Windows SDK headers hide anything newer than that version, so the runtime cannot call it by accident; newer functions (such as `IsWow64Process2`) are looked up at run time.
- The C standard is C89 on every platform today (clang/gcc `-std=c89 -pedantic`, MSVC `/TC`). A platform that needs C99 gets it in this table, not through an option.
- Hosted compilers (`wasm`, `asmjs`, `nacl`, `pnacl`) imply their own platform; `--platform` does not change them.
- The desktop compilers build for the OS of this machine. A `--platform` of another OS is not checked against it.

### C target options

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `--compiler` | one of `msvc` (`vc`, `vc++`, `cl`), `clang`, `gcc`, `wasm` (`emcc`, `emscripten`), `asmjs` (`asm.js`), `pnacl`, `nacl` | first installed **desktop** compiler (on Windows `msvc`, then `clang`; on macOS `clang`, then `gcc`; elsewhere `gcc`, then `clang`) | The compiler to build with. One per run: a list, or the option given twice, is an error. Hosted compilers (`wasm`, `asmjs`, `pnacl`, `nacl`) are used only when named. `gcc` is not supported on Windows and is an error there (see below the table). |
| `--no-build` | flag | off | Only generate C; do not invoke a C toolchain. With `--compiler` the code is the one for that compiler (the hosted compilers get different code than the desktop ones), and its tools need not be installed; without it, the code is for the desktop compilers. |
| `--simd` | one level, see below | `none` | The SIMD level of the build: the instruction sets the program is compiled for. One per run: a list, or the option given twice, is an error. |
| `--simd-vector` | `<type>=<set>[,<type>=<set>...]` | what the level gives each type | Puts single vector types on other instructions than the level gives them, below or above the level. See [`--simd-vector`](#--simd-vector). |
| `--no-simd` | flag | off; always on for `wasm`, `asmjs`, `nacl`, `pnacl` | Builds without intrinsics, whatever else the command line says. See [`--no-simd`](#--no-simd). |
| `--arch` | `x64` (`amd64`, `x86-64`, `x86_64`), `x86` (`i386`, `i686`, `win32`), `arm64` (`aarch64`), `arm` (`arm32`) | this machine | CPU family of the output. Without `--compiler`, other architectures are generated but not built. **Currently** naming a desktop compiler (`msvc`, `clang`, `gcc`) with a non-host `--arch` fails publish (exit 1, "The desktop C compilers are only driven for the architecture of this machine"); see **Native architecture** below. |
| `--gc` | `portable` (`portablegc`), `boehm`, `none` | `portable` | Garbage collector. **Boehm** is allow-listed only for PC platforms **Windows, macOS, and Linux**; `--gc boehm` on wasm, asm.js, NaCl, PNaCl, or any other C target fails at compile time naming that list. Hosted targets use PortableGC (or `none`). |
| `--gc-stress` | flag | off | PortableGC: collect on every managed allocation (`IL2X_GC_STRESS`). |
| `--gc-unsafe-per-thread` | flag | off | PortableGC: per-thread heaps without a global STW (unsafe). |
| `--configuration` | `debug`, `release` | `release` | Build configuration. |
| `--single-file` | flag | off (per-type files) | Emit one `.c` file instead of headers + a `.c` per type. |
| `--ide` | `vs` (`visualstudio`) | none | Also generate IDE projects (Visual Studio). |
| `--strip-type-names` | flag | off | Leave type names out of the binary. Types then have empty names, and none is found by a name at run time (`Type.GetType`, `Assembly.GetType`). |
| `--max-identifier-length` | non-negative integer | unlimited (`0`) | Cap generated identifier length (raised to at least 24 when set below 24). |
| `--embed-resources` | bytes, `all`, `none` | `1048576` | Manifest resources up to this size are embedded; larger ones go beside the executable. |
| `--define` | `NAME[=VALUE]` (repeatable) | — | C preprocessor definition. |
| `--include-dir` | directory (repeatable) | — | Extra include directory. |
| `--source` | `.c` file (repeatable) | — | Extra C source to compile and link. |
| `--lib` | library (repeatable) | — | Extra library to link. |
| `--native-library` | file (repeatable) | — | Static library that becomes part of the executable (`NativeLibrary` of .NET Native AOT). See [A native library inside the executable](#a-native-library-inside-the-executable). |

PortableGC **root mode is not a user option.** An internal compiler table maps platform → root recipe: current shadow-stack platforms (WASM, asm.js — list may grow) use a fixed **optimized** shadow stack (live-slot clearing); everyone else uses conservative native stack+register scan (precise heap) once that path is green. There is no `--portable-gc-rooting` / `--verify-gc-rooting` on publish. The shadow rooting verifier may run as an internal emit check on shadow-stack platforms only. Precise stack maps are LLVM-only later, never C.

**`GC.Collect()`** runs a full collection every time it is called, with PortableGC and BoehmGC, whether or not the program has started threads. With `--gc none` it does nothing.

**Weak references** work as in .NET with PortableGC and BoehmGC: `WeakReference`, `WeakReference<T>`, a `GCHandle` of type `Weak` or `WeakTrackResurrection`, and the keys of a `ConditionalWeakTable` do not keep their object alive, a freed object reads back as gone (`null`, `IsAlive` false, `TryGetTarget` false), and a value of a `ConditionalWeakTable` lives only as long as its key. For an object with a finalizer (see below) the order is the one of .NET: a weak reference is empty from the moment the finalizer is due, while one that tracks resurrection (`new WeakReference(target, true)`, `WeakTrackResurrection`) and the entry of a `ConditionalWeakTable` are still there when the finalizer runs, and stay when the finalizer makes the object reachable again. What differs from .NET:

- **When an object is freed.** On the platforms whose stacks are scanned conservatively (every desktop build, NaCl and PNaCl, and BoehmGC always), a value left over in a stack slot or a register that looks like a pointer to an object keeps that object alive, so a weak reference can still have its target after a collection that frees it in .NET. A program can rely on a target being gone only in the way a .NET program can rely on it at all: not at a particular moment.
- **The values of a `ConditionalWeakTable` that is itself no longer referenced** are freed by the next collection; .NET frees them after the finalizer of the table has run.
- **`--gc none`** frees nothing, so every target stays.
- **What it costs.** A program that can create a weak reference is built with `IL2X_WEAK_REFERENCES`: the collector then has the pass that empties them, and runs it in every collection while at least one exists. A program that cannot reach any of these types has none of it.

**Finalizers** run as in .NET with PortableGC and BoehmGC. An object of a class with a finalizer (`~T()`) has it run once, some time after a collection found that nothing refers to the object any more, and everything the object refers to is still there when it runs. `GC.SuppressFinalize` and `GC.ReRegisterForFinalize` work, an object its finalizer stores somewhere stays, `GC.WaitForPendingFinalizers()` waits until the finalizers of the objects found so far have run, an exception that leaves a finalizer ends the program like any unhandled one, and the finalizers of the objects that are left when the program ends are not run. What differs from .NET:

- **Which thread runs them.** A program that can start a thread (it can reach `Thread.Start`, the same rule that makes the runtime thread-safe) has a finalizer thread like .NET: a background thread, started when the first finalizer is due; on asm.js it is one of the emulated threads. A program that cannot start a thread gets no thread for this. Its finalizers run on the main thread, at three places: inside `GC.WaitForPendingFinalizers()`, at the end of `GC.Collect()`, and when the program creates the next object of a class with a finalizer. At the last two they never run while the main thread is inside a `lock`; they run at the next of the three places after it. So a finalizer never finds what a lock guards half changed unless the program asked for it there, which is what the finalizer thread of .NET gives by waiting for the lock. `GC.WaitForPendingFinalizers()` is where the program asks: it runs them inside a `lock` too, as the finalizer thread of .NET runs them while the program waits. A finalizer that takes a lock the caller holds gets it there, because it runs on the thread that holds it; in .NET the two threads wait for each other forever. At none of the places do they run inside a finalizer.
- **When an object is found dead.** As with weak references: where stacks are scanned conservatively, a stale value can keep an object alive for longer than in .NET, so its finalizer runs later, or not before the program ends.
- **`GC.ReRegisterForFinalize`** called several times for one object makes its finalizer run once more, not once per call.
- **`GC.SuppressFinalize` for an object whose finalizer is already due** comes too late: once a collection has found the object dead and put it in the queue, its finalizer runs. .NET still skips it. Only the finalizer of another object of the same queue can reach such an object, so this is rare.
- **Of the classes of the core library only `SafeHandle` and `ThreadLocal<T>` have a finalizer.** A `SafeHandle` that is dropped releases its handle, and a `ThreadLocal<T>` that is dropped lets go of the values the threads stored in it, as in .NET. A stream, a socket, a serial port or a timer that is dropped without `Dispose` is not closed by a finalizer.
- **`--gc none`** never finds an object dead, so no finalizer runs.
- **What it costs.** A program that creates an object of a class with a finalizer (a class derived from `SafeHandle` and `ThreadLocal<T>` are such classes) is built with `IL2X_FINALIZERS`: the collector then looks for the objects whose finalizers are due in every collection, creating such an object registers it, and the program has the code that runs them (and, with threads, the thread). A program that creates no such object has none of it: no code, no thread, no work in a collection.

**Thread static fields and `ThreadLocal<T>`** work as in .NET on every target and with every collector. Each thread has its own value of a `[ThreadStatic]` field: a thread that has not written the field reads zero or `null` whatever the initializer says (the initializer runs once, in the static constructor), what such a field refers to lives as long as its thread, and reflection (`FieldInfo.GetValue` / `SetValue`) reads and writes the value of the calling thread. `ThreadLocal<T>` has the value factory, `IsValueCreated`, `Values` (with `trackAllValues`) and `Dispose` of .NET.

- **What it costs.** A program with such fields is built with `IL2X_THREAD_STATICS`: every thread that touches one gets one block of memory for all of them, and reading a field is one check and an addition more than reading an ordinary static field. A program without such fields has none of it, and the fields work in a program without threads too.
- **A `ThreadLocal<T>` that is dropped without `Dispose`** lets go of its values when its finalizer has run, as in .NET, so a program that uses `ThreadLocal<T>` is one with finalizers (see above).
- **A thread that native code started** and that called into the program keeps its thread static fields, its `ThreadLocal<T>` values and its `Thread` object until the program ends, also after the thread has ended, unless the native code says that the thread ends (`il2x_thread_detach`, see [Threads that native code starts](#threads-that-native-code-starts)). `Thread.CurrentThread` on such a thread is a `Thread` of its own, a background thread as in .NET.

**`gcc` is not supported on Windows.** Naming it there is an error before anything is compiled:

```text
error: gcc is not supported on Windows. Use --compiler msvc or --compiler clang.
```

Microsoft's Windows toolchains do not include GCC, and a program built by a GCC for Windows (MinGW-w64) does not behave like an MSVC or Clang build of the same code. The case that showed it: BoehmGC built by GCC for Windows can stop a program that starts threads for ever during a collection, because it has no `__try` there and calls the C runtime's `signal()` while every other thread is suspended. The hosted compilers (`wasm`, `asmjs`, `nacl`, `pnacl`) are not affected, whatever their own compiler is based on.

#### Native architecture

An app runs only on the exact CPU architecture it was built for. Desktop binaries emit `IL2X_TARGET_ARCH_*`, and `il2x_runtime_init` compares it, before GC init, with the OS **native** architecture. A mismatch prints to stderr and exits `1`; there is no emulation path, so a 32-bit build on a 64-bit OS and an x64 build on ARM64 (even under emulation) both fail:

```text
IL2X: app is x86 but OS native architecture is x64; native architecture required
```

| OS | Native architecture from | Verified |
|----|--------------------------|----------|
| Windows | `IsWow64Process2` native machine; `GetNativeSystemInfo` fallback (sees WOW64, not x64-on-ARM64 emulation) | x64 runs; x86 build on x64 Windows exits 1 with the message above |
| Linux | `uname` machine (kernel architecture, so 32-bit on a 64-bit kernel fails) | not yet built or run on Linux |
| macOS | `uname` machine, corrected to `arm64` when `sysctl.proc_translated` is 1 (Rosetta) | not yet built or run on macOS |
| other / hosted | no check; hosted guests (wasm, asm.js, NaCl, PNaCl) define `IL2X_SKIP_NATIVE_ARCH_CHECK` | — |

Unknown native machines count as a mismatch. Compiling for another architecture is meant to be never blocked; today it is only allowed without `--compiler` (generate only), because publish rejects a non-host `--arch` with a desktop compiler. The test harness skips **running** cells whose compiled arch is not the host's.

The conservative scan reads `[saved SP, stack end)` for each thread, and what the thread put aside when it stopped: its registers, and the stack words of the runtime functions that stopped it. Those functions save registers of their caller on the stack before they use them, and that part of the stack is written over once they return, while the thread still counts as stopped for the whole of a native call or a wait. The stack end comes from the platform at thread attach: Windows `VirtualQuery`, macOS `pthread_get_stackaddr_np`, Linux `pthread_getattr_np`, NaCl `pthread_get_stack_end_np` (main thread only; NaCl reuses freed thread stack blocks, so started threads use a marker in their entry frame, checked against the API end), Emscripten `emscripten_stack_get_base`. A failed call aborts with its name; there is no guessed window. A platform not on this list fails to compile (`#error`) in `il2x_gc_portable.c` until a stack-end method is added. Under `--gc-stress`, each thread also checks that its stack end is above its entry frame and no more than 4MiB above it.

#### `--simd` levels

One value. A level stands for the instruction sets the program is compiled for, and has those of the levels of its architecture before it.

| Level | Architecture (`--arch`) | Instruction sets (the classes whose `IsSupported` is true) | Vector types |
|---|---|---|---|
| `none` (the default) | any | none: every `IsSupported` and `IsHardwareAccelerated` is false | all run their portable code |
| `x86-64-v1` | `x64`, `x86` | `X86Base`, `Sse`, `Sse2` | `Vector128` on SSE2; `Vector<T>` has 128 bits |
| `x86-64-v2` | `x64`, `x86` | + `Sse3`, `Ssse3`, `Sse41`, `Sse42`, `Popcnt` | the same, with the SSE4 forms |
| `x86-64-v3` | `x64`, `x86` | + `Avx`, `Avx2`, `Fma`, `Bmi1`, `Bmi2`, `Lzcnt` | `Vector256` on AVX2; `Vector<T>` has 256 bits |
| `x86-64-v4` | `x64`, `x86` | + `Avx512F`, `Avx512BW`, `Avx512CD`, `Avx512DQ` and their `VL` classes | `Vector512` on AVX-512; `Vector<T>` stays at 256 bits, as in .NET |
| `arm64-v1` | `arm64` | `ArmBase`, `AdvSimd` (NEON; ARMv8.0-A, which every ARM64 CPU has) | portable code: the vector types have no NEON code yet |
| `arm-v1` | `arm` | `ArmBase`, `AdvSimd` (ARMv7-A with NEON) | portable code |

- The x86-64 levels are those of the x86-64 psABI, limited to what IL2X has classes for. `Avx512Vbmi` is in no level: its `IsSupported` is always false.
- `Vector64<T>` runs its portable code at every level, and `Vector64.IsHardwareAccelerated` is always false. That is what .NET does on x86 and x64 too; on ARM, where .NET uses the 64 bit forms of NEON, the results are the same.
- `arm64-v2`, `arm64-v3` and `arm-v2` are reserved names for later ARM versions and are an error for now. **The ARM levels are untested**: nothing has been built or run on ARM hardware yet.
- Anything else is an error that lists the levels: a name that is no level, a level of another architecture (`arm64-v1` with `--arch x64`), a list, and the names older versions took (`baseline`, `native`, single instruction sets such as `sse2` or `avx2`, extras with `+`).
- `IsSupported` and `IsHardwareAccelerated` are compile-time constants of the build, and the code behind a check that is false is not compiled.
- **A build with a level needs a CPU that has the level.** Nothing checks this, not at launch either: on a CPU that lacks it the program ends with an illegal instruction. (The check of the CPU architecture at launch, see above, is a different one and stays.)
- One publish makes one build, for one level. To cover CPUs of several kinds, publish once for each level, each with its own `--output`.

Without `--simd` the program uses no intrinsics and runs on any CPU of the architecture. A level other than `none` is only used when it is named.

#### `--simd-vector`

`--simd-vector <type>=<set>[,<type>=<set>...]` puts single vector types on other instructions than the level gives them. The types are `vector64`, `vector128`, `vector256`, `vector512` and `vector` (`Vector<T>`). The option may be given more than once; a type named twice is an error.

| Set | What the type runs on | Types that take it | Level it needs |
|---|---|---|---|
| `software` | portable code, element by element | all | none |
| `sse` | 128 bit instructions (SSE2, and the SSE4 forms where the build has them) | `vector128`, `vector256`, `vector512`, `vector` (128 bits) | `x86-64-v1` |
| `avx2` | 256 bit instructions | `vector256`, `vector512`, `vector` (256 bits) | `x86-64-v3` |
| `avx512` | 512 bit instructions | `vector512` | `x86-64-v4` |

- **A type that is not named keeps what the level gives it:** the instructions of its own width when the level has them, and otherwise it runs on the next narrower type (`Vector512` as two `Vector256` halves, `Vector256` as two `Vector128` halves, `Vector<T>` with 128 bits as `Vector128`). A choice changes the type it names and the types that run on it, nothing else.
- **A set above the level raises the whole build.** The program is then built for the lowest level that has every set named, the *build level*, and `publish` prints it. The C compiler gets the flags of the build level for the whole program, and the intrinsics classes report it (`Avx2.IsSupported` is true). **The CPU has to have the build level**: nothing checks that, and on a CPU without it the program ends with an illegal instruction.
- **A set below the level takes instructions away from that type only.** Its `IsHardwareAccelerated` turns false and its operations take their other path, while the intrinsics classes still report the level for code that calls them directly.
- `none` is a level like the others, the one with nothing on, and it is the default: choices given without `--simd` add to it. With only `software` choices the build is the default one.

```text
IL2X.CLI publish App.dll --simd-vector vector128=sse                            the same build as --simd x86-64-v1
IL2X.CLI publish App.dll --simd-vector vector256=avx2                           build level x86-64-v3; Vector256 on AVX2, Vector128 and Vector<T> portable code
IL2X.CLI publish App.dll --simd x86-64-v1 --simd-vector vector256=avx2          build level x86-64-v3; Vector128 on SSE, Vector<T> 128 bits, Vector256 on AVX2
IL2X.CLI publish App.dll --simd x86-64-v3 --simd-vector vector256=sse,vector=sse  Vector256 as two SSE halves, Vector<T> 128 bits, Avx2.IsSupported still true
IL2X.CLI publish App.dll --simd x86-64-v4 --simd-vector vector512=avx2          Vector512 as two AVX2 halves
IL2X.CLI publish App.dll --simd x86-64-v3 --simd-vector vector128=software      Vector128 portable code, Vector256 and Vector<T> on AVX2
```

`publish` names the build in its last line, with the build level where it is not the level asked for:

```text
c [simd x86-64-v1+vector256=avx2, build level x86-64-v3]: 219 files written to ...
```

An error, before anything is written, is what cannot be built:

- A type or a set that does not exist, or a type named twice.
- A set of another architecture: `avx2` with `--arch arm64`. On ARM the vector types only take `software` for now, because they have no NEON code yet.
- A set there is no code for: one wider than the type (`vector128=avx2`), `vector=avx512` (`Vector<T>` has at most 256 bits), and anything but `software` for `vector64`.
- A choice the next narrower type contradicts. A type below its own width runs on the next narrower type, so it can only be on what that type is on. The message names the choice that is missing:

| Given | Error | Why |
|---|---|---|
| `--simd x86-64-v3 --simd-vector vector512=sse` | needs `vector256=sse` | `Vector512` without AVX-512 is two `Vector256` halves |
| `--simd x86-64-v1 --simd-vector vector256=software` | needs `vector128=software` | `Vector256` without AVX2 is two `Vector128` halves |
| `--simd x86-64-v1 --simd-vector vector=avx2` | needs `vector256=avx2` | `Vector<T>` with 256 bits is `Vector256` |
| `--simd x86-64-v3 --simd-vector vector256=sse` | needs `vector=sse` | the level gives `Vector<T>` 256 bits, which needs `Vector256` on AVX2 |
| `--simd x86-64-v1 --simd-vector vector=software` | needs `vector128=software` | `Vector<T>` with 128 bits is `Vector128` |

#### `--no-simd`

The master switch: the build has no intrinsics, as the default build. It wins over `--simd` and `--simd-vector` wherever it stands on the command line. The other SIMD options are dropped as the texts they are, right after the command line is read and before anything parses or checks them, so a level or a choice that does not exist is no error next to it. One note says what was dropped:

```text
note: --no-simd: ignoring --simd x86-64-v3, --simd-vector vector256=avx2
```

`--simd none` is a level, the one with nothing on; `--no-simd` is a switch that ends the discussion. Alone, both make the default build. With choices they differ: `--simd none --simd-vector vector128=sse` builds for `x86-64-v1`, and `--no-simd --simd-vector vector128=sse` builds without intrinsics.

**The hosted compilers (`wasm`, `asmjs`, `nacl`, `pnacl`) have no SIMD support** and use this same switch: naming one of them turns it on. Their build is the default one, and a level or a choice given for them is dropped with a note of the same kind, on `publish` (with `--no-build` too) and on `test`:

```text
note: wasm has no SIMD support: ignoring --simd x86-64-v3
```

### Direct P/Invoke

A P/Invoke method (`[DllImport]`) normally finds its function when it is called for the first time: the library is loaded by its name and the function is looked up in it. A library or function that is missing shows as a `DllNotFoundException` or `EntryPointNotFoundException` at that call.

A **direct** P/Invoke method is bound by the linker instead, as with `DirectPInvoke` of .NET Native AOT: the program refers to the function by its name, nothing is loaded or looked up when it runs, and a function that is missing is an error when the program is built. Which methods are direct is said with the names .NET uses:

| .NET Native AOT (project file) | IL2X `publish` | Meaning |
|--------------------------------|----------------|---------|
| `<DirectPInvoke Include="library" />` | `--direct-pinvoke library` | Every P/Invoke method of the library is direct. |
| `<DirectPInvoke Include="library!function" />` | `--direct-pinvoke library!function` | That function of the library is direct, the others are not. |
| `<DirectPInvokeList Include="file" />` | `--direct-pinvoke-list file` | A text file with one `library` or `library!function` per line. Empty lines and lines that begin with `#` are skipped. |
| `<NativeLibrary Include="file" />` | `--native-library file` | A static library that is linked into the executable (an option of the C target). |

`publish` takes an assembly, not a project, so it does not read the project file: pass the options. Several entries are written as one value with `;` between them or by repeating the option. The files of `--direct-pinvoke-list` are read first, then the entries of `--direct-pinvoke`; naming a library as a whole wins over naming functions of it, in either order. The tests name them as project items (see [`test`](#test)).

```text
IL2X.CLI publish App.dll --direct-pinvoke "sqlite3;user32!MessageBoxW" --lib sqlite3.lib --lib user32.lib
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
IL2X.CLI publish App.dll --compiler msvc --direct-pinvoke native --native-library native.lib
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
- **The library is one for the compiler that links it.** `msvc` and `clang` on Windows link the same `.lib`. Build it with the static C runtime, which is what cl and clang use unless told otherwise (`/MT`) and what IL2X builds programs with; a library built with `/MD` brings the DLL form of the runtime into the same program. A hosted compiler needs a library built by its own tools, so publish for it on its own.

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
- **Memory that crosses to native code** is `malloc` and `free`, see [below](#memory-that-crosses-to-native-code).

### `[LibraryImport]`

`[LibraryImport]` methods are supported. Their marshalling is written as C# code by the LibraryImport source generator of the .NET SDK when the program is compiled to IL; what IL2X compiles is that code and an inner `[DllImport]` method whose arguments need no conversion. So a `[LibraryImport]` method is looked up or bound like any other P/Invoke method, and [direct P/Invoke](#direct-pinvoke) applies to it by the name of its library.

What the generated code needs is in the core library of IL2X:

| Part | Types |
|------|-------|
| Declarations | `LibraryImportAttribute`, `StringMarshalling`, and in `System.Runtime.InteropServices.Marshalling`: `MarshalUsingAttribute`, `NativeMarshallingAttribute`, `CustomMarshallerAttribute`, `MarshalMode`, `ContiguousCollectionMarshallerAttribute` |
| Strings | `Utf16StringMarshaller` (`StringMarshalling.Utf16`, `UnmanagedType.LPWStr`), `Utf8StringMarshaller` (`StringMarshalling.Utf8`, `UnmanagedType.LPUTF8Str`), `AnsiStringMarshaller` (`UnmanagedType.LPStr`), `BStrStringMarshaller` (`UnmanagedType.BStr`) |
| Arrays and spans | `ArrayMarshaller<T, TUnmanagedElement>`, `PointerArrayMarshaller<T, TUnmanagedElement>`, `SpanMarshaller<T, TUnmanagedElement>`, `ReadOnlySpanMarshaller<T, TUnmanagedElement>`. Elements that are the same in native code are pinned and passed without a copy; others (`bool`, strings, elements with a marshaller) are converted one by one. |
| Handles | `SafeHandleMarshaller<T>` (a `SafeHandle` as an argument, a `ref` / `out` argument or the result) and `Marshal.InitHandle` |
| Calling conventions | `CallConvCdecl`, `CallConvStdcall`, `CallConvThiscall`, `CallConvFastcall`, `CallConvMemberFunction`, `CallConvSuppressGCTransition`. `[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]` on a P/Invoke method that names no convention itself decides its convention, as in .NET. `CallConvMemberFunction` is accepted and changes nothing; `CallConvSuppressGCTransition` and `[SuppressGCTransition]` leave out what is done around a native call for the garbage collector, see below. |

`SetLastError = true` (`Marshal.GetLastPInvokeError()`), `bool` and `char` arguments, `in` / `ref` / `out` arguments, function pointers and delegates as callbacks, and marshallers a program writes itself (`[CustomMarshaller]`, named with `[MarshalUsing]` or `[NativeMarshalling]`, with or without state) work as in .NET.

**Native calls and the garbage collector** work together as in .NET. A thread leaves the program for the time of a P/Invoke call, of a call through an unmanaged function pointer (`delegate* unmanaged`) and of a call of a delegate that `Marshal.GetDelegateForFunctionPointer` made: a collection that another thread starts does not wait for the native function to return, however long it takes (a message loop, a blocking read, a wait). When native code calls back, through a delegate it was given as a function pointer or through an `[UnmanagedCallersOnly]` method, the thread is back in the program for the time of that call. That also holds for a call that arrives on a thread native code started itself; the thread is made known to the collector by its first call.

- **`[SuppressGCTransition]`** on a P/Invoke method, and `CallConvSuppressGCTransition` in the convention of a function pointer, leave the two steps out. As in .NET that is for short functions that neither wait nor call back: a collection has to wait until such a function returns.
- **What it costs.** Only PortableGC in a program that can start threads does anything around a call into native code; with BoehmGC, with `--gc none` and in a program without threads such a call is a plain C call. A call from native code costs two small calls of the runtime everywhere.
- **An exception that leaves a method native code called** ends the program as an unhandled exception (the report on standard error, exit code 255), as in .NET Native AOT and in .NET on Linux and macOS. It does not reach a `catch` or `finally` of the code that made the native call: C has nothing to unwind the native functions in between with. Deviation from .NET with its JIT on Windows, which passes the exception on through native functions the system can unwind. Catch inside the method what the caller should not die of.
- **A thread that native code started** keeps a small record in PortableGC until the program ends, also after the thread has ended. The same goes for its thread static fields, its `ThreadLocal<T>` values and its `Thread` object, with every collector. Nothing tells the runtime that such a thread has ended, unless the native code does, see [Threads that native code starts](#threads-that-native-code-starts).

Deviations from .NET:

- **`AnsiStringMarshaller` writes and reads UTF-8** on every system, like `CharSet.Ansi` and `Marshal.PtrToStringAnsi` in IL2X. .NET uses the ANSI code page of the system on Windows.
- **`ComVariantMarshaller`** is not part of the core library. A program that uses it is compiled with a warning and throws `NotSupportedException` where it reaches it. `ComInterfaceMarshaller<T>` and `UniqueComInterfaceMarshaller<T>` are there, with `ComWrappers` and `StrategyBasedComWrappers`, the classes under them: see [COM objects](#com-objects).

Memory the marshallers hand over or take over (a string or an array as the result, `ref` and `out` arguments) is allocated and released as in .NET, see [Memory that crosses to native code](#memory-that-crosses-to-native-code).

### Objects that are asked which interfaces they implement

`IDynamicInterfaceCastable` works: an object of a class with that interface is asked, while the program runs, whether it can be used through an interface its class does not implement, and names the interface that has the code. .NET's generated COM code uses it for the object that stands for a COM object.

```csharp
class Remote : IDynamicInterfaceCastable
{
    public bool IsInterfaceImplemented(RuntimeTypeHandle interfaceType, bool throwIfNotImplemented)
        => interfaceType.Equals(typeof(IGreeter).TypeHandle);

    public RuntimeTypeHandle GetInterfaceImplementation(RuntimeTypeHandle interfaceType)
        => typeof(IGreeterCode).TypeHandle;
}

[DynamicInterfaceCastableImplementation]
interface IGreeterCode : IGreeter
{
    string IGreeter.Greet(string name) => "hello " + name;   // 'this' is the Remote object
}

IGreeter greeter = (IGreeter)(object)new Remote();
```

- **Casts and type tests** (`is`, `as`, a cast, a `switch` on the type, `Type.IsInstanceOfType`) ask the object when its class does not implement the interface, with `throwIfNotImplemented` as in .NET. Interfaces the class implements itself are used without asking. `Type.IsAssignableFrom` and `Type.GetInterfaces` look at the class only, as in .NET.
- **A call through the interface**, directly or through a delegate made of the method, asks `GetInterfaceImplementation` and runs the method of the interface it names: one that interface implements for the interface that is called, or a default method of the interface that is called. The errors are those of .NET: `InvalidCastException` for no answer (`default`), `InvalidOperationException` for an answer that is a class, an interface without `[DynamicInterfaceCastableImplementation]` or an interface that does not extend the one that is called, and `EntryPointNotFoundException` for a method the named interface has no body for.
- **What it costs.** A program without a class that implements `IDynamicInterfaceCastable` has nothing of it: no code, no data and no extra step in a cast. In a program with one, a cast that fails for an ordinary object costs one more test of a flag, and calls through an interface that a `[DynamicInterfaceCastableImplementation]` interface extends are always made through the table of the object (the optimizer does not turn them into direct calls).

Deviations from .NET:

- **The object is asked at every call.** .NET remembers per class which interface has the code for a method, so `GetInterfaceImplementation` usually runs once per class and method; in IL2X it runs for every call through the interface. Answers that depend on the object, not only on its class, therefore work in IL2X and are not reliable in .NET.
- **A cast to an interface that nothing in the program has code for fails**, also when the object says yes: an interface that no `[DynamicInterfaceCastableImplementation]` interface of the program extends. .NET lets the cast pass and throws at the first call.
- **Generic methods of the interface** (`T Get<T>()`) cannot be called on such an object; the call throws `InvalidCastException`. Generic interfaces (`IGreeter<T>`) work.

### COM objects

`System.Runtime.InteropServices.ComWrappers` works, on every target: a COM object is a pointer to tables of functions with reference counting and `QueryInterface`, and nothing of Windows is needed for it. A program derives a class from `ComWrappers`, as in .NET.

- **A managed object for native code.** `GetOrCreateComInterfaceForObject` gives the `IUnknown` of a COM object for a managed object; the same object gives the same pointer, with one more reference. Its interfaces are the tables `ComputeVtables` returns, each starting with the three functions of `GetIUnknownImpl`; a function of such a table finds its managed object with `ComInterfaceDispatch.GetInstance<T>`. `CreateComInterfaceFlags.CallerDefinedIUnknown` and `ICustomQueryInterface` work as in .NET.
- **How long it lives.** While native code holds a reference the managed object stays, also when nothing managed refers to it. After the last `Release` it lives as long as managed code refers to it, and native code that kept the pointer without a reference must not use it once the object is gone.
- **A managed object for a COM object.** `GetOrCreateObjectForComInstance` calls `CreateObject` the first time and gives the same managed object afterwards, whichever interface pointer of the COM object it gets; `GetOrRegisterObjectForComInstance` takes an object of the caller instead. `CreateObjectFlags.UniqueInstance` and `Unwrap`, the overloads with a user state, `TryGetComInstance` and `TryGetObject` work as in .NET. As in .NET the managed object holds no reference of its own: `CreateObject` takes the references it needs and the object gives them back.
- **What it costs.** A program that does not use `ComWrappers` has nothing of it. One that does has the finalizer thread, which frees the memory of a COM object after its managed object is gone.

**`[GeneratedComInterface]` and `[GeneratedComClass]` work**, on every target: the COM code the .NET SDK writes for them when the program is built is compiled like the rest of the program. It calls COM objects of native code through the interface, lets native code call managed objects, and converts parameters and results (strings, arrays, COM interfaces, `out` and `ref` parameters, exceptions as failure codes). Under it are `StrategyBasedComWrappers` and `ComObject` (`System.Runtime.InteropServices.Marshalling`), which work as in .NET:

- **A COM object of native code becomes a `ComObject`.** It has no interface of its own. A cast to a COM interface asks the COM object (`QueryInterface`) the first time and remembers the answer; calls through the interface run the code written for it (see [Objects that are asked which interfaces they implement](#objects-that-are-asked-which-interfaces-they-implement)). The `ComObject` gives the COM object up when the collector frees it, or in `FinalRelease` when it was made with `CreateObjectFlags.UniqueInstance`; after that it throws `ObjectDisposedException`.
- **A managed object** has the interfaces that are listed for its class (`IComExposedDetails`).
- **The three strategies** of .NET are there with their defaults, and a derived class can give its own: `IIUnknownStrategy` (how a COM object is held, asked and given up), `IIUnknownCacheStrategy` (what is remembered of its interfaces) and `IIUnknownInterfaceDetailsStrategy` (what is known of an interface or class: its id, its table of functions, the interface with its code).
- **What the SDK wrote is found by itself**, as in .NET: the SDK names it with an attribute on the interface (`IUnknownDerivedAttribute<T, TImpl>`) and on the class (`ComExposedClassAttribute<T>`), and the default `IIUnknownInterfaceDetailsStrategy` finds it there. .NET reads the attribute by reflection. IL2X keeps the code that creates it, and needs no reflection option for it: a program that uses the default strategy has a small table with a row for each COM interface and COM class it can meet at run time, and other programs have nothing of it. As in .NET the attribute of a class is not the attribute of the classes derived from it.
- **`ComInterfaceMarshaller<T>` and `UniqueComInterfaceMarshaller<T>`**, which the code of the SDK uses for a parameter or result that is a COM interface, work as in .NET. They share one `StrategyBasedComWrappers` with the default strategies, so a COM object gets the same managed object from all of them.

Deviations from .NET:

- **No reference tracking.** `CreateComInterfaceFlags.TrackerSupport`, `CreateObjectFlags.TrackerObject` and `RegisterForTrackerSupport` are accepted and do nothing; `ReleaseObjects` is never called. (.NET uses them for WinRT XAML objects.)
- **No aggregation.** `CreateObjectFlags.Aggregation` throws `NotSupportedException`.
- **`RegisterForMarshalling` has no effect.** The methods of `Marshal` that would use the registered instance belong to built-in COM, which is not supported.
- **No built-in COM.** A `ComObject` is used through interfaces with written code only, not through `[ComImport]` interfaces. The methods of `Marshal` for the COM support inside the .NET runtime (`GetObjectForIUnknown`, `GetIUnknownForObject`, `GetComInterfaceForObject`, `ReleaseComObject`, `GetNativeVariantForObject`, ...) are there and throw `PlatformNotSupportedException`, as in .NET on a system without built-in COM; `Marshal.IsComObject` is false for every object.
- **A failure code becomes the exception of its number.** On Windows, .NET keeps the exception a managed method threw under native code as the error information of the thread (`IErrorInfo`), and when the failure code comes back to managed code on that thread it throws that exception again. IL2X has no such information: `Marshal.ThrowExceptionForHR` and `Marshal.GetExceptionForHR` make a new exception of the type the number stands for, as .NET does on Linux and macOS.
- **Its own COM objects are known by the `QueryInterface` of `GetIUnknownImpl`.** `TryGetObject` and `Unwrap` look at the first function of the table behind the pointer. A table that starts with another `QueryInterface` is a foreign COM object to them.

### Threads that native code starts

A thread that native code started and that called the program has what every thread of the program has: thread static fields, `ThreadLocal<T>` values, a `Thread` object, and with PortableGC a small record in the collector. Nothing tells the runtime when such a thread ends, so all of that stays until the program ends. Native code that started a thread and called the program on it can say that the thread is about to end, with a function of the IL2X runtime:

```c
void il2x_thread_detach(void);
```

It is the same function on every system and with every compiler, like `mono_thread_detach` of Mono and `DetachCurrentThread` of JNI, and it is public API of the runtime: its name and what it does stay. Native code that is linked into the program (`--native-library`, `--lib`, `--source`) declares it as above and calls it on the thread that ends, when no function of the program is running on that thread any more.

- **What the call does.** The thread is what it was before its first call into the program. Its thread static fields and its `ThreadLocal<T>` values are let go, so the collector frees what only they held. Its `Thread` object reads as a thread that has ended (`IsAlive` is `false`, `Join` returns), as in .NET once such a thread is gone. PortableGC drops its record of the thread.
- **A thread may carry on after the call.** The next call into the program makes it known again, as a new thread to the program: new thread static fields, and a new `Thread` object with a new `ManagedThreadId`.
- **Where the call does nothing:** on the main thread and on a thread the program started with `Thread.Start`, which end on their own; while a function of the program is still running on the thread, that is inside a call from native code; on a thread that never called the program, or a second time; in a program that never starts a thread, which has its main thread only; on asm.js, where native code has no threads of its own; with `--gc none`.
- **A thread that ends without the call** behaves as before: what it had stays until the program ends. That is no error, only memory that is not given back, and it matters for a program whose native code starts many threads over its run.
- **Native code in a library that is loaded when the program runs** (a DLL or a shared library) cannot reach the function: the executable does not export it. Such code ends its threads without the call.
- **What it costs.** The function is part of a program that native code can call or that is linked with native code of its own; other programs do not have it.

### Memory that crosses to native code

A block that is allocated on one side of a native call and released on the other has to come from an allocator both sides use. IL2X uses the ones .NET uses, so native code written for .NET works unchanged:

| In the program | Windows (`msvc`, `clang`) | Hosted targets |
|----------------|---------------------------|----------------|
| `Marshal.AllocCoTaskMem`, `ReAllocCoTaskMem`, `FreeCoTaskMem`, `StringToCoTaskMemUni` / `UTF8` / `Ansi` / `Auto`, `ZeroFreeCoTaskMemUnicode` / `UTF8` | `CoTaskMemAlloc`, `CoTaskMemRealloc`, `CoTaskMemFree` | `malloc`, `realloc`, `free` |
| `Marshal.AllocHGlobal`, `ReAllocHGlobal`, `FreeHGlobal`, `StringToHGlobalUni` / `Ansi` / `Auto`, `ZeroFreeGlobalAllocUnicode` / `Ansi` | `LocalAlloc`, `LocalReAlloc`, `LocalFree` | `malloc`, `realloc`, `free` |
| `Marshal.StringToBSTR`, `PtrToStringBSTR`, `FreeBSTR`, `ZeroFreeBSTR`, `BStrStringMarshaller` (`UnmanagedType.BStr` of `[LibraryImport]`) | `SysAllocStringLen`, `SysFreeString` | `malloc` and `free` of a block that starts one pointer before the text, see below |
| `NativeMemory.Alloc`, `AllocZeroed`, `Realloc`, `Free` | `malloc`, `calloc`, `realloc`, `free` | the same |
| `NativeMemory.AlignedAlloc`, `AlignedRealloc`, `AlignedFree` | `_aligned_malloc`, `_aligned_realloc`, `_aligned_free` | blocks of IL2X's own, see the deviations |

What the marshalling of P/Invoke does with it, for `[DllImport]` and `[LibraryImport]` alike:

- **A string a native function returns is copied and then released** with `Marshal.FreeCoTaskMem`: the function has to allocate it with `CoTaskMemAlloc` on Windows and with `malloc` elsewhere. The same holds for a string result of a delegate made from a function pointer, and for the arrays and spans a `[LibraryImport]` method returns. A function that returns text it keeps itself (a literal, a static buffer) must not be declared as returning `string`: declare the result as `IntPtr` and read it with `Marshal.PtrToStringUTF8` or `Marshal.PtrToStringUni`.
- **Text in a structure** (`string` fields as `LPWStr`, `LPStr`, `LPUTF8Str`) is task memory. Native code that is given the structure by reference may release a text with `CoTaskMemFree` and store another from `CoTaskMemAlloc`; after the call the marshalling reads the texts and releases whatever the structure holds then. `Marshal.StructureToPtr` allocates the texts and `Marshal.DestroyStructure` releases them.
- **The texts of a `string[]` argument** are task memory as well, each text on its own. Native code may release one with `CoTaskMemFree` and store another from `CoTaskMemAlloc`; after the call the marshalling reads the texts back if the argument is `[Out]`, and releases whatever the array holds then. The array of addresses itself, like the copy of a `bool[]` or of an ANSI `char[]`, only lives for the time of the call.
- **A string argument by value** is a copy that only lives for the time of the call (or the characters of the string itself for UTF-16). Native code must not keep or release it.
- **`Marshal.FreeCoTaskMem` and `Marshal.FreeHGlobal` ignore zero**, and on Windows every value below 64K, which Windows uses for atoms and resource numbers in place of addresses.
- **`Marshal.ReAllocCoTaskMem` with a size of 0** releases the block and returns zero on Windows.
- **A BSTR**, the string of COM, is UTF-16 text that is followed by a zero and has its length in bytes, as a 32 bit number, in the four bytes before it; it may contain zeroes. On Windows it comes from `SysAllocStringLen` and is released with `SysFreeString`, by either side. On the hosted targets, which have no BSTR of their own, it has the layout .NET uses outside Windows: `malloc(sizeof(void*) + bytes + 2)`, the text starting `sizeof(void*)` into the block, released with `free` of the start of the block. A `[LibraryImport]` method with `[MarshalAs(UnmanagedType.BStr)]` releases a BSTR it gets as its result or through `out` / `ref`; a BSTR argument by value may lie on the stack of the caller, so native code must not keep or release it.

`ole32.dll`, which has the task allocator, and `oleaut32.dll`, which has the BSTR functions, are not link dependencies of the program: the runtime loads each when the program first allocates or releases such memory, like the other libraries of Windows it uses. A program that never does has no reference to them and no code for them.

Deviations from .NET:

- **`NativeMemory` is the heap of the C runtime the program is linked with**, which is the static one. Native code that is part of the program (`--native-library`, `--source`) uses the same heap. .NET uses the C runtime DLL of Windows.
- **Aligned blocks on the hosted targets** are ordinary blocks with the aligned address somewhere inside, because C89 has no aligned allocation. Native code cannot release them with `free`, and `NativeMemory.AlignedFree` cannot release a block of `aligned_alloc`.
- **A size of 0 on the hosted targets**: `Marshal.ReAllocCoTaskMem(block, 0)` returns a block of the smallest size; .NET on Unix releases the block and returns zero.
- **ANSI elements of an array** (`[DllImport]` without `CharSet.Unicode`): the texts of a `string[]` are UTF-8, like every ANSI text in IL2X, and a `char` of a `char[]` is its low byte. .NET uses the ANSI code page of the system on Windows for both. `ArraySubType = UnmanagedType.LPUTF8Str` is accepted for a `string[]`; .NET refuses it.

### Program arguments

`Main(string[] args)` gets the arguments the program was started with, and `Environment.GetCommandLineArgs()` gets the program as element 0 and the same arguments after it, as in .NET. On Windows the arguments are read as UTF-16 (the entry point of the generated C is `wmain`), so every character arrives; on the hosted targets they are UTF-8.

Element 0 is the program as the system names it to the entry point of C:

| Target | Element 0 |
|--------|-----------|
| `msvc`, `clang` on Windows | The program the way it was written on the command line (`App`, `bin\App.exe`, or a full path when the program that started it gave one), as in .NET Native AOT. |
| `wasm`, `asmjs` under Node | The path of the `.js` file of the program, with `/` between its parts. In a page: `./this.program`. |
| `nacl`, `pnacl` under `sel_ldr` | `NaClMain`, whatever the `.nexe` is called. |

Deviations from .NET:

- **Started with `dotnet App.dll`, .NET gives the path of `App.dll`** as element 0. A program published with .NET Native AOT gives what IL2X gives.
- **Under `sel_ldr` on Windows, characters outside ASCII are lost** before the program gets them: `sel_ldr` reads its own arguments in the code page of the system.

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
IL2X.CLI publish App.dll --reflect Plugin.Windows,Plugin.Linux --reflect App.Settings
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

`RuntimeHelpers.GetUninitializedObject` and `FormatterServices.GetUninitializedObject` need the option only for a type the program has no objects of. A type that is named at the call (`typeof(X)`, also `typeof(T)` in generic code) always works, and so does a type that is only known at run time when the program creates objects of it somewhere (for a value type: boxes one). Any other type throws `NotSupportedException`: a compiled program does not contain what objects of it need. Two deviations from .NET: for a type that is only known at run time the call does not run the static constructor, which runs when the program first uses a static member of the type or constructs an object of it; and of `FormatterServices` only `GetUninitializedObject` and `GetSafeUninitializedObject` exist.

`TypeDescriptor.GetProperties`, `GetEvents` and `GetAttributes` (`System.ComponentModel`) are built on the rows above: they find the properties, events and attributes of reflectable types, and a program that calls them pays what those rows cost. For any other type they answer with an empty list where .NET lists its members. A class that derives from `PropertyDescriptor` or `EventDescriptor` itself, and the lists of descriptors, need no option. Neither does an object that describes itself (`ICustomTypeDescriptor`, `CustomTypeDescriptor`): the methods of `TypeDescriptor` that take an object ask it, as .NET does, and only fall back to its type when they are told to (`noCustomTypeDesc`). Deviations from .NET:

- A list of attributes (`AttributeCollection`, `MemberDescriptor.Attributes`) that is asked for an attribute type it has no attribute of answers with the default attribute of that type only for `BrowsableAttribute`, `ReadOnlyAttribute`, `DisplayNameAttribute`, `DescriptionAttribute`, `CategoryAttribute`, `DesignOnlyAttribute`, `LocalizableAttribute`, `DesignerSerializationVisibilityAttribute` and `TypeConverterAttribute`, and with `null` for any other type. .NET finds the static field `Default` of every attribute class by reflection.
- The converter a property names with `[TypeConverter]` is only used when the converter class is reflectable; otherwise the property has the converter of its type.
- `TypeDescriptor.GetEvents` also lists the events of types that are not public, and `TypeDescriptor.GetAttributes` leaves out the attributes of the interfaces of a type.
- There are no editors (`PropertyDescriptor.GetEditor` returns `null`), type description providers, extender properties, default properties and events, components and sites.

A generic type without type arguments (`typeof(List<>)`, or what `GetGenericTypeDefinition()` returns) is only a name in a published program: it can be compared, asked what kind of type it is and used with `MakeGenericType`, but it has no base type, interfaces or members, nothing is assignable to it, and `GetGenericArguments()` throws `NotSupportedException` for it because type parameters have no `Type` objects. Naming one costs about 0.1 KB.

##### Instantiations of generic types

A published program contains the instantiations of generic types it uses somewhere. Code that puts one together at run time (a serializer that reads a `List<int>` property makes the list with `typeof(List<>).MakeGenericType(typeof(int))`, creates it and calls its members) needs it to be there with its constructors and members, so such an instantiation is named:

```text
IL2X.CLI publish App.dll --reflect "System.Collections.Generic.List<System.Int32>;System.Collections.Generic.Dictionary<System.String,App.Item[]>"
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
IL2X.CLI publish App.dll --reflect "App.Util::Convert<System.Int32>;App.Util::Pair<System.String,App.Item[]>"
```

The name is the type that declares the method, `::`, the name of the method and its type arguments, all types written as for [instantiations of generic types](#instantiations-of-generic-types): full names, `<...>` or `[...]` around the type arguments, `&lt;` for `<` in a project file. A method of a generic type is named with the type arguments of the type (`App.Box<System.Int32>::Combine<System.String>`). The name stands for every generic method of that type with that name and that many type parameters. Naming a method names its type as well: the type is reflectable without being named on its own. A type or method that does not exist is an error.

`MakeGenericMethod` throws `NotSupportedException` for an instantiation the program does not contain; the message names it in the spelling the option takes:

```text
'App.Util::Convert<System.Int32>' is not part of the compiled program: only the instantiations of a generic method that the program calls exist. Publishing the program with it as reflectable keeps it (--reflect "App.Util::Convert<System.Int32>").
```

A named instantiation costs the code of the method for those type arguments with everything it reaches, and about 0.3 KB for its description and the generated function that calls it (msvc, x64, release). It costs nothing in a program that never calls `MakeGenericMethod`: the name then only makes the type reflectable.

Deviations from .NET:

- A type lists its generic methods only in a program that calls `MakeGenericMethod`. Generic methods without code (abstract ones and those of interfaces) and generic methods with by-ref, pointer or `ref struct` parameters are never listed.
- A generic method without type arguments (what `GetMethod` returns) tells its name, its attributes, its parameters with their names and default values, and whether it is static or public. Type parameters have no `Type` objects: `GetGenericArguments()` throws `NotSupportedException` for it, and so do `ReturnType` and `ParameterInfo.ParameterType` where a type parameter is part of the type (`T`, `List<T>`, `T[]`). `ToString()` shows `?` in those places. The method `MakeGenericMethod` returns answers all of these.
- Whether the type arguments are ones the constraints of the method allow is not checked, neither for a named instantiation nor by `MakeGenericMethod`.
- A delegate that is made of an instantiation of a generic method does not tell its method (`Delegate.Method` throws `NotSupportedException`), as before.

##### Array types

`Array.CreateInstance(elementType, length)` and `elementType.MakeArrayType()` make an array type out of an element type at run time. A published program contains the array types it uses somewhere: the ones it creates arrays of, and the ones it names in a `typeof` or a cast. Those are found. An array type the program never mentions (a serializer that fills an `Item[]` property the program only ever reads) is named:

```text
IL2X.CLI publish App.dll --reflect "App.Item[];App.Item[][];System.Int32[,]"
```

The element type is written with its full name, followed by `[]`, or by `[,]`, `[,,]`, ... for an array of more dimensions. Several of them are read as `Type.ToString()` prints them: `App.Item[][,]` is a two-dimensional array of `App.Item[]`. The element type can be an instantiation of a generic type (`System.Collections.Generic.List<App.Item>[]`); naming the array does not make that instantiation reflectable.

For an array type the program does not contain, both throw `NotSupportedException`; the message names it in the spelling the option takes:

```text
'App.Item[]' is not part of the compiled program: only the array types that the program uses exist. Publishing the program with it as reflectable keeps it (--reflect "App.Item[]").
```

A named array type costs its runtime description, about 0.3 KB, and in a program that calls `Array.CreateInstance` or `Type.MakeArrayType` its implementations of the interface methods the program calls on arrays (about 1.5 KB per array type in a program with Newtonsoft.Json; msvc, x64, release). Nothing is added to a program that calls neither.

Deviations from .NET: `Array.CreateInstance` with lower bounds other than 0 throws `PlatformNotSupportedException`, and `MakeArrayType(1)` returns `T[]` where .NET returns the type of a one-dimensional array that can have a lower bound (`T[*]`).

Listed types are the ones `Assembly.GetTypes()` returns, in metadata order, nested types included. Generic type definitions (`List<>`) are not listed. Methods, properties and instance constructors of a listed type are not kept by the listing; only its static constructor can be found and run.

##### Types by name

`Type.GetType("App.Item")` with a name that is written where the method is called is answered when the program is compiled, and makes the type part of the program. A name that is only known when the program runs (it is read from a file, or put together) is looked up among the types the program has a runtime description of: the ones it uses in a way that needs one, and the ones it was published with. A type the program never mentions is not there to be found, so code that finds types by name (a serializer that reads the name of a type from its input) needs them named:

```text
IL2X.CLI publish App.dll --reflect App.Item --reflect "App.Item[]"
```

Names are written like .NET writes them: `Namespace.Name`, nested types as `Outer+Inner`, arrays with `[]` or `[,]` behind the element type, instantiations of generic types with their type arguments in brackets (``System.Collections.Generic.List`1[System.Int32]`` or ``System.Collections.Generic.List`1[[System.Int32, System.Private.CoreLib]]``), and the name of the assembly behind a comma (`App.Item, App`, also with `Version=...` behind it). As in .NET, a name without an assembly is looked for in the assembly of the code that calls `Type.GetType` and then in the core library, and `Assembly.GetType` looks in that assembly only.

For a name the program has no type of, both return `null`; with `throwOnError` they throw `TypeLoadException`, and `FileNotFoundException` for an assembly that is not part of the program. The message names the type in the spelling the option takes:

```text
Could not load type 'App.Item'. The program has no runtime description of a type with that name: it only contains the types it uses. Publishing the program with the type as reflectable keeps it (--reflect "App.Item").
```

This holds for the types of the core library too: `Type.GetType(name)` does not find `System.Int32` in a program that never boxes an `int` or names the type.

Deviations from .NET: the names of the assemblies of the .NET base class library (`System.Private.CoreLib`, `mscorlib`, `System.Runtime`, ...) all mean the core library. An assembly that is named with a type argument has to be part of the program, but type arguments are compared by their names alone, whatever assembly defines them. Without regard to case (`ignoreCase`), only the letters A to Z are compared that way. Pointer and by-reference types (`System.Int32*`, `System.Int32&`) are never found. Where `Type.GetType` is called through a delegate, the calling assembly is not known and a name without an assembly is looked for in every assembly. A program published with `--strip-type-names` finds no type by name.

##### Assemblies that are loaded by name

An assembly whose name is written in the code where it is loaded is reflectable without being named: it is treated exactly like an assembly named with `--reflect`, with the costs of the table above. Before a program is compiled, its IL is scanned once for a string literal that is given to `Assembly.Load`:

- as the argument of the call: `Assembly.Load("Plugin.Windows")`, also as a display name (`"Plugin.Windows, Version=1.0.0.0, ..."`);
- as the argument of a method that passes that parameter on unchanged to `Assembly.Load`, or to another method that does: `TryAdd("Plugin.Windows")` with `static bool TryAdd(string name) { ... Assembly.Load(name) ... }`. Libraries that try their back ends one after the other are written like this.

A literal that names no assembly of the program and no file where its assemblies are looked for changes nothing, as do the names of the core library. `publish` prints one line for each assembly it keeps this way.

The scan is deliberately simple. It does not see a name that reaches the call any other way (a field, a local variable, an array, a string that is put together or read from a file) or that is passed through a delegate or an overriding method: `Assembly.Load` throws `FileNotFoundException` for such an assembly unless it is named with `--reflect`, as .NET does for a name without a file; nothing is loaded at run time. The message names the assembly and says that it was not compiled into the program and can be added with `--reflect <name>`. It does not know which code runs either, so a call in code the program never reaches keeps its assembly too; that can only make the program larger. A program without such a literal is compiled exactly as before, and types are never detected: what a serializer inspects still has to be named.

Only the assemblies that refer to `Assembly.Load`, or to a method that passes a name on to it, are read for this. The scan took about 0.05 s of the 13 s it takes to compile a large windowed application whose libraries load their back ends this way, and takes nothing measurable in a program without such calls.

##### The application domain

`AppDomain.CurrentDomain` is there for programs and libraries that ask it where the program is and what it is made of. A compiled program is one executable, which makes these the deviations from .NET:

- `GetAssemblies()` returns every assembly the program was compiled from, the core library first. In .NET the list grows while assemblies are loaded; here it is complete from the start and never changes. An assembly that is only part of the program because it was named with `--reflect` is listed as well.
- The events take handlers, but none of them is ever raised:
  - `UnhandledException` and `FirstChanceException`: an exception that nothing catches is reported by the runtime on the standard error stream and ends the program with exit code 255, without running managed code.
  - `ProcessExit` and `DomainUnload`: no managed code runs after `Main` returns.
  - `AssemblyLoad`, `AssemblyResolve`, `TypeResolve` and `ResourceResolve`: nothing is loaded or looked for outside the program at run time.
- `GetData` returns what `SetData` or `AppContext.SetData` stored and `null` for every other name: the runtime has no settings of its own.
- `ExecuteAssembly`, `CreateInstance` and the methods like it, the principal methods and the monitoring counters do not exist. `CreateDomain` and `Unload` throw as they do in .NET.

A program that does not use `AppDomain` carries nothing of it. The list of assemblies is the table `Assembly.Load` and `Assembly.GetEntryAssembly` read.

---

## `test`

```text
IL2X.CLI test [options]
```

Each test is a console project under the tests directory. Project metadata can set expected exit code (`IL2XExpectedExitCode`), arguments (`IL2XArguments`), embed limit (`IL2XEmbedResources`), reflectable assemblies and types (`IL2XReflect`, see `--reflect`), messages the compiler has to give for the program (`IL2XExpectedDiagnostics`, one per line as printed), errors the compiler has to refuse the program with (`IL2XExpectedErrors`, one per line as printed: such a test passes when no executable is built and every one of them was given), and input kind (`IL2XInput`: assembly / `launcher` / `single-file`). The P/Invoke methods the linker binds are project items under the names of .NET Native AOT, `<DirectPInvoke Include="library" />`, `<DirectPInvoke Include="library!function" />` and `<DirectPInvokeList Include="file" />` (the file relative to the project; see [Direct P/Invoke](#direct-pinvoke)), and so is a static library that becomes part of the program, `<NativeLibrary Include="file" />`. A test cannot carry a library for every compiler, so it names a C source there (`<NativeLibrary Include="SuiteNative.c" />`): the runner builds it into a static library with the compiler of the run (`Tests/out/<test>/native/<compiler>`) and passes that as `--native-library`. The project file is read as it is written, without evaluating properties or conditions. `ExpectedOutput.txt` / `Input.txt` sit next to the project; A run with a SIMD level uses `ExpectedOutput.<level>.txt` (for example `ExpectedOutput.x86-64-v3.txt`) where the test has it, and `ExpectedOutput.txt` otherwise. A run with `--simd-vector` looks for `ExpectedOutput.<level>+<choices>.txt` instead, the level as it was given (`none` without one) and the choices in the order `vector64`, `vector128`, `vector256`, `vector512`, `vector`: `ExpectedOutput.x86-64-v3+vector256=sse,vector=sse.txt`. No other name is tried.

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `--tests` | directory | `Tests` (found automatically) | Directory of test projects. |
| `--filter` | text (repeatable) | all tests | Only tests whose name contains the text. |
| `--compiler` | same names as publish | first installed **desktop** compiler, as publish | The compiler to test. One per run: a list, or the option given twice, is an error; testing another compiler is another run. Hosted ones only when named. |
| `--gc` | `portable`, `boehm`, `none` (list) | `portable` | GCs to test. Boehm only on Windows, macOS, and Linux (same allow-list as publish). |
| `--gc-stress` | flag | off | PortableGC stress collects (compile-time). |
| `--layout` | `types`, `single` (list) | `types` | Output layouts to test. |
| `--simd` | same as publish | `none` | The SIMD level every test of the run is built for. One value. The CPU of this machine has to have the level: nothing checks that, and a test built for more ends with an illegal instruction. A run with a level writes to the same `Tests/out/<Test>/<gc>-<layout>` as a run without. |
| `--simd-vector` | same as publish | what the level gives each type | The instructions single vector types run on in every test of the run. The CPU of this machine has to have the build level. |
| `--no-simd` | flag | off; always on for the hosted compilers | As for publish: `--simd` and `--simd-vector` are dropped with a note, and the run is the default one, checked against the plain `ExpectedOutput.txt`. |
| `--configuration` | `debug`, `release` | `release` | Build configuration. |
| `--ide` | `vs` | none | Also generate IDE projects for every test. |
| `--no-build-tests` | flag | off | Do not rebuild test programs with `dotnet` first. |
| `--timeout` | seconds | `60` | Time limit for one test run. |
| `--host` | `node`, `firefox`, `chrome` | the default of the compiler | Where the programs run. `firefox`: **asm.js** in headless Firefox instead of Node (needs `--compiler asmjs`); pass `--firefox` (or set `IL2X_FIREFOX`) with `firefox.exe` when needed. `chrome`: **NaCl** and **PNaCl** in a page of a Chrome that still has Native Client instead of `sel_ldr` (needs `--compiler nacl` or `--compiler pnacl`); `--chrome` (or `IL2X_CHROME`) names its `chrome.exe`. See [NaCl and PNaCl in Chrome](#nacl-and-pnacl-in-chrome). |
| `--3rdparty` | directory | found automatically | Native third-party libraries. |
| `--gcc`, `--clang`, `--emsdk`, `--emsdk-node`, `--asmjs-emsdk`, `--asmjs-node`, `--nacl-sdk`, `--nacl-sel-ldr`, `--python27`, `--firefox`, `--chrome` | path | environment variable of the tool, then PATH | Same as publish. See [Tool locations](#tool-locations). |
| `--remove-bounds-checks`, `--remove-null-checks`, `--no-stack-nulling`, `--no-inline`, `--no-optimize` | flags | off | Same IL pipeline options as publish. |
| `-v`, `--verbose` | flag | off | Print compiler warnings and full failed-build output. |
| `--platform` | same as publish | host-inferred | OS / API floor (see publish). |

Root mode follows the same internal platform table as publish (no user rooting flags). Until that table fully owns selection, the test harness may keep an **undocumented internal** override for suite cells only; it is not part of the product CLI.

A run tests one compiler, and only **one run at a time**: runs share `Tests/out/<Test>/<gc>-<layout>`, so two of them at once race.

`gcc` is not part of the tests on Windows, where it is [not supported](#c-target-options): it is never the default compiler, and `--compiler gcc` ends the run with the same error as publish before any test is built. Every run on Windows also checks that the compiler gives that error.

---

## Hosted compilers and SDK environment

Desktop compilers are discovered on their own: `msvc` and `clang` on Windows, `gcc` where it is supported (not on Windows). Hosted compilers need an SDK.

**On Windows the desktop compilers are the ones Microsoft provides.** `msvc` is the compiler of the newest Visual Studio with the C++ tools, and `clang` is the Clang of that Visual Studio: its optional component "C++ Clang tools for Windows" (`VC\Tools\Llvm\x64\bin\clang.exe`). IL2X is tested with these. No other Clang is looked for, not on PATH either, so one that happens to be installed (MSYS2, a stand-alone LLVM) is never picked up by accident. Another Clang is used only when it is named: with `--clang <file>`, `IL2X_CLANG`, or `CC` when it names a clang. When the component is not installed and no Clang is named, `--compiler clang` is an error that says so.

### Tool locations

`publish` and `test` take the location of a tool as an option; they apply to every target of a publish. An option that is given is the only place tried for its tool. Without it the environment variable is used, then PATH where the last column says so. The only fixed directory IL2X knows is the default install location of Python 2.7 (`C:\Python27`), and it is tried last. When a tool is not found, the error names the option to pass.

| Option | Environment variable | Used for | Meaning | Then |
|--------|----------------------|----------|---------|------|
| `--emsdk <dir>` | `EMSDK`, `IL2X_EMSDK` | `wasm` | Upstream Emscripten SDK root (the `emsdk` directory). | `emcc` on PATH |
| `--emsdk-node <file>` | `EMSDK_NODE` | `wasm` | Node binary that runs WASM output. | `node` on PATH |
| `--asmjs-emsdk <dir>` | `IL2X_ASMJS_EMSDK`, then `EMSDK` when it is a fastcomp SDK | `asmjs` | Fastcomp Emscripten SDK root that emits true asm.js (`"use asm"`). The build always uses the Node inside this SDK (`node` on PATH when the SDK has none). | — |
| `--asmjs-node <file>` | `IL2X_ASMJS_NODE` | `asmjs` (`test`) | Node binary that runs asm.js output in `test`. Name a current one: see [asm.js](#asmjs). It is not used for the build. | The Node the program was built with |
| `--nacl-sdk <dir>` | `NACL_SDK_ROOT`, `IL2X_NACL_SDK` | `pnacl`, `nacl` | Pepper SDK root (`…/pepper_63`). | — |
| `--nacl-sel-ldr <file>` | `IL2X_NACL_SEL_LDR` | `pnacl`, `nacl` | `sel_ldr` that runs the output (needed when the SDK’s tool is not a Windows PE). The IRT next to it is used. | `tools/` of the Pepper SDK root and of the `pepper_*` trees under `IL2X_NACL_HOME` |
| `--python27 <file>` | `IL2X_PYTHON27` | `pnacl` | Python 2.7 interpreter for the Pepper `pnacl-*.bat` drivers. | a `python` on PATH that reports 2.7, then `C:\Python27\python.exe` |
| `--firefox <file>` | `IL2X_FIREFOX` | `asmjs` (`test --host firefox`) | `firefox.exe` for headless asm.js runs. | Firefox in the program files folder of the system, then `firefox` on PATH |
| `--chrome <file>` | `IL2X_CHROME` | `nacl`, `pnacl` (`test --host chrome`) | `chrome.exe` of a Chrome build with Native Client, for NaCl and PNaCl runs in a page. | None: it is not looked for |
| `--gcc <file>` | `IL2X_GCC`, then `CC` when it names gcc | `gcc` (not on Windows) | The gcc executable. | `gcc` on PATH |
| `--clang <file>` | `IL2X_CLANG`, then `CC` when it names clang | `clang` | A clang executable to use in place of the default one. | On Windows the Clang of Visual Studio and nothing else; elsewhere `clang` on PATH |

Environment variables without an option:

| Variable | Used for | Meaning |
|----------|----------|---------|
| `EM_CONFIG` | `wasm`, `asmjs` | If already set (e.g. by `emsdk_env`), the wasm toolchain inherits it and does not rewrite EMSDK env, unless `--emsdk` names the SDK. asm.js always uses the config of its own SDK. |
| `IL2X_NACL_HOME` | `pnacl`, `nacl` | Extra directory searched for `pepper_*` trees that have a `sel_ldr`. |
| `IL2X_WASM_BROWSER` | `wasm` | Truthy: prefer browser/`emrun` paths where applicable. |
| `IL2X_WASM_BROWSER_SMOKE` | `wasm` | Optional browser smoke helper path. |

### asm.js

- Built with the **fastcomp** Emscripten SDK (`1.40.1-fastcomp`), not the upstream WASM backend. A growable heap becomes "almost asm", so the heap is fixed at 256 MiB and there are **no pthreads**.
- **Threads are emulated** on one OS thread when the program can start one; see [Thread emulation on asm.js](#thread-emulation-on-asmjs).
- **Run the tests on a current Node.** `il2x test --compiler asmjs` runs the programs on the Node named with `--asmjs-node <file>` (or `IL2X_ASMJS_NODE`) and prints which one it uses and with which options. Without one they run on the Node inside the fastcomp SDK (12.18.1, from 2020), which is what the build needs and keeps using. That old Node is slower on large functions: V8 does not accept the programs as asm.js and runs them as ordinary JavaScript, and its version in Node 12 never optimizes a function of more than about 110,000 characters of JavaScript, so such a function is interpreted for good. A current Node is faster on those too. Measured on the same file: `Tests/RegularExpressions` 9 to 10 s on Node 12.18.1, about 4 s on Node 24.19.
  - **The runner passes `--no-maglev` to a current Node.** V8 has a compiler since Node 22, Maglev, that compiles a function that runs often whatever its size. The machine code of a JavaScript function of tens of megabytes does not fit, and Node ends with `FATAL ERROR: Assembler::GrowBuffer Allocation failed - process out of memory`, exit 134. The test runner asks the Node for its options and passes `--no-maglev` to one that has it; a program of yours that ends this way runs with `node --no-maglev Program.js`. The flag costs speed where Maglev would have worked: `RegularExpressions` takes 1.7 s without it. The abort was seen with Node 24.19 (V8 13.6), with methods of programs that [emulate threads](#thread-emulation-on-asmjs) (`Tests/Async`, `Tests/Monitors`) while methods with several `try` blocks were functions of 40 MB and more; see the next point. They are not any more, and both programs run on that Node without the flag.
- **`try` blocks and the size of a method.** The fastcomp compiler has no `setjmp` of its own. In a function that calls `setjmp` it writes, after every call that can throw, a jump to each `setjmp` call of the function, with a copy of every variable the jump needs; and it keeps a list of the `setjmp` calls the function has made, which it searches from the start.
  - A method therefore calls `setjmp` once each time its C function is called, however many `try` blocks it has and however often it enters them. Entering a `try` block costs the same every time.
  - What it costs: in a method with a `try` block, a variable that is still in use where a `catch`, a `finally` or a filter starts is kept in memory and read from there each time, whether it was written inside the `try` block or before it. (In a program that [emulates threads](#thread-emulation-on-asmjs) the variables of a method are in memory anyway.)
- Default host is Node; `--host firefox` runs the same artifact headless in Firefox. In a page, a program that uses files writes its output through the byte devices `Module.stdout` / `Module.stderr`; one that uses none is linked without Emscripten's file system and writes it line by line through `Module.print` / `Module.printErr` (the browser console when the page sets neither). The test page takes both.
- **Floats are computed as floats.** The link uses `-sPRECISE_F32=1`, so every `float` operation is rounded to single precision as in .NET: `16777216f + 1f` is `16777216`, float comparisons give what .NET gives, and `MathF.Round(2.5f, MidpointRounding.AwayFromZero)` is `3`. Without the option the fastcomp compiler computes floats as doubles and only rounds what is stored to memory.
  - **What it costs.** Float arithmetic that stays in local variables is about 3.5 to 4 times slower than it would be without the option, and than the same code on `double` (measured: a float polynomial in a loop, 40 million steps, 70 ms as doubles and 260 to 300 ms as floats). Float code that reads and writes arrays, vectors or matrices pays little or nothing (a dot product of two float arrays: about 20 % slower), and whole programs of the suite take the same time. Code that is only about speed can compute in `double`. The programs are 0.02 to 0.6 % larger.
  - **What still differs from .NET: the bits of a NaN.** A JavaScript engine does not keep the bits of a NaN that passes through a number. This holds for `float` and for `double`, and the option does not change it. A `float` whose bits are all ones can read back as the plain NaN `7FC00000`: that is `AllBitsSet` of `Vector2`, `Vector3` and `Vector4`, and the "true" elements of the comparisons of these types that return a vector (`Equals`, `GreaterThan`, `IsNaN`, ...). Which values pass through a number is the C compiler's choice: one that is only copied in memory keeps its bits, so the same expression can give `FFFFFFFF` in one method and `7FC00000` in another. `Math.CopySign(double.NaN, -1)` gives a NaN without the sign. Do not rely on the bits or the sign of a NaN on asm.js: use the methods that return `bool` (`EqualsAll`, `EqualsAny`, `float.IsNaN`, ...).
- Link uses `-sEMULATED_FUNCTION_POINTERS=1 -sALIASING_FUNCTION_POINTERS=0` so `MethodNative.Find` can compare function pointers across asm.js signature tables (`Delegate.Method`).
- `--js-opts 0` avoids a fastcomp optimizer abort on large modules; `--embed-file` (not `--preload-file`) ships side files for Node.
- **Pointers have to be aligned.** Reading or writing through a pointer whose address is not a multiple of the size of its type (`*(double*)(bytes + 9)`) gives the value at the address rounded down. Use `Unsafe.ReadUnaligned` / `Unsafe.WriteUnaligned` (or `MemoryMarshal.Read` / `Write`, `BinaryPrimitives`) for such addresses; these work on every target. Vectors are read correctly at any address: `Load`, `LoadUnsafe`, `Store`, `StoreUnsafe`, `CopyTo` and `Create` from an array or a span of the vector types (`Vector128<T>`, `Vector<T>` and the others).
- **Fields that are not aligned** (a field of a structure with `Pack = 1`, `2` or `4` that is larger than the pack, or a field at an odd `FieldOffset`) work as fields and as `ref`, `out` and `in` arguments:
  - Reading and writing the field, `x.Field += 1`, a `ref` local to it, a pointer to it (`&x.Field`, `fixed`) and the methods of `Unsafe` and `MemoryMarshal` on it give what .NET gives, as long as the reference or pointer is used in the method that took it.
  - **Passed to a method** (`Change(ref x.Field)`, `int.TryParse(text, out x.Field)`, `x.Field.ToString()`, `x.Pair.Swap()`, `Interlocked.Increment(ref x.Field)`, also through a delegate, an interface or a function pointer), the method gets a copy of the field and the copy is written back when the call returns. **The one difference from .NET: the write shows in the field when the call returns, not at the moment the method writes it.** A method that reads the field another way during the call (through a second reference or the object itself) sees the old value, a write made that other way during the call is overwritten on return, a call that throws leaves the field as it was, and `Interlocked` on such a field is not one step for another thread. `in` arguments and methods of a `readonly struct` are not written back.
  - **Not covered:** a reference or pointer to such a field that leaves the method which took it another way: returned by a method of your own (`ref int Value(ref Packed p) => ref p.Value`), stored in a `Span<T>` or another `ref struct`, or passed as a pointer parameter (`int*`). Reads and writes through it give the value at the address rounded down, as for any other pointer that is not aligned. Copy the field to a local first, or use `Unsafe.ReadUnaligned` / `WriteUnaligned`.

### Thread emulation on asm.js

asm.js has no pthreads, so IL2X runs managed threads as **logical threads** on the one OS thread.

**When it is on.** There is no flag. The C emitter turns it on when the target is `asmjs` and the program can reach `Thread.Start`, which includes the ThreadPool, `Task`, `async` methods and `System.Threading.Timer`. A program that never starts a thread is emitted and run as before. Only asm.js does this; WASM uses real pthreads.

**What it is.**

- The build defines `IL2X_THREADS` and `IL2X_THREAD_EMULATION`, and **every** managed method is emitted as a resumable function: its locals live in a frame on the logical thread's own frame stack (1 MiB, or the size given to the `Thread` constructor), memory from `stackalloc` lies behind that frame on the same stack, and it can return to a scheduler in the middle and continue later at the same place.
- A method that calls another one returns to a loop (`il2x_emulation_drive` in `il2x_resumable.c`) that runs the callee, so the JS stack stays flat however deep the managed calls go.
- A thread gives the others a turn where it would block: `Thread.Sleep`, `Yield`, `Join`, `Monitor.Enter` / `Wait`, wait handles and semaphores, and a static constructor that another thread is running. A loop that does none of these still steps aside, at every 64th back-edge or volatile read, for a thread whose sleep is over, for one that is ready, and for the main thread after it yielded.
- Native code that calls managed code (static constructors, reflection invoke, `typeof`, a callback from a C library) runs the scheduler nested on the C stack until its call is done. Inside such a call a thread gives the others a turn only where it would block, not in a loop: a thread that gets its turn there may make such a call too, and the first one then continues only after the second has returned.
- Each logical thread is its own PortableGC mutator with its own shadow stack, so the collector sees the roots of parked threads.
- When every thread waits and none can ever run, the program prints a line that starts with `IL2X: deadlock` to stderr and exits `1` instead of hanging.

**What is not supported.**

- **No parallelism and no preemption.** One thread runs at a time and the others get a turn only at the points above. A thread that computes for a long time in straight-line or recursive code holds up all the others, timers included.
- **Calls from native code finish in the reverse order they began.** A thread that blocks inside a call from native code (a callback, a static constructor) continues only after every such call that began later on another thread has returned. When one of those waits for something the first thread holds, neither finishes. `Main` is such a call for the main thread, wherever that gives the others a turn, loops included: a thread that waits inside a call from native code for a lock the main thread holds never gets it.
- **Waiting burns CPU and blocks the host.** When all threads sleep, the scheduler busy-waits on the clock; it does not return to the JS event loop (`emscripten_sleep` / Asyncify are not used). In a browser the page does not respond until `Main` returns, and JS callbacks (timers, network, input) do not run in between.
- **Sockets and HTTP** stay unsupported on asm.js, so the `AsyncIO` test is skipped.
- **Frame stack overflow is fatal:** a logical thread that fills its frame stack prints `IL2X: resumable stack overflow` and exits `1`; it is not a catchable exception.
- **Size and speed:** a program that starts threads is larger and slower than the same code without, since every method pays for being resumable. All frame stacks come out of the fixed 256 MiB heap.
- The ThreadPool starts up to 64 workers (not `Environment.ProcessorCount`), because a blocked worker cannot be replaced by a real one.

The tests that need threads (`Threading`, `UnhandledThreadException`, `WaitHandles`, `Monitors`, `Tasks`, `Async`, `GcStackReuse`, `GcThreadAttachStress`, `GcRetainDepth`) and others that start threads on the way (`Json`) run on this path.

### PNaCl limitations

- **Python 2.7:** the SDK's `pnacl-*.bat` drivers run `python` from PATH and need Python 2.7 (tested with 2.7.18). IL2X puts that interpreter first on the toolchain PATH (`--python27`, `IL2X_PYTHON27`, a 2.7 `python` on PATH, or `C:\Python27\python.exe`); Python 3 does not work.
- **Atomics:** pnacl-clang 3.7 rejects the `__atomic` builtins (`cannot compile this atomic library call yet`), so `il2x_atomic.c` uses its `__sync` block on `__pnacl__`. Threads stay supported.
- **Stress reports:** hosted targets skip `__builtin_return_address` / `llvm.returnaddress` (PNaCl ABI rejects it; asm.js fastcomp leaves it undefined), so `--gc-stress` reports record no caller frame on PNaCl / Emscripten.
- **Translation:** IL2X translates the `.pexe` with `-arch x86-64` and runs it under the x86-64 `sel_ldr`. The x86-32, ARM and MIPS translations of the same `.pexe` are untested.

### NaCl and PNaCl in Chrome

`il2x test --compiler nacl --host chrome --chrome <chrome.exe>` (and the same with `--compiler pnacl`) runs each test in a page instead of under `sel_ldr`. Chrome fetches the program from a local server on `127.0.0.1`: the x86-64 `.nexe` of NaCl, which it runs as it is, or the `.pexe` of PNaCl, which it translates with its own PNaCl translator first.

- **Which Chrome:** a build that still has Native Client and PNaCl (tested with Chromium 103.0.5048.0, snapshot `Win_x64_1000627`). It is only taken from `--chrome` or `IL2X_CHROME`; IL2X does not look for one, since an installed Chrome has no Native Client any more.
- **Native Client for all pages:** Chrome runs a `.nexe` of an ordinary page only when the entry `enable-nacl` of `chrome://flags` is on ("Support Native Client for all web applications, even those that were not installed from the Chrome Web Store"). A test does not use or change the profile that flag is stored in: it runs on a new profile and passes the switch `--enable-nacl`, which is the same setting.
- **The program is the one `sel_ldr` runs,** with a `main`, and no Pepper plugin. To the page such a module ends before it loads: the `embed` element reports `error` with `lastError` "NaCl module load failed: Nexe crashed during startup", and its `exitStatus` is the exit code of the program. This is the normal end, also for exit code 0.
- **Output:** standard output and error do not reach the page. Chrome writes them to the files the environment variables `NACL_EXE_STDOUT` and `NACL_EXE_STDERR` name, and only without its sandbox, so IL2X starts Chrome with `--no-sandbox` (and `--enable-nacl`) on a profile of its own that it deletes afterwards.
- **No arguments, no standard input:** tests that need either are skipped.
- **A window, off screen:** plugins do not run in headless mode of that Chrome, so it is started with a small window placed outside every screen.

### WASM under Node

- **Large modules and `Fatal process out of memory: Zone`:** plain `node` can abort a large WASM build with `Fatal process out of memory: Zone` (exit code `0x80000003` on Windows) when V8's optimizing compiler tiers up a very large function. `Tests/Vectors` does this on Node 24: each `Vector512<T>` test method compiles to about 1.5–1.75 MB of wasm. Run such builds with `node --liftoff-only` (V8's baseline compiler only), which runs them correctly. `il2x test` passes `--liftoff-only` for every WASM test.

### Other toolchain environment variables

| Variable | Meaning |
|----------|---------|
| `IL2X_EXTRA_CFLAGS` | Extra flags appended when compiling with the GNU toolchain (GCC/Clang desktop). |
| `IL2X_GCC` / `IL2X_CLANG` | Explicit path to `gcc` / `clang` (`--gcc` comes before `IL2X_GCC`, `--clang` before `IL2X_CLANG`). |
| `CC` | Used when it names the requested tool. |
Scratch logs for hosted targets belong under `Tests_Hosted/`, not the repo root.
