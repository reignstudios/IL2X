using System;

namespace IL2X.Runtime
{
	/// <summary>Functions of il2x_random.h: the random numbers of the operating system.</summary>
	internal static unsafe class RandomNative
	{
		/// <summary>Fills the buffer with random bytes; false when the platform has no source of them.</summary>
		[NativeExtern(NativeTarget.C, "il2x_random_bytes", Header = "il2x_random.h")]
		internal static extern bool Bytes(byte* buffer, int count);
	}
}
