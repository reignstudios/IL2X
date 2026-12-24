namespace System
{
	public class CannotUnloadAppDomainException : SystemException
	{
		public CannotUnloadAppDomainException() : base("Attempt to unload the AppDomain failed.") { }
		public CannotUnloadAppDomainException(string? message) : base(message) { }
		public CannotUnloadAppDomainException(string? message, Exception? innerException) : base(message, innerException) { }
	}
}
