namespace System
{
	/// <summary>An array with the wrong number of dimensions was passed to a method.</summary>
	public class RankException : SystemException
	{
		public RankException() : base("The specified arrays must have the same number of dimensions.") { }
		public RankException(string? message) : base(message) { }
		public RankException(string? message, Exception? innerException) : base(message, innerException) { }
	}
}
