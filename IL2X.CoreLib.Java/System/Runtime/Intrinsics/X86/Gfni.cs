using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Gfni)]
	public abstract unsafe class Gfni : Sse41
	{
		internal Gfni() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<byte> GaloisFieldAffineTransform(Vector128<byte> x, Vector128<byte> a, [ConstantExpected] byte b) => throw new PlatformNotSupportedException();
		public static Vector128<byte> GaloisFieldAffineTransformInverse(Vector128<byte> x, Vector128<byte> a, [ConstantExpected] byte b) => throw new PlatformNotSupportedException();
		public static Vector128<byte> GaloisFieldMultiply(Vector128<byte> left, Vector128<byte> right) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.GfniV256)]
		public abstract class V256
		{
			internal V256() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static Vector256<byte> GaloisFieldAffineTransform(Vector256<byte> x, Vector256<byte> a, [ConstantExpected] byte b) => throw new PlatformNotSupportedException();
			public static Vector256<byte> GaloisFieldAffineTransformInverse(Vector256<byte> x, Vector256<byte> a, [ConstantExpected] byte b) => throw new PlatformNotSupportedException();
			public static Vector256<byte> GaloisFieldMultiply(Vector256<byte> left, Vector256<byte> right) => throw new PlatformNotSupportedException();
		}

		[InstructionSet(InstructionSet.GfniV512)]
		public abstract class V512
		{
			internal V512() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static Vector512<byte> GaloisFieldAffineTransform(Vector512<byte> x, Vector512<byte> a, [ConstantExpected] byte b) => throw new PlatformNotSupportedException();
			public static Vector512<byte> GaloisFieldAffineTransformInverse(Vector512<byte> x, Vector512<byte> a, [ConstantExpected] byte b) => throw new PlatformNotSupportedException();
			public static Vector512<byte> GaloisFieldMultiply(Vector512<byte> left, Vector512<byte> right) => throw new PlatformNotSupportedException();
		}

		[InstructionSet(InstructionSet.Gfni, Is64Bit = true)]
		public new abstract class X64 : Sse41.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
