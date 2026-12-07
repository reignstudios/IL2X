namespace System.IO
{
	/// <summary>Data of a stream or file is not in the form that was expected.</summary>
	public class InvalidDataException : SystemException
	{
		public InvalidDataException() : base("Invalid data.")
		{
		}

		public InvalidDataException(string? message) : base(message)
		{
		}

		public InvalidDataException(string? message, Exception? innerException) : base(message, innerException)
		{
		}
	}
}
