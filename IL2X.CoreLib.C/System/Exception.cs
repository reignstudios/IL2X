using System.Runtime.Serialization;

namespace System
{
	public class Exception : ISerializable
	{
		private readonly string? _message;
		private readonly Exception? _innerException;

		public Exception() { }

		public Exception(string? message)
		{
			_message = message;
		}

		public Exception(string? message, Exception? innerException)
		{
			_message = message;
			_innerException = innerException;
		}

		/// <summary>
		/// The constructor of serialization. Deviation from .NET: nothing serializes objects here (see
		/// <see cref="SerializationInfo"/>); the constructor exists for exception classes that declare one.
		/// </summary>
		protected Exception(SerializationInfo info, StreamingContext context)
		{
			if (info == null) throw new ArgumentNullException("info");
		}

		public virtual void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			if (info == null) throw new ArgumentNullException("info");
		}

		public virtual string Message => _message ?? "Exception of type '" + base.ToString() + "' was thrown.";

		public Exception? InnerException => _innerException;

		/// <summary>
		/// The error code native code knows the exception by.
		/// Deviation from .NET: every exception starts with the code of System.Exception (COR_E_EXCEPTION);
		/// the exception classes do not set the codes .NET gives each of them.
		/// </summary>
		public int HResult { get; set; } = unchecked((int)0x80131500);

		/// <summary>Deviation from .NET: always null, the program keeps no information about its call stack.</summary>
		public virtual string? StackTrace => null;

		public virtual string? Source { get; set; }

		/// <summary>The exception at the end of the chain of inner exceptions: the root cause.</summary>
		public virtual Exception GetBaseException()
		{
			Exception back = this;
			for (Exception? inner = _innerException; inner != null; inner = inner._innerException) back = inner;
			return back;
		}

		public override string ToString() => base.ToString() + ": " + Message;
	}

	public class SystemException : Exception
	{
		public SystemException() { }
		public SystemException(string? message) : base(message) { }
		public SystemException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class NullReferenceException : SystemException
	{
		public NullReferenceException() : base("Object reference not set to an instance of an object.") { }
		public NullReferenceException(string? message) : base(message) { }
	}

	public class IndexOutOfRangeException : SystemException
	{
		public IndexOutOfRangeException() : base("Index was outside the bounds of the array.") { }
		public IndexOutOfRangeException(string? message) : base(message) { }
	}

	public class InvalidCastException : SystemException
	{
		public InvalidCastException() : base("Specified cast is not valid.") { }
		public InvalidCastException(string? message) : base(message) { }
	}

	public class ArrayTypeMismatchException : SystemException
	{
		public ArrayTypeMismatchException() : base("Attempted to access an element as a type incompatible with the array.") { }
		public ArrayTypeMismatchException(string? message) : base(message) { }
	}

	public class ArithmeticException : SystemException
	{
		public ArithmeticException() : base("Overflow or underflow in the arithmetic operation.") { }
		public ArithmeticException(string? message) : base(message) { }
	}

	public class DivideByZeroException : ArithmeticException
	{
		public DivideByZeroException() : base("Attempted to divide by zero.") { }
		public DivideByZeroException(string? message) : base(message) { }
	}

	public class OverflowException : ArithmeticException
	{
		public OverflowException() : base("Arithmetic operation resulted in an overflow.") { }
		public OverflowException(string? message) : base(message) { }
	}

	public class OutOfMemoryException : SystemException
	{
		public OutOfMemoryException() : base("Insufficient memory to continue the execution of the program.") { }
		public OutOfMemoryException(string? message) : base(message) { }
	}

	public class InvalidOperationException : SystemException
	{
		public InvalidOperationException() : base("Operation is not valid due to the current state of the object.") { }
		public InvalidOperationException(string? message) : base(message) { }
		public InvalidOperationException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class ObjectDisposedException : InvalidOperationException
	{
		private readonly string? _objectName;

		public ObjectDisposedException(string? objectName) : this(objectName, "Cannot access a disposed object.") { }

		public ObjectDisposedException(string? objectName, string? message) : base(message)
		{
			_objectName = objectName;
		}

		public string ObjectName => _objectName ?? "";

		public override string Message
		{
			get
			{
				string message = base.Message;
				return string.IsNullOrEmpty(_objectName) ? message : message + Environment.NewLine + "Object name: '" + _objectName + "'.";
			}
		}
	}

	public class UnauthorizedAccessException : SystemException
	{
		public UnauthorizedAccessException() : base("Attempted to perform an unauthorized operation.") { }
		public UnauthorizedAccessException(string? message) : base(message) { }
		public UnauthorizedAccessException(string? message, Exception? inner) : base(message, inner) { }
	}

	public class NotSupportedException : SystemException
	{
		public NotSupportedException() : base("Specified method is not supported.") { }
		public NotSupportedException(string? message) : base(message) { }
		public NotSupportedException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class PlatformNotSupportedException : NotSupportedException
	{
		public PlatformNotSupportedException() : base("Operation is not supported on this platform.") { }
		public PlatformNotSupportedException(string? message) : base(message) { }
	}

	public class NotImplementedException : SystemException
	{
		public NotImplementedException() : base("The method or operation is not implemented.") { }
		public NotImplementedException(string? message) : base(message) { }
	}

	public class ArgumentException : SystemException
	{
		private readonly string? _paramName;

		public ArgumentException() : base("Value does not fall within the expected range.") { }
		public ArgumentException(string? message) : base(message) { }
		public ArgumentException(string? message, Exception? innerException) : base(message, innerException) { }

		public ArgumentException(string? message, string? paramName) : base(message)
		{
			_paramName = paramName;
		}

		public ArgumentException(string? message, string? paramName, Exception? innerException) : base(message, innerException)
		{
			_paramName = paramName;
		}

		public virtual string? ParamName => _paramName;

		/// <summary>The message, followed by the name of the parameter when there is one.</summary>
		public override string Message
		{
			get
			{
				string message = base.Message;
				return string.IsNullOrEmpty(_paramName) ? message : message + " (Parameter '" + _paramName + "')";
			}
		}
	}

	public class ArgumentNullException : ArgumentException
	{
		public ArgumentNullException() : base("Value cannot be null.") { }
		public ArgumentNullException(string? paramName) : base("Value cannot be null.", paramName) { }
		public ArgumentNullException(string? paramName, string? message) : base(message, paramName) { }
	}

	public class ArgumentOutOfRangeException : ArgumentException
	{
		public ArgumentOutOfRangeException() : base("Specified argument was out of the range of valid values.") { }
		public ArgumentOutOfRangeException(string? paramName) : base("Specified argument was out of the range of valid values.", paramName) { }
		public ArgumentOutOfRangeException(string? paramName, string? message) : base(message, paramName) { }
	}
}
