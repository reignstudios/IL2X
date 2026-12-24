namespace System.Reflection
{
	/// <summary>More than one member or attribute matches where one was asked for.</summary>
	public sealed class AmbiguousMatchException : SystemException
	{
		public AmbiguousMatchException() : base("Ambiguous match found.") { }
		public AmbiguousMatchException(string? message) : base(message) { }
		public AmbiguousMatchException(string? message, Exception? inner) : base(message, inner) { }
	}

	public sealed class TargetException : Exception
	{
		public TargetException() : base("Non-static method requires a target.") { }
		public TargetException(string? message) : base(message) { }
	}

	/// <summary>Thrown by <see cref="MethodBase.Invoke"/> and <see cref="Delegate.DynamicInvoke"/> around the exception of the called method.</summary>
	public sealed class TargetInvocationException : Exception
	{
		public TargetInvocationException(Exception? inner) : base("Exception has been thrown by the target of an invocation.", inner) { }
		public TargetInvocationException(string? message, Exception? inner) : base(message, inner) { }
	}

	public sealed class TargetParameterCountException : Exception
	{
		public TargetParameterCountException() : base("Parameter count mismatch.") { }
		public TargetParameterCountException(string? message) : base(message) { }
	}
}
