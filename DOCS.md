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

### Planned (not implemented yet)

| Option | Planned values | Meaning |
|--------|----------------|---------|
| `--platform` | e.g. `win-11`, `win-10`, `win-7`, later `classic_mac-os9`; host-inferred when omitted | OS / API floor for every emitter. **Not a working CLI flag yet.** `--target` stays the emit backend. |

### C target options

| Option | Values | Default | Meaning |
|--------|--------|---------|---------|
| `--compiler` | comma/semicolon list: `msvc` (`vc`, `vc++`, `cl`), `clang`, `gcc`, `wasm` (`emcc`, `emscripten`), `asmjs` (`asm.js`), `pnacl`, `nacl` | first installed **desktop** compiler (`msvc` / `clang` / `gcc`) | Compilers to build with. Hosted compilers (`wasm`, `asmjs`, `pnacl`, `nacl`) are used only when named. |
| `--no-build` | flag | off | Only generate C; do not invoke a C toolchain. |
| `--simd` | see below | `baseline` | SIMD permutations; each is a complete output. |
| `--arch` | `x64` (`amd64`, `x86-64`, `x86_64`), `x86` (`i386`, `i686`, `win32`), `arm64` (`aarch64`), `arm` (`arm32`) | this machine | CPU family of the output. Other architectures are generated but not built here. |
| `--gc` | `portable` (`portablegc`), `boehm`, `none` | `portable` on desktop; `boehm` on hosted until PortableGC is validated there | Garbage collector. |
| `--gc-stress` | flag | off | PortableGC: collect on every managed allocation (`IL2X_GC_STRESS`). |
| `--gc-unsafe-per-thread` | flag | off | PortableGC: per-thread heaps without a global STW (unsafe). |
| `--portable-gc-rooting` | `conservative`, `optimized` (`optimised`), `baseline` | `conservative` on native once that mode is green; until then `optimized` (shadow). Shadow-required platforms default to `optimized`/`baseline` only | PortableGC root mode. `conservative` = scan native stack + register spills, precise heap (native default; one recipe per arch). `optimized` / `baseline` = shadow-stack live-slot clearing vs spill-everything. Shadow is for platforms that cannot scan a native stack (e.g. asm.js); not the x64 native matrix once conservative is default. Precise stack maps are LLVM-only later, never C. |
| `--verify-gc-rooting` | flag | on (`true`) for shadow modes; **N/A / off** for `conservative` | PortableGC shadow mode: fail the build if a ref is held unrooted across a safepoint. Does not apply to conservative stack scan. |
| `--no-verify-gc-rooting` | flag | — | Turn the shadow rooting verifier off. |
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
| `--gc` | `portable`, `boehm`, `none` (list) | `portable` on desktop; `boehm` on hosted until PortableGC is validated there | GCs to test. |
| `--gc-stress` | flag | off | PortableGC stress collects (compile-time). |
| `--portable-gc-rooting` | `conservative`, `optimized`, `baseline` | native default `conservative` once green; else `optimized` (shadow) | See publish table. Conservative is the native stress matrix; shadow modes are for platforms that require a shadow stack. |
| `--verify-gc-rooting` / `--no-verify-gc-rooting` | flags | verifier on for shadow; N/A for conservative | Shadow rooting verifier only. |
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

**Planned:** `--platform` — same meaning as under publish; **not implemented** on the test command yet.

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

### Other toolchain environment variables

| Variable | Meaning |
|----------|---------|
| `IL2X_EXTRA_CFLAGS` | Extra flags appended when compiling with the GNU toolchain (GCC/Clang desktop). |
| `IL2X_GCC` / `IL2X_CLANG` | Explicit path to `gcc` / `clang`. |
| `CC` | Used when it names the requested tool. |
| `IL2X_MSYS2` / `MSYS2_PATH` | MSYS2 root for finding MinGW/Clang tools on Windows. |
| `IL2X_JIT_VERBOSE`, `IL2X_JIT_CACHE`, `IL2X_JIT_LLVM` | LLVM-JIT launcher (see publish Clang options). |

Scratch logs for hosted targets belong under `Tests_Hosted/`, not the repo root.
