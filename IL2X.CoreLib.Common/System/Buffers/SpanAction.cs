namespace System.Buffers
{
	/// <summary>A method that works on a span of memory and a value that is passed along (String.Create).</summary>
	public delegate void SpanAction<T, in TArg>(Span<T> span, TArg arg);

	public delegate void ReadOnlySpanAction<T, in TArg>(ReadOnlySpan<T> span, TArg arg);
}
