using System;

namespace IL2X
{
	/// <summary>
	/// Goes with <c>[MethodImpl(MethodImplOptions.AggressiveInlining)]</c>: the method is copied into its callers
	/// only where the target inlines for speed, which is what the PC compilers do. Where the target inlines for
	/// size (wasm, asm.js, NaCl, PNaCl) the method stays a call.
	///
	/// For a method that is much more code on those targets than it looks like and is called many times from one
	/// method. The software multiply-add of float is the case it was made for: Matrix4x4 multiplication calls it 48
	/// times, and with 48 copies the function is too large for the JavaScript engine of an old Node to optimize.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
	public sealed class InlineForSpeedAttribute : Attribute
	{
	}
}