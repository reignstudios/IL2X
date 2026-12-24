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

			Exception? made = null;
			if (thrown is NullPointerException) made = new NullReferenceException();
			else if (thrown is JavaArithmeticException) made = new DivideByZeroException();
			else if (thrown is IndexOutOfBoundsException) made = new IndexOutOfRangeException();
			else if (thrown is ClassCastException) made = new InvalidCastException();
			else if (thrown is NegativeArraySizeException) made = new OverflowException();
			else if (thrown is ArrayStoreException) made = new ArrayTypeMismatchException();
			else if (thrown is OutOfMemoryError) made = new OutOfMemoryException();
			else if (thrown is UnsupportedOperationException) made = new NotSupportedException(((Throwable)thrown).GetMessage());
			else if (thrown is JavaException) made = new JavaRuntimeException(((Throwable)thrown).ToString());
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

	/// <summary>An exception of Java that .NET has no exception for. Its message is the name of the class of Java and its message.</summary>
	internal sealed class JavaRuntimeException : SystemException
	{
		internal JavaRuntimeException(string message) : base(message) { }
	}
}
