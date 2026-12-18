namespace System
{
	/// <summary>Converts an object of one type to another type (Array.ConvertAll, List&lt;T&gt;.ConvertAll).</summary>
	public delegate TOutput Converter<in TInput, out TOutput>(TInput input);
}
