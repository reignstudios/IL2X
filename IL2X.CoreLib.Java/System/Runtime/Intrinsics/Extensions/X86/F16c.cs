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
	[InstructionSet(InstructionSet.F16c)]
	public abstract class F16c : Avx
	{
		internal F16c() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<float> ConvertToVector128Single(Vector128<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector256<float> ConvertToVector256Single(Vector128<ushort> value) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToVector128Half(Vector128<float> value, [ConstantExpected(Max = (byte)4)] byte mode) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> ConvertToVector128Half(Vector256<float> value, [ConstantExpected(Max = (byte)4)] byte mode) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.F16c, Is64Bit = true)]
		public new abstract class X64 : Avx.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
