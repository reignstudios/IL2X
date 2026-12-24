using System;
using IL2X.Java.Lang;

namespace IL2X.Runtime
{
	/// <summary>
	/// What the JVM throws by itself, as the exceptions .NET throws in the same place. The checks of a program
	/// are those of the JVM (a null reference, an index, a cast, a division), so the JVM throws its own
	/// exceptions for them, and a handler of the program gets the .NET exception made here.
	/// </summary>
	internal static class JavaExceptions
	{
		/// <summary>The exception of each type whose static constructor has thrown, by the name of the class of the type.</summary>
		private static IL2X.Java.Util.HashMap? s_failedTypes;

		/// <summary>
		/// Called where the static constructor of a type ends with an exception. The result is what the
		/// constructor of the class throws in its place: the TypeInitializationException of the type, which
		/// the JVM hands on inside its own error and <see cref="Caught"/> takes out again. The JVM remembers
		/// that the class has failed and says so at every later access, with the name of the class only, so
		/// the exception is kept here.
		/// </summary>
		[NativeExport(NativeTarget.Java, "exception.cctor")]
		internal static object FailedStaticConstructor(object thrown, string typeName, string className)
		{
			object caught = Caught(thrown);
			if (caught is not Exception inner) return caught;

			var failed = new TypeInitializationException(typeName, inner);
			s_failedTypes ??= new IL2X.Java.Util.HashMap();
			s_failedTypes.Put(className, failed);
			return failed;
		}

		/// <summary>
		/// Called where a catch handler of the program begins to look at what was thrown. The result is the
		/// exception the handlers see: the object itself when it is an exception of the program, the .NET
		/// exception for one of the JVM. An error of the JVM that is no exception to .NET (a stack overflow,
		/// a class that does not load) comes back as it is, and no handler of the program takes it.
		/// </summary>
		[NativeExport(NativeTarget.Java, "exception.caught")]
		internal static object Caught(object thrown)
		{
			if (thrown is Exception) return thrown;

			// a static constructor that threw: the exception FailedStaticConstructor made, at the first access
			// to the type and at every later one
			if (thrown is ExceptionInInitializerError)
			{
				if ((object?)((Throwable)thrown).GetCause() is TypeInitializationException failed) return failed;
				return thrown;
			}
			if (thrown is NoClassDefFoundError)
			{
				string? message = ((Throwable)thrown).GetMessage();
				const string CouldNot = "Could not initialize class ";
				if (message != null && message.StartsWith(CouldNot) && s_failedTypes != null && s_failedTypes.Get(message.Substring(CouldNot.Length)) is TypeInitializationException failed) return failed;
				return thrown;
			}

			Exception? made = null;
			if (thrown is NullPointerException) made = new NullReferenceException();
			else if (thrown is JavaArithmeticException) made = new DivideByZeroException();
			else if (thrown is IndexOutOfBoundsException) made = new IndexOutOfRangeException();
			else if (thrown is ClassCastException) made = new InvalidCastException();
			else if (thrown is NegativeArraySizeException) made = new OverflowException();
			else if (thrown is ArrayStoreException) made = new ArrayTypeMismatchException();
			else if (thrown is OutOfMemoryError) made = new OutOfMemoryException();
			else if (thrown is IllegalMonitorStateException) made = new System.Threading.SynchronizationLockException();
			else if (thrown is UnsupportedOperationException) made = new NotSupportedException(((Throwable)thrown).GetMessage());
			else if (thrown is JavaException) made = new JavaRuntimeException(((Throwable)thrown).ToString(), thrown);
			if (made == null) return thrown;

			// where it was thrown is where the JVM threw
			((Throwable)(object)made).SetStackTrace(((Throwable)thrown).GetStackTrace());
			return made;
		}

		/// <summary>The exit code of a program that ends with an exception nothing took, on every target of IL2X.</summary>
		private const int UnhandledExitCode = 255;

		/// <summary>
		/// Called by the <c>main</c> of the program with what left the entry point: the report on standard error,
		/// as the other targets write it, with the stack trace of Java behind it, and the end of the JVM.
		/// </summary>
		[NativeExport(NativeTarget.Java, "exception.unhandled")]
		internal static void Unhandled(object thrown)
		{
			var report = (Throwable)Caught(thrown);
			IL2X.Java.IO.PrintStream error = JavaSystem.Error;
			error.Print("Unhandled exception. ");
			report.PrintStackTrace();
			error.Flush();
			JavaSystem.Exit(UnhandledExitCode);
		}
	}

	/// <summary>
	/// An exception of Java that .NET has no exception for. Its message is the name of the class of Java and its
	/// message. The library catches it where it calls Java and makes the exception .NET has for the failure
	/// (a SocketException for what a channel throws); <see cref="Thrown"/> is what it asks which failure it was.
	/// </summary>
	internal sealed class JavaRuntimeException : SystemException
	{
		/// <summary>The exception of Java itself.</summary>
		internal readonly object Thrown;

		internal JavaRuntimeException(string message, object thrown) : base(message)
		{
			Thrown = thrown;
		}

		/// <summary>The message of the exception of Java alone, without the name of its class; an empty text when it has none.</summary>
		internal string JavaMessage => ((Throwable)Thrown).GetMessage() ?? "";
	}
}
