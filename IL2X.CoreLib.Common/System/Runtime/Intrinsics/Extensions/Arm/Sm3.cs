using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The SM3 instructions of ARMv8.2: the parts of a round of the SM3 hash (SM3SS1, SM3TT1A, SM3TT1B, SM3TT2A,
	/// SM3TT2B) and the two steps of its message expansion (SM3PARTW1, SM3PARTW2). .NET has no class for them.
	/// A CPU has them together with the SM4 instructions and the compilers switch both on with one option, so
	/// <see cref="IsSupported"/> is true in a build with --simd-extension sm4, and without it the methods
	/// throw. Not for macOS: no CPU of Apple has these instructions.
	///
	/// Tested on ARM64 (Linux and Windows): each method against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSm4)]
	public abstract class Sm3 : ArmBase
	{
		internal Sm3() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>SM3SS1: the value SS1 of a round in the highest element, the other elements 0.</summary>
		[NativeExtern(NativeTarget.C, "vsm3ss1q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Ss1(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c);

		/// <summary>SM3TT1A: the half of a round with TT1, for the rounds whose function is the exclusive or of three words.</summary>
		[NativeExtern(NativeTarget.C, "vsm3tt1aq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Tt1A(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index);

		/// <summary>SM3TT1B: the same for the rounds whose function is the majority of three words.</summary>
		[NativeExtern(NativeTarget.C, "vsm3tt1bq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Tt1B(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index);

		/// <summary>SM3TT2A: the half of a round with TT2, for the rounds whose function is the exclusive or of three words.</summary>
		[NativeExtern(NativeTarget.C, "vsm3tt2aq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Tt2A(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index);

		/// <summary>SM3TT2B: the same for the rounds whose function chooses between two words.</summary>
		[NativeExtern(NativeTarget.C, "vsm3tt2bq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Tt2B(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected(Max = (byte)3)] byte index);

		/// <summary>SM3PARTW1: the first step for four words of the message expansion.</summary>
		[NativeExtern(NativeTarget.C, "vsm3partw1q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ScheduleUpdate0(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c);

		/// <summary>SM3PARTW2: the second step.</summary>
		[NativeExtern(NativeTarget.C, "vsm3partw2q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ScheduleUpdate1(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSm4, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
