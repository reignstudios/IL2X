using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.ArmCrc32)]
	public abstract class Crc32 : ArmBase
	{
		internal Crc32() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static uint ComputeCrc32(uint crc, byte data) => throw new PlatformNotSupportedException();
		public static uint ComputeCrc32(uint crc, ushort data) => throw new PlatformNotSupportedException();
		public static uint ComputeCrc32(uint crc, uint data) => throw new PlatformNotSupportedException();
		public static uint ComputeCrc32(uint crc, nuint data) => throw new PlatformNotSupportedException();
		public static uint ComputeCrc32C(uint crc, byte data) => throw new PlatformNotSupportedException();
		public static uint ComputeCrc32C(uint crc, ushort data) => throw new PlatformNotSupportedException();
		public static uint ComputeCrc32C(uint crc, uint data) => throw new PlatformNotSupportedException();
		public static uint ComputeCrc32C(uint crc, nuint data) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmCrc32, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			public static uint ComputeCrc32(uint crc, ulong data) => throw new PlatformNotSupportedException();
			public static uint ComputeCrc32C(uint crc, ulong data) => throw new PlatformNotSupportedException();
		}
	}
}
