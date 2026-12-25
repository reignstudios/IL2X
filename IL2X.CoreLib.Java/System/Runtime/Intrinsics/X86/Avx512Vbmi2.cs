using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.Avx512Vbmi2)]
	public abstract unsafe class Avx512Vbmi2 : Avx512Vbmi
	{
		internal Avx512Vbmi2() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector512<byte> Compress(Vector512<byte> merge, Vector512<byte> mask, Vector512<byte> value) => throw new PlatformNotSupportedException();
		public static Vector512<short> Compress(Vector512<short> merge, Vector512<short> mask, Vector512<short> value) => throw new PlatformNotSupportedException();
		public static Vector512<sbyte> Compress(Vector512<sbyte> merge, Vector512<sbyte> mask, Vector512<sbyte> value) => throw new PlatformNotSupportedException();
		public static Vector512<ushort> Compress(Vector512<ushort> merge, Vector512<ushort> mask, Vector512<ushort> value) => throw new PlatformNotSupportedException();
		public static void CompressStore(byte* address, Vector512<byte> mask, Vector512<byte> source) => throw new PlatformNotSupportedException();
		public static void CompressStore(short* address, Vector512<short> mask, Vector512<short> source) => throw new PlatformNotSupportedException();
		public static void CompressStore(sbyte* address, Vector512<sbyte> mask, Vector512<sbyte> source) => throw new PlatformNotSupportedException();
		public static void CompressStore(ushort* address, Vector512<ushort> mask, Vector512<ushort> source) => throw new PlatformNotSupportedException();
		public static Vector512<byte> Expand(Vector512<byte> merge, Vector512<byte> mask, Vector512<byte> value) => throw new PlatformNotSupportedException();
		public static Vector512<short> Expand(Vector512<short> merge, Vector512<short> mask, Vector512<short> value) => throw new PlatformNotSupportedException();
		public static Vector512<sbyte> Expand(Vector512<sbyte> merge, Vector512<sbyte> mask, Vector512<sbyte> value) => throw new PlatformNotSupportedException();
		public static Vector512<ushort> Expand(Vector512<ushort> merge, Vector512<ushort> mask, Vector512<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector512<byte> ExpandLoad(byte* address, Vector512<byte> mask, Vector512<byte> merge) => throw new PlatformNotSupportedException();
		public static Vector512<short> ExpandLoad(short* address, Vector512<short> mask, Vector512<short> merge) => throw new PlatformNotSupportedException();
		public static Vector512<sbyte> ExpandLoad(sbyte* address, Vector512<sbyte> mask, Vector512<sbyte> merge) => throw new PlatformNotSupportedException();
		public static Vector512<ushort> ExpandLoad(ushort* address, Vector512<ushort> mask, Vector512<ushort> merge) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.Avx512Vbmi2)]
		public new abstract class VL : Avx512Vbmi.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static Vector128<byte> Compress(Vector128<byte> merge, Vector128<byte> mask, Vector128<byte> value) => throw new PlatformNotSupportedException();
			public static Vector128<short> Compress(Vector128<short> merge, Vector128<short> mask, Vector128<short> value) => throw new PlatformNotSupportedException();
			public static Vector128<sbyte> Compress(Vector128<sbyte> merge, Vector128<sbyte> mask, Vector128<sbyte> value) => throw new PlatformNotSupportedException();
			public static Vector128<ushort> Compress(Vector128<ushort> merge, Vector128<ushort> mask, Vector128<ushort> value) => throw new PlatformNotSupportedException();
			public static void CompressStore(byte* address, Vector128<byte> mask, Vector128<byte> source) => throw new PlatformNotSupportedException();
			public static void CompressStore(short* address, Vector128<short> mask, Vector128<short> source) => throw new PlatformNotSupportedException();
			public static void CompressStore(sbyte* address, Vector128<sbyte> mask, Vector128<sbyte> source) => throw new PlatformNotSupportedException();
			public static void CompressStore(ushort* address, Vector128<ushort> mask, Vector128<ushort> source) => throw new PlatformNotSupportedException();
			public static Vector128<byte> Expand(Vector128<byte> merge, Vector128<byte> mask, Vector128<byte> value) => throw new PlatformNotSupportedException();
			public static Vector128<short> Expand(Vector128<short> merge, Vector128<short> mask, Vector128<short> value) => throw new PlatformNotSupportedException();
			public static Vector128<sbyte> Expand(Vector128<sbyte> merge, Vector128<sbyte> mask, Vector128<sbyte> value) => throw new PlatformNotSupportedException();
			public static Vector128<ushort> Expand(Vector128<ushort> merge, Vector128<ushort> mask, Vector128<ushort> value) => throw new PlatformNotSupportedException();
			public static Vector128<byte> ExpandLoad(byte* address, Vector128<byte> mask, Vector128<byte> merge) => throw new PlatformNotSupportedException();
			public static Vector128<short> ExpandLoad(short* address, Vector128<short> mask, Vector128<short> merge) => throw new PlatformNotSupportedException();
			public static Vector128<sbyte> ExpandLoad(sbyte* address, Vector128<sbyte> mask, Vector128<sbyte> merge) => throw new PlatformNotSupportedException();
			public static Vector128<ushort> ExpandLoad(ushort* address, Vector128<ushort> mask, Vector128<ushort> merge) => throw new PlatformNotSupportedException();
			public static Vector256<byte> Compress(Vector256<byte> merge, Vector256<byte> mask, Vector256<byte> value) => throw new PlatformNotSupportedException();
			public static Vector256<short> Compress(Vector256<short> merge, Vector256<short> mask, Vector256<short> value) => throw new PlatformNotSupportedException();
			public static Vector256<sbyte> Compress(Vector256<sbyte> merge, Vector256<sbyte> mask, Vector256<sbyte> value) => throw new PlatformNotSupportedException();
			public static Vector256<ushort> Compress(Vector256<ushort> merge, Vector256<ushort> mask, Vector256<ushort> value) => throw new PlatformNotSupportedException();
			public static void CompressStore(byte* address, Vector256<byte> mask, Vector256<byte> source) => throw new PlatformNotSupportedException();
			public static void CompressStore(short* address, Vector256<short> mask, Vector256<short> source) => throw new PlatformNotSupportedException();
			public static void CompressStore(sbyte* address, Vector256<sbyte> mask, Vector256<sbyte> source) => throw new PlatformNotSupportedException();
			public static void CompressStore(ushort* address, Vector256<ushort> mask, Vector256<ushort> source) => throw new PlatformNotSupportedException();
			public static Vector256<byte> Expand(Vector256<byte> merge, Vector256<byte> mask, Vector256<byte> value) => throw new PlatformNotSupportedException();
			public static Vector256<short> Expand(Vector256<short> merge, Vector256<short> mask, Vector256<short> value) => throw new PlatformNotSupportedException();
			public static Vector256<sbyte> Expand(Vector256<sbyte> merge, Vector256<sbyte> mask, Vector256<sbyte> value) => throw new PlatformNotSupportedException();
			public static Vector256<ushort> Expand(Vector256<ushort> merge, Vector256<ushort> mask, Vector256<ushort> value) => throw new PlatformNotSupportedException();
			public static Vector256<byte> ExpandLoad(byte* address, Vector256<byte> mask, Vector256<byte> merge) => throw new PlatformNotSupportedException();
			public static Vector256<short> ExpandLoad(short* address, Vector256<short> mask, Vector256<short> merge) => throw new PlatformNotSupportedException();
			public static Vector256<sbyte> ExpandLoad(sbyte* address, Vector256<sbyte> mask, Vector256<sbyte> merge) => throw new PlatformNotSupportedException();
			public static Vector256<ushort> ExpandLoad(ushort* address, Vector256<ushort> mask, Vector256<ushort> merge) => throw new PlatformNotSupportedException();
		}

		[InstructionSet(InstructionSet.Avx512Vbmi2, Is64Bit = true)]
		public new abstract class X64 : Avx512Vbmi.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
