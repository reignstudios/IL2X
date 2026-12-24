using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.ArmSha3)]
	public abstract class Sha3 : ArmBase
	{
		internal Sha3() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<byte> BitwiseClearXor(Vector128<byte> xor, Vector128<byte> value, Vector128<byte> mask) => throw new PlatformNotSupportedException();
		public static Vector128<short> BitwiseClearXor(Vector128<short> xor, Vector128<short> value, Vector128<short> mask) => throw new PlatformNotSupportedException();
		public static Vector128<int> BitwiseClearXor(Vector128<int> xor, Vector128<int> value, Vector128<int> mask) => throw new PlatformNotSupportedException();
		public static Vector128<long> BitwiseClearXor(Vector128<long> xor, Vector128<long> value, Vector128<long> mask) => throw new PlatformNotSupportedException();
		public static Vector128<sbyte> BitwiseClearXor(Vector128<sbyte> xor, Vector128<sbyte> value, Vector128<sbyte> mask) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> BitwiseClearXor(Vector128<ushort> xor, Vector128<ushort> value, Vector128<ushort> mask) => throw new PlatformNotSupportedException();
		public static Vector128<uint> BitwiseClearXor(Vector128<uint> xor, Vector128<uint> value, Vector128<uint> mask) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> BitwiseClearXor(Vector128<ulong> xor, Vector128<ulong> value, Vector128<ulong> mask) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> BitwiseRotateLeftBy1AndXor(Vector128<ulong> xor, Vector128<ulong> rol1) => throw new PlatformNotSupportedException();
		public static Vector128<byte> Xor(Vector128<byte> value1, Vector128<byte> value2, Vector128<byte> value3) => throw new PlatformNotSupportedException();
		public static Vector128<short> Xor(Vector128<short> value1, Vector128<short> value2, Vector128<short> value3) => throw new PlatformNotSupportedException();
		public static Vector128<int> Xor(Vector128<int> value1, Vector128<int> value2, Vector128<int> value3) => throw new PlatformNotSupportedException();
		public static Vector128<long> Xor(Vector128<long> value1, Vector128<long> value2, Vector128<long> value3) => throw new PlatformNotSupportedException();
		public static Vector128<sbyte> Xor(Vector128<sbyte> value1, Vector128<sbyte> value2, Vector128<sbyte> value3) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> Xor(Vector128<ushort> value1, Vector128<ushort> value2, Vector128<ushort> value3) => throw new PlatformNotSupportedException();
		public static Vector128<uint> Xor(Vector128<uint> value1, Vector128<uint> value2, Vector128<uint> value3) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> Xor(Vector128<ulong> value1, Vector128<ulong> value2, Vector128<ulong> value3) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> XorRotateRight(Vector128<ulong> left, Vector128<ulong> right, [ConstantExpected(Max = (byte)63)] byte count) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSha3, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
