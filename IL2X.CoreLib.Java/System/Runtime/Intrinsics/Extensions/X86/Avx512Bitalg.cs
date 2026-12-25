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
	[InstructionSet(InstructionSet.Avx512Bitalg)]
	public abstract class Avx512Bitalg : Avx512BW
	{
		internal Avx512Bitalg() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector512<byte> PopCount(Vector512<byte> value) => throw new PlatformNotSupportedException();
		public static Vector512<sbyte> PopCount(Vector512<sbyte> value) => throw new PlatformNotSupportedException();
		public static Vector512<short> PopCount(Vector512<short> value) => throw new PlatformNotSupportedException();
		public static Vector512<ushort> PopCount(Vector512<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector512<byte> ShuffleBits(Vector512<ulong> value, Vector512<byte> indices) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Avx512Bitalg)]
		public new abstract class VL : Avx512BW.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static Vector128<byte> PopCount(Vector128<byte> value) => throw new PlatformNotSupportedException();
			public static Vector128<sbyte> PopCount(Vector128<sbyte> value) => throw new PlatformNotSupportedException();
			public static Vector128<short> PopCount(Vector128<short> value) => throw new PlatformNotSupportedException();
			public static Vector128<ushort> PopCount(Vector128<ushort> value) => throw new PlatformNotSupportedException();
			public static Vector128<byte> ShuffleBits(Vector128<ulong> value, Vector128<byte> indices) => throw new PlatformNotSupportedException();
			public static Vector256<byte> PopCount(Vector256<byte> value) => throw new PlatformNotSupportedException();
			public static Vector256<sbyte> PopCount(Vector256<sbyte> value) => throw new PlatformNotSupportedException();
			public static Vector256<short> PopCount(Vector256<short> value) => throw new PlatformNotSupportedException();
			public static Vector256<ushort> PopCount(Vector256<ushort> value) => throw new PlatformNotSupportedException();
			public static Vector256<byte> ShuffleBits(Vector256<ulong> value, Vector256<byte> indices) => throw new PlatformNotSupportedException();
		}

		[InstructionSet(InstructionSet.Avx512Bitalg, Is64Bit = true)]
		public new abstract class X64 : Avx512BW.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
