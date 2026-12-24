namespace System.Diagnostics
{
	/// <summary>Thrown where a program reaches code it was written never to reach.</summary>
	public sealed class UnreachableException : Exception
	{
		private const string DefaultMessage = "The program executed an instruction that was thought to be unreachable.";

		public UnreachableException() : base(DefaultMessage)
		{
		}

		public UnreachableException(string? message) : base(message ?? DefaultMessage)
		{
		}

		public UnreachableException(string? message, Exception? innerException) : base(message ?? DefaultMessage, innerException)
		{
		}
	}
}
