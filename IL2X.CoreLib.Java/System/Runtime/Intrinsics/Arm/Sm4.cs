using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.ArmSm4)]
	public abstract class Sm4 : ArmBase
	{
		internal Sm4() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<uint> Encode(Vector128<uint> value, Vector128<uint> roundKeys) => throw new PlatformNotSupportedException();
		public static Vector128<uint> KeyUpdate(Vector128<uint> value, Vector128<uint> constant) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmSm4, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
