using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods of .NET do on a
	/// processor without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.ArmAes)]
	public abstract class Aes : ArmBase
	{
		internal Aes() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<byte> Decrypt(Vector128<byte> value, Vector128<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector128<byte> Encrypt(Vector128<byte> value, Vector128<byte> roundKey) => throw new PlatformNotSupportedException();
		public static Vector128<byte> InverseMixColumns(Vector128<byte> value) => throw new PlatformNotSupportedException();
		public static Vector128<byte> MixColumns(Vector128<byte> value) => throw new PlatformNotSupportedException();
		public static Vector128<long> PolynomialMultiplyWideningLower(Vector64<long> left, Vector64<long> right) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> PolynomialMultiplyWideningLower(Vector64<ulong> left, Vector64<ulong> right) => throw new PlatformNotSupportedException();
		public static Vector128<long> PolynomialMultiplyWideningUpper(Vector128<long> left, Vector128<long> right) => throw new PlatformNotSupportedException();
		public static Vector128<ulong> PolynomialMultiplyWideningUpper(Vector128<ulong> left, Vector128<ulong> right) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmAes, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
