using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Avx512CD)]
	public abstract unsafe class Avx512CD : Avx512F
	{
		internal Avx512CD() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector512<int> LeadingZeroCount(Vector512<int> value) => throw new PlatformNotSupportedException();
		public static Vector512<uint> LeadingZeroCount(Vector512<uint> value) => throw new PlatformNotSupportedException();
		public static Vector512<long> LeadingZeroCount(Vector512<long> value) => throw new PlatformNotSupportedException();
		public static Vector512<ulong> LeadingZeroCount(Vector512<ulong> value) => throw new PlatformNotSupportedException();
		public static Vector512<int> DetectConflicts(Vector512<int> value) => throw new PlatformNotSupportedException();
		public static Vector512<uint> DetectConflicts(Vector512<uint> value) => throw new PlatformNotSupportedException();
		public static Vector512<long> DetectConflicts(Vector512<long> value) => throw new PlatformNotSupportedException();
		public static Vector512<ulong> DetectConflicts(Vector512<ulong> value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Avx512CD)]
		public new abstract class VL : Avx512F.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static Vector256<int> LeadingZeroCount(Vector256<int> value) => throw new PlatformNotSupportedException();
			public static Vector256<uint> LeadingZeroCount(Vector256<uint> value) => throw new PlatformNotSupportedException();
			public static Vector256<long> LeadingZeroCount(Vector256<long> value) => throw new PlatformNotSupportedException();
			public static Vector256<ulong> LeadingZeroCount(Vector256<ulong> value) => throw new PlatformNotSupportedException();
			public static Vector256<int> DetectConflicts(Vector256<int> value) => throw new PlatformNotSupportedException();
			public static Vector256<uint> DetectConflicts(Vector256<uint> value) => throw new PlatformNotSupportedException();
			public static Vector256<long> DetectConflicts(Vector256<long> value) => throw new PlatformNotSupportedException();
			public static Vector256<ulong> DetectConflicts(Vector256<ulong> value) => throw new PlatformNotSupportedException();
			public static Vector128<int> LeadingZeroCount(Vector128<int> value) => throw new PlatformNotSupportedException();
			public static Vector128<uint> LeadingZeroCount(Vector128<uint> value) => throw new PlatformNotSupportedException();
			public static Vector128<long> LeadingZeroCount(Vector128<long> value) => throw new PlatformNotSupportedException();
			public static Vector128<ulong> LeadingZeroCount(Vector128<ulong> value) => throw new PlatformNotSupportedException();
			public static Vector128<int> DetectConflicts(Vector128<int> value) => throw new PlatformNotSupportedException();
			public static Vector128<uint> DetectConflicts(Vector128<uint> value) => throw new PlatformNotSupportedException();
			public static Vector128<long> DetectConflicts(Vector128<long> value) => throw new PlatformNotSupportedException();
			public static Vector128<ulong> DetectConflicts(Vector128<ulong> value) => throw new PlatformNotSupportedException();
		}

		[InstructionSet(InstructionSet.Avx512CD, Is64Bit = true)]
		public new abstract class X64 : Avx512F.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
