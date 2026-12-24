using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Sse3)]
	public abstract unsafe class Sse3 : Sse2
	{
		internal Sse3() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<float> AddSubtract(Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> AddSubtract(Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> HorizontalAdd(Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> HorizontalAdd(Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<float> HorizontalSubtract(Vector128<float> left, Vector128<float> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> HorizontalSubtract(Vector128<double> left, Vector128<double> right) => throw new PlatformNotSupportedException();
		public static Vector128<double> MoveAndDuplicate(Vector128<double> value) => throw new PlatformNotSupportedException();
		public static Vector128<float> MoveHighAndDuplicate(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<float> MoveLowAndDuplicate(Vector128<float> value) => throw new PlatformNotSupportedException();
		public static Vector128<double> LoadAndDuplicateToVector128(double* address) => throw new PlatformNotSupportedException();
		public static Vector128<sbyte> LoadDquVector128(sbyte* address) => throw new PlatformNotSupportedException();
		public static Vector128<byte> LoadDquVector128(byte* address) => throw new PlatformNotSupportedException();
		public static Vector128<short> LoadDquVector128(short* address) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> LoadDquVector128(ushort* address) => throw new PlatformNotSupportedException();
		public static Vector128<int> LoadDquVector128(int* address) => throw new PlatformNotSupportedException();
		public static Vector128<uint> LoadDquVector128(uint* address) => throw new PlatformNotSupportedException();
		public static Vector128<long> LoadDquVector128(long* address) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> LoadDquVector128(ulong* address) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Sse3, Is64Bit = true)]
		public new abstract class X64 : Sse2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
