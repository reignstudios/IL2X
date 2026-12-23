using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	// The hardware intrinsic classes of x86 and x64. As in .NET, a class stands for one instruction set, its
	// methods for single instructions, and IsSupported says whether they can be used.
	//
	// How IL2X compiles them (see IL2X.InstructionSet): IsSupported is a constant of the SIMD level a
	// program is published for, so the code behind a check that is false is not compiled at all. Every method
	// is mapped to the intrinsic function of the C compilers named by its [NativeExtern] attribute. Calling a
	// method of a class that is not supported throws PlatformNotSupportedException.
	//
	// Deviations from .NET:
	//  - Arguments marked [ConstantExpected] must be constants: they are immediate operands of the instruction,
	//    and there is no fallback for values only known at run time.
	//  - Not every method of .NET exists: gather, masked moves, string comparison (SSE4.2), prefetching and
	//    the overloads taking pointers where a vector overload does the same are missing, as are the
	//    instruction sets without a class here.
	//  - AVX-512 (Avx512F, Avx512BW, Avx512CD, Avx512DQ) is one unit, see IL2X.InstructionSet.Avx512F.
	//    Avx512Vbmi, Avx512Vbmi2 and AvxVnni.V512 are extensions on top of it (--simd-extension avx512vbmi,
	//    avx512vbmi2, avx512vnni).
	//    Its classes have the instructions on whole vectors and the ones that take a mask, which is a vector
	//    whose elements count by their top bit (compress and expand, masked loads and stores, blends, MoveMask).
	//    Missing are the forms with embedded rounding and on scalars, Classify, Fixup, GetMantissa, TernaryLogic
	//    on floating point vectors, the comparisons of the VL classes on floating point vectors, and some
	//    conversions.

	/// <summary>Instructions every x86 CPU has.</summary>
	[InstructionSet(InstructionSet.X86Base)]
	public abstract unsafe class X86Base
	{
		internal X86Base() { }

		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_pause", Header = "il2x_simd.h")]
		public static extern void Pause();

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.X86Base, Is64Bit = true)]
		public abstract class X64
		{
			internal X64() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
