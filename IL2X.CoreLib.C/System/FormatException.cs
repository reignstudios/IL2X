namespace System
{
	/// <summary>The format of an argument is invalid, or a composite format string is not well formed.</summary>
	public class FormatException : SystemException
	{
		public FormatException() : base("One of the identified items was in an invalid format.") { }
		public FormatException(string? message) : base(message) { }
		public FormatException(string? message, Exception? innerException) : base(message, innerException) { }
	}
}
