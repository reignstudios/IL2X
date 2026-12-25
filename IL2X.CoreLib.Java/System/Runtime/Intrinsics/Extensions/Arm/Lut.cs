using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The Java target: no JVM has instructions a program can name. <c>IsSupported</c> is false, here and in the
	/// classes inside, and every method throws PlatformNotSupportedException, as the methods do on a processor
	/// without the instructions. (Written by a generator from the class of the C core library.)
	/// </summary>
	[InstructionSet(InstructionSet.ArmLut)]
	public abstract class Lut : AdvSimd
	{
		internal Lut() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		public static Vector128<byte> Lookup2Bit(Vector128<byte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<sbyte> Lookup2Bit(Vector128<sbyte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> Lookup2Bit(Vector128<ushort> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)7)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<short> Lookup2Bit(Vector128<short> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)7)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<byte> Lookup4Bit(Vector128<byte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)1)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<sbyte> Lookup4Bit(Vector128<sbyte> table, Vector128<byte> indices, [ConstantExpected(Max = (byte)1)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<ushort> Lookup4Bit(Vector128<ushort> table0, Vector128<ushort> table1, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();
		public static Vector128<short> Lookup4Bit(Vector128<short> table0, Vector128<short> table1, Vector128<byte> indices, [ConstantExpected(Max = (byte)3)] byte index) => throw new PlatformNotSupportedException();

		[InstructionSet(InstructionSet.ArmLut, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
