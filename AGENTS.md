# IL2X Agent Instructions

You are working on **IL2X**, an ahead-of-time compiler that takes .NET IL and emits C (prefer C89; C99 or higher where a newer platform target needs it) or LLVM IR, with additional emitters for Java, JS, and other backends.

## Project Goals

- Prefer and implement C89 compatibility but allow C99 or higher for newer targets if it helps solve issues or performance. C89 will be needed for some legacy platforms.
- Platform-targeted: `--platform` is the OS / API floor (for example `win-11`, `win-10`, `win-7`, later `classic_mac-os9`). Default is inferred from the host OS so everyday commands need no flag. `--target` keeps its current meaning (the emit backend, e.g. `--target c`). Any emitter may use `--platform` to choose what is best for that OS version and API floor — not only for performance, since many requirements differ between OS versions.
- Produce a single linked executable from existing .NET IL assemblies.
- Support pluggable garbage collectors.
- Keep the runtime minimal and AOT-optimized.
- Support multiple emission targets from a shared core.
- Enable low-memory / embedded / retro scenarios with custom runtime subsets.
- Native architecture (desktop only): an app runs only on the CPU architecture it was built for. Compare the app’s compiled architecture with the OS’s **native** architecture at startup (not pointer size alone, and not “can the OS emulate this”). An x64 app must fail on ARM64 (and any non-x64) even when the OS can emulate it; the same for every other architecture. Check before GC init and thread registration; print the mismatch to stderr and exit with the runtime’s error exit code (or `1`). On Windows use the native machine from `IsWow64Process2` resolved at run time (older `IsWow64Process` path where it does not exist) — an emulated x64 process on ARM64 is not reported as WOW64. Linux/macOS equivalents (`uname` machine, Rosetta translated flag) when those targets are wired. Hosted guests are exempt: wasm32, wasm2js, and NaCl are native to their VM or sandbox. Compiling is never blocked: `--arch` stays as today; generate and compile cross-arch where the toolchain allows. The test harness may skip **running** cells that cannot run natively on this machine, but must not refuse to **build** them. On this hardware, run only native x64 desktop paths; write other arch paths as needed and test them later on matching native hardware.

## Solution Structure

- **IL2X.Core**  
  Core compiler library. Uses Mono.Cecil. Contains shared infrastructure, IL analysis, generic resolution, optimization, and emitter interfaces. Must support multiple backends (C, Java, JS, custom ASM, etc.). It contains no emitter and references none: nothing in it may name a type of an emitter library.

- **IL2X.Emitter.C**  
  The C emitter (folder, project, assembly and namespace `IL2X.Emitter.C`): its target description, the code that writes C, the C toolchains (`Toolchains`) and, as embedded resources, the native runtime files of its core library (those of `IL2X.CoreLib.Common` and those of `IL2X.CoreLib.C`). References IL2X.Core. Every backend has a library of its own beside it; an emitter library never references another emitter library.

- **IL2X.Emitter.LLVM**  
  The LLVM emitter (`--target llvm`; folder, project, assembly and namespace `IL2X.Emitter.LLVM`): its target description, the code that writes LLVM IR as text (`.ll`), its toolchain (`Toolchains`) and, as embedded resources, the native runtime files of its core library (those of `IL2X.CoreLib.Common` and those of `IL2X.CoreLib.LLVM`). References IL2X.Core. Its code is its own: it shares none with the C emitter, and the C emitter is the reference for what every operation means.

- **IL2X.CLI**  
  Console application that drives IL2X.Core and the emitter libraries. Handles argument parsing, multi-target publishing, and validation test execution.

- **IL2X.CoreLib.Common**  
  The files the core libraries share: the managed sources (`System`, `IL2X`, `Properties`) and the native runtime (`Native/C`), with the build settings every core library has (`IL2X.CoreLib.Common.props`). A folder of files, not a project and not an assembly: each core library compiles the files of it that it uses.

- **IL2X.CoreLib.C**  
  Custom AOT-oriented runtime library of the C target (folder, project and assembly `IL2X.CoreLib.C`, built as `IL2X.CoreLib.C.dll`). Every target has a core library of its own, under its own name (`IL2X.CoreLib.LLVM`, ...). It is built from the files of `IL2X.CoreLib.Common` and the files of its own folder, which holds only what differs for its target.  
  - **Shared until it differs.** A file of a core library, managed or native, is in `IL2X.CoreLib.Common` until it must differ for a target. On that day it moves out of the shared folder into the library that needs it different, at the same relative path, and every other library that uses it gets a copy at the same relative path: a commit of its own, without a change of content. Only then is it changed for one target. A file is either shared or has a copy in each library, never both. Nothing is copied up front.  
  - A change to a shared file is tested on every target that uses it.  
  - A fix in a file that has split says in its commit message whether the copies of the other libraries have the same problem. When they do, porting the fix is part of the same task, tested on that target.  
  - All types must be designed for AOT.  
  - Support attributes that allow `extern` methods to map directly to C functions.  
  - Should aim for a similar feature set to .NET Native AOT where practical, except when targeting non-C emitter subsets.  
  - Classes that are not further implemented should be auto-sealed for AOT.  
  - **May contain IL2X-specific code** (attributes, helper types, compiler-facing APIs, etc.). IL2X.Core is allowed to reference and use these files when needed.

- **IL2X.CoreLib.LLVM**  
  The core library of the LLVM target (folder, project and assembly `IL2X.CoreLib.LLVM`, built as `IL2X.CoreLib.LLVM.dll`), under the same rules as `IL2X.CoreLib.C`. So far it has no file of its own: it is built from the files of `IL2X.CoreLib.Common` alone.  
  - The compiler takes the core library of the target of the run (`TargetDescription.CoreLibFileName`), whichever core library the assemblies of the program were built against: a reference to any `IL2X.CoreLib.*` means the one of the run. Nothing in shared code names the core library of one target.

## Core Architecture Rules

1. **IL Pipeline**
   - IL must first run through an **IL optimizer** before being handed to any emitter.
   - Goal: maximize performance and reduce code complexity.
   - IL parsing and analysis steps should be modeled as resolved C# classes (including resolved generics) to surface AOT issues early.

2. **Generics**
   - Resolve and specialize generics in the front-end (Cecil-based).
   - Emitters should never see open generics.

3. **Emitter Design**
   - Shared logic lives in IL2X.Core.
   - Target-specific emitter logic must live in the library of its emitter (`IL2X.Emitter.C`, ...), under its own namespace. Where shared code needs an answer from the target, it asks the `TargetDescription` through a virtual member; it never checks for the description class of one emitter.
   - Compiler options are passed via a **Description** class that can carry target-specific settings (C, Java, JS, platform OS version, etc.).
   - One target and one compiler per run. IL2X compiles one target at a time; a run never takes a list of targets or of compilers, so no rule or code path exists for runs that mix them (PC and hosted compilers, for example). Another target or compiler is another run.
   - Emitter outputs should support an option to generate IDE project files (e.g. Visual Studio `.sln`/`.vcxproj`, etc.) so the generated code can be manually compiled in IDEs.
   - `--platform` (win-11, win-10, win-7, classic_mac-os9, …; host-inferred when omitted) is available to every emitter so each can pick APIs, language dialect, and runtime shape for that platform. `--target` remains the emit backend (default `c`).

4. **C Emitter Specifics**
   - Prefer C89 in generated output; allow C99 or higher for newer platform targets when it helps correctness, GC rooting, or performance. Legacy platforms that need C89 keep a C89 dialect.
   - C output must build with every supported C compiler, one compiler per run (`--compiler` names one; a list is an error). Initial compilers: **VC++**, **Clang**, and **GCC**. Additional compilers may be added later. **GCC is not supported on Windows** and is not built or tested there (`--compiler gcc` is an error on Windows, where the desktop compilers are VC++ and Clang). GCC stays a supported target on Linux and other platforms where it is the native compiler.
   - Default output should emit **each type into its own header(s) and .c file**.
   - Multiple headers per type may be required to correctly resolve C dependency / include order issues.
   - There must be a compiler option to instead emit everything into a **single .c file** (this is not the default).
   - Generated C should remain as portable as practical for the chosen platform target while still allowing compiler-specific adjustments via the Description options.
   - Strings are unicode following .NET
   - Runtime type metadata in C should have a lazy load option that caches after load so as not to bloat program memory
   - **GCC-only** `-fno-ipa-ra` (shadow-stack mode only): GnuToolchain passes it for `CCompiler.Gcc` when PortableGC uses the shadow stack (not Clang, HostedToolchain Emscripten/NaCl, or **conservative** root mode). Needed because GCC IPA register allocation across dense same-TU `il2x_gc_retain_reset` barriers in large single-file methods can keep caller-saved XMM values live incorrectly (PortableGC Vectors Clamp under shadow-stack stress). It does **not** apply once the native default is conservative stack/register scan (no retain_reset call density from shadow frames). MSVC has no equivalent switch; Clang has not shown the failure. GCC is not supported on Windows and is not built or tested there, so this only concerns GCC on Linux and other platforms where it is native.

5. **LLVM Emitter Specifics**
   - The output is LLVM IR as text, one module (`.ll`) per type, built by the `clang.exe` of the LLVM toolset of Visual Studio, which is found through the Visual Studio installation. The target has no option that names a compiler or its place: `--compiler` and the tool locations of the C target are errors with it, as is every other option it does not have. Windows on x64 only so far.
   - The runtime is the C runtime of the core library, compiled by that same Clang. Parts of it move to IR or to managed code later, where it helps.
   - IR declares what it uses of the runtime itself, and no compiler compares that with the headers. Two generated C files stand in for the check a C compiler makes for the C target, and nothing reaches the runtime around them:
     * `il2x_bridge.c`: one C function for each `[NativeExtern]` method the program calls (one for each constant it is called with, where it has immediate operands), with a signature of managed types only. IR never calls the native name: it can be a macro, and its declared types are those of a header.
     * `il2x_layout_check.c`: the sizes and offsets of the structs of the runtime the IR relies on (`LlvmLayout`), and the C type of every function and variable of the runtime the IR declares itself (`LlvmRuntime`). A runtime that no longer fits the IR does not compile. A symbol of the runtime that IR uses directly is added to `LlvmRuntime` with its C type, never declared where it is used.
   - A struct is its bytes in the IR (`[N x i8]`), always in memory, copied with `memcpy`; no LLVM struct types and no struct values in registers. `LlvmLayout` alone says where fields lie, and it gives every type the size, alignment and offsets the C compiler gives the struct the C emitter writes for it (the two targets share the runtime and its tables).
   - Functions take and return values as the C ABI of the platform passes the same values of C, so that generated code, the bridge and native code call each other through function pointers with nothing in between (`LlvmEmitState.PassedType`; Windows x64 so far: a struct of 1, 2, 4 or 8 bytes as an integer, any other as the address of a copy, and returned through a hidden first `sret` argument; integers of 1 and 2 bytes as they are, since Clang extends none of the types the runtime uses there). A new platform adds its rules there, among them `zeroext` / `signext` where its C ABI has the caller extend small integers.
   - Objects are reached through the runtime's own structs at the offsets `LlvmLayout` names, which `il2x_layout_check.c` checks: a virtual call loads the type of the object, its virtual table and the slot; an interface call asks the runtime for the methods of the interface (`il2x_interface_methods`); casts, type tests and unboxing call the functions of the runtime the C emitter calls. The description of a type (`il2x_type` with its tables, and `il2x_type_info` for what `System.Type` says about the type itself) is a constant of the module of the type, with the same content the C emitter writes.
   - The tables the runtime reads in a program that uses reflection (assemblies and their resources, methods, members, generic instantiations, types by name, array types, delegate types, COM details) are constants of modules of their own (`LlvmEmitter.Tables.cs`), under the conditions and with the content the C emitter writes them (`LlvmEmitState` asks the same questions as `CEmitState`). Each row is a struct of the runtime written member by member, and each such struct and each flag value is named in `il2x_layout_check.c` (`LlvmRuntime.CheckStruct`, `Check`): a table is never written without its check. The invokers, field accessors and attribute factories are IR of the compiler. A change to a table in one emitter is made in the other in the same task.
   - An interface call on an interface `IDynamicInterfaceCastable` objects can stand in for asks `il2x_dynamic_cast_method` in place of `il2x_interface_methods`, as on the C target, and the program is built with `IL2X_DYNAMIC_CASTS`.
   - The file of a module is named after its type; a name above 80 characters is cut and ends in the number of the type, as the files of the C target are.
   - A method that is reached with an object where it takes the address of a value (a virtual table or interface slot of a value type, a delegate over a boxed value) is reached through a generated function `<method>__unbox`; a generic virtual method is called through `<method>__dispatch`, which compares the type of the receiver. The constructor and `Invoke` of a delegate type have no IL and are written by the emitter. These are text templates in `LlvmTypeEmitter.Functions.cs`, not IR of the compiler.
   - Exceptions travel with the unwinder of Windows, not with the exception frames of the runtime (`LlvmMethodEmitter.Exceptions.cs`, `il2x_unwind.c` in `IL2X.CoreLib.LLVM`). A throw is `RaiseException` with a code of IL2X's own and the object as its argument. A call inside a `try` block is an `invoke` to the pad of its region, and entering or leaving the block is no code. The functions name `__C_specific_handler` as their personality: the IR is what Clang writes for `__try` of C. What every change there has to keep:
     * A region with catch handlers has one pad (`LlvmEmitState.CatchPad`). Its filter function says, while the system looks for the handler, whether one of the handlers takes the exception; the code behind the pad picks the handler when the stack has been unwound. **No call unwinds to a `catchswitch` directly:** the pad stands behind a cleanup pad that does nothing (`llvm.sideeffect` keeps it). LLVM 22 loses a value that is merged on a `catchswitch` (a phi there that the phi of a pad further out uses: WinEHPrepare stores `poison` for it), and a variable written in a `try` block then reads as garbage after an outer `catch` in release builds. TryHandlerLocals fails without the cleanup pad; `clang -O2 -c <module>.ll -mllvm -print-after=win-eh-prepare` shows the `store ... poison`.
     * A finally or fault handler runs for an exception as a function of its own (`<method>__unwind<region>`), which a cleanup pad calls with the addresses of the variables the handler uses. The call is never inlined (`noinline` at the call): LLVM writes no tables for a `try` block inside a pad, so a handler with a `try` block of its own would lose it. Code that leaves the `try` block runs the copy of the handler inside the method. **The cleanup pad keeps its `cleanupret` reachable:** it asks `il2x_unwind_handlers_run` (always 1, read as volatile) before it calls the handler. LLVM learns from the `cleanupret` which regions the pad lies in; a handler that always throws would lose it, and its exception would pass over the `catch` and `finally` blocks around it in the same method (release builds only; the scratch program `EhEdge` of the step found it, no test of the suite did).
     * No generated function is `nounwind`, and the C files are compiled with `-fexceptions`. Without either LLVM removes the handlers around calls it thinks cannot throw.
     * The runtime does not see these exceptions, so the places where it used to catch one are functions of the emitter. A method the runtime calls with nothing of the program below it (`LlvmRuntimeFiles.TakesEntryFunction`: the start of a thread, the finalizer thread, the detach of a thread) is passed as `<method>__entry`; `wmain` and a method native code calls end in a pad; all three report the exception and end the program (`il2x_unwind_unhandled`). A static constructor is given to `il2x_static_init` as a function that keeps its exception until the runtime has let go of the type (`il2x_unwind_keep`, `il2x_unwind_throw_kept`). A function of the runtime that calls back into the program needs one of the two, unless the exception may pass through it (`il2x_dynamic_cast_*`).
     * The exception on its way is `il2x_exception_current`: the filter that takes it stores it, `il2x_unwind_caught` reads it behind the pad, and the function of a handler puts it back when it ends, since the handler may have thrown and caught exceptions of its own. The variables of the runtime that each thread has its own copy of are declared `thread_local` exactly when the program can start threads, and `il2x_layout_check.c` fails when the runtime was compiled the other way.
   - A thread static field is a place in the block of memory the runtime gives each thread, as on the C target: a variable `<field>__offset` that `main` sets from `il2x_thread_static_add` before any code of the program runs, and each access goes through `il2x_thread_static`, a function every module that needs it defines for itself (the macro of that name in `il2x_runtime.h`, in IR). A variable of the runtime that is one per thread (`IL2X_THREAD_LOCAL`) is declared `thread_local` only in a program with threads, as the runtime defines it (`LlvmRuntime.IsThreadLocal`).
   - Native code reaches a program as on the C target: `--include-dir`, `--source`, `--lib` and `--native-library` mean what they mean there, and the stubs of P/Invoke methods, the functions native code calls and their marshalling are IR of the compiler (`IL2X.Core`), which the emitter writes like any other method. A direct P/Invoke method keeps the address of its function in a static field, which the emitter defines as that address (`@<field> = global ptr @<function>`, the function declared without types); there is no file like `il2x_pinvoke_direct.c`. The error that names the P/Invoke method of a function the linker did not find is shared with the C emitter (`DirectImportErrors`). `--lib` gives a library to the linker by its name (`-Xlinker`), since Clang would look for a file of that name; a value that begins with `-` is an option of Clang. The static libraries of the tests are built with the Clang and the `llvm-ar` of the toolset, as code and not as IR (`LlvmStaticLibrary`).
   - SIMD levels (`--simd`, `--simd-vector`) mean what they mean on the C target, and `LlvmSimd` is the one place that says what a level is to this target: the options Clang compiles the C files with (those the C target gives Clang) and the `target-features` every function of the IR names. The two must be the same list, or LLVM inlines nothing between IR and C: the features are the ones Clang writes for those options, the implied ones included (CRC32 with SSE4.2, XSAVE with AVX, F16C with AVX-512). When the toolset changes, compare them again (`clang -S -emit-llvm` of a C file with the options of each level; the `attributes` line). `il2x_layout_check.c` holds the C files to the level of the IR through the macros Clang defines (`__AVX2__`, ...).
   - A hardware intrinsic goes through the bridge like every `[NativeExtern]` method. A vector struct (`IsNativeVector`) is passed as its bytes: the bridge has a struct of the same size and alignment for each vector type and converts it with the `IL2X_SIMD_VECTOR_*` functions of `il2x_simd.h`. An immediate operand (`[ConstantExpected]`) must be a constant at the call, as on the C target, and the bridge has one function for each combination of constants (`<method>__bridge_<constant>`), with the literal in its body. Any other struct by value in a `[NativeExtern]` method is still an error.
   - Boxing allocates and copies inline, and the new object is held in a slot of the frame only. That is enough while the stacks are scanned conservatively; with precise roots (a later goal) every such value needs a root the collector is told about.
   - Release builds are linked as IR (ThinLTO with `lld-link`): the modules, the runtime and the bridge are optimized as one program, which is what makes a call through the bridge free. Every generated function carries the attributes Clang gives the C functions of the runtime (`LlvmModule`: `target-cpu`, `target-features`, `uwtable`); without the same CPU and features LLVM inlines nothing between the two. A method marked `NoInlining` gets `noinline`. Debug builds have no LTO. **PortableGC (`il2x_gc_portable.c`) is under ThinLTO like the rest of the runtime.** What LLVM makes of it depends on the program. Without threads (GcMutatorBench), creating an object becomes part of the method up to the calls that fetch memory or collect, and the poll at a back edge loses its branch (`il2x_gc_safepoint_slow` does nothing there; the volatile read stays). With threads (Threading), the poll keeps its branch and calls `il2x_gc_cooperate_after`, and creating an object stays a call (`il2x_gc_alloc_common`). That is sound only because the collector keeps the functions that own a stop frame out of line itself (`IL2X_GC_STOP_FRAME`, see Runtime & GC): such a function tells the collector where its own frame lies, and what the thread left is read from there down (`il2x_gc_park_capture`). Inlined into a method of the program, that frame is the frame of the method: what the collector keeps of the stack is then measured from the wrong place, and it ends the program when that is more than it has room for (`more than 256 words lie between a stop and the function that asked for it`, found with `--gc-stress` on AsyncIO and HttpServer before the mark existed; the file was compiled to code of its own until then). A new function of the collector that stops a thread needs the mark, and a change to how the collector is compiled needs the whole LLVM suite under `--gc-stress`. Negative control: `publish --target llvm --gc-stress --define IL2X_GC_NEG_INLINE_STOP_FRAME` on AsyncIO ends with that message.
   - What the emitter cannot generate yet is an error that names it ("... not supported by the LLVM target yet"), never output that behaves differently. A guard goes away in the commit that adds the feature.
   - `IL2X.CLI test --target llvm` runs the tests on this target: one configuration for each collector (`portable`, `none`), the same expected output as the C target, no `--compiler`. Its runs share `Tests/out` with the runs of the C target, so it is never run at the same time as one of them.
   - Collectors: PortableGC with the conservative scan, and none. No Boehm. Generated code carries no rooting: no frames, no retain or publish calls. What it does for the collector is what the C emitter does on the desktop: static fields with references are registered as roots at startup, every way back to the start of a loop asks whether a collection waits (jumps, branches and leaves), and calls into native code are bracketed in a program with threads. A value that is boxed is written into the box after the allocation and needs no retain call (the Box functions of the C emitter have them for the shadow stack): until then it lies in the registers or the stack of the function, which the scan reads.

6. **Runtime & GC**
   - GC interaction must go through **agnostic C functions**.
   - GC backends must be interchangeable.
   - Desktop apps: compiled architecture must match the OS’s native architecture (no WOW64, no x64-on-ARM64, no ARM64EC, no Rosetta). Fail at startup on a mismatch (stderr + error exit), before GC init and thread registration. Hosted guests (wasm32, wasm2js, NaCl) are exempt. **No GC code path for emulated execution** — do not write, keep, or test WOW64 context capture or other emulated-arch GC paths; the startup check makes them unreachable. Compiling other architectures on this host remains allowed (`--arch` unchanged); only launch validates. On current x64 test machines, only x64 desktop paths are run; other architecture register-scanning paths may be implemented and assumed correct until tested on native hardware.
   - Default GC for native targets without their own GC: **PortableGC** (custom, portable, CPU-agnostic, non-moving; heap traced precisely from type layout metadata).
     * **One root recipe per platform for C** — chosen only by an **internal compiler platform→root-mode table**, not by any user CLI flag. No alternate root modes tested in parallel on the same platform. Adding a shadow-stack platform later is an edit to that table.
     * **Table (current):** WASM and asm.js (wasm2js) → **shadow stack** (at least for now; list may grow). Everyone else (desktop native, NaCl, PNaCl, …) → **conservative** stack+register scan with a **precise** heap mark from type maps. Reuse the STW safepoint/blocking handshake. Interior pointers map through the page directory. No user-selectable shadow/conservative switch.
     * **Shadow variant on shadow-stack platforms:** fixed to the former **optimized** policy (live-slot clearing at safepoints). Not baseline spill-everything — that was a temporary desktop investigation ladder, not the production shadow recipe. The rooting verifier may remain as an **internal** emit-time check on shadow-stack platforms when cheap; it is not a documented user flag.
     * Until conservative mode passes the native stress bar (on Windows: MSVC and clang, since GCC is not supported, built or tested there; GCC where it is native, such as Linux; all on the chosen layout), the internal table may still map desktop → shadow temporarily; flip desktop to conservative in the same change that turns that matrix green. Do **not** keep a full shadow-stack stress matrix on x64 after the flip. If NaCl or PNaCl later cannot scan their stack, report with reason and add them to the shadow-stack rows of the table.
     * Trace heap references using compiler-generated type layout metadata. Keep the owning object alive for each live managed interior reference.
     * **A function of `il2x_gc_portable.c` that owns a stop frame is never inlined** (`IL2X_GC_STOP_FRAME`). Such a function has the local whose address it gives to `il2x_gc_park_capture`: what a thread leaves when it stops is kept from its stack pointer up to the frame of that function, 256 words at most (`IL2X_GC_PARK_KEPT_WORDS`). A compiler that sees the callers (the program as one C file with `--single-file`, link time optimization) would otherwise copy the function into a method of the program, the local then lies in the frame of that method, and a method with a large frame ends the program with `more than 256 words lie between a stop and the function that asked for it`. Every new function with such a local gets the macro. The macro is chosen by `IL2X_COMPILER_MSVC` and `IL2X_GNU_EXTENSIONS`, never by `__GNUC__`: Clang does not define `__GNUC__` on Windows, where it compiles for the ABI of Microsoft. `--define IL2X_GC_NEG_INLINE_STOP_FRAME` is the negative control.
     * **Precise stack rooting / exact stack maps are a future LLVM-backend item only — never for the C emitter.** Do not design, prototype, or keep C paths for exact register/native-stack maps. Do not add GC complexity for emulated execution (WOW64, x64-on-ARM64, ARM64EC, Rosetta); the startup native-architecture check makes those paths unreachable.
     * Shadow-stack-only machinery that **stops applying** on conservative platforms: emitter frames / publish / retain_reset / live-slot clearing, the shadow rooting verifier, liveafter / LiveSlots proofs, GCC `-fno-ipa-ra`, and the xmm0 / Vectors IPA investigation. STW, blocking, and attach-park stay for every root mode.
     * **Retired user CLI:** do not document or expose `--portable-gc-rooting` or `--verify-gc-rooting` as publish options. Root mode is table-driven. An undocumented internal suite-only override may exist briefly so existing test harness cells keep working until the table is wired; it is not a product flag.
     * Check for collection on managed allocation and skip it when memory pressure is low. Defer collection while GC is suspended and run a collection when GC resumes.
     * Offer an unsafe compiler option for per-thread collection without a global stop-the-world pause. Each thread collects its own heap and finds its roots using the platform’s selected root discovery mechanism. The programmer must keep any object accessed by another thread rooted on its owning heap for the duration of that access.
   - Optional alternate GC: **Boehm GC** (`--gc boehm`), kept for comparison on an **internal allow-list** only: **Windows, macOS, and Linux** (desktop PC). Every hosted target (WASM, asm.js, NaCl, PNaCl) and every new C target is **PortableGC only** (or `none`) unless the user adds a rule allowing Boehm there. `--gc boehm` outside the list fails at compile time with an error that names the allowed platforms. Default GC is PortableGC. Do not add Boehm emitter/toolchain/runtime/`#if` paths or suite cells for disallowed platforms.
   - **bdwgc submodule:** IL2X uses the official `https://github.com/bdwgc/bdwgc` repository at the stable release tag **`v8.2.12`**. Do not use the `reignstudios/bdwgc` fork for IL2X; do no merges, pushes, or patches on that fork for this project. Leave any existing fork clone as-is (do not delete it).
   - For Java, JS or any future target with its own GC, just use the target langs built in GC.
   - Support options for building a reduced runtime subset (especially for C89 / legacy platforms) aimed at low-memory embedded or retro platforms with custom GCs.
   - Non-C emitter targets may receive a generated runtime subset.

7. **Performance & Size Options**
   - Option to remove bounds checks.
   - Option to disable stack nulling (memory zeroing) solution-wide, independent of project settings.
   - SIMD support: compile IL paths in multiple ways depending on target architecture compatibility.

8. **AOT Behavior**
   - Auto-seal classes that are not further implemented.
   - CoreLib types must be AOT-optimized.
   - Prefer static resolution wherever possible.

## Cooperative Threading on Targets Without Native Threads

- Provide an opt-in single-threaded threading backend for targets without native threads, including asm.js and legacy operating systems. Aim to run existing code that uses threads for queued work and coordination.
  * Share one cooperative scheduler across `Thread.Start`, `ThreadPool`, and task scheduling. Use host-specific dispatch to run ready work. Synchronous callbacks run to completion or enter a supported cooperative wait.
  * Support `Thread.Join`, `Task.Wait` and its related APIs, and managed wait handles through a shared cooperative wait path. Check completion immediately. If the wait is pending, dispatch ready work and recheck completion, cancellation, and the deadline between work items. Zero-timeout waits only probe state.
  * Reuse CoreLib's completion flags, wait-handle state, and timeout logic. Preserve existing return values, task exceptions, and cancellation behavior. If a multi-handle wait acquires handles incrementally, release them on any unsuccessful exit, including an unsupported wait.
  * Give emulated threads distinct logical identities for `Thread.CurrentThread` and lock ownership. Restore the caller's identity when nested dispatch returns. Do not dispatch callbacks while holding internal scheduler or synchronization locks.
  * Detect self-joins and wait cycles when the dependency is known. If no ready work or host-supported polling can make progress, report the unsupported wait explicitly. Do not busy-spin or report a timeout before the deadline. On browser targets, a synchronous wait cannot rely on events that require returning control to the host.
  * Keep ordinary methods on the normal C call stack. Put the scheduling overhead at dispatch and wait points, and keep the native threading backend unchanged. Treat stack suspension as a separate feature if broader compatibility is needed.
  * Document reentrancy and wait limitations. Add CLI tests for start-and-join, task waits, a queued worker signaling a wait handle, zero-timeout probes, cancellation, lock ownership during nested dispatch, and waits that cannot make progress.

## Testing Requirements

- IL2X.CLI must include console application tests.
- Tests must return expected results to validate core emitter behavior.
- Tests should cover fundamental language features after IL optimization and emission.
- Run **one compiler's test suite at a time**. Suites for different compilers (clang, MSVC, wasm, asmjs, nacl) share `Tests/out/<Test>/<gc>-<layout>`, so parallel runs cause false failures.
- Scratch files, suite logs, and other test by-products for the hosted targets go under `Tests_Hosted`, never the repo root.
- WASM is tested with Node only; there are no Edge-specific WASM tests.
- asm.js tests run in Firefox only, never on Node: the target is for the browser engine that compiles asm.js, and V8 runs the same file as ordinary JavaScript. Pass the Firefox with `--firefox <file>` (or `IL2X_FIREFOX`); the path is always passed in, never hard-coded, and no installed Firefox is looked for, so a run without it is an error before any test. Each program runs headless with a temporary profile, never a profile of the user. A program that Firefox does not compile as asm.js fails its test with what Firefox said. The asm.js build keeps the Node inside the fastcomp SDK (see `DOCS.md`, asm.js).
- On this hardware, run only native x64 desktop test paths. The harness may skip running desktop cells whose compiled architecture is not the host’s native architecture, but must still allow building them. Hosted wasm32 / wasm2js / NaCl cells remain allowed. Other architectures' register-scanning and related paths are written as needed and tested later on matching native hosts.

## Coding Guidelines

- Prefer clear, portable C89 in generated output; allow C99 or higher for newer platform targets when it helps.
- Keep shared code well-organized; isolate target-specific logic.
- Design for extensibility (new emitters, new GC backends, additional C compilers, additional `--platform` values).
- When generating C, favor explicit control flow (jump points) that can later be adapted to languages without `goto` (Java, JS).
- Some platform targets that don't support unsafe pointers or other advanced features may reduce the CoreLib and runtime into a subset using compiler directives etc. (Which may be required for Java, JS etc)
- Document any intentional deviations from .NET behavior (CoreCLR, .NET Native AOT, Mono) in `SPEC.md`.
- IL2X.Core may reference IL2X-specific types, attributes, and helpers defined in the core libraries (`IL2X.CoreLib.Common/IL2X`) when necessary.
- Any change to a user-facing option (CLI flag, value, default, or meaning) updates `DOCS.md` in the same commit.
- `DOCS.md` is how to use the compiler: commands, options, targets, toolchains. `SPEC.md` is how a compiled program behaves at run time and where that differs from the other .NET runtimes: behavior differences, unsupported areas, per-target differences. A change to runtime behavior updates `SPEC.md` in the same commit.
- A text is in one of the two files only. Where a runtime difference matters for using the compiler (an option that changes behavior, a target limit to know before picking it), `DOCS.md` keeps a short note that links to the full text in `SPEC.md`.

## Priorities When Making Changes

1. Correctness for the chosen platform target; prefer C89, allow C99+ where a newer target needs it.
2. Clean separation between shared compiler logic and target-specific emitters.
3. Pluggable GC and minimal runtime; native-architecture-only execution (no emulated-arch app or GC paths).
4. Ability to consume existing IL assemblies.
5. Testability of core features via CLI tests.
6. Support for multiple C compilers and flexible output layouts (per-type files vs single file, plus IDE projects).

Always prefer solutions that keep the architecture extensible for future emitters (Java, JS, etc.), additional C compilers, and custom GC backends.

## Git policy for agents

Local commits to save state are fine, and a local branch if needed for that. Prefer committing on the branch that is checked out (PortableGC work should end up on one branch the user will merge into `main` themself when ready). If you make a side branch, keep it local, say so in your report, and make sure the final work lands on that one branch.

Never push, open or update a pull request, touch `main`, merge, rebase, amend or otherwise rewrite existing commits, delete branches, or change anything on origin. The user is not ready to merge; merging is theirs.

Do not run `git checkout`/`restore` of files, `reset`, `stash`, or `clean` on the working tree — revert by editing. Do not commit anything under `Tests_Hosted` except its README (the rest is gitignored).

Use checkpoints sensibly: commit at verified points (for example after a green rerun or before a risky change), with a clear message. List every commit and branch you created in each report.

This Project rule overrides any generic agent or cloud-agent workflow that says to push or open a PR when work is done.
