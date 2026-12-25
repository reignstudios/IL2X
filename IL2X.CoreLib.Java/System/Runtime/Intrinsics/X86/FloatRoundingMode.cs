namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// How the result of one instruction is rounded, whatever the rounding mode of the thread is
	/// (<see cref="Avx512F.Add(Vector512{float}, Vector512{float}, FloatRoundingMode)"/> and its relatives).
	/// An instruction that is given one reports no floating point exception.
	/// </summary>
	public enum FloatRoundingMode : byte
	{
		/// <summary>To the nearest number, and to the one with an even last bit when two are as near (_MM_FROUND_TO_NEAREST_INT | _MM_FROUND_NO_EXC).</summary>
		ToEven = 0x08,
		/// <summary>Down (_MM_FROUND_TO_NEG_INF | _MM_FROUND_NO_EXC).</summary>
		ToNegativeInfinity = 0x09,
		/// <summary>Up (_MM_FROUND_TO_POS_INF | _MM_FROUND_NO_EXC).</summary>
		ToPositiveInfinity = 0x0A,
		/// <summary>Toward zero (_MM_FROUND_TO_ZERO | _MM_FROUND_NO_EXC).</summary>
		ToZero = 0x0B,
	}
}
