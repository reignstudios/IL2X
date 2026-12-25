using System.Diagnostics.CodeAnalysis;

namespace System.Runtime.ExceptionServices
{
	/// <summary>
	/// An exception that was caught and is thrown again elsewhere; the C# compiler uses it for exceptions
	/// that pass an await in a catch or finally block.
	///
	/// Deviation from .NET: exceptions have no stack traces, so there is nothing to keep but the exception
	/// itself. Throw is <c>throw</c> of the same object.
	/// </summary>
	public sealed class ExceptionDispatchInfo
	{
		private readonly Exception _exception;

		private ExceptionDispatchInfo(Exception exception)
		{
			_exception = exception;
		}

		public static ExceptionDispatchInfo Capture(Exception source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return new ExceptionDispatchInfo(source);
		}

		public Exception SourceException => _exception;

		[DoesNotReturn]
		public void Throw()
		{
			throw _exception;
		}

		[DoesNotReturn]
		public static void Throw(Exception source)
		{
			if (source == null) throw new ArgumentNullException("source");
			throw source;
		}

		public static Exception SetCurrentStackTrace(Exception source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return source;
		}
	}
}
