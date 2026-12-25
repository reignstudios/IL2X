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
	[InstructionSet(InstructionSet.Avx512Vpopcntdq)]
	public abstract class Avx512Vpopcntdq : Avx512F
	{
		internal Avx512Vpopcntdq() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector512<int> PopCount(Vector512<int> value) => throw new PlatformNotSupportedException();
		public static Vector512<uint> PopCount(Vector512<uint> value) => throw new PlatformNotSupportedException();
		public static Vector512<long> PopCount(Vector512<long> value) => throw new PlatformNotSupportedException();
		public static Vector512<ulong> PopCount(Vector512<ulong> value) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Avx512Vpopcntdq)]
		public new abstract class VL : Avx512F.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static Vector128<int> PopCount(Vector128<int> value) => throw new PlatformNotSupportedException();
			public static Vector128<uint> PopCount(Vector128<uint> value) => throw new PlatformNotSupportedException();
			public static Vector128<long> PopCount(Vector128<long> value) => throw new PlatformNotSupportedException();
			public static Vector128<ulong> PopCount(Vector128<ulong> value) => throw new PlatformNotSupportedException();
			public static Vector256<int> PopCount(Vector256<int> value) => throw new PlatformNotSupportedException();
			public static Vector256<uint> PopCount(Vector256<uint> value) => throw new PlatformNotSupportedException();
			public static Vector256<long> PopCount(Vector256<long> value) => throw new PlatformNotSupportedException();
			public static Vector256<ulong> PopCount(Vector256<ulong> value) => throw new PlatformNotSupportedException();
		}

		[InstructionSet(InstructionSet.Avx512Vpopcntdq, Is64Bit = true)]
		public new abstract class X64 : Avx512F.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
