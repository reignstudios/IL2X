using IL2X;
using IL2X.Java.Lang;

namespace System
{
	/// <summary>
	/// An exception is a <c>java.lang.RuntimeException</c>: the JVM throws and catches it like its own, and
	/// its handlers are the handlers of the class file.
	/// </summary>
	[JavaSuperclass("java/lang/RuntimeException")]
	public class Exception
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

		public virtual string Message => _message ?? "Exception of type '" + TypeName + "' was thrown.";

		public Exception? InnerException => _innerException;

		/// <summary>The exception at the end of the chain of inner exceptions; the exception itself when it has none.</summary>
		public virtual Exception GetBaseException()
		{
			Exception current = this;
			while (current._innerException != null) current = current._innerException;
			return current;
		}

		/// <summary>Deviation from .NET: empty. Where an exception was thrown is known to the JVM, which prints it for one nobody catches.</summary>
		public virtual string? StackTrace => null;

		public int HResult { get; set; }
		public virtual string? Source { get; set; }

		// the name of the class, which is the name of the type for one that is not generic and not nested
		private string TypeName => Class.Of(this).GetName();

		public override string ToString()
		{
			string text = TypeName + ": " + Message;
			if (_innerException != null)
			{
				// as .NET writes it, without the stack traces
				text = text + Environment.NewLine + " ---> " + _innerException.ToString() + Environment.NewLine + "   --- End of inner exception stack trace ---";
			}
			return text;
		}
	}

	public class SystemException : Exception
	{
		public SystemException() { }
		public SystemException(string? message) : base(message) { }
		public SystemException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class ArithmeticException : SystemException
	{
		public ArithmeticException() : base("Overflow or underflow in the arithmetic operation.") { }
		public ArithmeticException(string? message) : base(message) { }
		public ArithmeticException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class OverflowException : ArithmeticException
	{
		public OverflowException() : base("Arithmetic operation resulted in an overflow.") { }
		public OverflowException(string? message) : base(message) { }
		public OverflowException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class DivideByZeroException : ArithmeticException
	{
		public DivideByZeroException() : base("Attempted to divide by zero.") { }
		public DivideByZeroException(string? message) : base(message) { }
		public DivideByZeroException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class NullReferenceException : SystemException
	{
		public NullReferenceException() : base("Object reference not set to an instance of an object.") { }
		public NullReferenceException(string? message) : base(message) { }
		public NullReferenceException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public sealed class IndexOutOfRangeException : SystemException
	{
		public IndexOutOfRangeException() : base("Index was outside the bounds of the array.") { }
		public IndexOutOfRangeException(string? message) : base(message) { }
		public IndexOutOfRangeException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class InvalidCastException : SystemException
	{
		public InvalidCastException() : base("Specified cast is not valid.") { }
		public InvalidCastException(string? message) : base(message) { }
		public InvalidCastException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class InvalidOperationException : SystemException
	{
		public InvalidOperationException() : base("Operation is not valid due to the current state of the object.") { }
		public InvalidOperationException(string? message) : base(message) { }
		public InvalidOperationException(string? message, Exception? innerException) : base(message, innerException) { }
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
		public PlatformNotSupportedException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class NotImplementedException : SystemException
	{
		public NotImplementedException() : base("The method or operation is not implemented.") { }
		public NotImplementedException(string? message) : base(message) { }
		public NotImplementedException(string? message, Exception? innerException) : base(message, innerException) { }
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

		public virtual string? ParamName => _paramName;

		public override string Message
		{
			get
			{
				string message = base.Message;
				return _paramName is null || _paramName.Length == 0 ? message : message + " (Parameter '" + _paramName + "')";
			}
		}
	}

	public class ArgumentNullException : ArgumentException
	{
		public ArgumentNullException() : base("Value cannot be null.") { }
		public ArgumentNullException(string? paramName) : base("Value cannot be null.", paramName) { }
		public ArgumentNullException(string? paramName, string? message) : base(message, paramName) { }
		public ArgumentNullException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class ArgumentOutOfRangeException : ArgumentException
	{
		public ArgumentOutOfRangeException() : base("Specified argument was out of the range of valid values.") { }
		public ArgumentOutOfRangeException(string? paramName) : base("Specified argument was out of the range of valid values.", paramName) { }
		public ArgumentOutOfRangeException(string? paramName, string? message) : base(message, paramName) { }
		public ArgumentOutOfRangeException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>
	/// A static constructor has thrown. The access that ran the constructor throws this, and so does every
	/// later access to the type, with the exception of the constructor as <see cref="Exception.InnerException"/>.
	/// </summary>
	public sealed class TypeInitializationException : SystemException
	{
		private readonly string _typeName;

		public TypeInitializationException(string? fullTypeName, Exception? innerException)
			: base(null, innerException)
		{
			_typeName = fullTypeName ?? "";
		}

		public string TypeName => _typeName;

		public override string Message => "The type initializer for '" + TypeName + "' threw an exception.";
	}

	public class ArrayTypeMismatchException : SystemException
	{
		public ArrayTypeMismatchException() : base("Attempted to access an element as a type incompatible with the array.") { }
		public ArrayTypeMismatchException(string? message) : base(message) { }
		public ArrayTypeMismatchException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class OutOfMemoryException : SystemException
	{
		public OutOfMemoryException() : base("Insufficient memory to continue the execution of the program.") { }
		public OutOfMemoryException(string? message) : base(message) { }
		public OutOfMemoryException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class FormatException : SystemException
	{
		public FormatException() : base("One of the identified items was in an invalid format.") { }
		public FormatException(string? message) : base(message) { }
		public FormatException(string? message, Exception? innerException) : base(message, innerException) { }
	}
}
