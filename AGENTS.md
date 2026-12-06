# IL2X Agent Instructions

You are working on **IL2X**, an ahead-of-time compiler that takes .NET IL and emits portable C89 (primary target), with additional emitters for Java, JS, and other backends.

## Project Goals

- **Highest priority**: C89 portability and platform independence.
- Produce a single linked executable from existing .NET IL assemblies.
- Support pluggable garbage collectors.
- Keep the runtime minimal and AOT-optimized.
- Support multiple emission targets from a shared core.
- Enable low-memory / embedded / retro scenarios with custom runtime subsets.

## Solution Structure

- **IL2X.Core**  
  Core compiler library. Uses Mono.Cecil. Contains shared infrastructure, IL analysis, generic resolution, optimization, and emitter interfaces. Must support multiple backends (C, Java, JS, custom ASM, etc.).

- **IL2X.CLI**  
  Console application that drives IL2X.Core. Handles argument parsing, multi-target publishing, and validation test execution.

- **IL2X.CoreLib**  
  Custom AOT-oriented runtime library.  
  - All types must be designed for AOT.  
  - Support attributes that allow `extern` methods to map directly to C functions.  
  - Should aim for a similar feature set to .NET Native AOT where practical, except when targeting non-C emitter subsets.  
  - Classes that are not further implemented should be auto-sealed for AOT.  
  - **May contain IL2X-specific code** (attributes, helper types, compiler-facing APIs, etc.). IL2X.Core is allowed to reference and use these files when needed.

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
   - Target-specific emitter logic must live under its own namespaces.
   - Compiler options are passed via a **Description** class that can carry target-specific settings (C, Java, JS, etc.).
   - Support emitting to multiple targets sequentially in one publish run.
   - Emitter outputs should support an option to generate IDE project files (e.g. Visual Studio `.sln`/`.vcxproj`, etc.) so the generated code can be manually compiled in IDEs.

4. **C89 Emitter Specifics**
   - C89 output must support targeting an array of C compilers. Initial targets: **VC++**, **Clang**, and **GCC**. Additional compilers may be added later.
   - Default C89 output should emit **each type into its own header(s) and .c file**.
   - Multiple headers per type may be required to correctly resolve C dependency / include order issues.
   - There must be a compiler option to instead emit everything into a **single .c file** (this is not the default).
   - Generated C should remain as portable as possible while still allowing compiler-specific adjustments via the Description options.
   - Strings are unicode following .NET
   - Runtime type metadata in C should have a lazy load option that caches after load so as not to bloat program memory

5. **Runtime & GC**
   - GC interaction must go through **agnostic C functions**.
   - GC backends must be interchangeable.
   - First supported GC: **Boehm GC**.
   - Later: custom portable, CPU-agnostic GC implementations.
   - Support options for building a reduced runtime subset (especially for C89) aimed at low-memory embedded or retro platforms with custom GCs.
   - Non-C emitter targets may receive a generated runtime subset.

6. **Performance & Size Options**
   - Option to remove bounds checks.
   - Option to disable stack nulling (memory zeroing) solution-wide, independent of project settings.
   - SIMD support: compile IL paths in multiple ways depending on target architecture compatibility.

7. **AOT Behavior**
   - Auto-seal classes that are not further implemented.
   - CoreLib types must be AOT-optimized.
   - Prefer static resolution wherever possible.

## Testing Requirements

- IL2X.CLI must include console application tests.
- Tests must return expected results to validate core emitter behavior.
- Tests should cover fundamental language features after IL optimization and emission.

## Coding Guidelines

- Prefer clear, portable C89 in generated output.
- Keep shared code well-organized; isolate target-specific logic.
- Design for extensibility (new emitters, new GC backends, additional C compilers).
- When generating C, favor explicit control flow (jump points) that can later be adapted to languages without `goto` (Java, JS).
- Some platform targets that don't support unsafe pointers or other advanced features may reduce the CoreLib and runtime into a subset using compiler directives etc. (Which may be required for Java, JS etc)
- Document any intentional deviations from .NET Native AOT behavior.
- IL2X.Core may reference IL2X-specific types, attributes, and helpers defined in IL2X.CoreLib when necessary.

## Priorities When Making Changes

1. C89 portability and correctness.
2. Clean separation between shared compiler logic and target-specific emitters.
3. Pluggable GC and minimal runtime.
4. Ability to consume existing IL assemblies.
5. Testability of core features via CLI tests.
6. Support for multiple C compilers and flexible output layouts (per-type files vs single file, plus IDE projects).

Always prefer solutions that keep the architecture extensible for future emitters (Java, JS, etc.), additional C compilers, and custom GC backends.