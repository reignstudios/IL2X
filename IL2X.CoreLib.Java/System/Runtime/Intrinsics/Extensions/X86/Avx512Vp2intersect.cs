using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Avx512Vp2intersect)]
	public abstract unsafe class Avx512Vp2intersect : Avx512F
	{
		internal Avx512Vp2intersect() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static (Vector512<int> Left, Vector512<int> Right) Intersect(Vector512<int> left, Vector512<int> right) => throw new PlatformNotSupportedException();
		public static (Vector512<uint> Left, Vector512<uint> Right) Intersect(Vector512<uint> left, Vector512<uint> right) => throw new PlatformNotSupportedException();
		public static (Vector512<long> Left, Vector512<long> Right) Intersect(Vector512<long> left, Vector512<long> right) => throw new PlatformNotSupportedException();
		public static (Vector512<ulong> Left, Vector512<ulong> Right) Intersect(Vector512<ulong> left, Vector512<ulong> right) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Avx512Vp2intersect)]
		public new abstract class VL : Avx512F.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static (Vector128<int> Left, Vector128<int> Right) Intersect(Vector128<int> left, Vector128<int> right) => throw new PlatformNotSupportedException();
			public static (Vector128<uint> Left, Vector128<uint> Right) Intersect(Vector128<uint> left, Vector128<uint> right) => throw new PlatformNotSupportedException();
			public static (Vector128<long> Left, Vector128<long> Right) Intersect(Vector128<long> left, Vector128<long> right) => throw new PlatformNotSupportedException();
			public static (Vector128<ulong> Left, Vector128<ulong> Right) Intersect(Vector128<ulong> left, Vector128<ulong> right) => throw new PlatformNotSupportedException();
			public static (Vector256<int> Left, Vector256<int> Right) Intersect(Vector256<int> left, Vector256<int> right) => throw new PlatformNotSupportedException();
			public static (Vector256<uint> Left, Vector256<uint> Right) Intersect(Vector256<uint> left, Vector256<uint> right) => throw new PlatformNotSupportedException();
			public static (Vector256<long> Left, Vector256<long> Right) Intersect(Vector256<long> left, Vector256<long> right) => throw new PlatformNotSupportedException();
			public static (Vector256<ulong> Left, Vector256<ulong> Right) Intersect(Vector256<ulong> left, Vector256<ulong> right) => throw new PlatformNotSupportedException();
		}

		[InstructionSet(InstructionSet.Avx512Vp2intersect, Is64Bit = true)]
		public new abstract class X64 : Avx512F.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
