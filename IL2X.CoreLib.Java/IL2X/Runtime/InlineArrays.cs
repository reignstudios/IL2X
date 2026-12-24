using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// What the C# compiler reaches the elements of an inline array with. It writes these methods into the
	/// program itself (&lt;PrivateImplementationDetails&gt;), where they reinterpret the address of the
	/// struct, which this target cannot compile. The compiler of IL2X calls the method of the same name
	/// here in place of each (TypeSystemContext.InlineArrayHelper).
	///
	/// The class of the JVM of an inline array holds its elements in an array (JavaTypeEmitter), and
	/// <see cref="Items"/> is that array.
	/// </summary>
	internal static class InlineArrays
	{
		[NativeExtern(NativeTarget.Java, "inlinearray items")]
		private static extern TElement[] Items<TBuffer, TElement>(in TBuffer buffer);

		internal static Span<TElement> InlineArrayAsSpan<TBuffer, TElement>(ref TBuffer buffer, int length)
		{
			return new Span<TElement>(Items<TBuffer, TElement>(in buffer), 0, length);
		}

		internal static ReadOnlySpan<TElement> InlineArrayAsReadOnlySpan<TBuffer, TElement>(in TBuffer buffer, int length)
		{
			return new ReadOnlySpan<TElement>(Items<TBuffer, TElement>(in buffer), 0, length);
		}

		internal static ref TElement InlineArrayElementRef<TBuffer, TElement>(ref TBuffer buffer, int index)
		{
			return ref Items<TBuffer, TElement>(in buffer)[index];
		}

		internal static ref readonly TElement InlineArrayElementRefReadOnly<TBuffer, TElement>(in TBuffer buffer, int index)
		{
			return ref Items<TBuffer, TElement>(in buffer)[index];
		}

		internal static ref TElement InlineArrayFirstElementRef<TBuffer, TElement>(ref TBuffer buffer)
		{
			return ref Items<TBuffer, TElement>(in buffer)[0];
		}

		internal static ref readonly TElement InlineArrayFirstElementRefReadOnly<TBuffer, TElement>(in TBuffer buffer)
		{
			return ref Items<TBuffer, TElement>(in buffer)[0];
		}
	}
}
