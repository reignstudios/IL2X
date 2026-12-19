using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Throw sites the native runtime and emitted checks call into.
	/// The exported names are declared in il2x_runtime.h.
	/// </summary>
	internal static class ThrowHelper
	{
		[NativeExport(NativeTarget.C, "il2x_throw_null_reference")]
		internal static void ThrowNullReference() => throw new NullReferenceException();

		[NativeExport(NativeTarget.C, "il2x_throw_index_out_of_range")]
		internal static void ThrowIndexOutOfRange() => throw new IndexOutOfRangeException();

		[NativeExport(NativeTarget.C, "il2x_throw_invalid_cast")]
		internal static void ThrowInvalidCast() => throw new InvalidCastException();

		[NativeExport(NativeTarget.C, "il2x_throw_divide_by_zero")]
		internal static void ThrowDivideByZero() => throw new DivideByZeroException();

		[NativeExport(NativeTarget.C, "il2x_throw_overflow")]
		internal static void ThrowOverflow() => throw new OverflowException();

		[NativeExport(NativeTarget.C, "il2x_throw_out_of_memory")]
		internal static void ThrowOutOfMemory() => throw new OutOfMemoryException();

		/// <summary>
		/// The exception of a type whose static constructor has thrown, which the runtime keeps for the type
		/// and throws at every access to it (il2x_static_init in il2x_runtime.h). The name is UTF-8 text, or
		/// null in a program without type names. IL can throw any object; one that is no exception is left out.
		/// Like the helpers above this may only call what the compiler inlines: with the threads of asm.js a
		/// method the runtime calls by name cannot call one that a thread could be suspended in.
		/// </summary>
		[NativeExport(NativeTarget.C, "il2x_static_init_failure")]
		internal static unsafe object CreateStaticConstructorFailure(void* typeName, object thrown)
			=> new TypeInitializationException((byte*)typeName, thrown as Exception);

		// ---- called by code the compiler generates in place of something that cannot be compiled ----

		/// <summary>Stands in for a hardware intrinsic of an instruction set the SIMD level was not built for.</summary>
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
