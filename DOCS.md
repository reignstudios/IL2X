# IL2X user documentation

How to invoke the compiler and what each option means. Values and defaults are taken from the CLI and emitter code as it exists today.

## Commands

```text
IL2X.CLI publish <program> [options]
IL2X.CLI test [options]
IL2X.CLI help [command]
```

- **publish** — Compile a .NET program ahead of time. The program is an assembly with an entry point (`.dll`), its launcher executable (`.exe` / native name), or a single-file app. IL2X.CoreLib replaces the .NET runtime a self-contained app may carry.
- **test** — Build the console projects under `Tests/`, compile each with IL2X, run it, and check exit code and stdout against the test’s expectations.
- **help** — Show the top-level help, or `help publish` / `help test` for that command.

Run the built CLI (for example `dotnet IL2X.CLI/bin/Release/net10.0/IL2X.CLI.dll …`, or the published executable).

---

## `publish`

```text
IL2X.CLI publish <program> [options]
```

Targets are emitted one after another. Options that follow a `--target` apply to that target.

### General options

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `-o`, `--output` | directory | `il2x` next to the program | Output directory. |
| `--corelib` | path | next to the program, then next to the compiler | `IL2X.CoreLib.dll` to use. |
| `--reference-path` | directory (repeatable) | — | Extra directory to search for referenced assemblies. |
| `--3rdparty` | directory | found automatically | Directory with native third-party libraries. |
| `--remove-bounds-checks` | flag | off | Do not check array indices. |
| `--remove-null-checks` | flag | off | Do not check references for null. |
| `--no-stack-nulling` | flag | off | Never zero locals, regardless of assembly settings. |
| `--no-inline` | flag | off (inlining on) | Do not copy small / `AggressiveInlining` methods into callers. |
| `--no-optimize` | flag | off (IL optimizer on) | Skip the IL optimizer. |
| `--strict` | flag | off | Places IL2X cannot compile are errors (otherwise `NotSupportedException` at run time + warning). |
| `-v`, `--verbose` | flag | off | Print warnings, including from C compilers. |

### Targets

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `--target` | `c` | `c` when no target is given | Start a new emit target (backend). |
| `--target-output` | directory | the target name | Output subdirectory under `--output` for this target. |
| `--platform` | `win-11`, `win-10`, `win-7`, `classic_mac-os9`, `linux`, `macos` | inferred from the host OS (Windows 11 build ≥22000 → `win-11`, else `win-10` / `win-7`; macOS → `macos`; Linux → `linux`) | OS / API floor for every emitter. Orthogonal to `--target` (emit backend), `--compiler`, and `--arch`. Emits `IL2X_PLATFORM_*` (e.g. `IL2X_PLATFORM_WIN_11`). |

### C target options

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `--compiler` | comma/semicolon list: `msvc` (`vc`, `vc++`, `cl`), `clang`, `gcc`, `wasm` (`emcc`, `emscripten`), `asmjs` (`asm.js`), `pnacl`, `nacl` | first installed **desktop** compiler (`msvc` / `clang` / `gcc`) | Compilers to build with. Hosted compilers (`wasm`, `asmjs`, `pnacl`, `nacl`) are used only when named. |
| `--no-build` | flag | off | Only generate C; do not invoke a C toolchain. |
| `--simd` | see below | `baseline` | SIMD permutations; each is a complete output. |
| `--arch` | `x64` (`amd64`, `x86-64`, `x86_64`), `x86` (`i386`, `i686`, `win32`), `arm64` (`aarch64`), `arm` (`arm32`) | this machine | CPU family of the output. Other architectures are generated but not built here. |

**Native architecture at launch (shipped):** desktop binaries emit `IL2X_TARGET_ARCH_*` and, before GC init, compare that to the OS **native** CPU architecture (Windows: `IsWow64Process2`, with `GetNativeSystemInfo` fallback). A mismatch — including under emulation (WOW64, x64-on-ARM64) — prints to stderr and exits `1`, for example:

```text
IL2X: app is x64 but OS native architecture is ARM64; native architecture required
```

Hosted guests (wasm / asm.js / NaCl / PNaCl) define `IL2X_SKIP_NATIVE_ARCH_CHECK` and skip this. Compile is never blocked for a non-host `--arch`; only the built app validates at run time. The test harness skips **running** cells whose compiled arch is not the host’s.
| `--gc` | `portable` (`portablegc`), `boehm`, `none` | `portable` | Garbage collector. **Boehm** is allow-listed only for PC platforms **Windows, macOS, and Linux**; `--gc boehm` on wasm, asm.js, NaCl, PNaCl, or any other C target fails at compile time naming that list. Hosted targets use PortableGC (or `none`). |
| `--gc-stress` | flag | off | PortableGC: collect on every managed allocation (`IL2X_GC_STRESS`). |
| `--gc-unsafe-per-thread` | flag | off | PortableGC: per-thread heaps without a global STW (unsafe). |
| `--configuration` | `debug`, `release` | `release` | Build configuration. |
| `--single-file` | flag | off (per-type files) | Emit one `.c` file instead of headers + a `.c` per type. |
| `--ide` | `vs` (`visualstudio`) | none | Also generate IDE projects (Visual Studio). |
| `--strip-type-names` | flag | off | Leave type names out of the binary. |
| `--max-identifier-length` | non-negative integer | unlimited (`0`) | Cap generated identifier length (raised to at least 24 when set below 24). |
| `--embed-resources` | bytes, `all`, `none` | `1048576` | Manifest resources up to this size are embedded; larger ones go beside the executable. |
| `--define` | `NAME[=VALUE]` (repeatable) | — | C preprocessor definition. |
| `--include-dir` | directory (repeatable) | — | Extra include directory. |
| `--source` | `.c` file (repeatable) | — | Extra C source to compile and link. |
| `--lib` | library (repeatable) | — | Extra library to link (not with `--llvm-jit`). |

PortableGC **root mode is not a user option.** An internal compiler table maps platform → root recipe: current shadow-stack platforms (WASM, asm.js — list may grow) use a fixed **optimized** shadow stack (live-slot clearing); everyone else uses conservative native stack+register scan (precise heap) once that path is green. There is no `--portable-gc-rooting` / `--verify-gc-rooting` on publish. The shadow rooting verifier may run as an internal emit check on shadow-stack platforms only. Precise stack maps are LLVM-only later, never C.

The conservative scan reads `[saved SP, stack end)` for each thread. The stack end comes from the platform at thread attach: Windows `VirtualQuery`, macOS `pthread_get_stackaddr_np`, Linux `pthread_getattr_np`, NaCl `pthread_get_stack_end_np` (main thread only; NaCl reuses freed thread stack blocks, so started threads use a marker in their entry frame, checked against the API end), Emscripten `emscripten_stack_get_base`. A failed call aborts with its name; there is no guessed window. A platform not on this list fails to compile (`#error`) in `il2x_gc_portable.c` until a stack-end method is added. Under `--gc-stress`, each thread also checks that its stack end is above its entry frame and no more than 4MiB above it.

#### `--simd` values

- `none` — no intrinsics; portable on any CPU of the architecture  
- `baseline` — what every CPU of the architecture has (`sse2` on x64/x86, `neon` on arm64)  
- `native` — everything this machine’s CPU supports  
- levels: `sse`, `sse2`, `sse3`, `ssse3`, `sse4.1`, `sse4.2`, `avx`, `avx2`, `avx512`, `x86-64-v2`, `x86-64-v3`, `x86-64-v4`, `neon`  
- extras with `+`: `fma`, `bmi1`, `bmi2`, `lzcnt`, `popcnt`, `vbmi` (example: `avx2+fma+bmi2`)  

A level includes the ones before it. With more than one permutation, each is written to a subdirectory named after it. `IsSupported` checks are compile-time constants per permutation.

### Clang-specific (`publish`)

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `--llvm-jit` | flag | off | Build an LLVM-JIT package (`bin/clang-jit`) instead of a normal executable; selects Clang when no compiler is named. |
| `--llvm-library` | path | Clang install’s `LLVM-C.dll` / `libLLVM.so` / `libLLVM.dylib` | LLVM shared library to ship. |
| `--no-llvm-library` | flag | off (library is shipped) | Do not copy the LLVM library; the launcher uses the machine’s. |

JIT launcher environment variables: `IL2X_JIT_VERBOSE` (`1` = verbose), `IL2X_JIT_CACHE` (`0` = no cache, else cache directory), `IL2X_JIT_LLVM` (override shipped LLVM library).

---

## `test`

```text
IL2X.CLI test [options]
```

Each test is a console project under the tests directory. Project metadata can set expected exit code (`IL2XExpectedExitCode`), arguments (`IL2XArguments`), embed limit (`IL2XEmbedResources`), and input kind (`IL2XInput`: assembly / `launcher` / `single-file`). `ExpectedOutput.txt` / `Input.txt` sit next to the project; SIMD-specific expected output uses `ExpectedOutput.<simd>.txt`.

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `--tests` | directory | `Tests` (found automatically) | Directory of test projects. |
| `--filter` | text (repeatable) | all tests | Only tests whose name contains the text. |
| `--compiler` | same list as publish | every installed **desktop** compiler | Compilers to test. Hosted ones only when named. |
| `--gc` | `portable`, `boehm`, `none` (list) | `portable` | GCs to test. Boehm only on Windows, macOS, and Linux (same allow-list as publish). |
| `--gc-stress` | flag | off | PortableGC stress collects (compile-time). |
| `--layout` | `types`, `single` (list) | `types` | Output layouts to test. |
| `--simd` | same as publish | `baseline` | SIMD permutations; ones this CPU cannot run are skipped at run time. |
| `--configuration` | `debug`, `release` | `release` | Build configuration. |
| `--ide` | `vs` | none | Also generate IDE projects for every test. |
| `--llvm-jit` | flag | off | Clang runs tests via LLVM JIT (`clang-jit`); packages omit a shipped LLVM library. |
| `--no-build-tests` | flag | off | Do not rebuild test programs with `dotnet` first. |
| `--timeout` | seconds | `60` | Time limit for one test run. |
| `--3rdparty` | directory | found automatically | Native third-party libraries. |
| `--remove-bounds-checks`, `--remove-null-checks`, `--no-stack-nulling`, `--no-inline`, `--no-optimize` | flags | off | Same IL pipeline options as publish. |
| `-v`, `--verbose` | flag | off | Print compiler warnings and full failed-build output. |
| `--platform` | same as publish | host-inferred | OS / API floor (see publish). |

Root mode follows the same internal platform table as publish (no user rooting flags). Until that table fully owns selection, the test harness may keep an **undocumented internal** override for suite cells only; it is not part of the product CLI.

Run **one compiler’s suite at a time**. Suites share `Tests/out/<Test>/<gc>-<layout>`; parallel runs race.

---

## Hosted compilers and SDK environment

Desktop compilers (`msvc`, `clang`, `gcc`) are discovered from PATH / Visual Studio / MSYS2. Hosted compilers need an SDK:

| Variable | Used for | Meaning |
|----------|----------|---------|
| `EMSDK` | `wasm`, `asmjs` | Activated Emscripten SDK root. |
| `IL2X_EMSDK` | `wasm`, `asmjs` | Alternate Emscripten root (same role as `EMSDK`). |
| `EM_CONFIG` | `wasm`, `asmjs` | If already set (e.g. by `emsdk_env`), the toolchain inherits it and does not rewrite EMSDK env. |
| `EMSDK_NODE` | `wasm`, `asmjs` | Node binary for running Emscripten output. |
| `NACL_SDK_ROOT` | `pnacl`, `nacl` | Pepper SDK root (`…/pepper_63`). |
| `IL2X_NACL_SDK` | `pnacl`, `nacl` | Alternate Pepper SDK root. |
| `IL2X_NACL_SEL_LDR` | `nacl` | Override path to `sel_ldr` (needed when the SDK’s tool is not a Windows PE). |
| `IL2X_NACL_HOME` | `nacl` | Extra directory searched for sibling `pepper_*` trees. |
| `IL2X_WASM_BROWSER` | `wasm` | Truthy: prefer browser/`emrun` paths where applicable. |
| `IL2X_WASM_BROWSER_SMOKE` | `wasm` | Optional browser smoke helper path. |

### PNaCl limitations

- **Python 2.7:** the SDK's `pnacl-*.bat` drivers run `python` from PATH and need Python 2.7 (tested with 2.7.18). Put it first on PATH for the IL2X process only; Python 3 does not work.
- **Atomics:** pnacl-clang 3.7 rejects the `__atomic` builtins (`cannot compile this atomic library call yet`), so `il2x_atomic.c` uses its `__sync` block on `__pnacl__`. Threads stay supported.
- **Stress reports:** PNaCl ABI verification rejects `llvm.returnaddress`, so `--gc-stress` reports record no caller frame on PNaCl.
- **Translation:** IL2X translates the `.pexe` with `-arch x86-64` and runs it under the x86-64 `sel_ldr`. The x86-32, ARM and MIPS translations of the same `.pexe` are untested.
- **8-byte structs are 8-aligned (layout differs from .NET):** see below.

#### PNaCl: 8-byte struct alignment

PNaCl turns every `volatile` access into an atomic, and atomics must be naturally aligned. IL2X declares locals that are written inside `try` regions `volatile` (exceptions use `setjmp`/`longjmp`), and clang copies an 8-byte struct as one 64-bit access. A struct of two 32-bit fields (`KeyValuePair<int,int>`, `CancellationTokenRegistration`, any `struct { int A; int B; }`) has 4-byte alignment, so that access is misaligned and the program fails to translate.

So on PNaCl only, every **plain** struct (no `[StructLayout]` `Explicit`, `Pack` or `Size`) that is **exactly 8 bytes with no 8-byte member** gets 8-byte alignment (`IL2X_PNACL_ALIGN8`, empty on every other target). Its own size stays 8. A struct that **contains** one can change size and field offsets:

```csharp
struct Pair  { public int A; public int B; }           // 8 bytes everywhere
struct Outer { public int X; public Pair P; public int Y; }
// .NET and other targets: sizeof(Outer) == 16, P at offset 4, Y at 12
// PNaCl:                  sizeof(Outer) == 24, P at offset 8, Y at 16
```

`sizeof(T)`, `Unsafe.SizeOf<T>()`, `Marshal.SizeOf<T>()`, `Marshal.SizeOf(Type)` and `Marshal.SizeOf(object)` all return the **real** C size (24 above). Array, `stackalloc` and `Span<T>` strides, and `MemoryMarshal.Cast` / `AsBytes` lengths, use the same size, so they stay consistent with each other. `Marshal.OffsetOf` is not implemented in IL2X.

When parsing a byte buffer that was laid out by .NET rules (a file format, a network packet), do not overlay `Outer` on it on PNaCl. Either read each field by itself at its .NET offset (`*(int*)(p + 4)`, `BinaryPrimitives.ReadInt32LittleEndian`), or use a flat struct without nested 8-byte structs (`struct OuterFlat { int X; int PA; int PB; int Y; }`), or give `Outer` an explicit layout as below. Code can detect the difference with `sizeof(Outer) != 16`.

`[StructLayout(LayoutKind.Explicit)]` with `[FieldOffset]`, and `[StructLayout(LayoutKind.Sequential, Pack = N)]`, are honored on PNaCl: a struct that declares either keeps its exact .NET size and offsets even when it nests such a struct. This is the way to get the .NET layout on every target:

```csharp
[StructLayout(LayoutKind.Explicit)]
struct OuterExplicit { [FieldOffset(0)] public int X; [FieldOffset(4)] public Pair P; }
[StructLayout(LayoutKind.Sequential, Pack = 4)]
struct OuterPacked { public int X; public Pair P; }
// every target, PNaCl included: sizeof == 12, P at offset 4
```

IL2X emits `#pragma pack(push, 4)` around these structs inside `#if defined(__pnacl__)` (the .NET alignment of the fields, capped by `Pack`), so the nested `Pair` keeps its 4-byte placement. A `volatile` copy of that nested `Pair` (the struct held in a local written inside a `try`) still builds and runs: under the pragma clang copies it as two aligned 32-bit accesses. `Tests/StructBufferLayout` checks all of this; its PNaCl expectation differs from .NET only in the plain `Outer` lines.

**Limitation: under-aligned fields in `try` locals.** A struct with under-aligned fields (`Pack` below a field's natural size, or a `[FieldOffset]` that is not a multiple of the field's size, e.g. `Pack = 1` with an `int`, or `[FieldOffset(2)] int`) may fail to build on PNaCl when it is held in a local that is written inside `try`, `catch` or `finally`. The PNaCl finalizer then stops with:

```
LLVM ERROR: atomic load/store must be at least naturally aligned, got 1, bytes expected at least 4 bytes, in:   %36 = load volatile i32, i32* %48, align 1
```

(the sizes and the instruction vary with the field). This is a build error, never wrong data. Whether a method hits it depends on whether clang keeps the local in memory, so treat the shape as unsupported in `try` locals. Workarounds, both tested:

- Keep the struct in a byte buffer or heap object and access it through a pointer (`Packet* p = (Packet*)(buf + 1); p->Value = ...`).
- Copy it into a naturally laid-out struct before the `try`, and use that copy inside.

Access through a pointer into a byte buffer works fully on PNaCl, including field reads, field writes, whole-struct copies and pointer indexing at unaligned addresses, and matches .NET byte for byte (`Tests/StructBufferLayout` covers a `Pack = 1` struct this way). IL2X.CoreLib declares no `Pack` and no `FieldOffset`, so the runtime itself never hits this.

### Other toolchain environment variables

| Variable | Meaning |
|----------|---------|
| `IL2X_EXTRA_CFLAGS` | Extra flags appended when compiling with the GNU toolchain (GCC/Clang desktop). |
| `IL2X_GCC` / `IL2X_CLANG` | Explicit path to `gcc` / `clang`. |
| `CC` | Used when it names the requested tool. |
| `IL2X_MSYS2` / `MSYS2_PATH` | MSYS2 root for finding MinGW/Clang tools on Windows. |
| `IL2X_JIT_VERBOSE`, `IL2X_JIT_CACHE`, `IL2X_JIT_LLVM` | LLVM-JIT launcher (see publish Clang options). |

Scratch logs for hosted targets belong under `Tests_Hosted/`, not the repo root.
