# IL2X runtime specification

How a program compiled with IL2X behaves at run time, and where that differs from the same program on the other .NET runtimes: CoreCLR (the JIT runtime of .NET), .NET Native AOT and Mono. Where nothing is said, the behaviour of .NET is what IL2X aims for; every intended difference is listed here. The text follows the code as it exists today.

How to run the compiler (commands, options, targets, toolchains) is in [DOCS.md](DOCS.md).

## The runtime in short

| | CoreCLR | .NET Native AOT | Mono | IL2X |
|---|---|---|---|---|
| How code runs | compiled by a JIT when it runs | compiled ahead of time to machine code | JIT, interpreter or ahead of time | compiled ahead of time to C89 source, which a C compiler builds, or to LLVM IR, which Clang builds |
| Code added when the program runs (`Assembly.LoadFrom`, `System.Reflection.Emit`) | yes | no | yes, except with full AOT | no |
| Reflection | everything | what trimming keeps | everything | what the program reaches, and what it is published with (`--reflect`) |
| Garbage collector | generational, moving | the same | generational, moving (SGen) | PortableGC (non-moving mark and sweep), BoehmGC, or none |
| An exception filter (`catch ... when`) runs | before any `finally` block between the throw and the handler | the same | the same | after those `finally` blocks on the C target, before them on the LLVM target |

- **One program, one executable.** Everything the program can reach is compiled into it: its own code, its libraries, and the core library of IL2X (`IL2X.CoreLib.C`, or `IL2X.CoreLib.LLVM` on the LLVM target), which takes the place of the .NET runtime and base class library. Nothing is loaded, compiled or interpreted when the program runs. `RuntimeFeature.IsDynamicCodeSupported` and `IsDynamicCodeCompiled` are false.
- **A part of the runtime is in a program only when the program can use it.** Threads, weak references, finalizers, thread static fields, COM and the tables of reflection each cost code, data and work at run time, and a program that cannot reach them has none of it. The sections below say what each one costs ("What it costs").
- **A place IL2X cannot compile** (a method the core library does not have, a construct that is not supported) gives a warning when the program is published and throws `NotSupportedException` when the program reaches it. With `--strict` it is an error instead.
- **The core library is IL2X's own** and does not have all of the .NET base class library.

## Targets

A program is built for one C compiler. What the runtime does depends on it:

| | `msvc`, `clang`, `gcc` (desktop) | `wasm` | `asmjs` | `nacl`, `pnacl` |
|---|---|---|---|---|
| Collectors (`--gc`) | PortableGC, BoehmGC, none | PortableGC, none | PortableGC, none | PortableGC, none |
| How PortableGC finds the references on a stack | conservative scan of stack and registers | shadow stack | shadow stack | conservative scan of stack and registers |
| Threads | threads of the system | pthreads (`-pthread`) | [emulated on one thread](#thread-emulation-on-asmjs) | pthreads |
| Finalizer thread, in a program that can start a thread | a background thread | a background thread | one of the emulated threads | a background thread |
| Native libraries loaded when the program runs | yes | no: direct P/Invoke only | no: direct P/Invoke only | no: direct P/Invoke only |
| Sockets, HTTP, starting processes, named pipes, serial ports | yes | no | no | no |
| SIMD instructions | the level of `--simd` | none | none | none |
| Check of the CPU architecture at launch | yes | no | no | no |
| [Program arguments](#program-arguments) outside ASCII | yes | yes | yes | lost under `sel_ldr` on Windows |

- **The LLVM target** (`--target llvm`) has no C compiler to choose. A program it builds behaves like one the desktop compilers build, in the first column, with these differences: the collectors are PortableGC and none (no BoehmGC), and a floating point number that is converted to an integer type that cannot hold it becomes what .NET makes of it: the nearest value of the type (of `int` for the types smaller than `int`, whose low bits are then taken), and 0 for NaN. On the C targets the result of such a conversion is whatever the C compiler and the processor give, since C leaves it undefined. It runs on the same runtime, so nothing else differs by intent. One more difference can show only in a program that breaks a rule of .NET: `Unsafe.As<T>(object)` that turns an array into an object of a class or the reverse, or an object into one of a class that has a field of another form at the same place (an `int` where the class of the object has a `float`), which .NET does not allow, and then reads or writes fields or elements through the result. A release build may then read a value from before a write, because the optimizer is told that the fields of objects, the elements of arrays and their lengths are different memory, and that two fields of objects stored in different forms are too (the forms are a number of 8, 16, 32 or 64 bits, a `float`, a `double`, a reference or pointer). A cast to a class that has fields of the same forms at the same places reads and writes correctly. A `ref`, a span or a pointer into the same memory is read and written as on the C targets, whatever its type, and so are the fields of a struct, which can overlap when its layout is explicit. Likewise, a virtual or an interface call on a reference that `Unsafe.As` gave a type its object does not have can throw InvalidCastException where the C targets call whatever the tables of the object hold. A release build also leaves out the creation of an object that nothing reads and that never leaves the method it is created in, once the methods it is passed to have become part of that method, unless its class has a finalizer. So `GC.GetTotalMemory` and the number of collections can be lower than on the C targets, an OutOfMemoryException that such an object would have caused is not thrown, and a loop that creates objects only to make the collector run may never make it run (`GC.Collect` does). The target is under construction and builds for Windows on x64 only: what it cannot generate yet is an error when the program is published, never a difference when it runs. See [DOCS.md](DOCS.md#llvm-target-options).
- **The Java target** (`--target java`) is not in this table: its program is a jar, and its collector, its threads and its checks are those of the JVM that runs it. It is a subset of IL2X and has a section of its own, [Programs of the Java target](#programs-of-the-java-target). The rest of this document is about the C and LLVM targets unless it says otherwise.
- **Tested:** `msvc`, `clang` and the LLVM target on Windows (x64 and ARM64); `clang`, `gcc` and the LLVM target on Linux (x64, ARM64 and RISC-V); `clang` and the LLVM target on macOS (x64 and ARM64); and the four hosted compilers. 32 bit ARM is written for and has not been built or run yet.
- **`gcc` on Windows** is refused, see [DOCS.md](DOCS.md#c-target-options).
- **The CPU architecture check** and the SIMD levels are options of the build: see [Native architecture](DOCS.md#native-architecture) and [`--simd` levels](DOCS.md#--simd-levels) in `DOCS.md`. What they mean at run time: `IsSupported` and `IsHardwareAccelerated` are constants of the build, and nothing checks at launch that the CPU has the level the program was built for.
- **Vectors on RISC-V.** .NET has no vector code for RISC-V: there `Vector128.IsHardwareAccelerated` and `Vector.IsHardwareAccelerated` are false on every CPU and `Vector<T>` is not accelerated. A program built with `--simd riscv64-v1` reports both as true and runs `Vector128`, `Vector<T>` (128 bits), `Vector256` and `Vector512` on the vector extension, with the results of the portable code (`Min` and `Max` with NaN and with the two zeros, conversions of numbers the target type cannot hold). A vector is read and written at any address, as in .NET.

### The vector types

`Vector64<T>`, `Vector128<T>`, `Vector256<T>`, `Vector512<T>` and `Vector<T>` have the methods of .NET 11. A result is the same in every build, whatever the `--simd` level and whichever instructions a vector type runs on. What differs from .NET:

- **Where .NET leaves a result to the processor, there is one result.** `MinNative` and `MaxNative` are `left < right ? left : right` and `left > right ? left : right`, which is what x86 computes (the second operand when one is NaN or both are zero), and `ClampNative` is the two one after the other. `ConvertToInt32Native` and `ConvertToInt64Native` give the smallest number of the type for a number out of range and for NaN, `ConvertToUInt32Native` and `ConvertToUInt64Native` what `ConvertToUInt32` and `ConvertToUInt64` give. `ShuffleNative` is `Shuffle`: an index outside the vector gives 0. `MultiplyAddEstimate` always multiplies and adds in one step, like `FusedMultiplyAdd`, also on a processor without the instruction.
- **The functions are computed element by element** with the functions of the C library (`Sin`, `Cos`, `SinCos`, `Asin`, `Exp`, `Log`, `Log2`), where .NET has vector code of its own: a result can differ from .NET in the last bits. The same holds for `Hypot` of doubles.
- **`DegreesToRadians` and `RadiansToDegrees`** are `(degrees * pi) / 180` and `(radians * 180) / pi` in the element type, the formulas of .NET 10. .NET 11 computes floats through `double`: its result can differ in the last bit, and it has a result where the product here is too large for a `float`.
- **`CopySign` of the smallest number of a signed integer type with a positive sign** leaves the number as it is. .NET does the same where it has vector instructions for the vector type and throws `OverflowException` where it has none.
- **`LoadAlignedNonTemporal` and `StoreAlignedNonTemporal`** are the aligned load and store: the processor is not told to keep the memory out of its cache.
- **The constants** (`Pi`, `E`, `Tau`, `Epsilon`, `NaN`, `PositiveInfinity`, `NegativeInfinity`, `NegativeZero`, `NegativeOne`, `SignSequence`) exist for every element type, and one the element type does not have throws `NotSupportedException` when it is read. In .NET such a program does not compile.
- **`nint` and `nuint` are no element types**, and the vector types have no string formats.

### The class `Arm.AdvSimd`

`System.Runtime.Intrinsics.Arm.AdvSimd` and `AdvSimd.Arm64` (NEON) have every method of .NET 11, and a method computes what the method of .NET computes: each was compared with .NET 11 on an ARM64 CPU. What differs from .NET:

- **An immediate operand has to be a constant**, as for every intrinsics class: a value that is none is an error when the program is published, and so is a constant outside the range of the instruction, where .NET throws `ArgumentOutOfRangeException` at run time. The exceptions are `LoadAndInsertScalar` and `StoreSelectedScalar` on two to four vectors: their index can be any number, and one outside the vector throws `ArgumentOutOfRangeException`, as in .NET.
- **The non-temporal forms** (`LoadPairVector64NonTemporal`, `LoadPairVector128NonTemporal`, `LoadPairScalarVector64NonTemporal`, `StorePairNonTemporal`, `StorePairScalarNonTemporal`) are the plain loads and stores: the processor is not told to keep the memory out of its cache.
- **A result that is NaN can have another sign or payload than in .NET**: which of two NaN operands an instruction hands on depends on their order, and a C compiler may swap the operands of an addition or a multiplication.
- **On 32 bit ARM** the methods NEON has only on ARM64 do not compile (everything with `double`, the class `Arm64`, lookups in tables of 16 bytes). No test machine has such a processor.
- **The class `Vector64` itself is plain code** ([DOCS.md](DOCS.md#--simd-levels)): only the methods of the ARM classes run a `Vector64<T>` on NEON.

### The other ARM classes

`ArmBase`, `Aes`, `Crc32`, `Dp`, `Rdm`, `Sha1`, `Sha256`, `Sha3` and `Sm4` of `System.Runtime.Intrinsics.Arm` have every method of .NET 11. The vector methods of `Dp`, `Rdm`, `Sha3` and `Sm4` were compared with .NET 11 on an ARM64 CPU that has all of them. All but `ArmBase` are there in a program built with their extension ([DOCS.md](DOCS.md#--simd-extension)). What differs from .NET:

- **The index of `Dp.DotProductBySelectedQuadruplet` has the range of the instruction**: 0 to 3 for a group of four bytes of a 128 bit vector, 0 and 1 for one of a 64 bit vector, and a constant above it is an error when the program is published. .NET declares 15 and 7 and throws `ArgumentOutOfRangeException` at run time for what the instruction does not have.
- **The count of `Sha3.XorRotateRight`** is a constant from 0 to 63.
- **`Sm4` is not for macOS**: no CPU of Apple has the instructions.
- **The methods on `nint` and `nuint`** (`ArmBase.LeadingZeroCount`, `ArmBase.ReverseElementBits`, `Crc32.ComputeCrc32`, `Crc32.ComputeCrc32C`) work on 64 bits in a 64 bit process and on 32 bits otherwise, as in .NET.

### The class `Arm.Sve`

`System.Runtime.Intrinsics.Arm.Sve` is supported in a program built with `--simd-extension sve` ([DOCS.md](DOCS.md#--simd-extension)), on Linux and Windows. What differs from .NET:

- **The registers are 128 bits wide in every program.** `Vector<T>` is 128 bits in a build for ARM64, and a Linux program asks the system at its start for SVE registers of that width, also on a CPU that has wider ones. A program on a CPU or system without SVE, or one that does not set that width, prints one line on standard error and ends with exit code 1 before any code of the program runs. Windows cannot set the width, so a Windows program ends that way on a CPU with wider registers. `Sve.IsSupported` and `Sve.Arm64.IsSupported` are constants of the build, as for every intrinsics class.
- **The class has every method of .NET 11** (1,592). `Sve2`, `SveSha3` and `SveSm4` are classes of their own, with extensions of their own (below).
- **An immediate operand does not have to be a constant** (the index of `ExtractVector` and of the methods `...BySelectedScalar`, the count of `ShiftRightArithmeticForDivide`, the rotation of `AddRotateComplex` and `MultiplyAddRotateComplex`, the control of `TrigonometricMultiplyAddCoefficient`, the type of a prefetch). A value outside the range of the instruction throws `ArgumentOutOfRangeException`, as in .NET; `DuplicateSelectedScalarToVector` with an index behind the last element gives zeros, as in .NET. A prefetch with a type the instruction does not have does nothing.
- **`SaturatingIncrementByActiveElementCount` and `SaturatingDecrementByActiveElementCount` on a `uint` or a `ulong`** stop at 0 and at the largest number of the unsigned type, which is what the instruction (`UQINCP`, `UQDECP`) and the documentation of .NET say. .NET 11 on the test machine stops at the ends of the signed type of the same size: 5 less 8 elements is 0 here and 18446744073709551613 there. The forms on vectors and the `SaturatingIncrementBy16BitElementCount` family are the same in both.
- **The first-fault register is the register of the CPU** (`SetFfr`, `GetFfr*`, the loads that fault first). Every call may change it: the C library uses it too, so read it straight after the load or the write it belongs to. It has a bit for every byte and holds masks that are true up to a byte and false from there on. The Cortex-A720 reads any other mask back as its leading true bytes alone (`SetFfr` of a mask of all `double` elements reads back as the first element), while an optimizing C compiler that sees the write and the read hands on what was written; .NET 11 reads what the CPU gives. A program that writes only what `GetFfr*` gave it never sees the difference.
- **A load that faults first or does not fault** (`LoadVectorFirstFaulting`, `LoadVectorNonFaulting`, the gathers of that kind) does what the instruction does: memory the program cannot read ends the true elements of the first-fault register and gives zeros from there on, but for the first element of a first-faulting load, where the program ends as it does for any other read of such memory.
- **A mask is a vector, as in .NET**: an element with any bit set is true (for `float` and `double` the bits count, so -0.0 and NaN are true), and a method that returns a mask sets every bit of its true elements.
- **`CreateTrueMask*` with a pattern that names more elements than the register has** (`SveMaskPattern.VectorCount32` for bytes, `VectorCount8` for `int`) gives a mask of no elements, and `Count*BitElements` gives 0, which is what the instruction does. .NET 11 gives the same when the pattern is a variable, and a mask of all elements when it is a constant in the source.
- **A comparison with elements of 64 bits** (`CompareEqual(Vector<sbyte>, Vector<long>)` and the other comparisons with `Vector<long>` or `Vector<ulong>` on the right) compares each element with the 64 bit element it lies in, which is what the documentation of .NET and the instruction say. .NET 11 on the test machine compares each element with the element of its own size at the same place of the right vector. The shifts by elements of 64 bits are the same in both.
- **Two compiler bugs can show** (`Sve.XorAcross` with LLVM 22, a mask of two constants with GCC 12): [DOCS.md](DOCS.md#--simd-extension).
- The class is not marked as experimental (`SYSLIB5003` in .NET).

What .NET does was read from .NET 11.0.0 on a Cortex-A720, whose registers are 128 bits wide: `Tests/Sve` prints every method for every element type, and its expected output is what .NET printed for the same file, but for the lines of the comparisons with 64 bits and of the counts on unsigned numbers, where the test prints which of the two happened.

### The classes `Arm.Sve2`, `Arm.SveSha3` and `Arm.SveSm4`

`System.Runtime.Intrinsics.Arm.Sve2` is supported in a program built with `--simd-extension sve2`, `SveSha3` in one built with `svesha3` and `SveSm4` in one built with `svesm4` ([DOCS.md](DOCS.md#--simd-extension)), on Linux and Windows. Each of the three is a build with SVE, and what is said of the class `Sve` above holds for them: the registers are 128 bits wide and the program ends at its start where the CPU or the system does not give that, a mask is a vector, and an instruction that has no mask in .NET runs on all elements. What differs from .NET:

- **The classes have every method of .NET 11** (`Sve2` 913, the other two 2 each).
- **An immediate operand does not have to be a constant** (a shift count, the index of a method `...BySelectedScalar`, a rotation). A value outside the range of the instruction throws `ArgumentOutOfRangeException`, as in .NET: a shift to the left takes 0 up to one less than the bits of an element, a shift to the right 1 up to the bits of an element (of the narrow element where the result is narrower), an index the elements of a vector.
- **`AddCarryWideningEven` and `AddCarryWideningOdd` add as the function the documentation of .NET names for them does** (`svadclb`, `svadclt`: the instructions ADCLB and ADCLT): to each even element of `left` the element of `right` (the even one, or the odd one) and the lowest bit of the odd element of `carry`, with the sum in the even element of the result and its carry in the odd one. That is the order `SubtractBorrowWideningEven` and `SubtractBorrowWideningOdd` have, here and in .NET. .NET 11 on the test machine computes the two additions with the vectors in another order: to each even element of `carry` the element of `left` and the lowest bit of the odd element of `right`.
- The classes are not marked as experimental (`SYSLIB5003` in .NET).

What .NET does was read from .NET 11.0.0 on a Cortex-A720: `Tests/Sve2` prints every method for every element type, and its expected output is what .NET printed for the same file, but for the eight lines of the additions with carry, where the test prints which of the two orders the result has.

## Garbage collection

Three collectors: **PortableGC** (the default; IL2X's own, a non-moving mark and sweep collector that knows exactly where the references inside objects are), **BoehmGC** (the conservative collector of Boehm, Demers and Weiser; desktop compilers only) and **none** (nothing is ever freed). Objects never move with any of them.

### Where PortableGC keeps objects

PortableGC takes its memory from the C library (`malloc`), on every target. An object of up to about 490 bytes (512 with the 16 bytes the collector keeps in front of it and, where the stacks are scanned, the word it keeps behind it) lies in a cell of a 64 KB block of cells of one size; the blocks are cut from chunks of 256 KB while the heap is small and of 1 MB later. A larger object is memory of its own. What a program can notice:

- **What an object costs.** A small object takes its size, the 16 bytes in front of it and, where the stacks are scanned for references (every target but WASM and asm.js), one word behind it, rounded up to the next multiple of 16: an object of 32 bytes takes 64 bytes on the desktop. A large object has 32 bytes in front of it (24 where pointers have 32 bits) and what the C library adds. A program built with `--gc-stress` keeps much more in front of every object, so there fewer objects count as small.
- **Memory grows in steps.** The first small object takes a chunk of 256 KB from the system, and a program whose objects have many different sizes holds a block for each size it uses.
- **The memory of small objects is used again, and given back in whole chunks.** A cell whose object is dead is used for the next object of the same size class. A block all of whose objects are dead is free for any size, so a program that had many objects of one size and later has many of another does not hold the memory of both. A chunk none of whose blocks was in use between the end of one collection and the end of the next is given back to the C library; what the C library gives back to the system is its own matter. Only two kinds of collection count for that: one the program asked for (`GC.Collect`), and one before which the program has created as many bytes of small objects as all the blocks hold. So memory that became free is still held after the first collection that found it, `GC.Collect` twice gives it back, and a program that never calls `GC.Collect` gets it back after it has allocated about twice what it holds without needing it. That keeps a heap that rises and falls in waves from asking for the same memory again in every wave. **One object that stays keeps its 64 KB block for its size class and its whole chunk (up to 1 MB) with the program**, since objects never move: a program that lets most of its objects die but keeps a few that are spread evenly among them gives back little. Large objects are given back to the C library when they are found dead.
- **A program built with `--gc-stress` gives no memory of small objects back** and uses no cell twice: a dead object stays where it was, overwritten, so that a use of it is found. Such a program needs far more memory than the same program without the option.
- **Out of memory.** An allocation that gets no memory collects, tries once more and throws `OutOfMemoryException`. For a small object that happens when no cell of its size is free and the C library has no chunk left, which can be while memory for a smaller request would still be there.
- **`GC.GetTotalMemory` counts a small object by its cell.** The collector does not read an object that has died, so it cannot ask it for its size: a small object counts for what its cell can hold, which is its size rounded up to the next cell size, at most 15 bytes more for each object (a tree of 4.2 million nodes of 32 bytes reads 160 MB, where the sizes of its objects add up to 128 MB). A larger object counts for its size. What the collector keeps in front of an object is not counted, as before. The same number decides when the next collection is due, so a program of many small objects collects somewhat earlier than the sizes of its objects alone would say.
- **Addresses and order.** A new object can lie where an object of the same size class died before. Nothing may depend on the address of an object or on the order of addresses.
- **Tools that watch `malloc`** see chunks and large objects, not single small objects.

### How references on the stack are found

How PortableGC finds the references that local variables and registers hold is fixed for each compiler. The one exception is the LLVM target, which has an option for it (`--gc-roots`).

- **`wasm` and `asmjs`: a shadow stack.** These targets give a program no way to read its own stack, so compiled methods keep their references in slots the collector knows, and a slot is cleared when its variable is no longer used. A collection finds exactly the references that are still in use.
- **Every other compiler (desktop, NaCl, PNaCl): a conservative scan** of the stack and the registers of each thread. Every word there that looks like the address of an object keeps that object alive, whether it is a reference or a number, and whether or not the variable is still used. Inside objects the collector stays exact: it follows the fields by their types.
- **The LLVM target with `--gc-roots precise`: frames.** Every compiled method that can reach a collection tells the collector which references it holds, and no stack is read at all. See [Precise roots on the LLVM target](#precise-roots-on-the-llvm-target).
- **BoehmGC** scans stacks conservatively as well, on every target it is available for.

What a program can notice of the conservative scan is under [Weak references](#weak-references) and [Finalizers](#finalizers): an object can live longer than in .NET. How the scan finds the stack of a thread:

The conservative scan reads `[saved SP, stack end)` for each thread, and what the thread put aside when it stopped: its registers, and the stack words of the runtime functions that stopped it. Those functions save registers of their caller on the stack before they use them, and that part of the stack is written over once they return, while the thread still counts as stopped for the whole of a native call or a wait. The stack end comes from the platform at thread attach: Windows `VirtualQuery`, macOS `pthread_get_stackaddr_np`, Linux `pthread_getattr_np`, NaCl `pthread_get_stack_end_np` (main thread only; NaCl reuses freed thread stack blocks, so started threads use a marker in their entry frame, checked against the API end), Emscripten `emscripten_stack_get_base`. A failed call aborts with its name; there is no guessed window. A platform not on this list fails to compile (`#error`) in `il2x_gc_portable.c` until a stack-end method is added. Under `--gc-stress`, each thread also checks that its stack end is above its entry frame and no more than 4MiB above it.

### Precise roots on the LLVM target

A program published with `--target llvm --gc-roots precise` (off by default, see `DOCS.md`) has the same collector and the same heap: nothing moves, and the references inside objects are found as before. What changes is which objects count as in use by the methods that are running. Without the option that is every object a word of a stack or a register points to. With it, it is exactly:

- **a variable or parameter that is still read later.** A variable is taken out when the last statement that reads it is done, not when the method returns. A variable whose address was taken (`ref`, `out`, a struct whose methods are called) and a variable of a `fixed` statement stay until the method returns or an exception leaves it.
- **a value a statement has computed and still needs**: the object a method is being called on, the address of a field or an array element, a struct on its way into a call.
- **the exception that is being thrown**, until a `catch` has it.

What a program can notice, all of it in the direction of .NET:

- **Objects die earlier.** An object whose last use is behind is collected by the next collection, while the method that created it still runs. Finalizers run earlier and weak references lose their targets earlier than in a build without the option, where a stale word of the stack can keep an object for any length of time. The tests that expect an exact number of collected objects pass (`LiveSlots`), which they cannot with the conservative scan.
- **`GC.KeepAlive` matters**, as in .NET: an object that only native code or a finalizer-sensitive resource still needs has to be kept with it.
- **A number that looks like an address keeps nothing alive.** A pointer into an object that the program holds as `IntPtr` or `void*` is a number: the object has to be pinned (`fixed`, a pinned `GCHandle`) or referenced elsewhere while the pointer is used. PortableGC never moves an object, so the pointer stays valid for as long as the object lives.
- **The address of a local variable as a number keeps nothing alive either, while an exception leaves the method of the variable.** A local variable with references in it (a struct with reference fields, a reference passed with `ref`) whose address the program has turned into a pointer and put aside (`Unsafe.AsPointer`, `&local` stored in a field) is read correctly by other code for as long as its method runs normally. From the moment an exception is made that leaves that method, the objects the variable names can be collected, although filters and `finally` blocks of the callers still run on top of its stack: code that reads the variable through such a pointer then (a filter, a finalizer, the constructor of the exception) can find references to collected objects. In .NET and in a build without the option the variable stays valid until the stack is unwound. A `ref` that is passed on as a `ref` is not affected.
- An object a method no longer uses can still be kept for a while: a value a statement held when an exception left it stays until its method returns, and the last exception a thread threw stays until the next one is caught.

### `GC.Collect()`

**`GC.Collect()`** runs a full collection every time it is called, with PortableGC and BoehmGC, whether or not the program has started threads. With `--gc none` it does nothing.

### Weak references

**Weak references** work as in .NET with PortableGC and BoehmGC: `WeakReference`, `WeakReference<T>`, a `GCHandle` of type `Weak` or `WeakTrackResurrection`, and the keys of a `ConditionalWeakTable` do not keep their object alive, a freed object reads back as gone (`null`, `IsAlive` false, `TryGetTarget` false), and a value of a `ConditionalWeakTable` lives only as long as its key. For an object with a finalizer (see below) the order is the one of .NET: a weak reference is empty from the moment the finalizer is due, while one that tracks resurrection (`new WeakReference(target, true)`, `WeakTrackResurrection`) and the entry of a `ConditionalWeakTable` are still there when the finalizer runs, and stay when the finalizer makes the object reachable again. What differs from .NET:

- **When an object is freed.** On the platforms whose stacks are scanned conservatively (every desktop build, NaCl and PNaCl, and BoehmGC always), a value left over in a stack slot or a register that looks like a pointer to an object keeps that object alive, so a weak reference can still have its target after a collection that frees it in .NET. A program can rely on a target being gone only in the way a .NET program can rely on it at all: not at a particular moment.
- **The values of a `ConditionalWeakTable` that is itself no longer referenced** are freed by the next collection; .NET frees them after the finalizer of the table has run.
- **`--gc none`** frees nothing, so every target stays.
- **What it costs.** A program that can create a weak reference is built with `IL2X_WEAK_REFERENCES`: the collector then has the pass that empties them, and runs it in every collection while at least one exists. A program that cannot reach any of these types has none of it.

### Finalizers

**Finalizers** run as in .NET with PortableGC and BoehmGC. An object of a class with a finalizer (`~T()`) has it run once, some time after a collection found that nothing refers to the object any more, and everything the object refers to is still there when it runs. `GC.SuppressFinalize` and `GC.ReRegisterForFinalize` work, an object its finalizer stores somewhere stays, `GC.WaitForPendingFinalizers()` waits until the finalizers of the objects found so far have run, an exception that leaves a finalizer ends the program like any unhandled one, and the finalizers of the objects that are left when the program ends are not run. What differs from .NET:

- **Which thread runs them.** A program that can start a thread (it can reach `Thread.Start`, the same rule that makes the runtime thread-safe) has a finalizer thread like .NET: a background thread, started when the first finalizer is due; on asm.js it is one of the emulated threads. A program that cannot start a thread gets no thread for this. Its finalizers run on the main thread, at three places: inside `GC.WaitForPendingFinalizers()`, at the end of `GC.Collect()`, and when the program creates the next object of a class with a finalizer. At the last two they never run while the main thread is inside a `lock`; they run at the next of the three places after it. So a finalizer never finds what a lock guards half changed unless the program asked for it there, which is what the finalizer thread of .NET gives by waiting for the lock. `GC.WaitForPendingFinalizers()` is where the program asks: it runs them inside a `lock` too, as the finalizer thread of .NET runs them while the program waits. A finalizer that takes a lock the caller holds gets it there, because it runs on the thread that holds it; in .NET the two threads wait for each other forever. At none of the places do they run inside a finalizer.
- **When an object is found dead.** As with weak references: where stacks are scanned conservatively, a stale value can keep an object alive for longer than in .NET, so its finalizer runs later, or not before the program ends.
- **`GC.ReRegisterForFinalize`** called several times for one object makes its finalizer run once more, not once per call.
- **`GC.SuppressFinalize` for an object whose finalizer is already due** comes too late: once a collection has found the object dead and put it in the queue, its finalizer runs. .NET still skips it. Only the finalizer of another object of the same queue can reach such an object, so this is rare.
- **Of the classes of the core library only `SafeHandle` and `ThreadLocal<T>` have a finalizer.** A `SafeHandle` that is dropped releases its handle, and a `ThreadLocal<T>` that is dropped lets go of the values the threads stored in it, as in .NET. A stream, a socket, a serial port or a timer that is dropped without `Dispose` is not closed by a finalizer.
- **`--gc none`** never finds an object dead, so no finalizer runs.
- **What it costs.** A program that creates an object of a class with a finalizer (a class derived from `SafeHandle` and `ThreadLocal<T>` are such classes) is built with `IL2X_FINALIZERS`: the collector then looks for the objects whose finalizers are due in every collection, creating such an object registers it, and the program has the code that runs them (and, with threads, the thread). A program that creates no such object has none of it: no code, no thread, no work in a collection.

## Threads

Programs that cannot reach `Thread.Start` (which includes the ThreadPool, `Task`, `async` methods and `System.Threading.Timer`) are built without threads: the runtime is then not made thread-safe and has no thread for finalizers.

### Thread static fields and `ThreadLocal<T>`

**Thread static fields and `ThreadLocal<T>`** work as in .NET on every target and with every collector. Each thread has its own value of a `[ThreadStatic]` field: a thread that has not written the field reads zero or `null` whatever the initializer says (the initializer runs once, in the static constructor), what such a field refers to lives as long as its thread, and reflection (`FieldInfo.GetValue` / `SetValue`) reads and writes the value of the calling thread. `ThreadLocal<T>` has the value factory, `IsValueCreated`, `Values` (with `trackAllValues`) and `Dispose` of .NET.

- **What it costs.** A program with such fields is built with `IL2X_THREAD_STATICS`: every thread that touches one gets one block of memory for all of them, and reading a field is one check and an addition more than reading an ordinary static field. A program without such fields has none of it, and the fields work in a program without threads too.
- **A `ThreadLocal<T>` that is dropped without `Dispose`** lets go of its values when its finalizer has run, as in .NET, so a program that uses `ThreadLocal<T>` is one with finalizers (see above).
- **A thread that native code started** and that called into the program keeps its thread static fields, its `ThreadLocal<T>` values and its `Thread` object until the program ends, also after the thread has ended, unless the native code says that the thread ends (`il2x_thread_detach`, see [Threads that native code starts](#threads-that-native-code-starts)). `Thread.CurrentThread` on such a thread is a `Thread` of its own, a background thread as in .NET.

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

### `Interlocked`

`System.Threading.Interlocked` works as in .NET, with these differences:

- **A variable of 2 bytes has to lie at an even address** for `Exchange` and `CompareExchange` (`short`, `ushort`, and through the generic forms `char` and an enum of that size). Every variable does, unless code reaches one through a pointer into memory it laid out itself, such as a structure packed by hand (`[StructLayout(Pack = 1)]`). A variable at an odd address is refused with `NotSupportedException`, a rule .NET does not have: not every processor can exchange such a variable in one step, and the rule is the same on every target.
- **A variable of 4 or 8 bytes at an address that is not a multiple of its size** (a field of a structure with `Pack = 1`) is changed under one lock of the process on every processor but x86 and x64, which change such a variable in one step: ARM64 and RISC-V have no instruction for it, and RISC-V ends the program on one. The methods of `Interlocked` see each other's changes whole there; a plain read on another thread can see such a variable half written, as it can in .NET on those processors.
- **The generic `Exchange<T>` and `CompareExchange<T>`** take reference types and value types of 1, 2, 4 or 8 bytes without references, and throw `NotSupportedException` for a value type that holds references or has another size. They do not check what else .NET rejects: other value types of these sizes (structures, `Nullable<T>`) are exchanged as their bits.
- **`MemoryBarrierProcessWide`** is the barrier of the calling thread only: the runtime has no way of interrupting the other threads. Code that pairs it with plain reads on other threads, instead of volatile ones, is not safe here.

### Thread emulation on asm.js

asm.js has no pthreads, so IL2X runs managed threads as **logical threads** on the one OS thread.

**When it is on.** There is no flag. The C emitter turns it on when the target is `asmjs` and the program can reach `Thread.Start`, which includes the ThreadPool, `Task`, `async` methods and `System.Threading.Timer`. A program that never starts a thread is emitted and run as before. Only asm.js does this; WASM uses real pthreads.

**What it is.**

- The build defines `IL2X_THREADS` and `IL2X_THREAD_EMULATION`, and **every** managed method is emitted as a resumable function: its locals live in a frame on the logical thread's own frame stack (1 MiB, or the size given to the `Thread` constructor), memory from `stackalloc` lies behind that frame on the same stack, and it can return to a scheduler in the middle and continue later at the same place.
- A method that calls another one returns to a loop (`il2x_emulation_drive` in `il2x_resumable.c`) that runs the callee, so the JS stack stays flat however deep the managed calls go.
- A thread gives the others a turn where it would block: `Thread.Sleep`, `Yield`, `Join`, `Monitor.Enter` / `Wait`, wait handles and semaphores, and a static constructor that another thread is running. A loop that does none of these still steps aside, at every 64th back-edge or volatile read, for a thread whose sleep is over, for one that is ready, and for the main thread after it yielded, however many threads are in such loops.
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

## Exceptions

On the C target exceptions are C `setjmp` / `longjmp`: the stack is unwound handler by handler, in one pass. .NET looks for the handler first and unwinds afterwards. The LLVM target gives its exceptions to the unwinder of Windows, which works in the two passes of .NET: filters run on it as they do in .NET, and the rest of this list holds on it too. What differs on it is under [Exceptions on the LLVM target](#exceptions-on-the-llvm-target). What follows from the one pass:

- **On the C target a filter (`catch ... when`) runs after the `finally` blocks between the throw and its handler.** In .NET, and on the LLVM target, the filters of all handlers on the stack run before anything is unwound.
- **An exception that nothing catches** is reported on the standard error stream (`Unhandled exception. <type>: <message>`) and ends the program with exit code 255. The `finally` blocks on the way have run by then, before the report; .NET prints the report first. .NET on Windows ends with the exit code `0xE0434352`.
- **No stack trace.** `Exception.StackTrace` is `null`, the report of an unhandled exception has none, and `System.Diagnostics.StackTrace` and `StackFrame` do not exist.
- **No managed code runs for an unhandled exception or at exit**: the events of `AppDomain` are never raised, see [The application domain](#the-application-domain).
- **An exception that leaves a method native code called** ends the program, see [Native calls and the garbage collector](#native-calls-and-the-garbage-collector).
- **An exception that leaves a finalizer** ends the program like any unhandled one, as in .NET.
- **On asm.js a method calls `setjmp` once each time it is called**, not once for each `try` block it enters. What the program does is the same; why, and what it costs, is under [asm.js](DOCS.md#asmjs) in `DOCS.md`.

### When a class is initialized

A class with a static constructor written out runs it exactly where .NET does: at the first access to one of its static fields, the first call of one of its static methods or constructors, and not before. That holds everywhere, loops included.

A class whose static fields have initializers and that has no static constructor of its own (the C# compiler marks it `beforefieldinit`) may, by the rules of .NET, be initialized at any time before the first access to one of its static fields. .NET and IL2X both do it at that first access, with one exception in IL2X, on every target, unless the program is built with `--no-optimize`:

- **A loop that reaches a static field of such a class on every round initializes the class in front of the loop.** The question whether the class is initialized is asked once, before the first round, and not in each round. The field can be reached in the loop itself or in a method the compiler inlined there. This is what lets a loop that sums into a static field run as fast as one that sums into a local (1.5 -> 0.03 ns a round on the LLVM target and with `clang`, 1.5 -> 0.4 ns with `msvc`; a program with threads on the LLVM target does not gain as long as its loops ask whether a collection waits).
- **What a program can notice.** The initializers run before anything the first round does ahead of the access, and they also run when the loop makes no round, or leaves its first round before it reaches the field. .NET would run them later, or not at all.
- **An initializer that throws** does so in front of the loop then, so a loop that makes no round can throw `TypeInitializationException` where .NET throws nothing. A `try` block around the loop catches the exception as before. A field that is reached inside a `try` block in the loop is not moved out of it: the `catch` in the loop sees the exception in every round, as in .NET.
- **A field that only some rounds reach** (behind an `if`) initializes its class in the round that reaches it, as in .NET.

The test `StaticInitLoops` has both kinds of class in loops, and initializers that throw.

### Static constructors that throw

As in .NET, on every target: a static constructor that ends with an exception has failed for good.

- The access that ran the constructor throws `TypeInitializationException`. Its `InnerException` is the exception of the constructor, and `TypeName` and the message name the type (an empty name in a program published with `--strip-type-names`).
- The constructor is not run again. Every later access that would have run it, on any thread, throws the same exception object, and so does a thread that waited while another one ran the constructor.
- A constructor that fails because the constructor of another type failed carries that type's `TypeInitializationException` as its inner exception. A constructor that catches the exception itself has not failed.
- When nothing catches it, the report on standard error names the `TypeInitializationException` and its message; the inner exception is not printed (.NET prints it too).

The test `StaticConstructorFailure` has these cases, and `StaticConstructorFailureThreads` the threads that wait.

### Exceptions on the LLVM target

A program built with `--target llvm` hands its exceptions to the unwinder of the system. On Windows it throws with `RaiseException` (exception code `0xE0494C58`, the object as its one argument), and the system unwinds the stack with the tables Clang writes for `__try` of C (structured exception handling). On Linux and macOS it throws with `_Unwind_RaiseException`, the unwinder C++ uses there, with an exception class of its own (`IL2XCLR` followed by a zero byte), and the tables of its functions are read by a function of the runtime of IL2X. A `try` block costs nothing until an exception is thrown in it. What a throw costs, against the C target, is under [LLVM target options](DOCS.md#llvm-target-options) in `DOCS.md`.

Unlike the C target, and like .NET:

- **A filter (`catch ... when`) runs before the `finally` blocks between the throw and its handler.** The system first asks the handlers on the stack, from the throw outwards, whether they take the exception, and a filter runs then: the methods between the throw and the filter are still on the stack, with their `finally` blocks not run and their locks still held. Only when a handler has taken the exception do the `finally` blocks run, and then the handler. A filter that answers no has run all the same, before those `finally` blocks. An exception that leaves a filter is dropped, and the filter counts as a no. A program whose output shows the order prints something else on the two targets (the test `ExceptionEdges`).

Like the C target:

- **An exception that nothing catches** is reported when its `finally` blocks have run, and the program ends with exit code 255. The same goes for one that leaves a thread, a finalizer or a method native code called.
- **A `finally` block that throws while an exception unwinds the stack** replaces that exception with its own, as in .NET.

What is different:

- **On Windows a debugger sees every throw** as a first-chance exception with the code above, before any handler has run, and so does a vectored exception handler that native code of the process has registered (`AddVectoredExceptionHandler`).
- **An exception of the system** (an access violation, a stack overflow) is no exception of the program on any target, and no `catch` takes it. On this target Windows looks through the handlers of the program for it and finds none; when native code further up the stack takes it, the `finally` blocks of the program in between run. On Linux such a fault is a signal, which no unwinder carries, and the program ends as on the C target.
- **On Linux an exception of another language that passes through the program** (a C++ exception thrown by native code the program called, caught by native code that called the program) is taken by no `catch` of the program, and its `finally` blocks run as it passes. The other way round, C++ code that catches everything (`catch (...)`) takes an exception of the program that reaches it.

## Native code

How P/Invoke methods are bound, and the options for it, is in [Direct P/Invoke](DOCS.md#direct-pinvoke) of `DOCS.md`, with the differences from .NET Native AOT in how the options match libraries and functions. On the hosted targets nothing can be loaded when the program runs: a P/Invoke method that is not direct throws `DllNotFoundException`.

### `[LibraryImport]`

`[LibraryImport]` methods are supported. Their marshalling is written as C# code by the LibraryImport source generator of the .NET SDK when the program is compiled to IL; what IL2X compiles is that code and an inner `[DllImport]` method whose arguments need no conversion. So a `[LibraryImport]` method is looked up or bound like any other P/Invoke method, and [direct P/Invoke](DOCS.md#direct-pinvoke) applies to it by the name of its library.

What the generated code needs is in the core library of IL2X:

| Part | Types |
|------|-------|
| Declarations | `LibraryImportAttribute`, `StringMarshalling`, and in `System.Runtime.InteropServices.Marshalling`: `MarshalUsingAttribute`, `NativeMarshallingAttribute`, `CustomMarshallerAttribute`, `MarshalMode`, `ContiguousCollectionMarshallerAttribute` |
| Strings | `Utf16StringMarshaller` (`StringMarshalling.Utf16`, `UnmanagedType.LPWStr`), `Utf8StringMarshaller` (`StringMarshalling.Utf8`, `UnmanagedType.LPUTF8Str`), `AnsiStringMarshaller` (`UnmanagedType.LPStr`), `BStrStringMarshaller` (`UnmanagedType.BStr`) |
| Arrays and spans | `ArrayMarshaller<T, TUnmanagedElement>`, `PointerArrayMarshaller<T, TUnmanagedElement>`, `SpanMarshaller<T, TUnmanagedElement>`, `ReadOnlySpanMarshaller<T, TUnmanagedElement>`. Elements that are the same in native code are pinned and passed without a copy; others (`bool`, strings, elements with a marshaller) are converted one by one. |
| Handles | `SafeHandleMarshaller<T>` (a `SafeHandle` as an argument, a `ref` / `out` argument or the result) and `Marshal.InitHandle` |
| Calling conventions | `CallConvCdecl`, `CallConvStdcall`, `CallConvThiscall`, `CallConvFastcall`, `CallConvMemberFunction`, `CallConvSuppressGCTransition`. `[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]` on a P/Invoke method that names no convention itself decides its convention, as in .NET. `CallConvMemberFunction` is accepted and changes nothing; `CallConvSuppressGCTransition` and `[SuppressGCTransition]` leave out what is done around a native call for the garbage collector, see below. |

`SetLastError = true` (`Marshal.GetLastPInvokeError()`), `bool` and `char` arguments, `in` / `ref` / `out` arguments, function pointers and delegates as callbacks, and marshallers a program writes itself (`[CustomMarshaller]`, named with `[MarshalUsing]` or `[NativeMarshalling]`, with or without state) work as in .NET.

### Native calls and the garbage collector

**Native calls and the garbage collector** work together as in .NET. A thread leaves the program for the time of a P/Invoke call, of a call through an unmanaged function pointer (`delegate* unmanaged`) and of a call of a delegate that `Marshal.GetDelegateForFunctionPointer` made: a collection that another thread starts does not wait for the native function to return, however long it takes (a message loop, a blocking read, a wait). When native code calls back, through a delegate it was given as a function pointer or through an `[UnmanagedCallersOnly]` method, the thread is back in the program for the time of that call. That also holds for a call that arrives on a thread native code started itself; the thread is made known to the collector by its first call.

- **`[SuppressGCTransition]`** on a P/Invoke method, and `CallConvSuppressGCTransition` in the convention of a function pointer, leave the two steps out. As in .NET that is for short functions that neither wait nor call back: a collection has to wait until such a function returns.
- **What it costs.** Only PortableGC in a program that can start threads does anything around a call into native code; with BoehmGC, with `--gc none` and in a program without threads such a call is a plain C call. A call from native code costs two small calls of the runtime everywhere.
- **An exception that leaves a method native code called** ends the program as an unhandled exception (the report on standard error, exit code 255), as in .NET Native AOT and in .NET on Linux and macOS. It does not reach a `catch` or `finally` of the code that made the native call: C has nothing to unwind the native functions in between with. Deviation from .NET with its JIT on Windows, which passes the exception on through native functions the system can unwind. Catch inside the method what the caller should not die of.
- **A thread that native code started** keeps a small record in PortableGC until the program ends, also after the thread has ended. The same goes for its thread static fields, its `ThreadLocal<T>` values and its `Thread` object, with every collector. Nothing tells the runtime that such a thread has ended, unless the native code does, see [Threads that native code starts](#threads-that-native-code-starts).

### Differences in marshalling

Deviations from .NET:

- **`AnsiStringMarshaller` writes and reads UTF-8** on every system, like `CharSet.Ansi` and `Marshal.PtrToStringAnsi` in IL2X. .NET uses the ANSI code page of the system on Windows.
- **`ComVariantMarshaller`** is not part of the core library. A program that uses it is compiled with a warning and throws `NotSupportedException` where it reaches it. `ComInterfaceMarshaller<T>` and `UniqueComInterfaceMarshaller<T>` are there, with `ComWrappers` and `StrategyBasedComWrappers`, the classes under them: see [COM objects](#com-objects).

Memory the marshallers hand over or take over (a string or an array as the result, `ref` and `out` arguments) is allocated and released as in .NET, see [Memory that crosses to native code](#memory-that-crosses-to-native-code).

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

## Reflection

A compiled program contains only the types and methods it can reach. Reflection that looks things up when the program runs finds what is there: what the program uses in a way that needs a description, and what it was published with (`--reflect`). For anything else it answers as for something that does not exist (`null`, an empty list) or throws `NotSupportedException` with a message that names the `--reflect` value to publish with. Which calls keep what, what that costs, and how names are written is in [Reflection and program size](DOCS.md#reflection-and-program-size) of `DOCS.md`. The differences from .NET that remain for things that are there:

### Objects made without a constructor

- `RuntimeHelpers.GetUninitializedObject` and `FormatterServices.GetUninitializedObject` do not run the static constructor of a type that is only known at run time; it runs when the program first uses a static member of the type or constructs an object of it.
- Of `FormatterServices` only `GetUninitializedObject` and `GetSafeUninitializedObject` exist.

### Generic types and methods

A generic type without type arguments (`typeof(List<>)`, or what `GetGenericTypeDefinition()` returns) is only a name in a published program: it can be compared, asked what kind of type it is and used with `MakeGenericType`, but it has no base type, interfaces or members, nothing is assignable to it, and `GetGenericArguments()` throws `NotSupportedException` for it because type parameters have no `Type` objects. Naming one costs about 0.1 KB.

- A type lists its generic methods only in a program that calls `MakeGenericMethod`. Generic methods without code (abstract ones and those of interfaces) and generic methods with by-ref, pointer or `ref struct` parameters are never listed.
- A generic method without type arguments (what `GetMethod` returns) tells its name, its attributes, its parameters with their names and default values, and whether it is static or public. Type parameters have no `Type` objects: `GetGenericArguments()` throws `NotSupportedException` for it, and so do `ReturnType` and `ParameterInfo.ParameterType` where a type parameter is part of the type (`T`, `List<T>`, `T[]`). `ToString()` shows `?` in those places. The method `MakeGenericMethod` returns answers all of these.
- Whether the type arguments are ones the constraints of the method allow is not checked, neither for a named instantiation nor by `MakeGenericMethod`.
- A delegate that is made of an instantiation of a generic method does not tell its method (`Delegate.Method` throws `NotSupportedException`), as before.

### Arrays

- `Array.CreateInstance` with lower bounds other than 0 throws `PlatformNotSupportedException`.
- `MakeArrayType(1)` returns `T[]` where .NET returns the type of a one-dimensional array that can have a lower bound (`T[*]`).

### Types by name

- The names of the assemblies of the .NET base class library (`System.Private.CoreLib`, `mscorlib`, `System.Runtime`, ...) all mean the core library.
- An assembly that is named with a type argument has to be part of the program, but type arguments are compared by their names alone, whatever assembly defines them.
- Without regard to case (`ignoreCase`), only the letters A to Z are compared that way.
- Pointer and by-reference types (`System.Int32*`, `System.Int32&`) are never found.
- Where `Type.GetType` is called through a delegate, the calling assembly is not known and a name without an assembly is looked for in every assembly.
- A program published with `--strip-type-names` finds no type by name.

### `TypeDescriptor`

`TypeDescriptor.GetProperties`, `GetEvents` and `GetAttributes` (`System.ComponentModel`) find the properties, events and attributes of reflectable types; for any other type they answer with an empty list where .NET lists its members.

- A list of attributes (`AttributeCollection`, `MemberDescriptor.Attributes`) that is asked for an attribute type it has no attribute of answers with the default attribute of that type only for `BrowsableAttribute`, `ReadOnlyAttribute`, `DisplayNameAttribute`, `DescriptionAttribute`, `CategoryAttribute`, `DesignOnlyAttribute`, `LocalizableAttribute`, `DesignerSerializationVisibilityAttribute` and `TypeConverterAttribute`, and with `null` for any other type. .NET finds the static field `Default` of every attribute class by reflection.
- The converter a property names with `[TypeConverter]` is only used when the converter class is reflectable; otherwise the property has the converter of its type.
- `TypeDescriptor.GetEvents` also lists the events of types that are not public, and `TypeDescriptor.GetAttributes` leaves out the attributes of the interfaces of a type.
- There are no editors (`PropertyDescriptor.GetEditor` returns `null`), type description providers, extender properties, default properties and events, components and sites.

### The application domain

`AppDomain.CurrentDomain` is there for programs and libraries that ask it where the program is and what it is made of. A compiled program is one executable, which makes these the deviations from .NET:

- `GetAssemblies()` returns every assembly the program was compiled from, the core library first. In .NET the list grows while assemblies are loaded; here it is complete from the start and never changes. An assembly that is only part of the program because it was named with `--reflect` is listed as well.
- The events take handlers, but none of them is ever raised:
  - `UnhandledException` and `FirstChanceException`: an exception that nothing catches is reported by the runtime on the standard error stream and ends the program with exit code 255, without running managed code.
  - `ProcessExit` and `DomainUnload`: no managed code runs after `Main` returns.
  - `AssemblyLoad`, `AssemblyResolve`, `TypeResolve` and `ResourceResolve`: nothing is loaded or looked for outside the program at run time.
- `GetData` returns what `SetData` or `AppContext.SetData` stored and `null` for every other name: the runtime has no settings of its own.
- `ExecuteAssembly`, `CreateInstance` and the methods like it, the principal methods and the monitoring counters do not exist. `CreateDomain` and `Unload` throw as they do in .NET.

A program that does not use `AppDomain` carries nothing of it. The list of assemblies is the table `Assembly.Load` and `Assembly.GetEntryAssembly` read.

## Sockets

Errors are those of Windows on every system, as their numbers are in .NET. One case is told apart by the runtime and not by the system: joining or leaving a multicast group with an address that is no group (`224.0.0.0` to `239.255.255.255`) is `AddressNotAvailable` everywhere, where .NET on Linux says `InvalidArgument`. On macOS, interface 0 as the multicast interface of an IPv6 socket is accepted and changes nothing: the system has no number for "the interface it chooses", which is what 0 means on Windows and Linux, so a socket that was given an interface before keeps it.

On Linux and macOS a program raises its limit of open files and sockets to the most the system allows it when it starts, as .NET does (the limit a program is started with is 256 on macOS for one a service starts, 1024 on Linux; on macOS it is raised to 10240 at most). A process the program starts gets the raised limit.

## Program arguments

`Main(string[] args)` gets the arguments the program was started with, and `Environment.GetCommandLineArgs()` gets the program as element 0 and the same arguments after it, as in .NET. On Windows the arguments are read as UTF-16 (the entry point of the generated C is `wmain`), so every character arrives; on the hosted targets they are UTF-8.

Element 0 is the program as the system names it to the entry point of C:

| Target | Element 0 |
|--------|-----------|
| `msvc`, `clang` on Windows | The program the way it was written on the command line (`App`, `bin\App.exe`, or a full path when the program that started it gave one), as in .NET Native AOT. |
| `wasm` under Node | The path of the `.js` file of the program, with `/` between its parts. |
| `asmjs` in a page | What the page set as `Module.thisProgram` before it loaded the program; the page of `il2x test` sets the file name of the script (`App.js`). `./this.program` when the page set nothing. |
| `nacl`, `pnacl` under `sel_ldr` | `NaClMain`, whatever the `.nexe` is called. |

Deviations from .NET:

- **Started with `dotnet App.dll`, .NET gives the path of `App.dll`** as element 0. A program published with .NET Native AOT gives what IL2X gives.
- **Under `sel_ldr` on Windows, characters outside ASCII are lost** before the program gets them: `sel_ldr` reads its own arguments in the code page of the system.

## Programs built with `--jit`

A program of the LLVM target that was published with `--jit` (the files and the environment variables are in `DOCS.md`, "The package of `--jit`") has no code of its own in its executable. Its code is what LLVM compiles from the IR next to the executable, on the PC and for the processor of that PC, kept in a cache.

- **The program runs that code or does not run.** There is no second copy to fall back on. A start that cannot get the code (a file of the package is missing when the code has to be made, the compile step fails, the processor is below the `--simd` level of the build, the cache folder cannot be used, the code cannot be placed) prints one line on standard error and ends with exit code 125, before `Main`, before the collector and before any static constructor. Nothing is written to standard output. A program that has to start under all conditions is published without `--jit`.
- **A start that finds no code waits for it.** The first start on a PC, the first after the program was built again or the cache was emptied, and every start of a process that runs elevated or as a service run the compile step (`il2x-jit.exe`, a process of its own) and wait: a tenth of a second for a small program, about 9 seconds for a web server with a 2 MB executable. Nothing of the program runs until then. Later starts take about a millisecond more than a build without the option for a small program, a few for a large one.
- **What a program can notice besides that.** It is the same program as a build without the option: the same IL, the same runtime, the same `--simd` level for `IsSupported` and the sizes of `Vector<T>`, which are fixed when the program is built and do not follow the processor. It is compiled by the same LLVM with other instructions, so what differs is what differs between two builds for two processor levels: the speed, and the bits of floating-point results where LLVM may choose the instruction (a multiplication and an addition are never contracted into one operation, so ordinary arithmetic is the same). Exceptions, threads, thread static fields, the collector and calls of native code work the same way. The C library, its heap and its streams are those of the executable.
- **Exit code 125 belongs to the loader.** A program that returns 125 from `Main` cannot be told from one that did not start by its exit code alone; the line on standard error (`<Program>: cannot start: ...`) is only written by the loader.

## Programs of the Java target

A program of `--target java` is class files that a JVM runs. The target is a subset of IL2X on purpose: it has no unsafe code and no native code, its core library is its own and smaller, and where the JVM already has something (strings, the collector, the checks), the program uses that and does not bring its own. The target is under construction, and this section says what holds for the part that is there.

- **`System.Object` is `java.lang.Object` and `System.String` is `java.lang.String`.** A string of the program is a Java string, with the same UTF-16 units, a half of a character pair without its other half included. `System.Exception` is a `java.lang.RuntimeException`. An object of any other class is an object of a class of the jar, under the name of its .NET type (`Namespace/Type`, a nested type as `Outer$Inner`).
- **A value of a struct is an object of the JVM, and a program cannot tell.** The JVM has no value types, so every variable, field and array element of a struct type has an object of its own, and assigning a struct copies the fields from one object into the other. What a struct does in .NET it does here: a copy is a copy, `default` is all zero, an array of structs has a value in every element. What differs is the cost: a struct variable is an allocation, and an array of structs holds one object for each element. A boxed number or enum is an object of a class of the jar (`System.Int32`), not of `java.lang.Integer`.
- **A reference (`ref`, `out`, `in`, a `ref` local, a `ref` return) is an object too** where it is handed on or kept: a small object that reads and writes the variable, the field or the array element. A variable whose address is handed on lives in such an object for the whole method. Two references cannot be compared (`Unsafe.AreSame`): that is not compiled yet.
- **A span is a part of an array** (`Span<T>`, `ReadOnlySpan<T>`): the array, where the part begins and its length. So a span over one variable (`new Span<T>(ref value)`, `new ReadOnlySpan<T>(in value)`) is a span over a copy of the value, and writing through it does not change the variable. A string converted to a `ReadOnlySpan<char>` (`AsSpan`, the implicit conversion) is a copy of its characters. There is no span over memory that is no array: `Span<T> s = stackalloc T[n]` is a span over a new array, and so is a `ReadOnlySpan<byte>` of constants; `Memory<T>.Pin` of an array or a string throws NotSupportedException, since memory has no address. `string.GetHashCode(ReadOnlySpan<char>)` is the hash code Java gives a string of those characters.
- **An array of more than one dimension (`T[,]`, `T[,,]`, ...) is one object with all its elements in one array of the JVM**, the last index varying fastest, and the lengths of its dimensions. It does what such an array does in .NET: creation with lengths or an initializer, elements of every type (structs included), `ref` to an element, `foreach`, `Length`, `Rank`, `GetLength`, `GetUpperBound`, `GetValue` and `SetValue`, `Clone`, `Array.Copy`, `Array.Clear`, `Buffer.BlockCopy`, casts and `is`, `typeof` and `GetType()`, and the exceptions (IndexOutOfRangeException, RankException, OverflowException for a negative length, OutOfMemoryException for too many elements). Every dimension starts at 0. What [`GetType()` of some arrays](#programs-of-the-java-target) says below holds for these arrays too: a `uint[,]` can say that it is a `System.Int32[,]`. A pointer to its elements (`fixed`) is unsafe code.
- **`Array.GetValue` gives an element of an array of an enum, or of an unsigned integer type, as a number of the signed integer type of its size**, for the reason `GetType()` names another array type: such an array is the array of that integer type to the JVM. An element of a `Nullable<T>[]` is returned as a `Nullable<T>`, where .NET returns a `T` or null, and `SetValue` stores no `T` there (InvalidCastException); `SetValue(null, ...)` on an array of structs stores the default value, as in .NET. `Array.Copy` between arrays of classes copies as in .NET (InvalidCastException at the first element that is not of the class of the destination, ArrayTypeMismatchException for classes that have nothing to do with each other); between arrays of different primitive types it throws ArrayTypeMismatchException, where .NET widens (`int[]` to `long[]`), and it does not box or unbox between an array of numbers and an `object[]`. `Array.ConstrainedCopy` takes nothing back when it stops at an element.
- **`Object.MemberwiseClone`** copies the fields, as in .NET, and a field of a struct type gets a value of its own. It is the `clone` of Java.
- **`ToString()` of an object whose class does not override it** is the full name of its type, as in .NET. `GetHashCode()` of such an object is the identity hash code of the JVM.
- **Code the target does not compile throws when it is reached.** The compiler warns for each such method when the program is published ([DOCS.md](DOCS.md#java-target-options)), and the method then throws `NotSupportedException` or the `java.lang.UnsupportedOperationException` of Java, with the text of the warning. Everything else of the program runs. Unsafe code is always of that kind: pointers, `stackalloc` outside a span, `sizeof` of a type whose size the compiler does not know, references used as numbers, and a call of a member of .NET that only works on memory: the members of `Unsafe`, `NativeMemory` and `Marshal`, those of `MemoryMarshal` that make a span or a reference of something else (`AsBytes`, `Cast`, `CreateSpan`, `GetReference`, `Read`, `Write`), `GetPinnableReference` of a span or a string, and `CollectionsMarshal.GetValueRefOrNullRef`, since a reference of this target is never null. Four of them are safe and work: `Unsafe.As<T>(object)`, which is a cast that is checked here (InvalidCastException where .NET would go on with an object of the wrong class), `Unsafe.Unbox<T>`, which is the reference to the value in a box that the `unbox` instruction gives, `Unsafe.SkipInit`, and the members of `Marshal` that convert between exceptions and HRESULT codes.
- **`nint` and `nuint` have 64 bits** on every JVM, and `IntPtr.Size` is 8. A reference is no number: it cannot be converted to one or compared by its address.
- **The collector is the one of the JVM.** Objects can move, nothing of [Garbage collection](#garbage-collection) above holds, and the program has no option for it.
- **Nothing checks the processor at launch**: a jar runs on every processor the JVM runs on.
- **The checks are those of the JVM, and a handler of the program sees the .NET exception.** A null reference, an index outside an array, a cast that fails, a division of integers by zero, an array of negative length and an object stored into an array of another type are found by the JVM, which throws its own exception. Where a `catch` of the program looks at it, it is the .NET exception: `NullReferenceException`, `IndexOutOfRangeException`, `InvalidCastException`, `DivideByZeroException`, `OverflowException`, `ArrayTypeMismatchException`, and `OutOfMemoryException` for `java.lang.OutOfMemoryError`. Every other exception of Java (a `java.lang.Exception`) is a `SystemException` whose message is the name of the Java class and its message. No option removes a check.
- **An error of the JVM that is no exception to .NET is caught by no handler of the program**: a stack overflow (`java.lang.StackOverflowError`), a class that does not load. Its `finally` blocks run, and it ends the program as an unhandled exception. .NET ends the process at a stack overflow without running anything.
- **A filter (`catch ... when`) runs after the `finally` blocks between the throw and its `try` block**, as on the C target and not as in .NET ([Exceptions](#exceptions)). An exception thrown in a filter is the answer no, as in .NET.
- **`int.MinValue / -1` and `int.MinValue % -1` throw OverflowException** (and the same for `long`), as in .NET, and so does checked arithmetic (`checked`). The JVM has no instruction for either, so these are calls of the core library; a division by a constant other than -1 is the instruction of the JVM.
- **A floating point number converted to an integer type that cannot hold it** becomes the nearest value of the type (of `int` for the types smaller than `int`, whose low bits are then taken), and 0 for NaN, which is what .NET makes of it.
- **A class is initialized when the JVM initializes its Java class**: before the first use of a static field, the first call of one of its static methods or its first object. Those are the moments .NET names for a class with a static constructor of its own, and within what it allows for one without ([When a class is initialized](#when-a-class-is-initialized)). **A base class is initialized before a class derived from it**, when the derived class is: .NET initializes the base class only when something of it is used, which for an object is the moment its constructor calls the one of the base class. A program sees that in the order of what its static constructors do. **The static constructor of a struct runs when the first value of the struct is made**, and that includes the value a local variable, a field or an array element of the struct type has from its start, where .NET runs it only when a constructor or a static member of the struct is used: a method with a local variable of the struct runs it when the method is entered. A static constructor that throws gives TypeInitializationException with the exception as its inner one, at the first use of the class and at every later one, as in .NET.
- **A delegate** is an object with its target and a small object of the jar that calls its method. Delegates over the same method and target are equal, `Delegate.Combine` and `Remove` work as in .NET, and so do lambdas and closures. `Delegate.Method`, `DynamicInvoke` and delegates made at run time (`Delegate.CreateDelegate`, `MethodInfo.CreateDelegate`) are there on the terms of [Reflection](#reflection). `BeginInvoke` and `EndInvoke` are not there, and a function pointer (`delegate*`) is unsafe code, as is one made of a delegate (`Marshal.GetFunctionPointerForDelegate`).
- **Reflection is what [Reflection](#reflection) above says it is on every target**, on the same terms: a type has its members when the program was published with it as reflectable (`--reflect`) or uses it in a way that needs them, and for anything else the answer is that of something that does not exist, or NotSupportedException with the `--reflect` value to publish with. That covers `typeof`, `GetType()`, the names, base type, interfaces and generic arguments of a type, `IsAssignableFrom`, the fields, properties, methods, constructors and events of a type with `Invoke`, `GetValue` and `SetValue`, attributes, parameters and their default values, `Activator.CreateInstance`, `MakeGenericType`, `MakeGenericMethod`, `MakeArrayType`, `Array.CreateInstance`, `Type.GetType(string)`, `Assembly`, `AppDomain`, `RuntimeHelpers.GetUninitializedObject` and `RunClassConstructor`, `Delegate.Method`, and what is built on them (`TypeDescriptor`, the type converters, `BindingList<T>`, `DefaultValueAttribute`, `System.Text.Json` with a generated context). A member is called through code that was written into the jar when the program was published, not through the reflection of Java. What differs from the other targets:
  - **An assembly has no manifest resources**: `GetManifestResourceNames()` is empty and `GetManifestResourceStream` returns null. The target has no `--embed-resources`.
  - **The handle of a field or of a method is not compiled yet** (`ldtoken` of a member, which C# writes for an expression tree and for some generated code; `FieldInfo.GetFieldFromHandle`, `MethodBase.GetMethodFromHandle`). `Type.TypeHandle` and `Type.GetTypeFromHandle` work.
  - **`RuntimeHelpers.GetUninitializedObject` runs the static constructor of the type**, as in .NET and not as [Objects made without a constructor](#objects-made-without-a-constructor) says of the other targets: the JVM initializes a class before it makes the first object of it.
  - **`AppContext.BaseDirectory` and `AppDomain.BaseDirectory` are the directory of the jar** (the first entry of the class path of the JVM).
  - `Enum.ToObject`, `Enum.Parse(Type, ...)` and `Enum.TryParse(Type, ...)` make a value of an enum the program names somewhere (`typeof`) or boxes a value of; for any other enum they throw NotSupportedException.
  - `FullName` of a generic type names its arguments without their assemblies (`System.Collections.Generic.List`1[System.Int32]`), as on the other targets.
  - What [`Array.GetValue`](#programs-of-the-java-target) gives for an array of an enum holds for reflection too: a value read from such an array is a number.
- **`GetType()` of some arrays names another array type**, because the JVM has one class for both. An array of an unsigned integer type and the array of the signed type of its size are one class (`uint[]` and `int[]`), and so are an array of an enum and the array of its integer type, and an array of an interface that arrays implement (`IEnumerable<T>[]`, `IList<T>[]`) and `object[]`. For each such class one type of the program answers for all its arrays, so a `uint[]` can say that it is a `System.Int32[]`. A cast or an `is` test from `object[]` to an array of such an interface succeeds, where .NET refuses it. An object of a class of Java that is no type of the program (something a method of Java returned) has a `Type` with the name of the Java class.
- **`Equals` and `GetHashCode` of a struct that overrides neither** compare and combine the fields one by one, with `Equals` of each field, which is what .NET gives. The number `GetHashCode` returns is another one than in .NET.
- **A `float` or `double` as text** (`ToString()`, concatenation, `Console.WriteLine`) is the shortest digits that read back as the same number, in the form .NET writes them ("1E+15", "1.5E-05", "-0", "NaN"). The digits are those of the JVM, and a JVM before Java 19 finds a digit more than needed for some numbers; the program then prints that digit.
- **Numbers, dates and the other values of the library are formatted and parsed by the code the other targets have** (`ToString("X")`, `{0:D3}`, `{0:N2}`, custom formats, `Parse` and `TryParse` with `NumberStyles`), with the results of .NET. The functions of `Math` and `MathF` are those of `java.lang.StrictMath`, which gives the same bits on every JVM; a result can differ from .NET's in the last bit. `Vector2`, `Vector3`, `Vector4`, `Quaternion` and the matrices are plain code, and their methods that read or write through an address are left out, as are `Vector<T>` and the vector types of `System.Runtime.Intrinsics` so far.
- **Text encodings are ASCII, Latin-1, UTF-8, UTF-16 and UTF-32**, and a program cannot derive an encoding of its own: what an encoding implements works on parts of arrays and is internal to the library.
- **Files and directories go through `java.io`** (`File`, `Directory`, `FileInfo`, `DirectoryInfo`, `FileStream`, `StreamReader`, `StreamWriter`, `Path`). Java knows one time of a file, the one it was last written at: `GetCreationTime`, `GetLastAccessTime` and `GetLastWriteTime` all give that one, and none can be set. Of the attributes only `ReadOnly`, `Hidden`, `Directory` and `Normal` are known, and they cannot be changed. There are no links. **The current directory is kept by the core library**: Java cannot change the one of the process, so `Environment.CurrentDirectory` and `Directory.SetCurrentDirectory` change where the relative paths of the program start and nothing a program started from it sees.
- **Sockets are channels of Java** (`java.nio.channels`): `Socket`, `TcpClient`, `TcpListener`, `UdpClient`, `NetworkStream`, `Dns` and `NetworkInterface` are there, with the synchronous and the asynchronous calls, time limits, `Poll`, `Select`, multicast and both versions of the internet protocol, and on top of them the HTTP classes the other targets have (`HttpClient`, `HttpListener`, the WebSocket classes, the web server of `Microsoft.AspNetCore`). An error is the `SocketError` of .NET, as [Sockets](#sockets) says for every system: the library tells it from the exception of Java, by its class and, where the class says too little, by its message. What differs from a socket of the other targets:
  - **`Socket.Handle` is a number of the socket in this program** (1 for the first), not a handle of the system: the JVM does not show the socket it has.
  - **A socket for IPv6 takes IPv4 too in the system, and Java has no option against it.** The library gives `DualMode` and `IPv6Only` their meaning itself: a socket for IPv6 alone refuses an IPv4 address it is to connect or send to (NetworkUnreachable), drops datagrams that came over IPv4, and a listener for IPv6 alone closes a connection that came over IPv4 before the program sees it. Two things show. The client of such a connection was connected for a moment, where .NET refuses it (ConnectionRefused). And a listener for all addresses of IPv6 and one for all addresses of IPv4 cannot have the same port: the second gets AddressAlreadyInUse, with or without `IPv6Only`.
  - **A stream socket that is bound is one that listens**, since Java has no socket that is bound first and told to listen later: a client that connects between `Bind` and `Listen` is connected, where .NET refuses it. The length `Listen` names for the queue of waiting connections is not used; the queue is as long as the system allows.
  - **Some options have no option of Java and are only kept**: `Ttl`, `DontFragment`, `ExclusiveAddressUse` and `SocketOptionName.DontRoute` give back what the program set (`Ttl` is 128 on Windows and 64 elsewhere until then) and change nothing. The time limits (`ReceiveTimeout`, `SendTimeout`) are kept by the library and hold. `IOControl` is as on the other targets.
  - **A datagram that is longer than the buffer it is read into is a `MessageSize` error on every system**, as in .NET on Windows, and `Available` of a datagram socket is the length of the next datagram.
  - **A socket that is closed while another thread waits in a call of it ends that call**: `Interrupted` for `Accept` and a datagram socket, `ConnectionAborted` for a connection, as in .NET on Windows.
  - **A multicast group that is joined without naming an interface is joined on one the library picks** (the first that is up, takes multicast and has an address of the version, loopback last), where the system would ask its routes.
  - **`NetworkInterface` knows what Java knows**: the name and the id of an interface are the name Java has for it (`lo`, `eth0`, `wlan1`, on Windows too), its type is told from that name (loopback, point to point, wireless, Ethernet), its speed is -1, and there are no DNS servers and no gateways. `Dns` asks the resolver of Java, which asks the one of the system.
  - **A JVM of Java 15 or newer is needed for a socket**: an older one has no channel of a connection for IPv4 alone.
  - Nothing of this was run on Linux or macOS so far: the tests of the target run on Windows.
- **TLS is the one of the JVM** (`SslStream` as a client, and with it `https` and `wss` addresses in `HttpClient` and `ClientWebSocket`): the versions and cipher suites the JVM has, **the certificates the JVM trusts (its own list, `cacerts`, not the one of the operating system)**, and the name of the server checked as HTTPS asks. A server whose certificate is not trusted, has expired or is for another name gives an AuthenticationException whose message says which and ends with what Java said. As on the other targets there are no client certificates, no validation callback, and no `AuthenticateAsServer`.
- **`Win32Exception` without an error number has the number 0**: there is no "last error" of a native call to take.
- **`Buffer.BlockCopy`, `ByteLength`, `GetByte` and `SetByte`** work on arrays of the primitive types, element by element, with the bytes in the order .NET has on a little endian processor.
- **There is one culture, the invariant one**, as on every target of IL2X, and a string comparison that asks for the rules of a culture uses the ordinal rules. Upper and lower case of a character are what the JVM says they are.
- **A thread is a thread of the JVM.** `Thread`, the thread pool, `Task`, `async` and `await`, `Parallel`, timers, wait handles, `SemaphoreSlim`, `ReaderWriterLockSlim`, `CancellationToken`, `ThreadLocal<T>`, thread static fields, the concurrent collections and `BlockingCollection<T>` are there and do what they do in .NET. The program ends when `Main` has returned and every foreground thread has ended; a background thread is a daemon thread of Java, so `IsBackground` cannot be changed while the thread runs (PlatformNotSupportedException). A thread cannot be interrupted or aborted, and its priority is only remembered. The thread pool has as many threads as the machine has processors at most (`SetMaxThreads` changes that) and does not add one when all of them wait. An exception no handler takes ends the program whatever thread it is on, as in .NET.
- **`lock` and `Monitor` are the monitor the JVM has for every object**, and a `lock` statement is what `synchronized` is in Java. Two things differ from .NET:
  - **There is no `Monitor.TryEnter`** (PlatformNotSupportedException): the JVM cannot ask for the monitor of an object without waiting for it. `System.Threading.Lock` has `TryEnter` (it is a `ReentrantLock` of Java, and `lock` on a variable of that type uses it), and `SemaphoreSlim`, `Mutex` and the other wait handles wait with a time limit.
  - **A monitor is given back by the method that took it.** `Monitor.Enter` in one method and `Monitor.Exit` in another throws SynchronizationLockException: where the first method returns with the monitor, and where the second exits a monitor it did not take. A `lock` statement, and `Monitor.Enter` and `Monitor.Exit` in the same method, never do either.

  `Monitor.Wait`, `Pulse` and `PulseAll` work as in .NET: a wait says whether it was pulsed or its time ran out, and a pulse wakes the thread that has waited longest. `Monitor.LockContentionCount` is 0.
- **`Interlocked` and `Volatile` work under one lock of the program.** The class files use nothing a JVM got after Java 8, and such a JVM has no way to compare and exchange a variable it is given a reference to. So the operations are atomic to each other and to the reads and writes of fields declared `volatile` (which are volatile fields of the JVM), and they are slower than in .NET: threads that use them wait for each other. A plain write to the same variable by another thread, which no program should rely on in .NET either, can be lost when it falls between the two halves of an operation.
- **A thread static field** (`[ThreadStatic]`) has a value for each thread, as in .NET, and what a thread stored there can be collected when the thread has ended.
- **A finalizer runs when the JVM has found its object dead**, on one thread of the program that runs nothing else, as in .NET. `GC.SuppressFinalize` and `GC.ReRegisterForFinalize` work, an object a finalizer made reachable again stays, and an exception that leaves a finalizer ends the program. Behind it is the finalization of Java (`Object.finalize`), which Java has marked for removal: on a JVM that no longer has it, or that was started with `--finalization=disabled`, no finalizer runs. `GC.WaitForPendingFinalizers` returns when the finalizers of everything the last `GC.Collect()` found have run. Finalizers do not run when the program ends, as in .NET.
- **`GC.Collect()` asks the JVM for a collection and waits until it has found what is dead.** A JVM that was told to ignore such calls (`-XX:+DisableExplicitGC`) does not collect, and the call then returns after two seconds once and at once from then on. The program cannot name generations: every overload collects everything, `GC.MaxGeneration` is 0, and `GC.CollectionCount` counts the collections the program asked for, not those the JVM began itself. `GC.GetTotalMemory` is what the JVM says is in use, `GC.AddMemoryPressure` and `RemoveMemoryPressure` check their argument and do nothing.
- **A weak reference is a weak reference of Java** (`WeakReference`, `WeakReference<T>`, a weak `GCHandle`). One that tracks resurrection (`trackResurrection: true`, `GCHandleType.WeakTrackResurrection`) behaves like one that does not: it is empty from the moment the finalizer of its object is due, also when the finalizer makes the object reachable again. (`Tests/FinalizerWeakReferences` has `ExpectedOutput.java.txt` for that.)
- **A `GCHandle` is a number of a table and never an address.** A pinned handle is a normal one, and `AddrOfPinnedObject` throws PlatformNotSupportedException for a handle that holds an object: an object has no address here.
- **A `ConditionalWeakTable<TKey, TValue>` keeps a value alive as long as the table and the key are, as in .NET, with two differences.** The JVM has no way to say "this value is alive only while that key is": the table holds the value itself and its key weakly, and drops the entry when the key is gone. So **a value that refers to its own key keeps the key alive, and the entry never goes away** while the table is there (.NET frees both). And the entry of a key goes when the finalizer of the key is due: a finalizer does not find its own object in a table, and an object a finalizer made reachable again has lost its values. Entries of dead keys leave their table at its next use and at `GC.Collect()`, which collects again (eight times at most) while that sets values free. (`Tests/ConditionalWeakTableLifetimes` has `ExpectedOutput.java.txt` for that.)
- **`Exception.StackTrace` is null.**
- **The console is written and read as UTF-8**, whatever the encoding of the system is, and what a call writes is written when the call returns. A line ends with `Environment.NewLine`, which is the line end of the system the JVM runs on. `Console.IsInputRedirected`, `IsOutputRedirected` and `IsErrorRedirected` are always true, since Java does not say what its streams are; `ForegroundColor` and `BackgroundColor` keep what the program set and change nothing on the screen. There are no `SetOut`, `SetError` and `SetIn`.
- **The exit code** of the program is what `Main` returns, or `Environment.ExitCode` when `Main` returns nothing; `Environment.Exit` and a `Main` that returns a number end the JVM with it. **The arguments** of the program are those behind the jar on the command line of `java -jar`, and the first element of `Environment.GetCommandLineArgs()` is the class path of the JVM (the jar). **On Windows the `java` launcher gives a program its arguments in the code page of the system**, before any code of the program runs: a character that code page does not have arrives as `?`.
- **What `Environment` and `OperatingSystem` say comes from the JVM**: the system from the properties `os.name` and `os.version` (`OperatingSystem.IsWindows()`, `IsLinux()`, `IsMacOS()`, `Environment.OSVersion`), `ProcessorCount` from `Runtime.availableProcessors`, environment variables from `System.getenv` (they cannot be set). `Environment.Version` is 10.0.0, and `Is64BitProcess` and `Is64BitOperatingSystem` are true whatever the JVM is, as `nint` has 64 bits. `Environment.ProcessId` is read from the name the JVM gives itself (`RuntimeMXBean.getName`), which begins with the number of the process on the JVMs of the tests; it is 0 on a JVM where it does not. `Environment.GetFolderPath` has no call of Java behind it: on Windows a folder is put together of the environment variables of the system (`USERPROFILE`, `APPDATA`, `LOCALAPPDATA`, `ProgramData`, `ProgramFiles`, `SystemRoot`, `PUBLIC`) and the name the folder usually has below them, so a folder the user has moved (documents kept in a cloud folder) is still looked for at its usual place; on every other system the folders are those the other targets have there.
- **The hash functions are the code the other targets have** (`SHA1`, `SHA256`, `SHA384`, `SHA512`, `MD5`, the HMAC classes, `IncrementalHash`), and `RandomNumberGenerator` is `java.security.SecureRandom`. `RuntimeHelpers.EnsureSufficientExecutionStack` does nothing: the JVM does not say how much stack is left.
- **The vector types are plain code** (`Vector<T>`, `Vector64<T>` to `Vector512<T>`, the vectors, matrices and quaternions of `System.Numerics`): the class files of the target have no vector instructions, so every operation is carried out element by element, with the results [The vector types](#the-vector-types) names for a build without vector instructions. What a program can notice:
  - `Vector<T>` has 128 bits. `IsHardwareAccelerated` is false for every vector type, and so is `IsSupported` of every class of `System.Runtime.Intrinsics.X86` and `System.Runtime.Intrinsics.Arm`; a method of such a class throws PlatformNotSupportedException, as it does in .NET on a processor without the instructions.
  - **A vector is read and written through a reference only where the reference leads to an element of an array** (`Vector128.LoadUnsafe(ref values[0])`, `vector.StoreUnsafe(ref values[i], offset)`, the same methods of the other vector types and of `Vector2`, `Vector3` and `Vector4`). The elements come from that array, and the method throws ArgumentOutOfRangeException or IndexOutOfRangeException where the vector does not fit into it; .NET reads and writes whatever memory is there. Any other reference (to a field, to a local variable) is a NotSupportedException.
  - The methods that take a pointer (`Load(T*)`, `LoadAligned`, `Store(T*)`, `StoreAligned` and the non-temporal forms) are unsafe code, like every method with a pointer.
  - Speed: a vector is an object of the JVM that holds its bits, and an operation is a loop over its elements. Code written with the vector types runs, and is slower than the same code written with plain numbers.
- **A method of the JVM has room for 65535 bytes of code.** A method of the program that needs more is an error when the program is published, which names the method (`A class file of the JVM has no room for ...`): the method has to be divided. A method of about a thousand lines of calls reaches that.
- **`RuntimeInformation` says what the JVM says**: `OSDescription` is the properties `os.name` and `os.version`, `OSArchitecture` and `ProcessArchitecture` come from `os.arch`, `IsOSPlatform` is what `OperatingSystem` says, and `FrameworkDescription` is `IL2X`.
- **What the first version of the target leaves out, and a later one can have:** processes, named pipes and serial ports. A program that uses one of them is told so when it is published (`Type not found: ...`, `Method not found: ...`), and the code throws when it is reached. `IDynamicInterfaceCastable` is not there for another reason: an object of the JVM is of the interfaces its class names and of no other. A program that creates an object of a class with that interface is refused when it is published.
- **An exception no handler takes** is reported on standard error as on the other targets (`Unhandled exception. <type>: <message>`), followed by the stack trace of Java, and ends the program with exit code 255. The `finally` blocks on the way have run by then. `Exception.ToString()` is the type, the message and the inner exceptions as .NET writes them, without a stack trace.

## Numbers and memory on asm.js

An asm.js program is JavaScript, and a program can see that in two places. The other targets do not have these differences.

### Floats on asm.js

- **Floats are computed as floats.** The link uses `-sPRECISE_F32=1`, so every `float` operation is rounded to single precision as in .NET: `16777216f + 1f` is `16777216`, float comparisons give what .NET gives, and `MathF.Round(2.5f, MidpointRounding.AwayFromZero)` is `3`. Without the option the fastcomp compiler computes floats as doubles and only rounds what is stored to memory.
  - **What it costs.** Float arithmetic that stays in local variables is about 3.5 to 4 times slower than it would be without the option, and than the same code on `double` (measured: a float polynomial in a loop, 40 million steps, 70 ms as doubles and 260 to 300 ms as floats). Float code that reads and writes arrays, vectors or matrices pays little or nothing (a dot product of two float arrays: about 20 % slower), and whole programs of the suite take the same time. Code that is only about speed can compute in `double`. The programs are 0.02 to 0.6 % larger.
  - **What still differs from .NET: the bits of a NaN.** A JavaScript engine does not keep the bits of a NaN that passes through a number. This holds for `float` and for `double`, and the option does not change it. A `float` whose bits are all ones can read back as the plain NaN `7FC00000`: that is `AllBitsSet` of `Vector2`, `Vector3` and `Vector4`, and the "true" elements of the comparisons of these types that return a vector (`Equals`, `GreaterThan`, `IsNaN`, ...). Which values pass through a number is the C compiler's choice: one that is only copied in memory keeps its bits, so the same expression can give `FFFFFFFF` in one method and `7FC00000` in another. `Math.CopySign(double.NaN, -1)` gives a NaN without the sign. Do not rely on the bits or the sign of a NaN on asm.js: use the methods that return `bool` (`EqualsAll`, `EqualsAny`, `float.IsNaN`, ...).

### Pointers and packed fields on asm.js

- **Pointers have to be aligned.** Reading or writing through a pointer whose address is not a multiple of the size of its type (`*(double*)(bytes + 9)`) gives the value at the address rounded down. Use `Unsafe.ReadUnaligned` / `Unsafe.WriteUnaligned` (or `MemoryMarshal.Read` / `Write`, `BinaryPrimitives`) for such addresses; these work on every target. Vectors are read correctly at any address: `Load`, `LoadUnsafe`, `Store`, `StoreUnsafe`, `CopyTo` and `Create` from an array or a span of the vector types (`Vector128<T>`, `Vector<T>` and the others).
- **Fields that are not aligned** (a field of a structure with `Pack = 1`, `2` or `4` that is larger than the pack, or a field at an odd `FieldOffset`) work as fields and as `ref`, `out` and `in` arguments:
  - Reading and writing the field, `x.Field += 1`, a `ref` local to it, a pointer to it (`&x.Field`, `fixed`) and the methods of `Unsafe` and `MemoryMarshal` on it give what .NET gives, as long as the reference or pointer is used in the method that took it.
  - **Passed to a method** (`Change(ref x.Field)`, `int.TryParse(text, out x.Field)`, `x.Field.ToString()`, `x.Pair.Swap()`, `Interlocked.Increment(ref x.Field)`, also through a delegate, an interface or a function pointer), the method gets a copy of the field and the copy is written back when the call returns. **The one difference from .NET: the write shows in the field when the call returns, not at the moment the method writes it.** A method that reads the field another way during the call (through a second reference or the object itself) sees the old value, a write made that other way during the call is overwritten on return, a call that throws leaves the field as it was, and `Interlocked` on such a field is not one step for another thread. `in` arguments and methods of a `readonly struct` are not written back.
  - **Not covered:** a reference or pointer to such a field that leaves the method which took it another way: returned by a method of your own (`ref int Value(ref Packed p) => ref p.Value`), stored in a `Span<T>` or another `ref struct`, or passed as a pointer parameter (`int*`). Reads and writes through it give the value at the address rounded down, as for any other pointer that is not aligned. Copy the field to a local first, or use `Unsafe.ReadUnaligned` / `WriteUnaligned`.
- **The same on RISC-V with the vector extension** (the C target with `--simd riscv64-v1`), for another reason. The vector extension lets a processor refuse a vector of numbers at an address that is no multiple of their size, and some do (the SpacemiT X60 ends the program with a bus error, `SIGBUS`). A C compiler that has the vector extension reads neighbouring numbers and the numbers of a loop as vectors, through pointers it takes for aligned ones. So in such a build:
  - **Fields that are not aligned** are compiled as on asm.js, with the one difference from .NET described above (a method that is passed such a field gets a copy, which is written back when the call returns).
  - **A pointer that is not aligned** (`*(int*)(bytes + 1)`, a `Span<int>` made over bytes at an odd address) reads and writes correctly one number at a time, and can end the program with a bus error where the C compiler made vector instructions of the code, which it does for loops and for numbers that lie side by side. Use `Unsafe.ReadUnaligned` / `Unsafe.WriteUnaligned`, `MemoryMarshal.Read` / `Write` or `BinaryPrimitives` there.
  - The vector types are read and written at any address.
  - A build without the level (the default) has no vector instructions and none of this, and neither has the LLVM target, which takes no address for aligned that the program computed.

## What is not supported

A list of the larger areas, each described where it belongs above or in `DOCS.md`:

- **Code that is made or loaded when the program runs:** `System.Reflection.Emit`, expression trees (of `System.Linq.Expressions` only the methods that find a `Func` or `Action` type exist), `Assembly.LoadFrom` and `LoadFile`, loading an assembly that was not compiled into the program. `Assembly.Load` finds the assemblies of the program by name.
- **Reflection on what the program does not contain**, see [Reflection](#reflection).
- **Stack traces**, see [Exceptions](#exceptions).
- **Application domains** other than the one of the program, and the events of `AppDomain`, see [The application domain](#the-application-domain).
- **Built-in COM** (`[ComImport]` interfaces, the COM methods of `Marshal`), COM aggregation and reference tracking, see [COM objects](#com-objects).
- **Arrays with lower bounds other than 0**, see [Arrays](#arrays).
- **Explicit layout of a class** (`[StructLayout(LayoutKind.Explicit)]` on a class). In .NET the fields of such a class lie at their `FieldOffset` and can overlap. Here they do not overlap on any target: they lie one after the other like the fields of any class, and the compiler warns when it builds the class (`Explicit layout of classes is not supported; the fields do not overlap`). A struct with explicit layout does overlap as in .NET, wherever it lies: as a field of a class, as an element of an array, in a local and behind a `ref`. So the way to get a union inside a class is a field whose type is such a struct.
- **Finalizers in the core library** other than those of `SafeHandle` and `ThreadLocal<T>`: a stream, socket or timer that is dropped without `Dispose` is not closed, see [Finalizers](#finalizers).
- **On the hosted targets:** native libraries loaded at run time, sockets and HTTP, starting processes, named pipes and serial ports, SIMD instructions. On asm.js also threads that run in parallel, see [Thread emulation on asm.js](#thread-emulation-on-asmjs).
- **`gcc` on Windows**, see [DOCS.md](DOCS.md#c-target-options).
- **On the Java target:** unsafe code and native code (P/Invoke, COM, function pointers to native code), and for now everything [its section](#programs-of-the-java-target) and [DOCS.md](DOCS.md#java-target-options) name as not there yet.
- **Running on another processor than the program was built for, emulation included.** The program prints the mismatch and exits with 1 before anything of it runs: an x64 program on Windows ARM64, an x64 program under Rosetta, a 32-bit program on a 64-bit system, a program started by QEMU's user mode emulator on Linux. See [Native architecture](DOCS.md#native-architecture) for how each system is asked and for what cannot be found (a whole emulated machine).
