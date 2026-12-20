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

		private System.Collections.IDictionary? _data;

		/// <summary>Values the program attaches to the exception. Deviation from .NET: the keys are in no particular order.</summary>
		public virtual System.Collections.IDictionary Data => _data ??= new System.Collections.Hashtable();

		/// <summary>
		/// The error code native code knows the exception by: the one the program or the constructor set,
		/// otherwise the one .NET gives the class of the exception (and so the classes derived from it).
		///
		/// The classes do not set their code when an exception is made, which every program would pay for;
		/// it is looked up here when it is asked for. Deviation from .NET: the classes of System.Xml and of
		/// cryptography have the code of their base class, not one of their own.
		/// </summary>
		public int HResult
		{
			get => _hasHResult ? _hResult : ClassHResult(this);
			set
			{
				_hResult = value;
				_hasHResult = true;
			}
		}

		/// <summary>What <see cref="HResult"/> was set to; only for classes that set it in every constructor.</summary>
		internal int _hResult;
		private bool _hasHResult;

		/// <summary>The codes of the exception classes of .NET: a class is asked for before its base class.</summary>
		private static int ClassHResult(Exception e)
		{
			if (e is ArgumentException)
			{
				if (e is ArgumentNullException) return unchecked((int)0x80004003);
				if (e is ArgumentOutOfRangeException) return unchecked((int)0x80131502);
				return unchecked((int)0x80070057);
			}
			if (e is ArithmeticException)
			{
				if (e is DivideByZeroException) return unchecked((int)0x80020012);
				if (e is OverflowException) return unchecked((int)0x80131516);
				return unchecked((int)0x80070216);
			}
			if (e is InvalidOperationException) return e is ObjectDisposedException ? unchecked((int)0x80131622) : unchecked((int)0x80131509);
			if (e is NotSupportedException) return e is PlatformNotSupportedException ? unchecked((int)0x80131539) : unchecked((int)0x80131515);
			if (e is NullReferenceException) return unchecked((int)0x80004003);
			if (e is InvalidCastException) return unchecked((int)0x80004002);
			if (e is IndexOutOfRangeException) return unchecked((int)0x80131508);
			if (e is NotImplementedException) return unchecked((int)0x80004001);
			if (e is FormatException) return unchecked((int)0x80131537);
			if (e is OutOfMemoryException) return unchecked((int)0x8007000E);
			if (e is OperationCanceledException) return unchecked((int)0x8013153B);
			if (e is System.Collections.Generic.KeyNotFoundException) return unchecked((int)0x80131577);
			if (e is System.IO.IOException)
			{
				if (e is System.IO.FileNotFoundException) return unchecked((int)0x80070002);
				if (e is System.IO.DirectoryNotFoundException) return unchecked((int)0x80070003);
				if (e is System.IO.EndOfStreamException) return unchecked((int)0x80070026);
				return unchecked((int)0x80131620);
			}
			if (e is UnauthorizedAccessException) return unchecked((int)0x80070005);
			if (e is TimeoutException) return unchecked((int)0x80131505);
			if (e is ArrayTypeMismatchException) return unchecked((int)0x80131503);
			if (e is RankException) return unchecked((int)0x80131517);
			if (e is MemberAccessException)
			{
				if (e is MissingMethodException) return unchecked((int)0x80131513);
				if (e is MissingMemberException) return unchecked((int)0x80131512);
				if (e is FieldAccessException) return unchecked((int)0x80131507);
				return unchecked((int)0x8013151A);
			}
			if (e is TypeLoadException)
			{
				if (e is DllNotFoundException) return unchecked((int)0x80131524);
				if (e is EntryPointNotFoundException) return unchecked((int)0x80131523);
				return unchecked((int)0x80131522);
			}
			if (e is System.Runtime.InteropServices.MarshalDirectiveException) return unchecked((int)0x80131535);
			if (e is System.Threading.SynchronizationLockException) return unchecked((int)0x80131518);
			if (e is System.Threading.ThreadStateException) return unchecked((int)0x80131520);
			if (e is System.Threading.ThreadAbortException) return unchecked((int)0x80131530);
			if (e is System.Threading.AbandonedMutexException) return unchecked((int)0x8013152D);
			if (e is System.Reflection.AmbiguousMatchException) return unchecked((int)0x8000211D);
			if (e is System.Reflection.TargetException) return unchecked((int)0x80131603);
			if (e is System.Reflection.TargetInvocationException) return unchecked((int)0x80131604);
			if (e is System.Reflection.TargetParameterCountException) return unchecked((int)0x8002000E);
			if (e is System.Runtime.Serialization.SerializationException) return unchecked((int)0x8013150C);
			if (e is CannotUnloadAppDomainException) return unchecked((int)0x80131015);
			if (e is ApplicationException) return unchecked((int)0x80131600);
			if (e is SystemException) return unchecked((int)0x80131501);
			return unchecked((int)0x80131500);
		}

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

	/// <summary>
	/// The static constructor of a type has thrown: what the access that ran the constructor throws, and every
	/// later access to the type, with the exception of the constructor as <see cref="Exception.InnerException"/>.
	/// </summary>
	public sealed unsafe class TypeInitializationException : SystemException
	{
		private string? _typeName;

		/// <summary>The name as the runtime has it (UTF-8 text), until the name is asked for.</summary>
		private readonly byte* _nativeTypeName;

		public TypeInitializationException(string? fullTypeName, Exception? innerException)
			: base(null, innerException)
		{
			_typeName = fullTypeName ?? "";
		}

		/// <summary>
		/// For the runtime (IL2X.Runtime.ThrowHelper). It makes the exception in a place where no method can
		/// be called (a thread of asm.js could be suspended in one), so this only stores what it is given,
		/// and the name becomes a string when the program asks for it.
		/// </summary>
		internal TypeInitializationException(byte* typeName, Exception? innerException)
			: base(null, innerException)
		{
			_nativeTypeName = typeName;
		}

		public string TypeName
		{
			get
			{
				// two threads that come here at once store strings with the same text
				if (_typeName == null) _typeName = _nativeTypeName != null ? String.CreateFromUtf8(_nativeTypeName) : "";
				return _typeName;
			}
		}

		public override string Message => "The type initializer for '" + TypeName + "' threw an exception.";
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

		public static unsafe void ThrowIfNull([System.Diagnostics.CodeAnalysis.NotNull] void* argument,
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
}
