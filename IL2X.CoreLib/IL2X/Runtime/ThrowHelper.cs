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
	}
}
