using System;

namespace IL2X.Runtime
{
	/// <summary>Called by code the compiler generates in place of something that cannot be compiled.</summary>
	internal static class ThrowHelper
	{
		/// <summary>Stands in for a hardware intrinsic of an instruction set the program was not built for: all of them, on this target.</summary>
		internal static void ThrowPlatformNotSupported() => throw new PlatformNotSupportedException();

		/// <summary>
		/// The exception thrown by code the compiler put in the place of something it cannot compile
		/// (see CompilerDescription.TreatUnsupportedCodeAsError). The message says what it was.
		/// </summary>
		internal static Exception CreateNotCompiled(string message) => new NotSupportedException(message);

		/// <summary>Stands in for a vector operation on an element type vectors do not exist for.</summary>
		internal static void ThrowNotSupported() => throw new NotSupportedException("Specified type is not supported");
	}
}
