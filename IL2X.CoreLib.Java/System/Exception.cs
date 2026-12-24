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

		public ArgumentException(string? message, string? paramName, Exception? innerException) : base(message, innerException)
		{
			_paramName = paramName;
		}

		public virtual string? ParamName => _paramName;

		public static void ThrowIfNullOrEmpty([System.Diagnostics.CodeAnalysis.NotNull] string? argument,
			[System.Runtime.CompilerServices.CallerArgumentExpression("argument")] string? paramName = null)
		{
			if (argument == null) throw new ArgumentNullException(paramName);
			if (argument.Length == 0) throw new ArgumentException("The value cannot be an empty string.", paramName);
		}

		public static void ThrowIfNullOrWhiteSpace([System.Diagnostics.CodeAnalysis.NotNull] string? argument,
			[System.Runtime.CompilerServices.CallerArgumentExpression("argument")] string? paramName = null)
		{
			if (argument == null) throw new ArgumentNullException(paramName);
			if (string.IsNullOrWhiteSpace(argument))
				throw new ArgumentException("The value cannot be an empty string or composed entirely of whitespace.", paramName);
		}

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
		public ArgumentNullException(string? message, Exception? innerException) : base(message, innerException) { }

		public static void ThrowIfNull([System.Diagnostics.CodeAnalysis.NotNull] object? argument,
			[System.Runtime.CompilerServices.CallerArgumentExpression("argument")] string? paramName = null)
		{
			if (argument == null) throw new ArgumentNullException(paramName);
		}
	}

	public class ArgumentOutOfRangeException : ArgumentException
	{
		public ArgumentOutOfRangeException() : base("Specified argument was out of the range of valid values.") { }
		public ArgumentOutOfRangeException(string? paramName) : base("Specified argument was out of the range of valid values.", paramName) { }
		public ArgumentOutOfRangeException(string? paramName, string? message) : base(message, paramName) { }
		public ArgumentOutOfRangeException(string? message, Exception? innerException) : base(message, innerException) { }

		public ArgumentOutOfRangeException(string? paramName, object? actualValue, string? message) : base(message, paramName)
		{
			ActualValue = actualValue;
		}

		/// <summary>The value of the argument that was out of range, when the code that threw gave one.</summary>
		public virtual object? ActualValue { get; }

		public override string Message
		{
			get
			{
				string message = base.Message;
				if (ActualValue == null) return message;
				return message + Environment.NewLine + "Actual value was " + ActualValue + ".";
			}
		}

		public static void ThrowIfEqual<T>(T value, T other,
			[System.Runtime.CompilerServices.CallerArgumentExpression("value")] string? paramName = null) where T : IEquatable<T>?
		{
			if (System.Collections.Generic.EqualityComparer<T>.Default.Equals(value, other))
				throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + Text(value) + "') must not be equal to '" + Text(other) + "'.");
		}

		public static void ThrowIfNotEqual<T>(T value, T other,
			[System.Runtime.CompilerServices.CallerArgumentExpression("value")] string? paramName = null) where T : IEquatable<T>?
		{
			if (!System.Collections.Generic.EqualityComparer<T>.Default.Equals(value, other))
				throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + Text(value) + "') must be equal to '" + Text(other) + "'.");
		}

		public static void ThrowIfGreaterThan<T>(T value, T other,
			[System.Runtime.CompilerServices.CallerArgumentExpression("value")] string? paramName = null) where T : IComparable<T>
		{
			if (value.CompareTo(other) > 0)
				throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + Text(value) + "') must be less than or equal to '" + Text(other) + "'.");
		}

		public static void ThrowIfGreaterThanOrEqual<T>(T value, T other,
			[System.Runtime.CompilerServices.CallerArgumentExpression("value")] string? paramName = null) where T : IComparable<T>
		{
			if (value.CompareTo(other) >= 0)
				throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + Text(value) + "') must be less than '" + Text(other) + "'.");
		}

		public static void ThrowIfLessThan<T>(T value, T other,
			[System.Runtime.CompilerServices.CallerArgumentExpression("value")] string? paramName = null) where T : IComparable<T>
		{
			if (value.CompareTo(other) < 0)
				throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + Text(value) + "') must be greater than or equal to '" + Text(other) + "'.");
		}

		public static void ThrowIfLessThanOrEqual<T>(T value, T other,
			[System.Runtime.CompilerServices.CallerArgumentExpression("value")] string? paramName = null) where T : IComparable<T>
		{
			if (value.CompareTo(other) <= 0)
				throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + Text(value) + "') must be greater than '" + Text(other) + "'.");
		}

		private static string Text<T>(T value) => value?.ToString() ?? "null";
	}

	/// <summary>The base .NET once meant for the exceptions of programs.</summary>
	public class ApplicationException : Exception
	{
		public ApplicationException() : base("Error in the application.") { }
		public ApplicationException(string? message) : base(message) { }
		public ApplicationException(string? message, Exception? innerException) : base(message, innerException) { }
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

	public class ObjectDisposedException : InvalidOperationException
	{
		private readonly string? _objectName;

		public ObjectDisposedException(string? objectName) : this(objectName, "Cannot access a disposed object.") { }

		public ObjectDisposedException(string? objectName, string? message) : base(message)
		{
			_objectName = objectName;
		}

		public string ObjectName => _objectName ?? "";

		/// <summary>Throws when the condition holds, naming the type of the instance as the object.</summary>
		public static void ThrowIf([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(true)] bool condition, object instance)
		{
			if (condition) throw new ObjectDisposedException(instance?.GetType().FullName);
		}

		public static void ThrowIf([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(true)] bool condition, Type type)
		{
			if (condition) throw new ObjectDisposedException(type?.FullName);
		}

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

	/// <summary>The time allotted for an operation has run out.</summary>
	public class TimeoutException : SystemException
	{
		public TimeoutException() : base("The operation has timed out.") { }
		public TimeoutException(string? message) : base(message) { }
		public TimeoutException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>A member of a class is used in a way its accessibility does not allow.</summary>
	public class MemberAccessException : SystemException
	{
		public MemberAccessException() : base("Cannot access member.") { }
		public MemberAccessException(string? message) : base(message) { }
		public MemberAccessException(string? message, Exception? inner) : base(message, inner) { }
	}

	/// <summary>A field is used in a way it does not allow: a constant or a readonly static field is written.</summary>
	public class FieldAccessException : MemberAccessException
	{
		public FieldAccessException() : base("Attempted to access a field that is not accessible by the caller.") { }
		public FieldAccessException(string? message) : base(message) { }
		public FieldAccessException(string? message, Exception? inner) : base(message, inner) { }
	}

	/// <summary>A member that does not exist is used.</summary>
	public class MissingMemberException : MemberAccessException
	{
		public MissingMemberException() : base("Attempted to access a missing member.") { }
		public MissingMemberException(string? message) : base(message) { }
		public MissingMemberException(string? message, Exception? inner) : base(message, inner) { }
	}

	/// <summary>A method or constructor that does not exist is called.</summary>
	public class MissingMethodException : MissingMemberException
	{
		public MissingMethodException() : base("Attempted to access a missing method.") { }
		public MissingMethodException(string? message) : base(message) { }
		public MissingMethodException(string? message, Exception? inner) : base(message, inner) { }
	}
}
